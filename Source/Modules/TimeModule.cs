using System.Collections;
using UnityEngine;

namespace DebugModPlus.Modules;

public class TimeModule {
    internal const float MinimumSpeed = 0.05f;
    internal const float MaximumSpeed = 4f;
    internal const float SpeedStep = 0.1f;
    private static float selectedSpeed = 1f;
    private static bool advancingFrame;

    internal static bool IsPaused => RCGTime.GlobalSimulationSpeed <= 0f;
    internal static float SelectedSpeed {
        get {
            if (!advancingFrame && !IsPaused) selectedSpeed = Mathf.Clamp(RCGTime.GlobalSimulationSpeed, MinimumSpeed, MaximumSpeed);
            return selectedSpeed;
        }
    }
    internal static void SetSpeed(float speed) {
        if (float.IsNaN(speed) || float.IsInfinity(speed)) return;
        selectedSpeed = Mathf.Clamp(speed, MinimumSpeed, MaximumSpeed);
        if (!IsPaused && !advancingFrame) RCGTime.GlobalSimulationSpeed = selectedSpeed;
    }
    [BindableMethod(Name = "Decrease Time Speed")]
    private static void DecreaseSpeed() => SetSpeed(Mathf.Round((SelectedSpeed - SpeedStep) * 100f) / 100f);
    [BindableMethod(Name = "Increase Time Speed")]
    private static void IncreaseSpeed() => SetSpeed(Mathf.Round((SelectedSpeed + SpeedStep) * 100f) / 100f);
    [BindableMethod(Name = "Reset Time Speed")]
    private static void ResetSpeed() => SetSpeed(1f);
    internal static void Decrease() => DecreaseSpeed();
    internal static void Increase() => IncreaseSpeed();
    internal static void Reset() => ResetSpeed();

    [BindableMethod(Name = "Play/Pause")]
    private static void PlayPause() {
        if (advancingFrame) return;
        if (IsPaused) RCGTime.GlobalSimulationSpeed = selectedSpeed;
        else {
            selectedSpeed = SelectedSpeed;
            RCGTime.GlobalSimulationSpeed = 0;
        }
    }
    [BindableMethod(Name = "Advance Frame")]
    private static void FrameAdvance() {
        if (advancingFrame) return;
        if (!IsPaused) selectedSpeed = SelectedSpeed;
        RCGTime.GlobalSimulationSpeed = 0;
        advancingFrame = true;
        DebugModPlus.Instance.StartCoroutine(AdvanceFrameCoro());
    }
    private static IEnumerator AdvanceFrameCoro() {
        RCGTime.GlobalSimulationSpeed = 1;
        yield return null;
        RCGTime.GlobalSimulationSpeed = 0;
        advancingFrame = false;
    }
}
