using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using NineSolsAPI.Utils;
using TAS;
using UnityEngine;

namespace DebugModPlus.Modules;

public class InfotextModule(ConfigEntry<InfotextModule.InfotextFilter> filter) {
    [Flags]
    public enum InfotextFilter {
        None = 0, GameInfo = 1 << 1, BasicPlayerInfo = 1 << 2,
        AdvancedPlayerInfo = 1 << 3, RespawnInfo = 1 << 4, DamageInfo = 1 << 5,
        InteractableInfo = 1 << 7, DebugInfo = 1 << 8, DebugInfoEnemies = 1 << 9,
        All = 0x10000000 | GameInfo | BasicPlayerInfo | AdvancedPlayerInfo | RespawnInfo | DamageInfo | InteractableInfo,
    }
    private static bool infotextActive;
    internal static bool IsActive => infotextActive;
    [BindableMethod(Name = "Toggle Infotext")]
    private static void ToggleInfoText() => infotextActive = !infotextActive;

    private readonly List<(string label, string value)> left = new();
    private readonly List<(string label, string value)> right = new();
    private GUIStyle? labelStyle, valueStyle, background;
    private Font? labelFont, valueFont;
    private string extra = "";
    private void Add(List<(string label, string value)> column, string label, object? value) =>
        column.Add((ChineseText.T(label), value?.ToString() ?? "--"));
    private static string Mark(bool value) => value ? "✓" : "X";
    private static string Vector(Vector2 value) => $"{value.x:0.00}, {value.y:0.00}";
    private static string Cooldown(float value) => $"{Mathf.Max(0, value):0.00}s";
    private static string Energy(PlayerEnergy? energy) => energy is not null && energy ? $"{energy.Value:0.##} / {energy.MaxValue:0.##}" : "--";
    private static string InputSummary(Player player) {
        var a = player.actions;
        if (a == null) return "--";
        var parts = new List<string>();
        if (a.MoveLeft.IsPressed) parts.Add("←");
        if (a.MoveRight.IsPressed) parts.Add("→");
        if (a.MoveUp.IsPressed) parts.Add("↑");
        if (a.MoveDown.IsPressed) parts.Add("↓");
        if (a.Attack.IsPressed) parts.Add(ChineseText.T("Input attack"));
        if (a.Parry.IsPressed) parts.Add(ChineseText.T("Input parry"));
        if (a.Jump.IsPressed) parts.Add(ChineseText.T("Input jump"));
        if (a.Dodge.IsPressed) parts.Add(ChineseText.T("Input dodge"));
        if (a.FooAttack.IsPressed) parts.Add(ChineseText.T("Input talisman"));
        return parts.Count == 0 ? "--" : string.Join(" ", parts);
    }
    public void Update() {
        if (!infotextActive) return;
        if (GameCore.IsAvailable() && RCGTime.timeScale <= 0 && UIManager.IsAvailable() && !UIManager.Instance.PausePanelUI.isActiveAndEnabled) return;
        left.Clear(); right.Clear(); extra = "";
        if (!GameCore.IsAvailable() || !GameCore.Instance.player) {
            Add(left, "Game State", ChineseText.T("Main menu"));
            return;
        }
        try {
            var info = new GameInfo();
            var player = GameCore.Instance.player;
            var state = player.CurrentStateType;
            if (filter.Value.HasFlag(InfotextFilter.BasicPlayerInfo)) {
                Add(left, "Position", Vector(info.PlayerPos));
                Add(left, "Velocity", Vector(info.PlayerSpeed));
                Add(left, "Average speed", Vector(info.PlayerAvgSpeed));
                Add(left, "Input actions", InputSummary(player));
                Add(left, "Input mode", player.playerInput ? player.playerInput.currentStateType.ToString() : "--");
                Add(left, "Player state", state);
                Add(left, "Health", $"{info.PlayerHp:0.##} / {info.PlayerMaxHp:0.##}");
                Add(left, "Internal injury", info.PlayerIntDmg.ToString("0.##"));
                Add(left, "Qi", Energy(player.chiContainer));
                Add(left, "Bow ammo", Energy(player.ammo));
            }
            if (filter.Value.HasFlag(InfotextFilter.DamageInfo)) {
                Add(left, "Tao Fruits", info.FruitCount?.ToString() ?? ChineseText.T("Unavailable"));
                Add(left, "Attack / talisman", $"{info.AttackDamage:0.##} / {info.FooDamage:0.##}");
            }
            if (filter.Value.HasFlag(InfotextFilter.RespawnInfo)) {
                Add(left, "Spawn position", Vector(info.PlayerRespawn));
                Add(left, "Safe position", Vector(info.PlayerSafePos));
                Add(left, "Scene position", Vector(info.SceneRespawn));
            }
            if (filter.Value.HasFlag(InfotextFilter.AdvancedPlayerInfo)) {
                Add(right, "Attacking", Mark(state is PlayerStateType.Attack or PlayerStateType.ChargedAttack));
                Add(right, "Parrying", Mark(state is PlayerStateType.Parry or PlayerStateType.ParryCounterDefense));
                Add(right, "Dodging", Mark(state == PlayerStateType.Roll));
                Add(right, "Jump state", info.PlayerJumpState);
                Add(right, "Falling", Mark(!player.onGround && player.FinalVelocity.y < -0.01f));
                Add(right, "Grounded", Mark(player.onGround));
                Add(right, "Wall / ledge", $"{Mark(info.PlayerWall)} / {Mark(info.PlayerLedge)}");
                Add(right, "Rope", Mark(info.PlayerRope));
                Add(right, "Kicked", Mark(info.PlayerKicked));
                // CanJump includes buffered input; display the non-input ground-jump conditions instead.
                var groundJumpReady = player.canMoveFromClip && !player.lockJump && !player.lockMoving &&
                    !player.slopeSlip && !player.IsSlowWalk && !player.TempDisableJump &&
                    (player.onGround || (player.IsAirBorne && player.jumpGraceTimer > 0f));
                Add(right, "Ground jump conditions", Mark(groundJumpReady));
                Add(right, "Can air jump", Mark(player.canAirJump));
                Add(right, "Can down dash", Mark(player.CanDownDash));
                Add(right, "Attack cooldown", Cooldown(player.meleeAttackCooldownTimer));
                Add(right, "Parry cooldown", Cooldown(player.parryCoolDownTimer));
                Add(right, "Roll cooldown", Cooldown(player.rollCooldownTimer));
                Add(right, "Dash cooldown", Cooldown(player.dashCooldownTimer));
                Add(right, "Jump timer", string.IsNullOrEmpty(info.PlayerJumpTimer) ? "--" : info.PlayerJumpTimer);
                var anim = player.animator;
                var animationName = anim ? anim.ResolveHash(anim.GetCurrentAnimatorStateInfo(0).m_Name) : "--";
                Add(right, "Animation", string.IsNullOrEmpty(animationName) ? "--" : animationName);
            }
            if (filter.Value.HasFlag(InfotextFilter.InteractableInfo))
                Add(right, "Interactables", info.Interactables.Count == 0 ? ChineseText.T("None") : string.Join(", ", info.Interactables));
            if (filter.Value.HasFlag(InfotextFilter.GameInfo)) {
                Add(right, "Scene", info.GameLevel);
                Add(right, "Game State", info.CoreState);
                if (!string.IsNullOrEmpty(info.Cutscene)) Add(right, "Cutscene", info.Cutscene);
            }
            if (info.ErrorText != null) extra += info.ErrorText;
            if (filter.Value.HasFlag(InfotextFilter.DebugInfo)) extra += "\n" + DebugInfo.GetInfoText();
            if (filter.Value.HasFlag(InfotextFilter.DebugInfoEnemies)) extra += "\n" + DebugInfo.GetMonsterInfotext();
        } catch (Exception e) { extra = e.ToString(); Log.Error(e); }
    }
    public void OnGui() {
        if (!infotextActive) return;
        labelFont ??= Font.CreateDynamicFontFromOSFont(new[] { "SimSun", "Microsoft YaHei", "Arial Unicode MS" }, 18);
        valueFont ??= Font.CreateDynamicFontFromOSFont(new[] { "Trajan Pro", "Times New Roman", "Microsoft YaHei" }, 18);
        labelStyle ??= new GUIStyle(GUI.skin.label) { font = labelFont, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        valueStyle ??= new GUIStyle(GUI.skin.label) { font = valueFont, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
        background ??= new GUIStyle(GUI.skin.box);
        var scale = Mathf.Clamp(Screen.height / 1080f, 0.65f, 1.25f);
        labelStyle.fontSize = valueStyle.fontSize = Mathf.RoundToInt(18 * scale);
        var rowHeight = 25 * scale;
        var colWidth = 365 * scale;
        var labelWidth = 142 * scale;
        var padding = 12 * scale;
        var count = Math.Max(left.Count, right.Count);
        var panelWidth = colWidth * 2 + padding * 2;
        var panelHeight = rowHeight * count + padding * 2;
        var extraContent = string.IsNullOrEmpty(extra) ? null : new GUIContent(extra);
        var extraHeight = extraContent == null ? 0 : labelStyle.CalcHeight(extraContent, panelWidth) + padding * 2;
        var origin = new Vector2(10, Mathf.Max(10, Screen.height - panelHeight - extraHeight - 10));
        GUI.Box(new Rect(origin.x, origin.y, panelWidth, panelHeight), GUIContent.none, background);
        DrawColumn(left, origin.x + padding, origin.y + padding, colWidth, labelWidth, rowHeight);
        DrawColumn(right, origin.x + padding + colWidth, origin.y + padding, colWidth, labelWidth, rowHeight);
        if (extraContent != null)
            GUI.Box(new Rect(origin.x, origin.y + panelHeight, panelWidth, extraHeight), extraContent, labelStyle);
    }
    private void DrawColumn(List<(string label, string value)> rows, float x, float y, float width, float labelWidth, float height) {
        for (var i = 0; i < rows.Count; i++) {
            GUI.Label(new Rect(x, y + i * height, labelWidth, height), rows[i].label, labelStyle);
            GUI.Label(new Rect(x + labelWidth, y + i * height, width - labelWidth - 8, height), rows[i].value, valueStyle);
        }
    }
    public void Destroy() { }
}
