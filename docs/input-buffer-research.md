# 九日预输入调研：仙步中按跳跃

调研日期：2026-11-29。对象为本机 Steam 版九日的 `NineSols_Data/Managed/Assembly-CSharp.dll`，SHA-256：`51f2921c61e237d7fc6a38f31de2c8bea8dd5826cf381d2fb8033b3c66afd743`。本文依据托管程序集静态反编译和已有日志；本次没有修改或运行游戏，也没有对预输入窗口做专门的实测。

## 结论

仙步对应 `PlayerStateType.Roll`。跳跃按下事件会由 `ConditionTimer` 记录最近触发时间；普通地面跳跃使用 0.15 秒输入缓冲。`PlayerRollState.OnStateUpdate` 没有直接调用 `JumpCheck()`；当冲刺状态结束或由其他事件切换到可检查跳跃的状态后，如果输入仍在有效期内且满足相应条件，就可能触发跳跃。输入过早、缓存过期，或有更高优先级动作/限制条件时，不保证触发。

0.15 秒是源码中 `FalseTimer < 0.15f` 的判断窗口，而不是保证按键在所有游戏条件下都会被执行的时间。计时器使用 `Time.deltaTime`，不应不加验证地直接等同于录制文件中的墙钟时间；逐帧、暂停、慢动作和调用顺序都需要实测。

## 调用链

1. `Player.Start` 将 `Jump.WasPressed` 注册为 `jumpWasPressedCondition`。这跟踪的是一次按下事件，而不是只跟踪按键是否持续按住。
2. `ConditionTimer.Update` 用 `Time.deltaTime` 更新条件。按下帧将 `_isFalseTimer` 设为 0；之后条件为假时持续累加。
3. 普通分支的 `InputBuffered` 判断 `FalseTimer < 0.15f`。`Player.CanJump` 还会检查慢走、临时禁跳；`IsWeak` 分支使用 `FalseTimer < 0.25f`，不能将它当成所有场景通用值。
4. 冲刺状态的 `OnStateUpdate` 会检查其他行为；`canMove` 为真时可检查贴符、攻击、下平台和格挡，但该分支没有 `JumpCheck()`。碰墙、抓绳、下冲落地等也可能触发状态变化。
5. 基类 `PlayerBaseState.AnimationEvent` 收到 `Done` 时切回 `Normal`；收到 `CanMove` 时只设置 `canMove`，不等于直接执行跳跃。其他状态变化可能让冲刺提前结束。
6. `PlayerNormalState.OnStateUpdate` 中，武器、反击、贴符、攻击、冲刺、交互和墙面等检查位于跳跃检查之前；这些分支成功时可能提前返回。之后才调用 `player.JumpCheck()`。
7. `JumpCheck` 先检查动画允许移动、跳跃锁定、移动锁定、斜坡滑动等；地面分支要求 `CanJump` 且满足接地或空中离地宽限。成功时调用 `GroundJump()`。空中分支另有条件。
8. `MechanicalJump` 中调用 `jumpWasPressedCondition.ExtendFalseTime()`，把条件的 false 计时设为很大值，使本次输入不再满足缓冲判断；它也清除 `jumpBufferTimer`。

## 关键代码摘录

以下摘录用于说明调用关系，省略了与本问题无关的分支；以实际游戏版本为准。

```csharp
// Player.Start
jumpWasPressedCondition = ConditionTimer.AddCondition(
    () => playerInput.gameplayActions.Jump.WasPressed);

// ConditionTimer.Condition
public bool InputBuffered => FalseTimer < 0.15f;
```

```csharp
// Player.CanJump：普通状态与虚弱状态的窗口不同
if (IsSlowWalk || TempDisableJump) return false;
if (IsWeak) return jumpWasPressedCondition.FalseTimer < 0.25f;
return jumpWasPressedCondition.InputBuffered;
```

```csharp
// PlayerBaseState.AnimationEvent
case PlayerAnimationEventTag.CanMove:
    canMove = true;
    break;
case PlayerAnimationEventTag.Done:
    player.ChangeState(PlayerStateType.Normal);
    break;
```

