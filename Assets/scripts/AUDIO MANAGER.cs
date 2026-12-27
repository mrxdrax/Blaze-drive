using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AUDIOMANAGER : MonoBehaviour
{
    [Header("Vehicle SFX")]
    public AudioSource engineSource;
    public AudioSource tireScreechSource;
    public AudioSource crashSfxSource;

    [Header("Weather SFX")]
    public AudioSource rainAmbientSource;
    [SerializeField] private float rainVolume = 0.45f;

    [SerializeField] private float minEnginePitch = 0.75f;
    [SerializeField] private float maxEnginePitch = 2.1f;
    [SerializeField] private float minEngineVolume = 0.25f;
    [SerializeField] private float maxEngineVolume = 0.65f;
    [SerializeField] private float pitchSmoothSpeed = 6f;

    private const string MuteKey = "IsMuted";
    private const float AccelerationPitchBoost = 0.15f;
    private const float ScreechVolume = 0.5f;
    private const float ScreechFadeSpeed = 3f;

    // Runs once on app launch, so a saved mute also applies to the main menu.
    [RuntimeInitializeOnLoadMethod]
    private static void ApplySavedMute()
    {
        AudioListener.volume = PlayerPrefs.GetInt(MuteKey, 0) == 1 ? 0f : 1f;
    }

    private void Awake()
    {
        ApplySavedMute();
    }

    void Start()
    {
        StartLoop(engineSource);
        StartLoop(tireScreechSource);
    }

    private void StartLoop(AudioSource source)
    {
        if (source == null || source.clip == null) return;

        source.loop = true;
        source.volume = 0f;
        source.Play();
    }

    public void UpdateEngineAudio(float normalizedSpeed, bool isAccelerating, bool isCrashed)
    {
        if (isCrashed)
        {
            UpdateTireScreech(false);
        }

        if (engineSource == null) return;

        float blend = pitchSmoothSpeed * Time.deltaTime;

        if (isCrashed)
        {
            engineSource.volume = Mathf.MoveTowards(engineSource.volume, 0f, Time.deltaTime);
            return;
        }

        float speed = Mathf.Clamp01(normalizedSpeed);
        float targetPitch = Mathf.Lerp(minEnginePitch, maxEnginePitch, speed);
        if (isAccelerating)
        {
            targetPitch += AccelerationPitchBoost;
        }

        engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, blend);
        engineSource.volume = Mathf.Lerp(engineSource.volume, Mathf.Lerp(minEngineVolume, maxEngineVolume, speed), blend);
    }

    public void UpdateTireScreech(bool isSkidding)
    {
        if (tireScreechSource == null) return;

        float targetVolume = isSkidding ? ScreechVolume : 0f;
        tireScreechSource.volume = Mathf.MoveTowards(tireScreechSource.volume, targetVolume, ScreechFadeSpeed * Time.deltaTime);

        if (isSkidding && !tireScreechSource.isPlaying && tireScreechSource.clip != null)
        {
            tireScreechSource.loop = true;
            tireScreechSource.Play();
        }
    }

    public void PlayCrashSFX()
    {
        if (crashSfxSource != null && crashSfxSource.clip != null)
        {
            crashSfxSource.Play();
        }
    }

    // Driven by WeatherManager, which already fades the value.
    public void SetRainIntensity(float intensity)
    {
        if (rainAmbientSource == null || rainAmbientSource.clip == null) return;

        rainAmbientSource.volume = rainVolume * Mathf.Clamp01(intensity);

        if (intensity > 0f && !rainAmbientSource.isPlaying)
        {
            rainAmbientSource.loop = true;
            rainAmbientSource.Play();
        }
        else if (intensity <= 0f && rainAmbientSource.isPlaying)
        {
            rainAmbientSource.Stop();
        }
    }

    public void ToggleMute()
    {
        bool mute = AudioListener.volume > 0f;
        AudioListener.volume = mute ? 0f : 1f;
        PlayerPrefs.SetInt(MuteKey, mute ? 1 : 0);
        PlayerPrefs.Save();
    }
}
