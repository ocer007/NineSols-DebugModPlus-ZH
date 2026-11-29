using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using NineSolsAPI;
using NineSolsAPI.Utils;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DebugModPlus.Modules;

internal static class ActionTraceModule {
    private static ConfigEntry<string> outputDirectory = null!;
    internal static string FilePath => Path.Combine(outputDirectory.Value, "action-trace.txt");
    internal static void Initialize(ConfigFile config) {
        outputDirectory = config.Bind("Action Recording", "Output directory", Path.Combine(Paths.GameRootPath, "ModData", "DebugModPlus", "Trace"), "Absolute directory for the temporary action trace. Stop recording before changing this setting.");
    }
    internal static bool IsRecording { get; private set; }
    private static string? sessionFilePath;
    private static string? previousScene, previousInput, previousAnimation, previousState;
    private const int MaxVisibleEntries = 8;
    private static readonly Queue<string> visibleEntries = new();
    private static GUIStyle? overlayBox, overlayText;

    private static string Clean(string value) => value.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
    private static void Write(string kind, string value) {
        var now = DateTimeOffset.Now;
        var frame = Time.frameCount;
        var clean = Clean(value);
        var line = $"{now:yyyy-MM-dd HH:mm:ss.fff zzz}\tframe={frame}\trealtime={Time.realtimeSinceStartup:0.000}\t{kind}\t{clean}";
        File.AppendAllText(sessionFilePath ?? FilePath, line + "\n", new UTF8Encoding(false));
        visibleEntries.Enqueue($"{now:HH:mm:ss.fff}  #{frame}  {kind}  {clean}");
        while (visibleEntries.Count > MaxVisibleEntries) visibleEntries.Dequeue();
    }
    private static void ResetSnapshot() { previousScene = previousInput = previousAnimation = previousState = null; }

    [BindableMethod(Name = "Toggle Action Recording")]
    private static void ToggleRecording() {
        if (IsRecording) { Stop(); return; }
        try {
            sessionFilePath = FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(sessionFilePath));
            visibleEntries.Clear();
            Write("SESSION", "START");
            ResetSnapshot();
            IsRecording = true;
            ToastManager.Toast(ChineseText.T("Recording started"));
            Log.Info($"Action recording started: {sessionFilePath}");
        } catch (Exception e) { Fail(e); }
    }
    private static void Stop() {
        if (!IsRecording) return;
        IsRecording = false;
        try { Write("SESSION", "STOP"); } catch (Exception e) { Log.Error(e); }
        ResetSnapshot();
        ToastManager.Toast(ChineseText.T("Recording stopped"));
    }
    [BindableMethod(Name = "Delete Action Recording")]
    private static void DeleteRecording() {
        if (IsRecording) Stop();
        try {
            var path = sessionFilePath ?? FilePath;
            if (File.Exists(path)) File.Delete(path);
            sessionFilePath = null;
            visibleEntries.Clear();
            ResetSnapshot();
            ToastManager.Toast(ChineseText.T("Recording deleted"));
        } catch (Exception e) { Log.Error(e); ToastManager.Toast(ChineseText.T("Recording delete failed")); }
    }
    private static void Fail(Exception e) {
        IsRecording = false;
        ResetSnapshot();
        Log.Error($"Action recording stopped: {e}");
        ToastManager.Toast(ChineseText.T("Recording failed"));
    }
    private static string Input(Player player) {
        var a = player.actions;
        if (a == null) return "unavailable";
        var pressed = new List<string>();
        if (a.MoveLeft.IsPressed) pressed.Add("Left");
        if (a.MoveRight.IsPressed) pressed.Add("Right");
        if (a.MoveUp.IsPressed) pressed.Add("Up");
        if (a.MoveDown.IsPressed) pressed.Add("Down");
        if (a.Attack.IsPressed) pressed.Add("Attack");
        if (a.Parry.IsPressed) pressed.Add("Parry");
        if (a.Jump.IsPressed) pressed.Add("Jump");
        if (a.Dodge.IsPressed) pressed.Add("Dodge");
        if (a.FooAttack.IsPressed) pressed.Add("Talisman");
        if (a.WeaponAttack.IsPressed) pressed.Add("Weapon");
        if (a.Heal.IsPressed) pressed.Add("Heal");
        if (a.Hack.IsPressed) pressed.Add("Hack");
        if (a.Drone.IsPressed) pressed.Add("Drone");
        if (a.TreePower.IsPressed) pressed.Add("TreePower");
        return pressed.Count == 0 ? "none" : string.Join("+", pressed);
    }
    private static string Animation(Player player) {
        var animator = player.animator;
        if (!animator || animator.layerCount == 0) return "unavailable";
        var current = animator.GetCurrentAnimatorStateInfo(0);
        var name = animator.ResolveHash(current.m_Name);
        var result = $"{(string.IsNullOrEmpty(name) ? "unknown" : name)} (hash={current.fullPathHash})";
        if (animator.IsInTransition(0)) {
            var next = animator.GetNextAnimatorStateInfo(0);
            var nextName = animator.ResolveHash(next.m_Name);
            result += $" -> {(string.IsNullOrEmpty(nextName) ? "unknown" : nextName)} (hash={next.fullPathHash})";
        }
        return result;
    }
    private static void Changed(string kind, string value, ref string? previous) {
        if (previous == value) return;
        Write(kind, value);
        previous = value;
    }
    internal static void Update() {
        if (!IsRecording) return;
        try {
            var scene = SceneManager.GetActiveScene().name;
            Changed("SCENE", scene, ref previousScene);
            if (!GameCore.IsAvailable() || !GameCore.Instance.player) {
                Changed("INPUT", "unavailable", ref previousInput);
                Changed("ANIMATION", "unavailable", ref previousAnimation);
                Changed("STATE", "unavailable", ref previousState);
                return;
            }
            var player = GameCore.Instance.player;
            Changed("INPUT", Input(player), ref previousInput);
            Changed("ANIMATION", Animation(player), ref previousAnimation);
            Changed("STATE", player.CurrentStateType.ToString(), ref previousState);
        } catch (Exception e) { Fail(e); }
    }
    internal static void OnGui() {
        if (!IsRecording) return;
        var scale = Mathf.Clamp(Screen.height / 1080f, 0.65f, 1.25f);
        var width = Mathf.Min(660 * scale, Screen.width - 20);
        var lineHeight = 22 * scale;
        var height = (MaxVisibleEntries + 1) * lineHeight + 20 * scale;
        var x = (Screen.width - width) / 2;
        var y = Screen.height * 0.20f;
        overlayBox ??= new GUIStyle(GUI.skin.box);
        overlayText ??= new GUIStyle(GUI.skin.label) { font = ChineseText.Font, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        overlayText.fontSize = Mathf.RoundToInt(16 * scale);
        GUI.Box(new Rect(x, y, width, height), GUIContent.none, overlayBox);
        GUI.Label(new Rect(x + 10 * scale, y + 8 * scale, width - 20 * scale, lineHeight), ChineseText.T("Live action recording"), overlayText);
        var index = 1;
        foreach (var entry in visibleEntries) {
            GUI.Label(new Rect(x + 10 * scale, y + 8 * scale + index * lineHeight, width - 20 * scale, lineHeight), entry, overlayText);
            index++;
        }
    }
    internal static void Shutdown() { if (IsRecording) Stop(); }
}
