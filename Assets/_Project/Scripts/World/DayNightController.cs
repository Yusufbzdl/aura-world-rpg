using AuraWorld.Core;
using UnityEngine;

namespace AuraWorld.World
{
    /// <summary>
    /// Dinamik gün/gece döngüsü. Renkleri AuraPalette tek kaynağından alır ve
    /// DirectionalLight + Trilight Ambient + Fog değerlerini senkronize günceller.
    /// </summary>
    public class DayNightController : MonoBehaviour
    {
        [SerializeField] private Light sunLight;
        [SerializeField, Range(0f, 1f)] private float timeOfDay = 0.28f;
        [SerializeField] private float fullCycleSeconds = 240f;
        [SerializeField] private bool pauseCycle;

        private static readonly Color DaySkyAmbient = new Color(0.416f, 0.643f, 0.910f);
        private static readonly Color NightSkyAmbient = new Color(0.110f, 0.165f, 0.320f);
        private static readonly Color DayEquator = new Color(0.725f, 0.784f, 0.863f);
        private static readonly Color SunsetLight = new Color(1.00f, 0.68f, 0.42f);
        private static readonly Color MoonLight = new Color(0.48f, 0.60f, 0.90f);

        private void Start()
        {
            if (sunLight == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                {
                    if (l.type == LightType.Directional)
                    {
                        sunLight = l;
                        break;
                    }
                }
            }
            ApplyLighting();
        }

        private void Update()
        {
            if (!pauseCycle && fullCycleSeconds > 1f)
            {
                timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime / fullCycleSeconds, 1f);
            }
            ApplyLighting();
        }

        public void SetTimeOfDay(float normalized01)
        {
            timeOfDay = Mathf.Repeat(normalized01, 1f);
            ApplyLighting();
        }

        private void ApplyLighting()
        {
            float sunAngle = timeOfDay * Mathf.PI * 2f;
            float sunHeight = Mathf.Sin(sunAngle);
            float dayT = Mathf.Clamp01((sunHeight + 0.15f) / 1.15f);
            float sunsetT = Mathf.Clamp01(1f - Mathf.Abs(sunHeight) * 3.5f);

            if (sunLight != null)
            {
                float pitch = Mathf.Clamp(sunHeight * 52f, 20f, 62f);
                sunLight.transform.rotation = Quaternion.Euler(pitch, -38f, 0f);
                sunLight.intensity = Mathf.Lerp(0.45f, 1.35f, dayT);
                sunLight.color = Color.Lerp(Color.Lerp(MoonLight, AuraPalette.SunWarmIvory, dayT), SunsetLight, sunsetT * 0.72f);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(NightSkyAmbient, DaySkyAmbient, dayT);
            RenderSettings.ambientEquatorColor = Color.Lerp(NightSkyAmbient * 1.1f, DayEquator, dayT);
            RenderSettings.ambientGroundColor = AuraPalette.AmbientGroundWarm;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0042f;
            Color dayFog = AuraPalette.SkyDayHorizon;
            Color nightFog = AuraPalette.ObsidianNight;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(nightFog, dayFog, dayT), AuraPalette.SkySunsetHorizon, sunsetT * 0.55f);
        }
    }
}
