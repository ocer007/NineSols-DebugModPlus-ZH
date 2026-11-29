using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using InputExtension;
using DebugModPlus.Modules;
using NineSolsAPI;
using UnityEngine;

namespace DebugModPlus;

internal class DebugActionToggle {
    public bool Value;
    public required Action<bool> OnChange;
}

internal class DebugAction {
    public required Action OnChange;
}

public class DebugUI : MonoBehaviour {
    public bool settingsOpen = false;

    private GUIStyle? styleButton;
    private GUIStyle? styleToggle;
    private GUIStyle? timeControlStyle;
    private GUIStyle? timeInputStyle;
    private GUIStyle? timePanelStyle, timeLabelStyle, skillPanelStyle, skillTileStyle;
    private bool speedInputDirty;
    private string speedInput = "1";
    private string? speedInputError;
    private bool languageListOpen;
    private readonly Dictionary<string, Texture2D> skillIcons = new();
    private GUIStyle? skillTextStyle;
    private Vector2 scrollPosition;
    private Vector2 languageScrollPosition;
    private GUIStyle? languageWindowStyle;

    private Dictionary<string, DebugActionToggle> toggles = new();
    private Dictionary<string, DebugAction> actions = new();

    private void Awake() {
        toggles.Clear();
    }

    public void AddBindableMethods(ConfigFile config, Type ty) {
        foreach (var method in ty.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            if (method.GetCustomAttribute<BindableMethod>() is { } attr) {
                var actionName = attr.Name ?? method.Name;
                var action = (Action)Delegate.CreateDelegate(typeof(Action), method);


                var shortcutName = new string(Array.FindAll(actionName.ToCharArray(), char.IsLetterOrDigit));
                var keyboardShortcut =
                    config.Bind("Shortcuts",
                        shortcutName,
                        attr.DefaultKeybind != null
                            ? new KeyboardShortcut(attr.DefaultKeybind[^1], attr.DefaultKeybind[..^1])
                            : new KeyboardShortcut());

                actions.Add(actionName, new DebugAction { OnChange = action });

                KeybindManager.Add(this, action, () => keyboardShortcut.Value);
            }
    }

    public void AddToggle(string actionName, Action<bool> onChange, bool defaultValue = false) {
        toggles.Add(actionName,
            new DebugActionToggle {
                Value = defaultValue,
                OnChange = onChange,
            });
    }

    private void OnGUI() {
        if (!settingsOpen) return;

        RCGInput.SetCursorVisible(true);

        const int padding = 20;
        styleButton ??= new GUIStyle(GUI.skin.box) {
            font = ChineseText.Font,
            alignment = TextAnchor.MiddleRight,
            padding = new RectOffset(padding, padding, 8, 8),
            fixedHeight = 60,
            fontSize = 20,
        };

        styleToggle ??= new GUIStyle(GUI.skin.toggle) {
            // styleToggle.alignment = TextAnchor.MiddleLeft;
            // styleToggle.padding = new RectOffset(padding, padding, padding, padding);
            fontSize = 20,
        };

        GUILayout.BeginArea(new Rect(padding, padding, Screen.width - padding * 2, Screen.height - padding * 2));

        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();


        scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Width(360), GUILayout.Height(Screen.height - padding * 2));
        GUILayout.BeginVertical();

        if (GUILayout.Button($"{ChineseText.T("Language")}: {ChineseText.CurrentName} ...", styleButton))
            languageListOpen = true;

        foreach (var (name, toggle) in toggles)
            if (GUILayout.Button($"{name}: {toggle.Value}", styleButton)) {
                toggle.Value = !toggle.Value;
                toggle.OnChange(toggle.Value);
                ToastManager.Toast($"change {name} to {toggle.Value}");
            }

        foreach (var (name, toggle) in actions) {
            if (name is "Decrease Time Speed" or "Increase Time Speed" or "Reset Time Speed") continue;
            if (name == "Play/Pause") DrawTimeSpeed();
            if (GUILayout.Button(name == "Toggle Action Recording"
                    ? ChineseText.T(ActionTraceModule.IsRecording ? "Stop action recording" : "Start action recording")
                    : ChineseText.Action(name), styleButton))
                toggle.OnChange();
        }

        GUILayout.EndVertical();
        GUILayout.EndScrollView();

        GUILayout.EndHorizontal();

        GUILayout.FlexibleSpace();
        GUILayout.EndArea();

        DrawSkillGrid();
        if (languageListOpen) {
            languageWindowStyle ??= new GUIStyle(GUI.skin.window) {
                font = ChineseText.Font,
                fontSize = 20,
                padding = new RectOffset(16, 16, 30, 16),
            };
            var width = Mathf.Min(380, Screen.width - 40);
            var height = Mathf.Min(440, Screen.height - 40);
            var rect = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
            GUI.ModalWindow(0x4E534C, rect, DrawLanguageWindow, ChineseText.T("Choose language"), languageWindowStyle);
        }
    }

