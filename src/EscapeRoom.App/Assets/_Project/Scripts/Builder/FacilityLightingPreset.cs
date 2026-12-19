using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeRoom.App.Builder
{
    public enum FacilitySectorTier
    {
        SectorA_Lv01To02 = 0,
        SectorB_Lv03To04 = 1,
        SectorC_Lv05To06 = 2,
        SectorD_Lv07To08 = 3,
        SectorE_Lv09To10 = 4
    }

    /// <summary>
    /// Áp dụng bầu không khí ánh sáng tối đặc trưng {ESC} & sương mù mượt trong nhà BLACKSITE-09
    /// theo 5 tầng phân khu (A1-A2, B1-B2, C1-C2, D1-D2, E1-E2).
    /// </summary>
    public class FacilityLightingPreset : MonoBehaviour
    {
        [Header("Indoor Base Settings")]
        [SerializeField] private Color _ambientFlatColor = new Color(0.145f, 0.185f, 0.235f, 1f);
        [SerializeField] private Color _ambientSkyColor = new Color(0.175f, 0.220f, 0.275f, 1f);
        [SerializeField] private Color _ambientEquatorColor = new Color(0.130f, 0.165f, 0.210f, 1f);
        [SerializeField] private Color _ambientGroundColor = new Color(0.085f, 0.105f, 0.135f, 1f);
        [SerializeField] private float _indoorDirectionalIntensity = 0.28f;
        [SerializeField] private float _minIndoorFillIntensity = 0.28f;
        [SerializeField] private Color _indoorDirectionalColor = new Color(0.76f, 0.86f, 0.96f, 1f);
        [SerializeField] private float _reflectionIntensity = 0.45f;
        [SerializeField] private float _maxFogDensity = 0.0095f;
        [SerializeField] private float _fogDensityScale = 0.45f;

        [Header("5-Tier Sector Fog Colors (A1-A2 .. E1-E2)")]
        [SerializeField] private Color _sectorAFogColor = new Color(0.032f, 0.048f, 0.068f, 1f);
        [SerializeField] private Color _sectorBFogColor = new Color(0.038f, 0.044f, 0.066f, 1f);
        [SerializeField] private Color _sectorCFogColor = new Color(0.028f, 0.056f, 0.064f, 1f);
        [SerializeField] private Color _sectorDFogColor = new Color(0.060f, 0.030f, 0.038f, 1f);
        [SerializeField] private Color _sectorEFogColor = new Color(0.050f, 0.028f, 0.068f, 1f);

        [Header("5-Tier Sector Fog Density (Exp2)")]
        [SerializeField] private float _sectorADensity = 0.0055f;
        [SerializeField] private float _sectorBDensity = 0.0070f;
        [SerializeField] private float _sectorCDensity = 0.0080f;
        [SerializeField] private float _sectorDDensity = 0.0090f;
        [SerializeField] private float _sectorEDensity = 0.0095f;

        private Light _indoorFillLight;

        public FacilitySectorTier CurrentTier { get; private set; } = FacilitySectorTier.SectorA_Lv01To02;

        public void ApplyForLevel(string levelId)
        {
            FacilitySectorTier tier = ResolveTier(levelId);
            ApplyTier(tier);
        }

        public void ApplyTier(FacilitySectorTier tier)
        {
            CurrentTier = tier;

            ConfigureIndoorDirectionalFill();

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientLight = _ambientFlatColor;
            RenderSettings.ambientSkyColor = _ambientSkyColor;
            RenderSettings.ambientEquatorColor = _ambientEquatorColor;
            RenderSettings.ambientGroundColor = _ambientGroundColor;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = null;
            RenderSettings.reflectionIntensity = _reflectionIntensity;

            Color fogColor;
            float fogDensity;
            switch (tier)
            {
                case FacilitySectorTier.SectorB_Lv03To04:
                    fogColor = _sectorBFogColor;
                    fogDensity = _sectorBDensity;
                    break;
                case FacilitySectorTier.SectorC_Lv05To06:
                    fogColor = _sectorCFogColor;
                    fogDensity = _sectorCDensity;
                    break;
                case FacilitySectorTier.SectorD_Lv07To08:
                    fogColor = _sectorDFogColor;
                    fogDensity = _sectorDDensity;
                    break;
                case FacilitySectorTier.SectorE_Lv09To10:
                    fogColor = _sectorEFogColor;
                    fogDensity = _sectorEDensity;
                    break;
                default:
                    fogColor = _sectorAFogColor;
                    fogDensity = _sectorADensity;
                    break;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = Mathf.Min(fogDensity * _fogDensityScale, _maxFogDensity);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = fogColor;
            }
        }

        public static FacilitySectorTier ResolveTier(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId))
            {
                return FacilitySectorTier.SectorA_Lv01To02;
            }

            string normalized = levelId.Trim().ToUpperInvariant();
            if (normalized.EndsWith("03", StringComparison.Ordinal) ||
                normalized.EndsWith("04", StringComparison.Ordinal))
            {
                return FacilitySectorTier.SectorB_Lv03To04;
            }

            if (normalized.EndsWith("05", StringComparison.Ordinal) ||
                normalized.EndsWith("06", StringComparison.Ordinal))
            {
                return FacilitySectorTier.SectorC_Lv05To06;
            }

            if (normalized.EndsWith("07", StringComparison.Ordinal) ||
                normalized.EndsWith("08", StringComparison.Ordinal))
            {
                return FacilitySectorTier.SectorD_Lv07To08;
            }

            if (normalized.EndsWith("09", StringComparison.Ordinal) ||
                normalized.EndsWith("10", StringComparison.Ordinal))
            {
                return FacilitySectorTier.SectorE_Lv09To10;
            }

            return FacilitySectorTier.SectorA_Lv01To02;
        }

        private void ConfigureIndoorDirectionalFill()
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            Light primaryDirectional = null;
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l != null && l.type == LightType.Directional)
                {
                    if (primaryDirectional == null)
                    {
                        primaryDirectional = l;
                    }
                    else
                    {
                        l.intensity = 0f;
                    }
                }
            }

            float effectiveFillIntensity = Mathf.Max(_indoorDirectionalIntensity, _minIndoorFillIntensity);

            if (primaryDirectional == null && effectiveFillIntensity > 0.001f)
            {
                if (_indoorFillLight == null)
                {
                    GameObject fillGo = new GameObject("IndoorHemisphereFillLight");
                    fillGo.transform.SetParent(transform, false);
                    fillGo.transform.rotation = Quaternion.Euler(58f, -32f, 0f);
                    _indoorFillLight = fillGo.AddComponent<Light>();
                    _indoorFillLight.type = LightType.Directional;
                }

                primaryDirectional = _indoorFillLight;
            }

            if (primaryDirectional != null)
            {
                primaryDirectional.color = _indoorDirectionalColor;
                primaryDirectional.intensity = effectiveFillIntensity;
                primaryDirectional.shadows = LightShadows.None;
                primaryDirectional.transform.rotation = Quaternion.Euler(58f, -32f, 0f);
            }
        }
    }
}
