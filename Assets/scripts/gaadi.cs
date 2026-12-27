using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class gaadi : MonoBehaviour
{
    [SerializeField] float speed = 5f;

    [Header("Lane Changing")]
    [SerializeField] private float minChangeInterval = 2.5f;
    [SerializeField] private float maxChangeInterval = 5.5f;
    [SerializeField] private float lateralSpeed = 2.5f;
    [SerializeField] private float safeGap = 14f;
    [SerializeField] private float playerSafeGap = 25f;
    [SerializeField] private float maxYawTilt = 8f;
    [SerializeField] private float yawSpeed = 30f;

    [Header("Difficulty (player speed as shown on the HUD)")]
    [SerializeField] private float slowTierSpeed = 40f;
    [SerializeField] private float midTierSpeed = 50f;
    [SerializeField] private float fastTierSpeed = 60f;
    [Range(0f, 1f)] [SerializeField] private float slowTierChance = 0.3f;
    [Range(0f, 1f)] [SerializeField] private float midTierChance = 0.4f;
    [Range(0f, 1f)] [SerializeField] private float fastTierChance = 0.5f;

    private static readonly List<gaadi> activeTraffic = new List<gaadi>();

    private float[] laneXPositions;
    private Transform player;
    private carscripts playerScript;
    private float eagerness;
    private int laneIndex;
    private int targetLane;
    private float remainingShift;
    private float changeTimer;
    private float yaw;
    private Vector3 localCentre;
    private float halfLength;

    private Vector3 Centre => transform.TransformPoint(localCentre);

    void OnEnable()
    {
        activeTraffic.Add(this);
    }

    void OnDisable()
    {
        activeTraffic.Remove(this);
    }

    // Called by the traffic manager right after spawning.
    public void SetUpLanes(float[] lanes, int startLane, Transform playerCar)
    {
        laneXPositions = lanes;
        laneIndex = targetLane = startLane;
        player = playerCar;
        playerScript = playerCar != null ? playerCar.GetComponent<carscripts>() : null;
        // Rolled once per car, so only that share of the traffic ever changes lanes.
        eagerness = Random.value;
        changeTimer = Random.Range(minChangeInterval, maxChangeInterval);
        MeasureBody();
    }

    // Model pivots sit well away from the visible body, so distances are measured from the colliders.
    private void MeasureBody()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>();
        if (colliders.Length == 0) return;

        Bounds bounds = colliders[0].bounds;
        for (int i = 1; i < colliders.Length; i++)
        {
            bounds.Encapsulate(colliders[i].bounds);
        }

        localCentre = transform.InverseTransformPoint(bounds.center);
        halfLength = bounds.extents.z;
    }

    // Update is called once per frame
    void Update()
    {
        transform.Translate(0f, 0f, speed * Time.deltaTime, Space.World);

        if (laneXPositions == null) return;

        if (targetLane == laneIndex)
        {
            changeTimer -= Time.deltaTime;
            if (changeTimer <= 0f)
            {
                changeTimer = Random.Range(minChangeInterval, maxChangeInterval);
                TryStartLaneChange();
            }
        }
        else
        {
            ShiftTowardsTargetLane();
        }

        UpdateYawTilt();
    }

    private bool WantsToChangeLane()
    {
        if (playerScript == null) return false;

        float playerSpeed = playerScript.findspeed();
        if (playerSpeed < slowTierSpeed) return false;

        float chance = playerSpeed >= fastTierSpeed ? fastTierChance
            : playerSpeed >= midTierSpeed ? midTierChance
            : slowTierChance;
        return eagerness <= chance;
    }

    private void TryStartLaneChange()
    {
        if (laneXPositions.Length < 2 || !WantsToChangeLane()) return;
        if (player != null && Mathf.Abs(Centre.z - player.position.z) < playerSafeGap) return;

        int newLane;
        if (laneIndex == 0)
        {
            newLane = 1;
        }
        else if (laneIndex == laneXPositions.Length - 1)
        {
            newLane = laneIndex - 1;
        }
        else
        {
            newLane = Random.value < 0.5f ? laneIndex - 1 : laneIndex + 1;
        }

        if (!IsLaneClear(newLane)) return;

        targetLane = newLane;
        remainingShift = laneXPositions[targetLane] - laneXPositions[laneIndex];
    }

    private bool IsLaneClear(int lane)
    {
        float z = Centre.z;

        for (int i = 0; i < activeTraffic.Count; i++)
        {
            gaadi other = activeTraffic[i];
            if (other == this || other.laneXPositions == null) continue;

            // A car that is mid-change holds both its old and new lane.
            if (other.laneIndex != lane && other.targetLane != lane) continue;

            float requiredGap = Mathf.Max(safeGap, halfLength + other.halfLength + 2f);
            if (Mathf.Abs(other.Centre.z - z) < requiredGap) return false;
        }

        return true;
    }

    private void ShiftTowardsTargetLane()
    {
        float next = Mathf.MoveTowards(remainingShift, 0f, lateralSpeed * Time.deltaTime);
        transform.position += new Vector3(remainingShift - next, 0f, 0f);
        remainingShift = next;

        if (remainingShift == 0f)
        {
            laneIndex = targetLane;
        }
    }

    private void UpdateYawTilt()
    {
        // Straightens out over the last metre of the move.
        float targetYaw = maxYawTilt * Mathf.Clamp(remainingShift, -1f, 1f);
        float nextYaw = Mathf.MoveTowards(yaw, targetYaw, yawSpeed * Time.deltaTime);
        if (nextYaw == yaw) return;

        transform.RotateAround(Centre, Vector3.up, nextYaw - yaw);
        yaw = nextYaw;
    }
}
