namespace Lighden.View;

internal enum PartialTemplateKind
{
    Harmonics,
    Octaves,
    Primes,
    Pulse,
    Fm,
    Random,
}

/// <summary>
/// テンプレートから各倍音の音量を計算します。
/// 計算結果は、最も大きい倍音が 1 になるようにそろえます。
/// </summary>
internal sealed class PartialTemplateCalculator
{
    /// <summary>FM の波形を合成する 1 周期あたりの点数。256 倍音を十分に上回るナイキスト周波数を確保する。</summary>
    private const int FmSampleCount = 4096;
    /// <summary>これより小さい FM の倍音の振幅は、FFT の丸め誤差とみなして 0 にする。</summary>
    private const double FmNoiseAmplitude = 1e-12;

    private readonly double[] _real = new double[FmSampleCount];
    private readonly double[] _imaginary = new double[FmSampleCount];

    /// <param name="ratio1">基音の倍音番号。テンプレートの n 番目の倍音を n × ratio1 番目の倍音に移す。</param>
    /// <param name="ratio2">テンプレートごとの形を決める値。FM ではモジュレーターの周波数比で、ratio1 の影響を受けない。</param>
    /// <param name="levels">各倍音の音量の書き込み先。i 番目の要素が i + 1 番目の倍音に対応する。</param>
    public void Calculate(PartialTemplateKind kind, int ratio1, int ratio2, double balance, double color, Span<double> levels)
    {
        levels.Clear();
        if (kind == PartialTemplateKind.Fm)
        {
            // モジュレーターの周波数比を ratio1 で上げないため、倍音を移さずにキャリアの周波数を ratio1 にして直接計算する
            CalculateFm(ratio1, ratio2, balance, color, levels);
        }
        else
        {
            CalculateTemplate(kind, ratio2, balance, color, levels[..(levels.Length / ratio1)]);
            SpreadToMultiples(ratio1, levels);
        }

        Normalize(levels);
    }

