using UnityEngine;
using UnityEngine.Rendering;

// Cycles Clear -> Transition -> Rainy/Windy -> Transition -> Clear.
// The clear look is read from the scene at start; only the overcast look is set here.
public class WeatherManager : MonoBehaviour
{
    private enum State { Clear, ToRain, Rainy, ToClear }

    [Header("References")]
    [SerializeField] private Transform car;
    [SerializeField] private Rigidbody carBody;
    [SerializeField] private Light sun;
    [SerializeField] private Material particleMaterial;
    [SerializeField] private Material rippleMaterial;
    [SerializeField] private Material roadMaterial;
    [SerializeField] private AUDIOMANAGER audioManager;

    [Header("Timing in seconds (random between X and Y)")]
    [SerializeField] private Vector2 clearDuration = new Vector2(25f, 40f);
    [SerializeField] private Vector2 transitionDuration = new Vector2(10f, 20f);
    [SerializeField] private Vector2 rainDuration = new Vector2(25f, 40f);
    [Tooltip("Seconds after the sky starts darkening before drops fall.")]
    [SerializeField] private float rainStartDelay = 1.5f;
    [Tooltip("Rain has fully stopped this many seconds before the clearing transition ends.")]
    [SerializeField] private float rainEarlyStopOffset = 4f;
    [SerializeField] private float rainFadeSeconds = 2.5f;

    [Header("Road Splashes and Wetness")]
    [SerializeField] private float splashRate = 600f;
    [SerializeField] private float splashHeight = 0.05f;
    [SerializeField] private float roadCentreX = -1.6f;
    [SerializeField] private float roadWidth = 14f;
    [SerializeField] private float drySmoothness = 0.1f;
    [SerializeField] private float wetSmoothness = 0.57f;
    [SerializeField] private float wettingSeconds = 4f;
    [SerializeField] private float dryingSeconds = 8f;

    [Header("Overcast Sky")]
    [SerializeField] private Color overcastSkyTint = new Color(0.55f, 0.56f, 0.6f);
    [SerializeField] private Color overcastGround = new Color(0.53f, 0.59f, 0.66f);
    [SerializeField] private float overcastExposure = 0.75f;
    [SerializeField] private float overcastAtmosphere = 0.6f;
    [Tooltip("6-sided and Panoramic skies are multiplied by this when overcast; the fog follows so the horizon stays seamless.")]
    [SerializeField] private Color overcastSkyBrightness = new Color(0.7f, 0.74f, 0.8f, 1f);

    [Header("Overcast Light and Fog")]
    [SerializeField] private float overcastLightIntensity = 0.9f;
    [SerializeField] private Color overcastLightColor = new Color(0.82f, 0.87f, 0.95f);
    [SerializeField] private float overcastShadowStrength = 0.45f;
    [SerializeField] private float overcastAmbientScale = 0.8f;
    [SerializeField] private Color overcastFogColor = new Color(0.56f, 0.62f, 0.69f);
    [SerializeField] private float overcastFogStart = 35f;
    [SerializeField] private float overcastFogEnd = 95f;

    [Header("Rain and Wind")]
    [SerializeField] private float rainRate = 550f;
    [SerializeField] private float windRate = 36f;
    [SerializeField] private float crossWind = 4f;

    private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
    private static readonly int GroundId = Shader.PropertyToID("_GroundColor");
    private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
    private static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");
    private static readonly int SunSizeId = Shader.PropertyToID("_SunSize");
    private static readonly int TintId = Shader.PropertyToID("_Tint");
    private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
    private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

    private State state = State.Clear;
    private float timer;
    private float stateLength;
    private float blend;

    private Material sky;
    private bool proceduralSky;
    private Color clearTexturedTint;
    private Material wetRoad;
    private float rain;
    private float wetness;
    private Transform splashTransform;
    private ParticleSystem.EmissionModule splashEmission;
    private Color clearSkyTint, clearGround, clearLightColor, clearFogColor;
    private Color clearAmbientSky, clearAmbientEquator, clearAmbientGround;
    private float clearExposure, clearAtmosphere, clearSunSize;
    private float clearLightIntensity, clearShadowStrength, clearFogStart, clearFogEnd;

    private Transform rainTransform, windTransform;
    private ParticleSystem.EmissionModule rainEmission, windEmission;

