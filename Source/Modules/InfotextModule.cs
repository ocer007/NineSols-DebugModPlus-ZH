using System;
using TAS;
using UnityEngine;
using System.Reflection;
using BepInEx.Configuration;

namespace DebugModPlus.Modules;

public class InfotextModule(ConfigEntry<InfotextModule.InfotextFilter> filter) {
    [Flags]
    public enum InfotextFilter {
        None = 0,
        GameInfo = 1 << 1,
        BasicPlayerInfo = 1 << 2,
        AdvancedPlayerInfo = 1 << 3,
        RespawnInfo = 1 << 4,
        DamageInfo = 1 << 5,

        // EnemyInfo = 1 << 6,
        InteractableInfo = 1 << 7,
        DebugInfo = 1 << 8,
        DebugInfoEnemies = 1 << 9,

        All = 0x10000000 | GameInfo | BasicPlayerInfo | AdvancedPlayerInfo | RespawnInfo |
              DamageInfo | /*EnemyInfo | */
              InteractableInfo,
    }

    private static bool infotextActive = false;
    internal static bool IsActive => infotextActive;
    private string debugCanvasInfoText = "";

    [BindableMethod(Name = "Toggle Infotext")]
    private static void ToggleInfoText() {
        infotextActive = !infotextActive;
    }

    //TODO: Make info text not update each frame when in frame by frame
    //      However it cant just be a simple timescale check cuz it needs to work with bow !
    public void Update() {
        var text = "";
        if (infotextActive) {
            if (!SingletonBehaviour<GameCore>.IsAvailable()) {
                text += ChineseText.T("Main menu") + " ";
                text += PlayerInputBinder.IsAvailable() ? PlayerInputBinder.Instance.currentStateType.ToString() : "";
            } else if (RCGTime.timeScale > 0 || UIManager.Instance.PausePanelUI.isActiveAndEnabled) {
                text = UpdateInfoText();
            } else return;
        }

        debugCanvasInfoText = text;
    }


