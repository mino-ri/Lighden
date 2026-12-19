namespace Lighden.View;

internal enum PartialTemplateKind
{
    NoSelection = -1,
    Harmonics = 0,
    Octaves = 1,
    Primes = 2,
    Pulse = 3,
    Fm = 4,
    Random = 5,
}

/// <summary>
/// テンプレートから各倍音の音量を計算します。
/// 計算結果は、最も大きい倍音が 1 になるようにそろえます。
/// </summary>
internal static class PartialTemplateCalculator
{
    /// <summary>これより小さい FM の倍音の振幅は、サイドバンドどうしの打ち消し合いで残る丸め誤差とみなして 0 にする。</summary>
    private const double FmNoiseAmplitude = 1e-12;
    /// <summary>Bessel 関数の後退漸化式で、値の絶対値がこれを超えたら全体を縮めてオーバーフローを防ぐ。</summary>
    private const double BesselRescaleThreshold = 17179869184.0;
    private const double BesselRescaleFactor = 1.0 / BesselRescaleThreshold;
    /// <summary>この個数以下の Bessel 関数の値は、スタック上に確保する。</summary>
    private const int BesselStackAllocationLimit = 1024;

    /// <param name="ratio1">基音の倍音番号。テンプレートの n 番目の倍音を n × ratio1 番目の倍音に移す。</param>
    /// <param name="ratio2">テンプレートごとの形を決める値。FM ではモジュレーターの周波数比で、ratio1 の影響を受けない。</param>
    /// <param name="levels">各倍音の音量の書き込み先。i 番目の要素が i + 1 番目の倍音に対応する。</param>
    public static void Calculate(PartialTemplateKind kind, int ratio1, int ratio2, double balance, double color, Span<double> levels)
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

    /// <summary>
    /// sin(cθ + I sin mθ) = Σ J_k(I) sin((c + km)θ) により、各サイドバンドの振幅を Bessel 関数から求めます。
    /// </summary>
    private static void CalculateFm(int carrierRatio, int modulatorRatio, double balance, double color, Span<double> levels)
    {
        var modulationIndex = 2.0 * Math.PI * balance;
        var maxSidebandIndex = (levels.Length + carrierRatio) / modulatorRatio;
        var besselCount = maxSidebandIndex + 1;
        Span<double> bessel = besselCount <= BesselStackAllocationLimit ? stackalloc double[besselCount] : new double[besselCount];
        BesselJ(modulationIndex, bessel);

        for (var k = -maxSidebandIndex; k <= maxSidebandIndex; k++)
        {
            var frequency = carrierRatio + k * modulatorRatio;
            if (frequency == 0 || Math.Abs(frequency) > levels.Length) continue;

            // J_-k(x) = (-1)^k J_k(x)
            var amplitude = k < 0 && -k % 2 == 1 ? -bessel[-k] : bessel[Math.Abs(k)];
            // sin(-fθ) = -sin(fθ) のため、負の周波数の成分は符号を反転して正の周波数側へ折り返す
            levels[Math.Abs(frequency) - 1] += frequency > 0 ? amplitude : -amplitude;
        }

        for (var i = 0; i < levels.Length; i++)
        {
            var amplitude = Math.Abs(levels[i]);
            levels[i] = amplitude < FmNoiseAmplitude ? 0.0 : amplitude * Math.Pow(i + 1, color);
        }
    }

    /// <summary>
    /// 第一種 Bessel 関数 J_0(x) ～ J_{values.Length - 1}(x) を、Miller の後退漸化式 J_(k-1) = (2k / x) J_k - J_(k+1) でまとめて求めます。
    /// </summary>
    internal static void BesselJ(double x, Span<double> values)
    {
        values.Clear();
        if (x == 0.0)
        {
            values[0] = 1.0;
            return;
        }

        var absoluteX = Math.Abs(x);
        var maxOrder = values.Length - 1;
        // 開始次数を必要な次数と x より十分高くするほど、仮の初期値による誤差が小さくなる。目安は Numerical Recipes の bessj に倣う
        var scale = Math.Max(maxOrder, (int)Math.Ceiling(absoluteX));
        var startOrder = 2 * ((scale + 16 + (int)Math.Sqrt(160.0 * scale)) / 2);

        var next = 0.0;
        var current = 1.0;
        // J_0 + 2 Σ J_2k = 1 による正規化のための和。開始次数は偶数なので、開始値も含める
        var evenSum = 2.0 * current;
        for (var k = startOrder; k > 0; k--)
        {
            (current, next) = (2.0 * k / absoluteX * current - next, current);
            var order = k - 1;
            if (order <= maxOrder)
            {
                values[order] = current;
            }

            if (order % 2 == 0)
            {
                evenSum += order == 0 ? current : 2.0 * current;
            }

            if (Math.Abs(current) > BesselRescaleThreshold)
            {
                current *= BesselRescaleFactor;
                next *= BesselRescaleFactor;
                evenSum *= BesselRescaleFactor;
                for (var i = order; i <= maxOrder; i++)
                {
                    values[i] *= BesselRescaleFactor;
                }
            }
        }

        var normalization = 1.0 / evenSum;
        for (var i = 0; i <= maxOrder; i++)
        {
            // J_n(-x) = (-1)^n J_n(x)
            values[i] *= x < 0.0 && i % 2 == 1 ? -normalization : normalization;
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
}