    private void Start()
    {
        // A copy, so the Mat_BlazeSky asset is never modified by play.
        if (RenderSettings.skybox != null)
        {
            sky = new Material(RenderSettings.skybox);
            RenderSettings.skybox = sky;
            proceduralSky = sky.HasProperty(SkyTintId);
            clearExposure = sky.HasProperty(ExposureId) ? sky.GetFloat(ExposureId) : 1f;

            if (proceduralSky)
            {
                clearSkyTint = sky.GetColor(SkyTintId);
                clearGround = sky.GetColor(GroundId);
                clearAtmosphere = sky.GetFloat(AtmosphereId);
                clearSunSize = sky.GetFloat(SunSizeId);
            }
            else if (sky.HasProperty(TintId))
            {
                clearTexturedTint = sky.GetColor(TintId);
            }
        }

        if (sun != null)
        {
            clearLightColor = sun.color;
            clearLightIntensity = sun.intensity;
            clearShadowStrength = sun.shadowStrength;
        }

        clearFogColor = RenderSettings.fogColor;
        clearFogStart = RenderSettings.fogStartDistance;
        clearFogEnd = RenderSettings.fogEndDistance;
        clearAmbientSky = RenderSettings.ambientSkyColor;
        clearAmbientEquator = RenderSettings.ambientEquatorColor;
        clearAmbientGround = RenderSettings.ambientGroundColor;

        if (particleMaterial != null)
        {
            CreateRain();
            CreateWind();
        }

        if (rippleMaterial != null)
        {
            CreateSplashes();
        }

        CopyRoadMaterial();
        ApplyRain();
        ApplyWetness();

        EnterState(State.Clear, clearDuration);
    }

    private void OnDestroy()
    {
        if (sky != null) Destroy(sky);
        if (wetRoad != null) Destroy(wetRoad);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float progress = Mathf.Clamp01(timer / stateLength);

        switch (state)
        {
            case State.Clear:
                if (progress >= 1f) EnterState(State.ToRain, transitionDuration);
                break;

            case State.ToRain:
                SetBlend(Mathf.SmoothStep(0f, 1f, progress));
                if (progress >= 1f) EnterState(State.Rainy, rainDuration);
                break;

            case State.Rainy:
                if (progress >= 1f) EnterState(State.ToClear, transitionDuration);
                break;

            case State.ToClear:
                SetBlend(Mathf.SmoothStep(1f, 0f, progress));
                if (progress >= 1f) EnterState(State.Clear, clearDuration);
                break;
        }

        UpdateRain();
    }

    // Rain runs on its own clock: it starts after the sky has begun to change and stops before the sky is clear.
    private void UpdateRain()
    {
        bool raining =
            (state == State.ToRain && timer >= rainStartDelay) ||
            state == State.Rainy ||
            (state == State.ToClear && timer < stateLength - rainEarlyStopOffset - rainFadeSeconds);

        float nextRain = Mathf.MoveTowards(rain, raining ? 1f : 0f, Time.deltaTime / Mathf.Max(0.1f, rainFadeSeconds));
        if (nextRain != rain)
        {
            rain = nextRain;
            ApplyRain();
        }

        float seconds = rain > wetness ? wettingSeconds : dryingSeconds;
        float nextWetness = Mathf.MoveTowards(wetness, rain, Time.deltaTime / Mathf.Max(0.1f, seconds));
        if (nextWetness != wetness)
        {
            wetness = nextWetness;
            ApplyWetness();
        }
    }

    private void ApplyRain()
    {
        if (rainTransform != null) rainEmission.rateOverTime = rainRate * rain;
        if (splashTransform != null) splashEmission.rateOverTime = splashRate * rain;
        if (audioManager != null) audioManager.SetRainIntensity(rain);
    }

    private void ApplyWetness()
    {
        if (wetRoad == null) return;

        float smoothness = Mathf.Lerp(drySmoothness, wetSmoothness, wetness);
        wetRoad.SetFloat(GlossinessId, smoothness);
        wetRoad.SetFloat(SmoothnessId, smoothness);
    }

    // The road tiles are switched to a copy, so the material asset is never modified by play.
    private void CopyRoadMaterial()
    {
        if (roadMaterial == null) return;

        wetRoad = new Material(roadMaterial);
        foreach (MeshRenderer road in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (road.sharedMaterial == roadMaterial) road.sharedMaterial = wetRoad;
        }
    }

    // Emitters follow the car rather than the camera, so the crash orbit sees the same weather.
    private void LateUpdate()
    {
        if (car == null) return;

        Vector3 position = car.position;
        float lead = carBody != null ? Mathf.Max(0f, carBody.linearVelocity.z) : 0f;

        if (rainTransform != null)
        {
            rainTransform.position = position + new Vector3(0f, 9f, 8f + lead * 0.5f);
            windTransform.position = position + new Vector3(-14f, 2.5f, 10f + lead * 0.6f);
        }

        if (splashTransform != null)
        {
            splashTransform.position = new Vector3(roadCentreX, splashHeight, position.z + 9f + lead * 0.5f);
        }
    }

    private void EnterState(State next, Vector2 duration)
    {
        state = next;
        timer = 0f;
        stateLength = Mathf.Max(0.1f, Random.Range(duration.x, duration.y));
    }