    private void OnDestroy() {
        foreach (var icon in skillIcons.Values) if (icon) Destroy(icon);
    }

    private void DrawTimeSpeed() {
        timePanelStyle ??= new GUIStyle(styleButton) { fixedHeight = 0, padding = new RectOffset(8, 8, 8, 8), stretchWidth = true };
        timeControlStyle ??= new GUIStyle(styleButton) { fixedHeight = 36, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(2, 2, 2, 2), fontSize = 17 };
        timeInputStyle ??= new GUIStyle(timeControlStyle) { padding = new RectOffset(4, 4, 4, 4) };
        timeLabelStyle ??= new GUIStyle(GUI.skin.label) { font = ChineseText.Font, fontSize = 20, alignment = TextAnchor.MiddleRight, fixedHeight = 30, padding = new RectOffset(4, 12, 2, 2) };
        GUILayout.BeginVertical(timePanelStyle, GUILayout.ExpandWidth(true));
        var speed = TimeModule.SelectedSpeed;
        GUILayout.Label($"{ChineseText.T("Time speed")}: {speed:0.##}x" + (TimeModule.IsPaused ? $" ({ChineseText.T("Paused")})" : ""), timeLabelStyle);
        if (!speedInputDirty) speedInput = speed.ToString("0.##", CultureInfo.InvariantCulture);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("−", timeControlStyle, GUILayout.Width(35))) { TimeModule.Decrease(); speedInput = TimeModule.SelectedSpeed.ToString("0.##", CultureInfo.InvariantCulture); speedInputError = null; speedInputDirty = false; }
        var editedInput = GUILayout.TextField(speedInput, 8, timeInputStyle, GUILayout.MinWidth(50), GUILayout.ExpandWidth(true));
        if (editedInput != speedInput) { speedInput = editedInput; speedInputDirty = true; }
        if (GUILayout.Button("+", timeControlStyle, GUILayout.Width(35))) { TimeModule.Increase(); speedInput = TimeModule.SelectedSpeed.ToString("0.##", CultureInfo.InvariantCulture); speedInputError = null; speedInputDirty = false; }
        if (GUILayout.Button(ChineseText.T("Reset"), timeControlStyle, GUILayout.Width(62))) { TimeModule.Reset(); speedInput = "1"; speedInputError = null; speedInputDirty = false; }
        if (GUILayout.Button(ChineseText.T("Apply"), timeControlStyle, GUILayout.Width(62))) {
            if (float.TryParse(speedInput.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
                !float.IsNaN(parsed) && !float.IsInfinity(parsed) && parsed >= TimeModule.MinimumSpeed && parsed <= TimeModule.MaximumSpeed) {
                TimeModule.SetSpeed(parsed);
                speedInput = TimeModule.SelectedSpeed.ToString("0.##", CultureInfo.InvariantCulture);
                speedInputError = null;
                speedInputDirty = false;
            } else speedInputError = ChineseText.T("Speed range");
        }
        GUILayout.EndHorizontal();
        if (speedInputError != null) GUILayout.Label(speedInputError, timeLabelStyle);
        GUILayout.EndVertical();
    }