    private string UpdateInfoText() {
        /* [Debug v0.0.0]
         * -------------------------------
         * A11_S0_Boss_YiGung
         * Game State: Playing
         * Cutscene:   asdlkfjasdflk
         * -------------------------------
         * HP:         80/120 (10)
         * Int DMG:    30 (10)
         *
         * Position:  (1232.32, 12424.12)
         * Speed: (120, 0) Avg: (120, 40)
         * -------------------------------
         * Spawn Pos: (1200, 1400)
         * Safe Pos: (1200, 1400)
         * Scene Pos: (1230, 0)
         * -------------------------------
         * Player State:  Normal
         * Player Rope:   asdlkfj, 12312.123
         * Player Ledge:  True
         * Player Wall:   True
         * Player Kicked: True
         *
         * Jump State: Jumping
         * Jump Timer: 1.24s
         * -------------------------------
         * Tao Fruits: 2
         * Attack: 20 | Foo: 32
         * -------------------------------
         * Enemy HP: 400/1200
         * Total HP DMG:  400
         * Total INT DMG: 20
         * -------------------------------
         * Interactables:
         *    Door
         *    Chest
         *
         */
        var text = "";
        try {
            var version = Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            text = $"DebugModPlus (v{version})";
            const string spacer = "\n----------------------------------------------\n";

            var infoData = new GameInfo();
            if (infoData.ErrorText is not null) text += "\n" + infoData.ErrorText;

            if (filter.Value.HasFlag(InfotextFilter.GameInfo)) {
                text += spacer;
                text += infoData.GameLevel;
                text += "\n" + ChineseText.T("Game State: ") + infoData.CoreState;
                text += "\n" + ChineseText.T("Cutscene: ") + infoData.Cutscene;
            }

            if (filter.Value.HasFlag(InfotextFilter.BasicPlayerInfo)) {
                text += spacer;
                text += ChineseText.T("HP: ") + infoData.PlayerHp + "/" + infoData.PlayerMaxHp + " (" + infoData.PlayerLostHp +
                        ")";
                text += "\n" + ChineseText.T("Internal injury: ") + infoData.PlayerIntDmg + " (" + infoData.PlayerIntNewDmg + ")";
                text += "\n";
                text += "\n" + ChineseText.T("Position: ") + infoData.PlayerPos;
                text += "\n" + ChineseText.T("Speed: ") + infoData.PlayerSpeed;
                text += "\n" + ChineseText.T("Average speed: ") + infoData.PlayerAvgSpeed;
            }

            if (filter.Value.HasFlag(InfotextFilter.RespawnInfo)) {
                text += spacer;
                text += ChineseText.T("Spawn position: ") + infoData.PlayerRespawn;
                text += "\n" + ChineseText.T("Safe position: ") + infoData.PlayerSafePos;
                text += "\n" + ChineseText.T("Scene position: ") + infoData.SceneRespawn;
            }

            if (filter.Value.HasFlag(InfotextFilter.AdvancedPlayerInfo)) {
                text += spacer;
                text += ChineseText.T("Player state: ") + infoData.playerState;
                text += "\n" + ChineseText.T("Rope: ") + infoData.PlayerRope;
                if (infoData.PlayerRope) text += " (x: " + infoData.PlayerRopeX + ")";

                text += "\n" + ChineseText.T("Ledge: ") + infoData.PlayerLedge;
                text += "\n" + ChineseText.T("Wall: ") + infoData.PlayerWall;
                text += "\n" + ChineseText.T("Kicked: ") + infoData.PlayerKicked;
                text += "\n";
                text += "\n" + ChineseText.T("Jump state: ") + infoData.PlayerJumpState;
                text += "\n" + ChineseText.T("Jump timer: ") + infoData.PlayerJumpTimer;
            }

            if (filter.Value.HasFlag(InfotextFilter.DamageInfo)) {
                text += spacer;
                text += ChineseText.T("Tao Fruits: ") + (infoData.FruitCount?.ToString() ?? ChineseText.T("Unavailable"));
                text += "\n" + ChineseText.T("Attack: ") + infoData.AttackDamage + " | " + ChineseText.T("Talisman: ") + infoData.FooDamage;
            }

            //if (showEnemyInfo) {
            //    text += spacer;
            //    text += "Enemy HP: " + infoData.enemyHP + "/" + infoData.enemyMaxHP + "\n";
            //    text += "Total HP DMG: " + infoData.totalHPDamage + "\n";
            //    text += "Total INT DMG: " + infoData.totalINTDamage + "\n";
            //}

            if (filter.Value.HasFlag(InfotextFilter.InteractableInfo)) {
                text += spacer;
                text += ChineseText.T("Interactables: ");
                if (infoData.Interactables.Count == 0) text += ChineseText.T("None");
                else {
                    foreach (var interactable in infoData.Interactables) {
                        if (interactable is not "") text += "\n" + "  " + interactable;
                    }
                }
            }

            if (filter.Value.HasFlag(InfotextFilter.DebugInfo)) {
                text += spacer;
                text += DebugInfo.GetInfoText();
            }

            if (filter.Value.HasFlag(InfotextFilter.DebugInfoEnemies)) {
                text += spacer;
                text += DebugInfo.GetMonsterInfotext();
            }
        } catch (Exception e) {
            Log.Error(e);
        }

        return text;
    }


    public void OnGui() {
        if (!infotextActive) return;

        style ??= new GUIStyle(GUI.skin.box) {
            font = ChineseText.Font,
            fontSize = 20,
            wordWrap = false,
            alignment = TextAnchor.UpperLeft,
            padding = new RectOffset(10, 10, 10, 10),
            fontStyle = FontStyle.Bold,
            // normal = { background = TextureUtils.GetColorTexture(new Color(0, 0, 0, 0)) },
        };

        var content = new GUIContent(debugCanvasInfoText);
        var textSize = style.CalcSize(content);
        // CalcSize may underestimate multiline glyph bounds; use the larger height and extra breathing room.
        var width = textSize.x + 16;
        var height = Mathf.Max(textSize.y, style.CalcHeight(content, width)) + 20;
        GUI.Box(new Rect(10, 10, width, height), content, style);
    }

    private GUIStyle? style;

    public void Destroy() {
        // UnityEngine.Object.Destroy(debugCanvasInfoText.gameObject);
    }
}