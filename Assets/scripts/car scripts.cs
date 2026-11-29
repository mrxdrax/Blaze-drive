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

    [Header("VFX Particle Systems")]
    public ParticleSystem leftExhaustFlame;
    public ParticleSystem rightExhaustFlame;
    public ParticleSystem leftTireSmoke;
    public ParticleSystem rightTireSmoke;
    public ParticleSystem collisionSparks;

    private ParticleSystem.EmissionModule leftExhaustEmission, rightExhaustEmission;
    private ParticleSystem.EmissionModule leftSmokeEmission, rightSmokeEmission;

    private bool isCrashed = false;

    void Start()
    {
        Time.timeScale = 1f;
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        rigidbody.centerOfMass = centremass.localPosition;

        if (leftExhaustFlame != null)
        {
            leftExhaustEmission = leftExhaustFlame.emission;
            leftExhaustEmission.rateOverTime = 0f;
            leftExhaustFlame.Play();
        }

        if (rightExhaustFlame != null)
        {
            rightExhaustEmission = rightExhaustFlame.emission;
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
            return;
        }

        motorforce();
        updatewheel();
        getinput();
        steering();
        applybrakes();
        powersteering();
        UpdateVFX();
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
        float exhaustRate = verticalinput > 0.1f || currentSpeed > 45f
            ? Mathf.Lerp(15f, 45f, Mathf.Clamp01(currentSpeed / 90f))
            : 0f;
        bool emitTireSmoke =
            (Mathf.Abs(horizontalinput) > 0.35f && currentSpeed > 25f) ||
            (Input.GetKey(KeyCode.Space) && currentSpeed > 20f);

        if (leftExhaustFlame != null)
        {
            leftExhaustEmission.rateOverTime = exhaustRate;
        }

        if (rightExhaustFlame != null)
        {
            rightExhaustEmission.rateOverTime = exhaustRate;
        }

        float smokeRate = emitTireSmoke ? 35f : 0f;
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

    void applybrakes()
    {
        if (Input.GetKey(KeyCode.Space))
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
        frontrightwheel.motorTorque = carspeed * verticalinput;
        frontleftwheel.motorTorque = carspeed * verticalinput;
    }

    void steering()
    {
        frontleftwheel.steerAngle = steeringangle * horizontalinput;
        frontrightwheel.steerAngle = steeringangle * horizontalinput;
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

        float speed = rigidbody.velocity.magnitude * 2.23693629f;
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
            Debug.Log("Game Over!");
            TriggerCrashSequence();
        }
    }

    private void TriggerCrashSequence()
    {
        isCrashed = true;
        rigidbody.velocity = Vector3.zero;
        rigidbody.angularVelocity = Vector3.zero;
        rigidbody.isKinematic = true;
        UpdateVFX();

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
            finalScoreText.text = "SCORE: " + Mathf.FloorToInt(canvasManager.score).ToString();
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