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
        if (!TryStep(((IAudioParameter)parameter).NormalizedValue, parameter.ParameterInfo.StepCount, distance, out var newValue)) return false;

        using (parameter.BeginEdit())
        {
            parameter.PlainValue = parameter.NormalizedToPlain(newValue);
        }

        return true;
    }

    /// <summary>回転量を蓄積し、1 ノッチ分以上たまっていればその分だけ動かした正規化された値を求めます。</summary>
    /// <param name="currentValue">現在の正規化された値。</param>
    /// <param name="stepCount">値の段階数。0 なら連続値。</param>
    /// <param name="distance">ホイールの回転量。正の値で値が増加する。</param>
    /// <param name="newValue">変更後の正規化された値。</param>
    /// <returns>値が変わる場合は <see langword="true"/>。</returns>
    public bool TryStep(double currentValue, int stepCount, float distance, out double newValue)
    {
        // 高精度タッチパッドなどでは 1 ノッチ未満の回転量が届くため、端数を次回に持ち越す
        _remainder += distance;
        var steps = (int)_remainder;
        newValue = currentValue;
        if (steps == 0) return false;
        _remainder -= steps;

        if (stepCount == 0)
        {
            stepCount = ContinuousStepCount;
        }

        newValue = Math.Clamp(Math.Round(currentValue * stepCount) + steps, 0.0, stepCount) / stepCount;
        return newValue != currentValue;
    }
}
