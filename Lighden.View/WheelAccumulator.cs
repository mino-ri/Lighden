using VpBridge;

namespace Lighden.View;

/// <summary>マウスホイールの回転量を蓄積し、パラメーターの値をステップ単位で変更します。</summary>
internal struct WheelAccumulator
{
    // 連続値パラメーターでは、ホイール 1 ノッチあたり全範囲の 1/64 だけ動かす
    private const int ContinuousStepCount = 64;
    private float _remainder;

    /// <summary>回転量を蓄積し、1 ノッチ分以上たまっていればその分だけパラメーターの値を変更します。</summary>
    /// <param name="distance">ホイールの回転量。正の値で値が増加する。</param>
    /// <returns>パラメーターの値を変更した場合は <see langword="true"/>。</returns>
    public bool Apply(AudioParameter parameter, float distance)
    {
        // 高精度タッチパッドなどでは 1 ノッチ未満の回転量が届くため、端数を次回に持ち越す
        _remainder += distance;
        var steps = (int)_remainder;
        if (steps == 0) return false;
        _remainder -= steps;

        var stepCount = parameter.ParameterInfo.StepCount == 0 ? ContinuousStepCount : parameter.ParameterInfo.StepCount;
        var currentValue = ((IAudioParameter)parameter).NormalizedValue;
        var newValue = Math.Clamp(Math.Round(currentValue * stepCount) + steps, 0.0, stepCount) / stepCount;
        if (newValue == currentValue) return false;

        using (parameter.BeginEdit())
        {
            parameter.PlainValue = parameter.NormalizedToPlain(newValue);
        }

        return true;
    }
}
