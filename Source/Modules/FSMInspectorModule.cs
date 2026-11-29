using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DebugModPlus.Utils;
using HarmonyLib;
using MonsterLove.StateMachine;
using NineSolsAPI;
using NineSolsAPI.Utils;
using RCGFSM.Animation;
using RCGFSM.GameObjects;
using RCGFSM.StateEvents;
using RCGFSM.Transition;
using RCGFSM.Variable;
using UnityEngine;
using UnityEngine.Events;

namespace DebugModPlus.Modules;

[HarmonyPatch]
public class FsmInspectorModule {
    private static GUIStyle? style;

    private string? text;

    private static string InspectFsmMonsterLove(FSMStateMachineRunner runner) {
        var text = "";
        var machines = runner.GetMachines();

        var mb = runner.GetComponent<MonsterBase>();
        if (mb) text += $"\n{ChineseText.T("Monster animation state ")}{mb.currentPlayingAnimatorState}\n\n";

        foreach (var machine in machines) {
            var stateType = machine.GetType().GenericTypeArguments[0];
            text += $"{ChineseText.T("State type: ")}{stateType}\n";

            var currentState = machine.CurrentStateMap.stateObj;
            text += $"{ChineseText.T("Current state: ")}{currentState}\n";

            foreach (var (state, stateBehaviour) in machine.GetStates()) {
                text += $"  {state} ({stateBehaviour.GetType().Name})\n";

                if (stateBehaviour is MonsterState monsterState) {
                    text += $"    {ChineseText.T("Exit State: ")}{monsterState.exitState}\n";

                    if (stateBehaviour is StealthPreAttackState pre) {
                        text += $"    {ChineseText.T("Approaching Scheme Index ")}{pre.SchemesIndex}\n";
                        for (var i = 0; i < pre.ApproachingSchemes.Count; i++) {
                            var approaching = pre.ApproachingSchemes[i];
                            text += $"    {ChineseText.T("Approaching Scheme ")}{i}: {approaching.name}\n";
                            text += $"      {ChineseText.T("exit range: ")}{approaching.ExitApproachingRange}\n";
                        }
                    }

                    var stateActions =
                        AccessBaseField<AbstractStateAction[]>(stateBehaviour, typeof(MonsterState), "stateActions");
                    if (stateActions.Length > 0) text += ChineseText.T("Has state actions") + "\n";
                    // text += $"    {monsterState.AccessField<AbstractStateAction[]>("stateActions")}\n";
                    // ToastManager.Toast(field==null);
                    // text += $"    {monsterState.AccessField<AbstractStateAction[]>("stateActions")}\n";
                }
            }
        }

        return text;
    }

    private string StateName(string name) => name.TrimStartMatches("[State] ").ToString();

    private static string VariableName(AbstractVariable? variable) {
        if (variable == null) return "null";

        var name = variable.ToString().TrimStartMatches("[Variable] ")
            .TrimEndMatches(" (VariableBool)").ToString();

        return $"{name} {variable.FinalData?.GetSaveID}";
    }

    private string TransitionName(AbstractStateTransition transition) {
        if (!transition) return "null";

        return transition.name.TrimStartMatches("[Action] ").ToString()
            .TrimStartMatches("[Transition] ").ToString();
    }

    private bool hideAnimationTransitions = true;
    private bool hideDefaultTransitions = true;
    private static bool showFlagIds = true;

    private bool UnityEventHasCalls(UnityEvent e) => e.GetPersistentEventCount() > 0 || e.m_Calls.Count > 0;

