using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class carscripts : MonoBehaviour
{
    public float carspeed = 10f;
    public float steeringangle = 30f;
    public Transform centremass;
    public Rigidbody rigidbody;
    public WheelCollider frontrightwheel;
    public WheelCollider frontleftwheel;
    public WheelCollider backrightwheel;
    public WheelCollider backleftwheel;

    public Transform frontrightwheeltransform;
    public Transform frontleftwheeltransform;
    public Transform backrightwheeltransform;
    public Transform backleftwheeltransform;
    public GameObject fadein;
    float verticalinput;
    float horizontalinput;
    public Animator animator;

    [Header("Feedback References")]
    public CameraFeelController cameraFeel;

    [Header("Feedback & Crash UI References")]
    public GameObject playerControlsCanvas;
    public GameObject gameOverPanel;
    public TextMeshProUGUI finalScoreText;
    public canvamanager canvasManager;

    [Header("Launch Boost (speed as shown on the HUD)")]
    [SerializeField] private float launchBoost = 3f;
    [SerializeField] private float launchBoostEndSpeed = 15f;

    [Header("Handling (speed as shown on the HUD)")]
    [SerializeField] private float lowSpeedGrip = 1.9f;
    [SerializeField] private float highSpeedGrip = 2.3f;
    [SerializeField] private float steerReduceStartSpeed = 20f;
    [SerializeField] private float steerReduceEndSpeed = 45f;
    [Range(0.2f, 1f)] [SerializeField] private float highSpeedSteerFactor = 0.5f;
    [SerializeField] private float stabilityAngularDamping = 1.75f;

    private float appliedGrip;

    [Header("Mobile Controls")]
    [SerializeField] private PedalButton brakePedal;

    [Header("VFX Particle Systems")]
    public ParticleSystem leftExhaustFlame;
    public ParticleSystem rightExhaustFlame;
    public ParticleSystem leftTireSmoke;
    public ParticleSystem rightTireSmoke;
    public ParticleSystem collisionSparks;

    [Header("Audio")]
    [SerializeField] private AUDIOMANAGER audioManager;

    [SerializeField] private float peakExhaustSpeed = 75f;
    [SerializeField] private float minExhaustRate = 25f;
    [SerializeField] private float maxExhaustRate = 95f;
    [SerializeField] private float minExhaustSize = 0.22f;
    [SerializeField] private float maxExhaustSize = 0.45f;
    [SerializeField] private float minExhaustSpeed = 6f;
    [SerializeField] private float maxExhaustSpeed = 14f;

    private ParticleSystem.EmissionModule leftExhaustEmission, rightExhaustEmission;
    private ParticleSystem.EmissionModule leftSmokeEmission, rightSmokeEmission;
    private ParticleSystem.MainModule leftExhaustMain, rightExhaustMain;

    private bool isCrashed = false;
    private bool isNewHighScore = false;

    void Start()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        rigidbody.centerOfMass = centremass.localPosition;
        rigidbody.angularDamping = stabilityAngularDamping;
        ApplyGrip(lowSpeedGrip);

        if (audioManager == null)
        {
            audioManager = FindFirstObjectByType<AUDIOMANAGER>();
        }

        if (leftExhaustFlame != null)
        {
            leftExhaustEmission = leftExhaustFlame.emission;
            leftExhaustMain = leftExhaustFlame.main;
            leftExhaustEmission.rateOverTime = 0f;
            leftExhaustFlame.Play();
        }

        if (rightExhaustFlame != null)
        {
            rightExhaustEmission = rightExhaustFlame.emission;
            rightExhaustMain = rightExhaustFlame.main;
            rightExhaustEmission.rateOverTime = 0f;
            rightExhaustFlame.Play();
        }

        if (leftTireSmoke != null)
        {
            leftSmokeEmission = leftTireSmoke.emission;
            leftSmokeEmission.rateOverTime = 0f;
            leftTireSmoke.Play();
        }

        if (rightTireSmoke != null)
        {
            rightSmokeEmission = rightTireSmoke.emission;
            rightSmokeEmission.rateOverTime = 0f;
            rightTireSmoke.Play();
        }

        if (collisionSparks != null)
        {
            collisionSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void FixedUpdate()
    {
        if (isCrashed)
        {
            UpdateVFX();
            UpdateAudio();
            return;
        }

        motorforce();
        updatewheel();
        getinput();
        steering();
        applybrakes();
        powersteering();
        UpdateVFX();
        UpdateAudio();
    }

    private void UpdateAudio()
    {
        if (audioManager == null) return;

        float currentSpeed = findspeed();
        audioManager.UpdateEngineAudio(Mathf.Clamp01(currentSpeed / peakExhaustSpeed), verticalinput > 0.05f, isCrashed);

        bool isSkidding = !isCrashed &&
            ((Mathf.Abs(horizontalinput) > 0.2f && currentSpeed > 15f) ||
             (IsBraking() && currentSpeed > 10f));
        audioManager.UpdateTireScreech(isSkidding);
    }

    private void UpdateVFX()
    {
        if (isCrashed)
        {
            if (leftExhaustFlame != null)
            {
                leftExhaustEmission.rateOverTime = 0f;
            }

            if (rightExhaustFlame != null)
            {
                rightExhaustEmission.rateOverTime = 0f;
            }

            if (leftTireSmoke != null)
            {
                leftSmokeEmission.rateOverTime = 0f;
            }

            if (rightTireSmoke != null)
            {
                rightSmokeEmission.rateOverTime = 0f;
            }

            return;
        }

        float currentSpeed = findspeed();
        bool isAccelerating = verticalinput > 0.05f;
        bool boostTireSmoke =
            (Mathf.Abs(horizontalinput) > 0.15f && currentSpeed > 10f) ||
            (IsBraking() && currentSpeed > 10f);
        float smokeRate = boostTireSmoke ? 85f : currentSpeed > 12f ? 30f : 0f;

        if (leftExhaustFlame != null)
        {
            if (isAccelerating)
            {
                float speedFactor = Mathf.Clamp01(currentSpeed / peakExhaustSpeed);
                leftExhaustEmission.rateOverTime = Mathf.Lerp(minExhaustRate, maxExhaustRate, speedFactor);
                leftExhaustMain.startSize = Mathf.Lerp(minExhaustSize, maxExhaustSize, speedFactor);
                leftExhaustMain.startSpeed = Mathf.Lerp(minExhaustSpeed, maxExhaustSpeed, speedFactor);
            }
            else
            {
                leftExhaustEmission.rateOverTime = 0f;
            }
        }

        if (rightExhaustFlame != null)
        {
            if (isAccelerating)
            {
                float speedFactor = Mathf.Clamp01(currentSpeed / peakExhaustSpeed);
                rightExhaustEmission.rateOverTime = Mathf.Lerp(minExhaustRate, maxExhaustRate, speedFactor);
                rightExhaustMain.startSize = Mathf.Lerp(minExhaustSize, maxExhaustSize, speedFactor);
                rightExhaustMain.startSpeed = Mathf.Lerp(minExhaustSpeed, maxExhaustSpeed, speedFactor);
            }
            else
            {
                rightExhaustEmission.rateOverTime = 0f;
            }
        }

        if (leftTireSmoke != null)
        {
            leftSmokeEmission.rateOverTime = smokeRate;
        }

        if (rightTireSmoke != null)
        {
            rightSmokeEmission.rateOverTime = smokeRate;
        }
    }

    void getinput()
    {
        verticalinput = SimpleInput.GetAxis("Vertical");
        horizontalinput = SimpleInput.GetAxis("Horizontal");
    }

    // Space on keyboard, or the on-screen brake pedal.
    private bool IsBraking()
    {
        return Input.GetKey(KeyCode.Space) || (brakePedal != null && brakePedal.IsPressed);
    }

    void applybrakes()
    {
        if (IsBraking())
        {
            frontleftwheel.brakeTorque = 1000f;
            frontrightwheel.brakeTorque = 1000f;
            backleftwheel.brakeTorque = 1000f;
            backrightwheel.brakeTorque = 1000f;
        }
        else
        {
            frontleftwheel.brakeTorque = 0f;
            frontrightwheel.brakeTorque = 0f;
            backleftwheel.brakeTorque = 0f;
            backrightwheel.brakeTorque = 0f;
        }
    }

    void motorforce()
    {
        float torque = carspeed * verticalinput;

        // Extra pull from a standstill, easing back to normal torque by launchBoostEndSpeed. Forward only.
        if (verticalinput > 0f)
        {
            torque *= Mathf.Lerp(launchBoost, 1f, findspeed() / launchBoostEndSpeed);
        }

        frontrightwheel.motorTorque = torque;
        frontleftwheel.motorTorque = torque;
    }

    void steering()
    {
        float currentSpeed = findspeed();

        // Full lock when slow, easing down as speed rises so a quick flick cannot spin the car.
        float steerFactor = Mathf.Lerp(1f, highSpeedSteerFactor,
            Mathf.InverseLerp(steerReduceStartSpeed, steerReduceEndSpeed, currentSpeed));
        float angle = steeringangle * steerFactor * horizontalinput;
        frontleftwheel.steerAngle = angle;
        frontrightwheel.steerAngle = angle;

        float grip = Mathf.Lerp(lowSpeedGrip, highSpeedGrip, currentSpeed / steerReduceEndSpeed);
        if (Mathf.Abs(grip - appliedGrip) > 0.02f)
        {
            ApplyGrip(grip);
        }
    }

    private void ApplyGrip(float grip)
    {
        appliedGrip = grip;
        SetSidewaysStiffness(frontleftwheel, grip);
        SetSidewaysStiffness(frontrightwheel, grip);
        SetSidewaysStiffness(backleftwheel, grip);
        SetSidewaysStiffness(backrightwheel, grip);
    }

    private static void SetSidewaysStiffness(WheelCollider wheel, float stiffness)
    {
        WheelFrictionCurve friction = wheel.sidewaysFriction;
        friction.stiffness = stiffness;
        wheel.sidewaysFriction = friction;
    }

    void powersteering()
    {
        if (horizontalinput == 0)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, 0, 0), Time.deltaTime);
        }
    }

    void updatewheel()
    {
        rotatewheel(frontrightwheel, frontrightwheeltransform);
        rotatewheel(frontleftwheel, frontleftwheeltransform);
        rotatewheel(backrightwheel, backrightwheeltransform);
        rotatewheel(backleftwheel, backleftwheeltransform);
    }

    void rotatewheel(WheelCollider wheelCollider, Transform transform)
    {
        Vector3 pos;
        Quaternion rot;
        wheelCollider.GetWorldPose(out pos, out rot);
        transform.position = pos;
        transform.rotation = rot;
    }

    public float findspeed()
    {
        if (isCrashed) return 0f;

        float speed = rigidbody.linearVelocity.magnitude * 2.23693629f;
        return speed;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isCrashed) return;

        if (collisionSparks != null && collision.contactCount > 0)
        {
            collisionSparks.transform.position = collision.contacts[0].point;
            collisionSparks.Play();
        }

        if (cameraFeel != null && collision.relativeVelocity.magnitude > 2f)
        {
            float impactIntensity = Mathf.Clamp(collision.relativeVelocity.magnitude * 0.15f, 0.8f, 3.5f);
            cameraFeel.TriggerShake(impactIntensity);
        }

        if (collision.gameObject.CompareTag("DEATH"))
        {
            Debug.Log("Game Over! Hit: " + collision.gameObject.name);
            TriggerCrashSequence();
        }
    }

    private void TriggerCrashSequence()
    {
        isCrashed = true;
        rigidbody.linearVelocity = Vector3.zero;
        rigidbody.angularVelocity = Vector3.zero;
        rigidbody.isKinematic = true;
        UpdateVFX();

        if (audioManager != null)
        {
            audioManager.PlayCrashSFX();
        }

        // Saved at the moment of impact, so leaving before the panel appears keeps the record.
        if (canvasManager != null)
        {
            isNewHighScore = canvasManager.TrySaveHighScore();
        }

        gaadi[] trafficVehicles = FindObjectsOfType<gaadi>();
        foreach (gaadi trafficVehicle in trafficVehicles)
        {
            trafficVehicle.enabled = false;
        }

        if (cameraFeel != null)
        {
            cameraFeel.TriggerShake(3.2f);
            cameraFeel.StartCrashOrbit();
        }

        if (playerControlsCanvas != null)
        {
            playerControlsCanvas.SetActive(false);
        }

        StartCoroutine(ShowCrashGameOverUI());
    }

    private IEnumerator ShowCrashGameOverUI()
    {
        yield return new WaitForSecondsRealtime(1.2f);

        if (finalScoreText != null && canvasManager != null)
        {
            int finalScore = canvasManager.FinalScore;
            finalScoreText.text = isNewHighScore
                ? "SCORE: " + finalScore + "\n<color=#FFD700>NEW BEST: " + finalScore + "!</color>"
                : "SCORE: " + finalScore + "\nBEST: " + canvasManager.HighScore;
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
    }

    IEnumerator ShowGameOverUI()
    {
        yield return new WaitForSeconds(0.5f);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }
}