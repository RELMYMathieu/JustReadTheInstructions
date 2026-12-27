using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace JustReadTheInstructions
{
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class JRTISettings : MonoBehaviour
    {
        private static readonly string ModRoot = KSPUtil.ApplicationRootPath + "GameData/JustReadTheInstructions/";
        private static readonly string ConfigPath = ModRoot + "PluginData/settings.cfg";
        private static readonly string LegacyConfigPath = ModRoot + "settings.cfg";

        public static int RenderWidth { get; internal set; } = 1280;
        public static int RenderHeight { get; internal set; } = 720;
        public static int AntiAliasing { get; internal set; } = 2;
        public static bool UseHDR { get; internal set; } = true;

        public static bool UnlockFov { get; internal set; } = false;
        public static bool EnableDockingOverlay { get; internal set; } = true;

        public static float MaxWindowScale { get; internal set; } = 3f;
        public static float MinWindowScale { get; internal set; } = 0.5f;

        public static bool FixedPreviewAspectRatio { get; internal set; } = true;
        public static bool MinimalUI { get; internal set; } = false;
        public static int MaxPreviewSize { get; internal set; } = 360;
        public static uint MaxOpenCameras { get; internal set; } = 32u;

        public const string DocsUrl = "https://relmymathieu.github.io/JustReadTheInstructions/";

        public static bool IsLoaded { get; private set; }

        public static bool EnableStreamServer { get; internal set; } = true;
        public static int StreamPort { get; internal set; } = 8080;
        public static int StreamJpegQuality { get; internal set; } = 90;
        public static int StreamMaxFps { get; internal set; } = 30;
        public static bool SpreadCaptures { get; internal set; } = true;
        public static bool AutoStreamCameras { get; internal set; } = false;
        public static bool RequireControlKey { get; internal set; } = false;
        public static string ControlKey { get; internal set; } = "";
        public static string AllowedHosts { get; internal set; } = "";

        public static float FramePeriod => 1f / Mathf.Max(1, StreamMaxFps);

        public static bool EnableDeferred { get; internal set; } = true;
        public static bool EnableTUFX { get; internal set; } = true;
        public static bool EnableEVE { get; internal set; } = true;
        public static bool EnableParallax { get; internal set; } = false;
        public static bool EnableFirefly { get; internal set; } = true;
        public static bool EnableStockAeroFX { get; internal set; } = true;
        public static bool EnableScatterer { get; internal set; } = true;
        public static bool EnableHullcamFilter { get; internal set; } = true;
        public static bool EnableVGFX { get; internal set; } = true;
        public static bool ShowTrajectories { get; internal set; } = false;

        private static readonly int[] ValidAntiAliasingValues = { 0, 1, 2, 4, 8 };

        internal static int SanitizeAntiAliasing(int value)
        {
            int best = ValidAntiAliasingValues[0];
            int bestDist = int.MaxValue;
            foreach (int v in ValidAntiAliasingValues)
            {
                int dist = Math.Abs(v - value);
                if (dist < bestDist) { bestDist = dist; best = v; }
            }
            return best;
        }

        private static void Sanitize()
        {
            RenderWidth = Mathf.Clamp(RenderWidth, 128, 7680);
            RenderHeight = Mathf.Clamp(RenderHeight, 128, 4320);
            AntiAliasing = SanitizeAntiAliasing(AntiAliasing);
            MaxPreviewSize = Mathf.Clamp(MaxPreviewSize, 100, 2000);
            MaxWindowScale = Mathf.Clamp(MaxWindowScale, 1f, 10f);
            MinWindowScale = Mathf.Clamp(MinWindowScale, 0.1f, 1f);
            MinWindowScale = Mathf.Min(MinWindowScale, MaxWindowScale);
            StreamPort = Mathf.Clamp(StreamPort, 1024, 65535);
            StreamJpegQuality = Mathf.Clamp(StreamJpegQuality, 1, 100);
            StreamMaxFps = Mathf.Clamp(StreamMaxFps, 1, 120);
            if (RequireControlKey && !ApiAccess.IsValidKey(ControlKey)) ControlKey = ApiAccess.NewKey();
        }

        void Awake()
        {
            DontDestroyOnLoad(this);
            LoadConfig();
            IsLoaded = true;
        }

        private static void LoadConfig()
        {
            try
            {
                Debug.Log("[JRTI]: Loading configuration...");

                bool legacy = !File.Exists(ConfigPath) && File.Exists(LegacyConfigPath);
                ConfigNode fileNode = legacy || File.Exists(ConfigPath)
                    ? ConfigNode.Load(legacy ? LegacyConfigPath : ConfigPath)
                    : null;
                if (fileNode == null || !fileNode.HasNode("Settings"))
                {
                    Debug.Log("[JRTI]: No config found, using defaults");
                    return;
                }

                ConfigNode settings = fileNode.GetNode("Settings");

                RenderWidth = ParseInt(settings, "RenderWidth", RenderWidth);
                RenderHeight = ParseInt(settings, "RenderHeight", RenderHeight);
                AntiAliasing = ParseInt(settings, "AntiAliasing", AntiAliasing);
                UseHDR = ParseBool(settings, "UseHDR", UseHDR);
                UnlockFov = ParseBool(settings, "UnlockFov", UnlockFov);
                EnableDockingOverlay = ParseBool(settings, "EnableDockingOverlay", EnableDockingOverlay);
                MaxOpenCameras = ParseUInt(settings, "MaxOpenCameras", MaxOpenCameras, 1, 64);
                MaxWindowScale = ParseFloat(settings, "MaxWindowScale", MaxWindowScale);
                MinWindowScale = ParseFloat(settings, "MinWindowScale", MinWindowScale);
                FixedPreviewAspectRatio = ParseBool(settings, "FixedPreviewAspectRatio", FixedPreviewAspectRatio);
                MinimalUI = ParseBool(settings, "MinimalUI", MinimalUI);
                MaxPreviewSize = ParseInt(settings, "MaxPreviewSize", MaxPreviewSize);
                EnableStreamServer = ParseBool(settings, "EnableStreamServer", EnableStreamServer);
                StreamPort = ParseInt(settings, "StreamPort", StreamPort);
                StreamJpegQuality = ParseInt(settings, "StreamJpegQuality", StreamJpegQuality);
                StreamMaxFps = ParseInt(settings, "StreamMaxFps", StreamMaxFps);
                SpreadCaptures = ParseBool(settings, "SpreadCaptures", SpreadCaptures);
                AutoStreamCameras = ParseBool(settings, "AutoStreamCameras", AutoStreamCameras);
                RequireControlKey = ParseBool(settings, "RequireControlKey", RequireControlKey);
                ControlKey = settings.GetValue("ControlKey") ?? ControlKey;
                AllowedHosts = settings.GetValue("AllowedHosts") ?? AllowedHosts;

                EnableDeferred = ParseBool(settings, "EnableDeferred", EnableDeferred);
                EnableTUFX = ParseBool(settings, "EnableTUFX", EnableTUFX);
                EnableEVE = ParseBool(settings, "EnableEVE", EnableEVE);
                EnableParallax = ParseBool(settings, "EnableParallax", EnableParallax);
                EnableFirefly = ParseBool(settings, "EnableFirefly", EnableFirefly);
                EnableStockAeroFX = ParseBool(settings, "EnableStockAeroFX", EnableStockAeroFX);
                EnableScatterer = ParseBool(settings, "EnableScatterer", EnableScatterer);
                EnableHullcamFilter = ParseBool(settings, "EnableHullcamFilter", EnableHullcamFilter);
                EnableVGFX = ParseBool(settings, "EnableVGFX", EnableVGFX);
                ShowTrajectories = ParseBool(settings, "ShowTrajectories", ShowTrajectories);

                Sanitize();
                if (legacy) MoveLegacyConfig();

                Debug.Log($"[JRTI]: Config loaded - {RenderWidth}x{RenderHeight}");
                Debug.Log($"[JRTI]: Stream config - port:{StreamPort}, quality:{StreamJpegQuality}, maxFps:{StreamMaxFps}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JRTI]: Failed to load config: {ex.Message}");
            }
        }

        private static void MoveLegacyConfig()
        {
            if (!Save()) return;
            try
            {
                File.Delete(LegacyConfigPath);
                Debug.Log($"[JRTI]: Settings moved to {ConfigPath} so mod updates no longer reset them");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JRTI]: Could not delete the old settings file {LegacyConfigPath}: {ex.Message}");
            }
        }

        public static bool Save()
        {
            try
            {
                Sanitize();

                var root = new ConfigNode();
                var settings = root.AddNode("Settings");

                settings.AddValue("RenderWidth", RenderWidth);
                settings.AddValue("RenderHeight", RenderHeight);
                settings.AddValue("AntiAliasing", AntiAliasing);
                settings.AddValue("UseHDR", UseHDR);
                settings.AddValue("UnlockFov", UnlockFov);
                settings.AddValue("EnableDockingOverlay", EnableDockingOverlay);
                settings.AddValue("MaxWindowScale", MaxWindowScale.ToString(CultureInfo.InvariantCulture));
                settings.AddValue("MinWindowScale", MinWindowScale.ToString(CultureInfo.InvariantCulture));
                settings.AddValue("FixedPreviewAspectRatio", FixedPreviewAspectRatio);
                settings.AddValue("MinimalUI", MinimalUI);
                settings.AddValue("MaxPreviewSize", MaxPreviewSize);
                settings.AddValue("MaxOpenCameras", MaxOpenCameras);
                settings.AddValue("EnableStreamServer", EnableStreamServer);
                settings.AddValue("StreamPort", StreamPort);
                settings.AddValue("StreamJpegQuality", StreamJpegQuality);
                settings.AddValue("StreamMaxFps", StreamMaxFps);
                settings.AddValue("SpreadCaptures", SpreadCaptures);
                settings.AddValue("AutoStreamCameras", AutoStreamCameras);
                settings.AddValue("RequireControlKey", RequireControlKey);
                settings.AddValue("ControlKey", ControlKey);
                settings.AddValue("AllowedHosts", AllowedHosts);

                settings.AddValue("EnableDeferred", EnableDeferred);
                settings.AddValue("EnableTUFX", EnableTUFX);
                settings.AddValue("EnableEVE", EnableEVE);
                settings.AddValue("EnableParallax", EnableParallax);
                settings.AddValue("EnableFirefly", EnableFirefly);
                settings.AddValue("EnableStockAeroFX", EnableStockAeroFX);
                settings.AddValue("EnableScatterer", EnableScatterer);
                settings.AddValue("EnableHullcamFilter", EnableHullcamFilter);
                settings.AddValue("EnableVGFX", EnableVGFX);
                settings.AddValue("ShowTrajectories", ShowTrajectories);

                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                root.Save(ConfigPath);
                Debug.Log("[JRTI]: Settings saved");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JRTI]: Failed to save config: {ex.Message}");
                return false;
            }
        }

        private static int ParseInt(ConfigNode node, string key, int defaultValue)
        {
            if (!node.HasValue(key) || !int.TryParse(node.GetValue(key), out int result))
                return defaultValue;
            return result;
        }

        private static float ParseFloat(ConfigNode node, string key, float defaultValue)
        {
            if (!node.HasValue(key) || !float.TryParse(node.GetValue(key),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out float result))
                return defaultValue;
            return result;
        }

        private static bool ParseBool(ConfigNode node, string key, bool defaultValue)
        {
            return node.HasValue(key) && bool.TryParse(node.GetValue(key), out bool result)
                ? result
                : defaultValue;
        }

        private static uint ParseUInt(ConfigNode node, string key, uint defaultValue, uint min = uint.MinValue, uint max = uint.MaxValue)
        {
            if (!node.HasValue(key) || !uint.TryParse(node.GetValue(key), out uint result))
                return defaultValue;

            if (result < min) return min;
            if (result > max) return max;
            return result;
        }
    }
}