    private string InspectFSM(GameObject gameObject) {
        if (!gameObject) return "";

        // RCGFlagFetcher
        // RCGArgEventBinder
        // StateMachineOwner
        var text = "";

        var runner = gameObject.GetComponent<FSMStateMachineRunner>();
        if (runner) return InspectFsmMonsterLove(runner);

        var owner = gameObject.GetComponent<StateMachineOwner>();
        if (!owner) return ChineseText.T("No state machine found");

        var context = owner.FsmContext;

        if (context.fsm == null) {
            text += ChineseText.T("State machine is null");
            return text;
        }

        text += $"{ChineseText.T("Current state: ")}{context.fsm.State.gameObject.name.TrimStartMatches("[State] ").ToString()}\n";
        text += $"{ChineseText.T("Last transition: ")}{TransitionName(context.LastTransition)}\n";
        foreach (var state in context.States) {
            text += $"{ChineseText.T("State " )}{StateName(state.name)}:\n";
            text += "  " + ChineseText.T("Actions:") + "\n";
            foreach (var action in state.Actions) {
                // just calls transitioncheck for its AbstractStateTransition
                if (action is StateTransitionAction) continue;

                var actionStr = action.ToString();

                if (action is AnimatorPlayAction animAction) {
                    if (hideAnimationTransitions) continue;

                    actionStr = ChineseText.Format("Play animation {0} on {1}", animAction.StateName, animAction.animator?.name ?? "null");
                } else if (action is GameObjectActivateAction activateAction) {
                    actionStr =
                        $"{activateAction.name.TrimStartMatches("[Action] ").ToString()}";
                    if (activateAction.enableObj is { Count: > 0 }) {
                        actionStr +=
                            $", {ChineseText.T("enable objects")} {activateAction.enableObj.Select(x => $"'{x.name}'").Join()}";
                    }

                    if (activateAction.disableObj is { Count: > 0 }) {
                        actionStr +=
                            $", {ChineseText.T("disable objects")} {activateAction.disableObj.Select(x => $"'{x.name}'").Join()}";
                    }
                } else if (action is StateEventAction stateEventAction) {
                    var hasEnter = UnityEventHasCalls(stateEventAction.OnStateEnterEvent);
                    var hasUpdate = UnityEventHasCalls(stateEventAction.OnStateUpdateEvent);
                    var hasExit = UnityEventHasCalls(stateEventAction.OnStateExitEvent);

                    actionStr =
                        $"{ChineseText.T("EventAction")} {(hasEnter ? ChineseText.T("Enter") + " " : "")}{(hasUpdate ? ChineseText.T("Update") + " " : "")}{(hasExit ? ChineseText.T("Exit") + " " : "")}{(!hasEnter && !hasUpdate && !hasExit ? ChineseText.T("<empty>") : "")}";
                } else if (action is SetVariableBoolAction setVarBoolAction) {
                    if (setVarBoolAction.Multiple) {
                        // todo
                    } else {
                        actionStr =
                            $"{ChineseText.T("set bool")} {VariableName(setVarBoolAction.targetFlag)} = {setVarBoolAction.TargetValue}";
                    }
                }

                if (action.GetComponent<RCGEventSender>() is { } sender) {
                    actionStr +=
                        $"{ChineseText.T("sending event")} {sender.eventType?.ToString().TrimEndMatches(" (RCGEventType)").ToString()} {sender.bindReceivers?.Count} {ChineseText.T("to receivers")}";
                }

                if (!action.isActiveAndEnabled) actionStr = $"{ChineseText.T("(disabled)")} {actionStr}";

                text += $"    {actionStr}\n";
            }


            var transitionHeaderOnce = true;
            foreach (var transition in state.Transitions) {
                if (hideDefaultTransitions && transition.IsDefaultTransition) continue;

                if (transitionHeaderOnce) {
                    text += "  " + ChineseText.T("Transitions:") + "\n";
                    transitionHeaderOnce = false;
                }

                var transitionName = transition.name.TrimStartMatches("[Action] ").ToString()
                    .TrimStartMatches("[Transition] ");

                text +=
                    $"    {(transition.IsDefaultTransition ? ChineseText.T("default") : "")} {ChineseText.T("to")} {StateName(transition.target.name)} ({transitionName.ToString()})\n";
                foreach (var condition in transition.Conditions()) {
                    var conditionStr = ConditionStr(condition);
                    text += $"      {conditionStr}\n";
                }
            }
        }

        return text;
    }