    private Texture2D? GetSkillIcon(string name) {
        if (skillIcons.TryGetValue(name, out var cached)) return cached;
        using var stream = typeof(DebugUI).Assembly.GetManifestResourceStream($"DebugModPlus.skills.{name}");
        if (stream == null) return null;
        var bytes = new byte[stream.Length];
        var offset = 0;
        while (offset < bytes.Length) {
            var read = stream.Read(bytes, offset, bytes.Length - offset);
            if (read == 0) break;
            offset += read;
        }
        var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (offset != bytes.Length || !ImageConversion.LoadImage(image, bytes, true)) {
            Destroy(image);
            return null;
        }
        skillIcons[name] = image;
        return image;
    }

    private void DrawSkillGrid() {
        skillPanelStyle ??= new GUIStyle(styleButton) { fixedHeight = 0, padding = new RectOffset(0, 0, 0, 0) };
        skillTileStyle ??= new GUIStyle(styleButton) { fixedHeight = 0, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(0, 0, 0, 0) };
        var scale = Mathf.Clamp(Screen.height / 1080f, 0.65f, 1.2f);
        var cardW = 95 * scale;
        var cardH = 84 * scale;
        var gap = 4 * scale;
        var margin = 8 * scale;
        var titleHeight = 20 * scale;
        var x = 10 * scale;
        var y = Screen.height * 0.28f;
        const int columns = 5;
        var gridW = columns * cardW + (columns - 1) * gap;
        var rowCount = Mathf.CeilToInt((float)MovementSkills.Items.Length / columns);
        var gridH = rowCount * cardH + (rowCount - 1) * gap;
        var fontSize = Mathf.RoundToInt(14 * scale);
        skillTextStyle ??= new GUIStyle(GUI.skin.label) { font = ChineseText.Font, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
        skillTextStyle.fontSize = fontSize;
        GUI.Box(new Rect(x, y, gridW + margin * 2, titleHeight + gridH + margin * 2), GUIContent.none, skillPanelStyle);
        GUI.Label(new Rect(x + margin, y + margin, gridW, titleHeight), ChineseText.T("Movement skills"), skillTextStyle);
        for (var i = 0; i < MovementSkills.Items.Length; i++) {
            var skill = MovementSkills.Items[i];
            var rect = new Rect(x + margin + (i % columns) * (cardW + gap), y + margin + titleHeight + (i / columns) * (cardH + gap), cardW, cardH);
            var available = MovementSkills.TryGet(skill, out var ability) && ability != null;
            var status = available ? MovementSkills.Status(skill, ability!) : ChineseText.T("Skill unavailable");
            var oldColor = GUI.color;
            if (!available) GUI.color = new Color(1, 1, 1, 0.4f);
            if (GUI.Button(rect, GUIContent.none, skillTileStyle) && available) {
                try {
                    var error = MovementSkills.Toggle(skill, ability!);
                    if (error != null) ToastManager.Toast(error);
                } catch (Exception error) { Log.Error(error); ToastManager.Toast(ChineseText.T("Skill change failed")); }
            }
            var icon = GetSkillIcon(skill.Icon);
            if (icon) {
                if (available && (!ability!.IsAcquired || !ability.IsEquipped)) GUI.color = new Color(1, 1, 1, 0.4f);
                var size = 42 * scale;
                GUI.DrawTexture(new Rect(rect.center.x - size / 2, rect.y + 2 * scale, size, size), icon, ScaleMode.ScaleToFit, true);
                GUI.color = oldColor;
            }
            GUI.Label(new Rect(rect.x + 2, rect.y + 45 * scale, rect.width - 4, 18 * scale), ChineseText.T(skill.Label), skillTextStyle);
            GUI.Label(new Rect(rect.x + 2, rect.y + 63 * scale, rect.width - 4, 18 * scale), status, skillTextStyle);
            GUI.color = oldColor;
        }
    }

    private void DrawLanguageWindow(int id) {
        languageScrollPosition = GUILayout.BeginScrollView(languageScrollPosition, GUILayout.ExpandHeight(true));
        foreach (var option in ChineseText.Languages) {
            var selected = option.Code == ChineseText.CurrentCode ? "[✓] " : "[  ] ";
            if (GUILayout.Button(selected + option.DisplayName, styleButton)) {
                ChineseText.SelectLanguage(option.Code);
                languageListOpen = false;
            }
        }
        GUILayout.EndScrollView();
        if (GUILayout.Button(ChineseText.T("Close"), styleButton)) languageListOpen = false;
    }
}