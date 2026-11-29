using UnityEngine;
using Cinemachine;

[RequireComponent(typeof(CinemachineVirtualCamera))]
public class CameraFeelController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private carscripts carScript;

    [Header("Arcade Chase Framing")]
    [SerializeField] private Vector3 chaseOffset = new Vector3(0f, 3.1f, -6.8f);
    [SerializeField] private Vector3 lookAheadOffset = new Vector3(0f, 0.85f, 6.5f);

    [Header("Speed FOV")]
    [SerializeField] private float baseFOV = 62f;
    [SerializeField] private float maxSpeedFOV = 76f;
    [SerializeField] private float maxReferenceSpeed = 90f;
    [SerializeField] private float fovSmoothSpeed = 5f;

    [Header("Steering Tilt (Dutch)")]
    [SerializeField] private float maxTiltAngle = 2.5f;
    [SerializeField] private float tiltSmoothSpeed = 7f;

    [Header("Collision Shake")]
    [SerializeField] private float shakeDecaySpeed = 8f;

    [Header("Dr. Driving 360 Crash Orbit")]
    [SerializeField] private float orbitDistance = 10.5f;
    [SerializeField] private float orbitHeight = 4.2f;
    [SerializeField] private float orbitSpeed = 28f;
    [SerializeField] private float crashFOV = 66f;

    private CinemachineVirtualCamera vCam;
    private CinemachineTransposer transposer;
    private CinemachineComposer composer;
    private CinemachineBasicMultiChannelPerlin noiseModule;
    private float currentShakeAmplitude;
    private float currentOrbitAngle;
    private bool isCrashOrbiting;

    private void Awake()
    {
        vCam = GetComponent<CinemachineVirtualCamera>();
        CacheCameraComponents();
        noiseModule = vCam.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
    }

    private void OnValidate()
    {
        if (vCam == null)
        {
            vCam = GetComponent<CinemachineVirtualCamera>();
        }

        CacheCameraComponents();
    }

    private void CacheCameraComponents()
    {
        if (vCam == null) return;

        transposer = vCam.GetCinemachineComponent<CinemachineTransposer>();
        composer = vCam.GetCinemachineComponent<CinemachineComposer>();
        if (transposer != null)
        {
            transposer.m_BindingMode = CinemachineTransposer.BindingMode.WorldSpace;
            transposer.m_FollowOffset = chaseOffset;
            transposer.m_XDamping = 0.25f;
            transposer.m_YDamping = 0.5f;
            transposer.m_ZDamping = 0f;
        }

        if (composer != null)
        {
            composer.m_TrackedObjectOffset = lookAheadOffset;
            composer.m_HorizontalDamping = 0.15f;
            composer.m_VerticalDamping = 0.25f;
            composer.m_DeadZoneWidth = 0f;
            composer.m_DeadZoneHeight = 0f;
        }
    }

    private void LateUpdate()
    {
        if (carScript == null) return;

        if (isCrashOrbiting)
        {
            currentOrbitAngle += orbitSpeed * Time.unscaledDeltaTime;
            float angleRadians = currentOrbitAngle * Mathf.Deg2Rad;
            Vector3 orbitPosition = carScript.transform.position + new Vector3(
                Mathf.Sin(angleRadians) * orbitDistance,
                orbitHeight,
                Mathf.Cos(angleRadians) * orbitDistance);

            transform.position = Vector3.Lerp(transform.position, orbitPosition, Time.unscaledDeltaTime);
            if (composer == null)
            {
                transform.rotation = Quaternion.LookRotation(carScript.transform.position - transform.position);
            }
            vCam.m_Lens.Dutch = Mathf.Lerp(vCam.m_Lens.Dutch, 0f, Time.unscaledDeltaTime);
            vCam.m_Lens.FieldOfView = Mathf.Lerp(vCam.m_Lens.FieldOfView, crashFOV, Time.unscaledDeltaTime);
        }
        else
        {
            // 1. Speed ke hisaab se FOV widen karna
            float currentSpeed = carScript.findspeed();
            float speedRatio = Mathf.Clamp01(currentSpeed / maxReferenceSpeed);
            float targetFOV = Mathf.Lerp(baseFOV, maxSpeedFOV, speedRatio);
            vCam.m_Lens.FieldOfView = Mathf.Lerp(vCam.m_Lens.FieldOfView, targetFOV, fovSmoothSpeed * Time.deltaTime);

            // 2. Turn lene par subtle camera bank/tilt (Dutch angle)
            float steerInput = SimpleInput.GetAxis("Horizontal");
            float targetDutch = -steerInput * maxTiltAngle * Mathf.Clamp01(speedRatio * 1.5f);
            vCam.m_Lens.Dutch = Mathf.Lerp(vCam.m_Lens.Dutch, targetDutch, tiltSmoothSpeed * Time.deltaTime);
        }

        // 3. Collision shake ko smoothly zero par wapas lana
        if (noiseModule != null && currentShakeAmplitude > 0.001f)
        {
            currentShakeAmplitude = Mathf.Lerp(currentShakeAmplitude, 0f, shakeDecaySpeed * Time.unscaledDeltaTime);
            noiseModule.m_AmplitudeGain = currentShakeAmplitude;
        }
    }

    public void StartCrashOrbit()
    {
        if (isCrashOrbiting || carScript == null) return;

        isCrashOrbiting = true;
        Vector3 dirFromCar = transform.position - carScript.transform.position;
        currentOrbitAngle = Mathf.Atan2(dirFromCar.x, dirFromCar.z) * Mathf.Rad2Deg;

        if (transposer != null)
        {
            transposer.enabled = false;
        }

        vCam.LookAt = carScript.transform;
        if (composer != null)
        {
            composer.enabled = true;
            composer.m_TrackedObjectOffset = new Vector3(0f, 0.6f, 0f);
        }
    }

    public void TriggerShake(float intensity = 2.5f)
    {
        currentShakeAmplitude = Mathf.Max(currentShakeAmplitude, intensity);
        if (noiseModule != null)
        {
            noiseModule.m_AmplitudeGain = currentShakeAmplitude;
        }
    }
}