    public static string ConditionStr(AbstractConditionComp condition) {
        var name = condition.name.TrimStartMatches("[Condition] ").ToString();
        var conditionStr = "";

        switch (condition) {
            case FlagBoolCondition boolCondition: {
                conditionStr =
                    $"{name} {ChineseText.T("bool flag")} {VariableName(boolCondition.flagBool)} {ChineseText.T("current")} {boolCondition.flagBool?.FlagValue}";
                if (showFlagIds) conditionStr += $" {boolCondition.flagBool?.boolFlag?.FinalSaveID}";
                if (showFlagIds) conditionStr += $" {boolCondition.flagBool}";
                break;
            }
            case GeneralCondition generalCondition: {
                if (showFlagIds) conditionStr += $" {generalCondition}";
                break;
            }
            case PlayerMovePredictCondition movePredictCondition: {
                conditionStr += ChineseText.T("Player");
                if (movePredictCondition.ParryDetect) conditionStr += " " + ChineseText.T("Parry");
                if (movePredictCondition.DodgeDetect) conditionStr += " " + ChineseText.T("Dash");
                if (movePredictCondition.JumpDetect) conditionStr += " " + ChineseText.T("Jump");
                if (movePredictCondition.InAirDetect) conditionStr += " " + ChineseText.T("InAir");
                if (movePredictCondition.AttackDetect) conditionStr += " " + ChineseText.T("Attack");
                if (movePredictCondition.ThirdAttackDetect) conditionStr += " " + ChineseText.T("Third");
                if (movePredictCondition.ChargeAttackDetect) conditionStr += " " + ChineseText.T("Charged");
                if (movePredictCondition.FooDetect) conditionStr += " " + ChineseText.T("Foo");
                if (movePredictCondition.ArrowDetect) conditionStr += " " + ChineseText.T("Shoots");
                // ReSharper disable once CompareOfFloatsByEqualityOperator
                if (movePredictCondition.randomChance != 1.0)
                    conditionStr += $" {ChineseText.T("at")} {movePredictCondition.randomChance * 100:0}%";
                break;
            }
            default: {
                if (showFlagIds) conditionStr += $" {condition.GetType()}";
                break;
            }
        }

        if (condition.FinalResultInverted) conditionStr = $"{ChineseText.T("(inverted)")} {conditionStr}";
        return $"({ChineseText.T(condition.FinalResult ? "true" : "false")}) {conditionStr}";
    }

    public List<GameObject> Objects = [];

    public void OnGui() {
        var extra = new GameObject[] { };
        // { GameObject.Find("A2_S5_ BossHorseman_GameLevel/Room/StealthGameMonster_SpearHorseMan") };

        try {
            text = "";
            foreach (var obj in Objects.Concat(extra)) {
                if (!obj) {
                    text += "\n";
                    continue;
                }

                text += $"{obj.name}\n";
                text += "  " + ObjectUtils.ObjectPath(obj);
                text += "\n";
                try {
                    text += InspectFSM(obj);
                } catch (Exception e) {
                    text += e.ToString();
                }

                text += "\n";
            }
        } catch (Exception e) {
            ToastManager.Toast(e);
        }

        text = text?.Trim();

        const int padding = 8;
        if (style == null) {
            style = new GUIStyle(GUI.skin.label) {
                font = ChineseText.Font,
                fontSize = 20,
                normal = {
                    background = UiUtils.GetColorTexture(new Color(0f, 0f, 0f, 0.5f)),
                },
            };
        }

        var size = style.CalcSize(new GUIContent(text));

        GUI.Label(new Rect(padding, padding, size.x, size.y), text, style);
    }

    private static T AccessBaseField<T>(object val, Type baseType, string fieldName) =>
        (T)baseType
            .GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)!
            .GetValue(val);
}