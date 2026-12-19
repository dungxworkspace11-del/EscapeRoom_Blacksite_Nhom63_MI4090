namespace EscapeRoom.App.Bridge
{
    /// <summary>
    /// Stage 3B: Trạng thái toàn cục cho Chế độ Admin / Dev Console [F1].
    /// Tách biệt hoàn toàn khỏi EscapeRoom.Core để giữ kiến trúc sạch.
    /// </summary>
    public static class AdminModeService
    {
        public static bool IsAdminEnabled { get; set; } = true;
        public static bool IsPanelOpen { get; set; }
        public static bool IsGodModeEnabled { get; set; }
        public static bool IsTimerFrozen { get; set; }
        public static bool IsNoClipEnabled { get; set; }
        public static float SpeedMultiplier { get; set; } = 1f;
        public static bool IsHudHiddenForCapture { get; set; }
        public static bool IsTelemetryVisible { get; set; }

        public static bool IsAnyAdminOverrideActive =>
            IsGodModeEnabled
            || IsTimerFrozen
            || IsNoClipEnabled
            || SpeedMultiplier > 1.01f
            || IsHudHiddenForCapture
            || IsTelemetryVisible;

        public static void ResetRuntimeToggles()
        {
            IsPanelOpen = false;
            IsGodModeEnabled = false;
            IsTimerFrozen = false;
            IsNoClipEnabled = false;
            SpeedMultiplier = 1f;
            IsHudHiddenForCapture = false;
            IsTelemetryVisible = false;
        }
    }
}
