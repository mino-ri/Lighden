using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using Lighden.Metadata;

namespace Lighden.Core;

/// <summary>
/// オシレーターのフィルター特性を求めます。
/// 各倍音に掛ける係数は <c>GetDryLevel(filteredLevel) + filteredLevel * CalculateBell(...)</c> です。
/// </summary>
public static class OscillatorFilter
{
    /// <summary>フィルターの効果が及ばない帯域に掛かる係数を求めます。</summary>
    [AudioTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float GetDryLevel(float filteredLevel) => MathF.Min(1f, 1f - filteredLevel);

    /// <summary>カットオフで 1、カットオフから離れるほど 0 に近づく、フィルターの効果の大きさを求めます。</summary>
    /// <param name="octaveFromCutoff">カットオフ周波数を基準とした、オクターブ単位の周波数。</param>
    /// <param name="lowCut">カットオフより低い側の減衰の速さ。0 で減衰しない。</param>
    /// <param name="highCut">カットオフより高い側の減衰の速さ。0 で減衰しない。</param>
    [AudioTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector256<float> CalculateBell(Vector256<float> octaveFromCutoff, float lowCut, float highCut)
    {
        // 低い側では octaveFromCutoff が負になるため、符号を反転した係数を掛けることで両側とも正の値を選ぶ
        var lowFactor = Vector256.Create(-4f * lowCut * lowCut);
        var highFactor = Vector256.Create(4f * highCut * highCut);
        var distance = Vector256.Max(octaveFromCutoff * lowFactor, octaveFromCutoff * highFactor);
        return Vector256.Exp(-distance * distance);
    }
}
