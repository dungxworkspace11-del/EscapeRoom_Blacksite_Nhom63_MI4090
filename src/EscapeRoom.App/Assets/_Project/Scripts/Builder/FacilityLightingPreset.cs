using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace EscapeRoom.App.Builder
{
    public enum FacilitySectorTier
    {
        SectorA_Lv01To03 = 0,
        SectorB_Lv04To06 = 1,
        SectorC_Lv07To08 = 2,
        SectorD_Lv09To10 = 3
    }

    /// <summary>
    /// Áp dụng bầu không khí ánh sáng tối đặc trưng {ESC} & sương mù mượt trong nhà BLACKSITE-09
    /// theo từng cụm phân khu (LV01-03, 04-06, 07-08, 09-10).
    /// </summary>
    public class FacilityLightingPreset : MonoBehaviour
    {
        [Header("Indoor Base Settings")]
        [SerializeField] private Color _ambientFlatColor = new Color(0.012f, 0.016f, 0.024f, 1f);
        [SerializeField] private float _indoorDirectionalIntensity = 0f;

        [Header("Sector Fog Colors")]
        [SerializeField] private Color _sectorAFogColor = new Color(0.018f, 0.024f, 0.036f, 1f);
        [SerializeField] private Color _sectorBFogColor = new Color(0.014f, 0.032f, 0.034f, 1f);
        [SerializeField] private Color _sectorCFogColor = new Color(0.042f, 0.018f, 0.022f, 1f);
        [SerializeField] private Color _sectorDFogColor = new Color(0.028f, 0.015f, 0.042f, 1f);

        [Header("Sector Fog Density (Exp2)")]
        [SerializeField] private float _sectorADensity = 0.016f;
        [SerializeField] private float _sectorBDensity = 0.018f;
        [SerializeField] private float _sectorCDensity = 0.021f;
        [SerializeField] private float _sectorDDensity = 0.024f;

        public FacilitySectorTier CurrentTier { get; private set; } = FacilitySectorTier.SectorA_Lv01To03;

        public void ApplyForLevel(string levelId)
        {
            FacilitySectorTier tier = ResolveTier(levelId);
            ApplyTier(tier);
        }

        public void ApplyTier(FacilitySectorTier tier)
        {
            CurrentTier = tier;

            DisableOutdoorDirectionalLights();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = _ambientFlatColor;

            Color fogColor;
            float fogDensity;
            switch (tier)
            {
                case FacilitySectorTier.SectorB_Lv04To06:
                    fogColor = _sectorBFogColor;
                    fogDensity = _sectorBDensity;
                    break;
                case FacilitySectorTier.SectorC_Lv07To08:
                    fogColor = _sectorCFogColor;
                    fogDensity = _sectorCDensity;
                    break;
                case FacilitySectorTier.SectorD_Lv09To10:
                    fogColor = _sectorDFogColor;
                    fogDensity = _sectorDDensity;
                    break;
                default:
                    fogColor = _sectorAFogColor;
                    fogDensity = _sectorADensity;
                    break;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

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
                return FacilitySectorTier.SectorA_Lv01To03;
            }

            string normalized = levelId.Trim().ToUpperInvariant();
            if (normalized.EndsWith("04", StringComparison.Ordinal) ||
                normalized.EndsWith("05", StringComparison.Ordinal) ||
                normalized.EndsWith("06", StringComparison.Ordinal))
            {
                return FacilitySectorTier.SectorB_Lv04To06;
            }

            if (normalized.EndsWith("07", StringComparison.Ordinal) ||
                normalized.EndsWith("08", StringComparison.Ordinal))
            {
                return FacilitySectorTier.SectorC_Lv07To08;
            }

            if (normalized.EndsWith("09", StringComparison.Ordinal) ||
                normalized.EndsWith("10", StringComparison.Ordinal))
            {
                return FacilitySectorTier.SectorD_Lv09To10;
            }

            return FacilitySectorTier.SectorA_Lv01To03;
        }

        private void DisableOutdoorDirectionalLights()
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l != null && l.type == LightType.Directional)
                {
                    l.intensity = _indoorDirectionalIntensity;
                }
            }
        }
    }
}
