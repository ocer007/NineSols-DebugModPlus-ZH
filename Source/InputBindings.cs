using BepInEx.Configuration;
using UnityEngine;

namespace DebugModPlus;

// Movement and mouse inputs use KeyCode because they are held or clicked, not commands.
internal static class InputBindings {
    internal static ConfigEntry<KeyCode> CameraUp = null!, CameraDown = null!, CameraLeft = null!, CameraRight = null!, CameraFast = null!, MapClick = null!, FsmPick = null!;
    internal static ConfigEntry<KeyboardShortcut> MapReloadModifier = null!, MapReloadAlternate = null!, SaveLayerModifier = null!, SaveCancel = null!;
    internal static ConfigEntry<KeyboardShortcut>[] SaveSlots = new ConfigEntry<KeyboardShortcut>[10], SaveKeypadSlots = new ConfigEntry<KeyboardShortcut>[10];
    internal static void Initialize(ConfigFile config) {
        CameraUp = config.Bind("Freecam Controls", "Up", KeyCode.W);
        CameraDown = config.Bind("Freecam Controls", "Down", KeyCode.S);
        CameraLeft = config.Bind("Freecam Controls", "Left", KeyCode.A);
        CameraRight = config.Bind("Freecam Controls", "Right", KeyCode.D);
        CameraFast = config.Bind("Freecam Controls", "Fast Modifier", KeyCode.LeftShift);
        MapClick = config.Bind("Map Controls", "Teleport Mouse Button", KeyCode.Mouse0);
        MapReloadModifier = config.Bind("Map Controls", "Force Reload Modifier", new KeyboardShortcut(KeyCode.LeftControl));
        MapReloadAlternate = config.Bind("Map Controls", "Force Reload Alternate Modifier", new KeyboardShortcut(KeyCode.RightControl));
        FsmPick = config.Bind("Shortcuts", "FSM Picker Mouse Button", KeyCode.Mouse0);
        SaveLayerModifier = config.Bind("Savestates", "Secondary Layer Modifier", new KeyboardShortcut(KeyCode.LeftControl));
        SaveCancel = config.Bind("Savestates", "Cancel", new KeyboardShortcut(KeyCode.Escape));
        for (int i = 0; i < 10; i++) {
            SaveSlots[i] = config.Bind("Savestate Slot Keys", $"Slot {i}", new KeyboardShortcut(KeyCode.Alpha0 + i));
            SaveKeypadSlots[i] = config.Bind("Savestate Slot Keys", $"Slot {i} keypad", new KeyboardShortcut(KeyCode.Keypad0 + i));
        }
    }
}
