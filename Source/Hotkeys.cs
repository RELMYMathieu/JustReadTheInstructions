using UnityEngine;

// Turns out, Linux users have it rough.
// This is here to address the fact that some Linux distros assign something already to my cool hotkeys ):
// So, if the user is on Linux, we will use the Y key instead of F7 for the main window hotkey!

namespace JustReadTheInstructions
{
    internal static class Hotkeys
    {
        private static readonly bool SystemTakesFunctionKeys =
            Application.platform == RuntimePlatform.LinuxPlayer || Wine.IsRunning;

        public static readonly string MainWindowHint = SystemTakesFunctionKeys ? " (Ctrl+Alt+Y)" : " (Ctrl+Alt+F7)";
        public static readonly string SettingsHint = SystemTakesFunctionKeys ? "" : " (Ctrl+Alt+F8)";
        public static readonly string OverlayHint = SystemTakesFunctionKeys ? "" : " (Ctrl+Alt+F6)";

        public static bool MainWindowPressed => Pressed(KeyCode.F7) || Pressed(KeyCode.Y);
        public static bool SettingsPressed => Pressed(KeyCode.F8) || Pressed(KeyCode.F9);
        public static bool OverlayPressed => Pressed(KeyCode.F6);

        private static bool Pressed(KeyCode key)
            => Input.GetKeyDown(key)
                && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                && (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));
    }
}