```csharp
// Player.JumpCheck：地面与空中是不同路径
if (CanJump && (onGround || (IsAirBorne && jumpGraceTimer > 0f))) {
    GroundJump();
    ChangeState(PlayerStateType.Normal);
    return true;
}
if (jumpWasPressedCondition.FalseTimer < 0.2f && !onGround && AirJumpCheck())
    return true;
```

上面最后一段省略了函数开头的 `canMoveFromClip`、`lockJump`、`lockMoving` 和 `slopeSlip` 限制。`AirJumpCheck()` 还要求纵云步能力生效和空中跳跃计数满足条件，并在成功时消耗缓冲。

## 不要混为一谈的计时器

- `jumpWasPressedCondition.InputBuffered`：普通输入缓冲，源码阈值 0.15 秒。
- `jumpWasPressedCondition.FalseTimer < 0.2f`：空中跳跃检查使用的窗口；还有能力、位置和次数限制。
- `jumpGraceTimer`：离地后的地面跳跃宽限条件，具体数值由角色数据和运行状态决定，本次未确定。
- `jumpBufferTimer` / `jumpIsInsideBuffer`：另一个由 `statData.JumpBufferTime` 驱动的跳跃缓冲变量；代码中用于例如 `CanDuck`，不能未经追踪就视作与上述 `ConditionTimer` 是同一个值。
- `PlayerInputCommandQueue`：当前静态代码的 `UpdateAllAction()` 只更新格挡动作，里面的 0.5 秒队列不应当作为跳跃缓冲时间。

## 动画证据和限制

本地导出的 `DashRollDodge` 动画资源里可见 0.21666667 秒的 `CanMove` 事件、0.25 秒的 `Done` 事件。但**尚未核实这个资源在用户实际操作和各冲刺变体中如何映射到 Animator 状态及播放速度**；不能直接将 0.25 秒作为所有冲刺的实测长度或精确可跳时机。`CanMove` 事件本身也不能证明此时可以跳跃取消。

## 本机参考材料

这些文件位于工作区的 `ResearchOutput`，不属于本仓库，其他机器可能没有：

- `ResearchOutput/NineSols/StaticInspection/Player.cs`：输入注册、`CanJump`、`JumpCheck`、二段跳及缓存清理。
- `ResearchOutput/NineSols/StaticInspection/PlayerNormalState.cs`：普通状态下的检查顺序。
- `ResearchOutput/NineSols/StaticInspection/PlayerBaseState.cs`：动画事件和返回普通状态。
- `ResearchOutput/NineSols/InputBufferStudy/bin/Debug/net10.0/PlayerRollState.cs`：冲刺状态。
- `ResearchOutput/NineSols/InputBufferStudy/bin/Debug/net10.0/ConditionTimer.cs`：预输入条件计时。
- `ResearchOutput/NineSols/InputBufferStudy/bin/Debug/net10.0/PlayerInputCommandQueue.cs`：另一套输入队列。
- `ResearchOutput/NineSols/StaticInspection/resources.assets-1936.json`：`DashRollDodge` 动画事件导出。

反编译辅助程序在 `ResearchOutput/NineSols/InputBufferStudy/`，读取本机游戏 DLL 和工作区 ILSpy 依赖，输出位于其 `bin/Debug/net10.0/`。这些是版本相关的研究产物，不应作为可移植源码依赖。

## 后续验证

使用第 4 开发槽，在相同平地位置分别于仙步开始、中段、末段轻按跳跃；每次只按一次，记录输入、`Roll` → `Normal` 的状态变化和跳跃动画。再测试按住跳跃、不同方向、离地和空中冲刺。

DebugMod 的 `logs/action-trace.txt` 可记录输入状态、Animator 第 0 层和角色状态，但它每个 Unity `Update` 采样一次，可能漏掉极短变化；它不直接记录 `FalseTimer`、动画事件或精确的动作调用。因此，日志能辅助定位，不能单独证明缓冲阈值。若要确认边界，需要临时读取 `jumpWasPressedCondition.FalseTimer`、当前状态、`JumpCheck()` 是否调用及结果，并对照帧号与游戏计时。记录器和实验只在明确的测试范围内使用。