    private static void CalculateTemplate(PartialTemplateKind kind, int ratio, double balance, double color, Span<double> levels)
    {
        switch (kind)
        {
            case PartialTemplateKind.Harmonics:
                CalculateGrouped(ratio, balance, color, levels, static (n, ratio) => n % ratio == 0);
                break;
            case PartialTemplateKind.Primes:
                CalculateGrouped(ratio, balance, color, levels, static (n, ratio) => n % ratio == 0 && IsPrime(n / ratio));
                break;
            case PartialTemplateKind.Pulse:
                CalculatePulse(ratio, balance, color, levels);
                break;
            case PartialTemplateKind.Octaves:
                CalculateOctaves(ratio, balance, color, levels);
                break;
            case PartialTemplateKind.Random:
                CalculateRandom(ratio, balance, color, levels);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    /// <summary>先頭に置かれたテンプレートの n 番目の倍音を、n × ratio1 番目の倍音に移します。</summary>
    private static void SpreadToMultiples(int ratio1, Span<double> levels)
    {
        if (ratio1 == 1) return;

        // 移動先は常に未処理の移動元より後ろにあるため、後ろから処理すればその場で移せる
        for (var n = levels.Length / ratio1; n >= 1; n--)
        {
            levels[n * ratio1 - 1] = levels[n - 1];
            levels[n - 1] = 0.0;
        }
    }

    /// <summary>
    /// Balance から 2 つのグループの重みを求めます。
    /// -1 で 1 つ目のグループのみ、+1 で 2 つ目のグループのみ、0 で両方が同じ重みになります。
    /// </summary>
    internal static (double First, double Second) GetBalanceWeights(double balance)
    {
        return balance < 0.0 ? (1.0, Attenuate(-balance)) : (Attenuate(balance), 1.0);
    }

    // 減衰量をスペクトル表示の縦軸上で線形に変化させるため、表示と同じ変換を使う
    private static double Attenuate(double amount) => SpectrumControl.GraphToValue(1.0 - amount);

    private static void CalculateGrouped(int ratio, double balance, double color, Span<double> levels, Func<int, int, bool> isInSecondGroup)
    {
        var (otherWeight, selectedWeight) = GetBalanceWeights(balance);
        for (var i = 0; i < levels.Length; i++)
        {
            var n = i + 1;
            levels[i] = (isInSecondGroup(n, ratio) ? selectedWeight : otherWeight) * Math.Pow(n, -1.0 + color);
        }
    }

    private void CalculateFm(int carrierRatio, int modulatorRatio, double balance, double color, Span<double> levels)
    {
        var modulationIndex = 2.0 * Math.PI * balance;
        for (var j = 0; j < FmSampleCount; j++)
        {
            var theta = 2.0 * Math.PI * j / FmSampleCount;
            _real[j] = Math.Sin(carrierRatio * theta + modulationIndex * Math.Sin(modulatorRatio * theta));
            _imaginary[j] = 0.0;
        }

        Fft(_real, _imaginary);

        for (var i = 0; i < levels.Length; i++)
        {
            var n = i + 1;
            var amplitude = 2.0 * Math.Sqrt(_real[n] * _real[n] + _imaginary[n] * _imaginary[n]) / FmSampleCount;
            levels[i] = amplitude < FmNoiseAmplitude ? 0.0 : amplitude * Math.Pow(n, color);
        }
    }

    private static void CalculatePulse(int ratio, double balance, double color, Span<double> levels)
    {
        var duty = (1.0 + balance) / (2.0 * ratio);
        for (var i = 0; i < levels.Length; i++)
        {
            var n = i + 1;
            var x = n * duty;
            // sin(π·x) をそのまま計算すると x が整数のときに 1e-16 程度残り、正規化で平らなスペクトルになってしまうため、最も近い整数を引いて厳密に 0 にする
            levels[i] = Math.Abs(Math.Sin(Math.PI * (x - Math.Round(x)))) * Math.Pow(n, -1.0 + color);
        }
    }

    private static void CalculateOctaves(int ratio, double balance, double color, Span<double> levels)
    {
        var (otherWeight, powerWeight) = GetBalanceWeights(balance);
        for (var i = 0; i < levels.Length; i++)
        {
            levels[i] = otherWeight * Math.Pow(i + 1, -1.0 + color);
        }

        // Ratio が 1 なら累乗列は基音だけであり、Ratio を掛け続けるループが終わらなくなるため、1 回で抜けるようにする
        var step = ratio == 1 ? levels.Length + 1 : ratio;
        for (var power = 1; power <= levels.Length; power *= step)
        {
            levels[power - 1] = powerWeight * Math.Pow(power, -1.0 + color);
        }
    }

    private static void CalculateRandom(int ratio, double balance, double color, Span<double> levels)
    {
        var randomness = (1.0 + balance) / 2.0;
        for (var i = 0; i < levels.Length; i++)
        {
            var n = i + 1;
            levels[i] = (1.0 - randomness + randomness * GetRandomUnit(ratio, n)) * Math.Pow(n, -1.0 + color);
        }
    }

    /// <summary>(ratio, n) から 0 以上 1 未満の決まった値を求めます。</summary>
    /// <remarks>System.Random はバージョン間で同じ列を保証しないため、SplitMix64 で計算します。</remarks>
    internal static double GetRandomUnit(int ratio, int n)
    {
        var state = ((ulong)(uint)ratio << 32) | (uint)n;
        state += 0x9E3779B97F4A7C15UL;
        state = (state ^ (state >> 30)) * 0xBF58476D1CE4E5B9UL;
        state = (state ^ (state >> 27)) * 0x94D049BB133111EBUL;
        state ^= state >> 31;
        return (state >> 11) * (1.0 / (1UL << 53));
    }

    private static void Normalize(Span<double> levels)
    {
        var max = 0.0;
        foreach (var level in levels)
        {
            max = Math.Max(max, level);
        }

        if (max <= 0.0) return;

        for (var i = 0; i < levels.Length; i++)
        {
            levels[i] /= max;
        }
    }

    internal static bool IsPrime(int value)
    {
        if (value < 2) return false;

        for (var divisor = 2; divisor * divisor <= value; divisor++)
        {
            if (value % divisor == 0) return false;
        }

        return true;
    }

    /// <summary>長さが 2 のべき乗の複素数列に、その場で離散フーリエ変換を施します。</summary>
    internal static void Fft(Span<double> real, Span<double> imaginary)
    {
        var length = real.Length;

        for (int i = 1, j = 0; i < length; i++)
        {
            var bit = length >> 1;
            for (; (j & bit) != 0; bit >>= 1)
            {
                j ^= bit;
            }

            j ^= bit;
            if (i < j)
            {
                (real[i], real[j]) = (real[j], real[i]);
                (imaginary[i], imaginary[j]) = (imaginary[j], imaginary[i]);
            }
        }

        for (var size = 2; size <= length; size <<= 1)
        {
            var angle = -2.0 * Math.PI / size;
            var half = size / 2;
            for (var start = 0; start < length; start += size)
            {
                for (var k = 0; k < half; k++)
                {
                    var (sin, cos) = Math.SinCos(angle * k);
                    var even = start + k;
                    var odd = even + half;
                    var oddReal = real[odd] * cos - imaginary[odd] * sin;
                    var oddImaginary = real[odd] * sin + imaginary[odd] * cos;
                    real[odd] = real[even] - oddReal;
                    imaginary[odd] = imaginary[even] - oddImaginary;
                    real[even] += oddReal;
                    imaginary[even] += oddImaginary;
                }
            }
        }
    }
}