    private void SetBlend(float value)
    {
        blend = value;

        if (sky != null && !proceduralSky)
        {
            sky.SetColor(TintId, clearTexturedTint * Color.Lerp(Color.white, overcastSkyBrightness, blend));
        }
        else if (sky != null)
        {
            sky.SetColor(SkyTintId, Color.Lerp(clearSkyTint, overcastSkyTint, blend));
            sky.SetColor(GroundId, Color.Lerp(clearGround, overcastGround, blend));
            sky.SetFloat(ExposureId, Mathf.Lerp(clearExposure, overcastExposure, blend));
            sky.SetFloat(AtmosphereId, Mathf.Lerp(clearAtmosphere, overcastAtmosphere, blend));
            sky.SetFloat(SunSizeId, Mathf.Lerp(clearSunSize, 0f, blend));
        }

        if (sun != null)
        {
            sun.color = Color.Lerp(clearLightColor, overcastLightColor, blend);
            sun.intensity = Mathf.Lerp(clearLightIntensity, overcastLightIntensity, blend);
            sun.shadowStrength = Mathf.Lerp(clearShadowStrength, overcastShadowStrength, blend);
        }

        Color fogTarget = proceduralSky ? overcastFogColor : clearFogColor * overcastSkyBrightness;
        RenderSettings.fogColor = Color.Lerp(clearFogColor, fogTarget, blend);
        RenderSettings.fogStartDistance = Mathf.Lerp(clearFogStart, overcastFogStart, blend);
        RenderSettings.fogEndDistance = Mathf.Lerp(clearFogEnd, overcastFogEnd, blend);

        float ambient = Mathf.Lerp(1f, overcastAmbientScale, blend);
        RenderSettings.ambientSkyColor = clearAmbientSky * ambient;
        RenderSettings.ambientEquatorColor = clearAmbientEquator * ambient;
        RenderSettings.ambientGroundColor = clearAmbientGround * ambient;

        if (rainTransform != null)
        {
            windEmission.rateOverTime = windRate * blend;
        }
    }

    private void CreateRain()
    {
        ParticleSystem rain = CreateSystem("RainFX", 0.65f, 750, new Vector3(22f, 1f, 34f),
            new Vector3(crossWind, -22f, 0f), 0.04f, 0.055f, new Color(0.86f, 0.92f, 1f, 0.8f), 0.04f, 4f);
        rainTransform = rain.transform;
        rainEmission = rain.emission;

        // Drops die where they land. Medium quality keeps the cost low enough for phones.
        ParticleSystem.CollisionModule collision = rain.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.quality = ParticleSystemCollisionQuality.Medium;
        collision.sendCollisionMessages = false;
        collision.bounce = 0f;
        collision.lifetimeLoss = 1f;
        collision.maxCollisionShapes = 64;
    }

    private void CreateWind()
    {
        ParticleSystem wind = CreateSystem("WindFX", 1.3f, 80, new Vector3(2f, 5f, 28f),
            new Vector3(22f, -1.2f, -3f), 0.05f, 0.09f, new Color(1f, 1f, 1f, 0.47f), 0.15f, 8f);
        windTransform = wind.transform;
        windEmission = wind.emission;
    }

    // Flat rings that appear on the road, spread outwards and fade.
    private void CreateSplashes()
    {
        GameObject holder = new GameObject("RainSplashFX");
        holder.transform.SetParent(transform, false);

        ParticleSystem splash = holder.AddComponent<ParticleSystem>();
        splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = splash.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.6f);
        main.startSpeed = 0f;
        main.startSize = 0.85f;
        main.startColor = new Color(1f, 1f, 1f, 0.86f);
        main.maxParticles = 400;

        splashEmission = splash.emission;
        splashEmission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = splash.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(roadWidth, 0.01f, 30f);

        ParticleSystem.SizeOverLifetimeModule size = splash.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.18f, 1f, 1f));

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule color = splash.colorOverLifetime;
        color.enabled = true;
        color.color = fade;

        ParticleSystemRenderer splashRenderer = holder.GetComponent<ParticleSystemRenderer>();
        splashRenderer.sharedMaterial = rippleMaterial;
        splashRenderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        splashRenderer.shadowCastingMode = ShadowCastingMode.Off;
        splashRenderer.receiveShadows = false;

        splash.Play();
        splashTransform = holder.transform;
    }

    // A box of stretched, world-space particles that all travel at one velocity.
    private ParticleSystem CreateSystem(string name, float lifetime, int maxParticles, Vector3 box,
        Vector3 velocity, float minSize, float maxSize, Color color, float speedScale, float lengthScale)
    {
        GameObject holder = new GameObject(name);
        holder.transform.SetParent(transform, false);

        ParticleSystem system = holder.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = color;
        main.maxParticles = maxParticles;

        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;

        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        ParticleSystem.VelocityOverLifetimeModule motion = system.velocityOverLifetime;
        motion.enabled = true;
        motion.space = ParticleSystemSimulationSpace.World;
        motion.x = velocity.x;
        motion.y = velocity.y;
        motion.z = velocity.z;

        ParticleSystemRenderer particleRenderer = holder.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = particleMaterial;
        particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        particleRenderer.velocityScale = speedScale;
        particleRenderer.lengthScale = lengthScale;
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;

        system.Play();
        return system;
    }
}
