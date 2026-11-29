using System;
using UnityEngine;

namespace DebugModPlus.Modules;

// These are game progress flags: enabling an unlearned ability may persist in the save.
internal static class MovementSkills {
    internal sealed class Skill {
        internal readonly string Label;
        internal readonly string Icon;
        internal readonly Func<PlayerMainAbilityCollection, PlayerAbilityData> Resolve;
        internal Skill(string label, string icon, Func<PlayerMainAbilityCollection, PlayerAbilityData> resolve) { Label = label; Icon = icon; Resolve = resolve; }
    }
    internal static readonly Skill[] Items = {
        new("Immortal Dash", "Skill-Immortal_Dash.png", x => x.RollDodgeAbility),
        new("Air Dash", "Skill-Air_Dash.png", x => x.RollDodgeInAirUpgrade),
        new("Cloud Leap", "Skill-Cloud_Leap.png", x => x.AirJumpAbility),
        new("Swift Runner", "Skill-Swift_Runner.png", x => x.RunAbility.AbilityData),
        new("Tai-Chi Kick", "Skill-Tai-Chi_Kick.png", x => x.ParryJumpKickAbility),
        new("Skull Kick", "Skill-Skull_Kick.png", x => x.DownAttack.AbilityData),
        new("Swift Rise", "Skill-Swift_Rise.png", x => x.RollToCancelHurtAbility.AbilityData),
        new("Charged Strike", "Skill-Charged_Strike.png", x => x.ChargedAttackAbility),
        new("Unbounded Counter", "Skill-Unbounded_Counter.png", x => x.ParryCounterAbility),
        new("Swift Descent Jade", "Swift_descent.png", x => x.DownDashJade.AbilityData),
    };
    internal static PlayerMainAbilityCollection? Abilities => GameCore.IsAvailable() && Player.i ? Player.i.mainAbilities : null;
    internal static bool TryGet(Skill skill, out PlayerAbilityData? ability) {
        ability = null;
        var abilities = Abilities;
        if (!abilities) return false;
        ability = skill.Resolve(abilities!);
        return ability;
    }
    internal static string Status(Skill skill, PlayerAbilityData ability) =>
        !ability.IsAcquired ? ChineseText.T("Not learned") : ChineseText.T(ability.IsEquipped ? "Enabled" : "Disabled");
    internal static string? Toggle(Skill skill, PlayerAbilityData ability) {
        var abilities = Abilities;
        if (!abilities) return ChineseText.T("Skill unavailable");
        if (ability.IsAcquired && ability.IsEquipped) {
            ability.UnEquipCheck();
            return null;
        }
        if (!ability.IsAcquired) ability.PlayerPicked();
        if (!ability.IsEquipped && !ability.EquipCheck(false)) return ChineseText.T("Cannot equip jade");
        return null;
    }
}
