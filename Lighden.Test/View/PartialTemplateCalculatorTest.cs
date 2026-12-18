using Lighden.View;

namespace Lighden.Test.View;

public static class PartialTemplateCalculatorTest
{
    private const int PartialCount = 256;
    private const double Tolerance = 1e-9;
    private const double FmTolerance = 1e-6;

    private static double[] Calculate(PartialTemplateKind kind, int ratio2, double balance, double color) => Calculate(kind, 1, ratio2, balance, color);

    private static double[] Calculate(PartialTemplateKind kind, int ratio1, int ratio2, double balance, double color)
    {
        var levels = new double[PartialCount];
        PartialTemplateCalculator.Calculate(kind, ratio1, ratio2, balance, color, levels);
        return levels;
    }

    [Fact]
    public static void Calculate_HarmonicsでBalanceとColorが0ならのこぎり波になる()
    {
        var levels = Calculate(PartialTemplateKind.Harmonics, 3, 0.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            Assert.Equal(1.0 / (i + 1), levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_HarmonicsでRatio2が2でBalanceがマイナス1なら矩形波になる()
    {
        var levels = Calculate(PartialTemplateKind.Harmonics, 2, -1.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            Assert.Equal(n % 2 == 1 ? 1.0 / n : 0.0, levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_HarmonicsでBalanceがプラス1ならRatio2の倍数だけが鳴り最大値が1になる()
    {
        var levels = Calculate(PartialTemplateKind.Harmonics, 3, 1.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            Assert.Equal(n % 3 == 0 ? 3.0 / n : 0.0, levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_HarmonicsのColorは全倍音にnのマイナス1プラスColor乗を掛ける()
    {
        var levels = Calculate(PartialTemplateKind.Harmonics, 1, 0.0, 0.5);

        for (var i = 0; i < PartialCount; i++)
        {
            Assert.Equal(Math.Pow(i + 1, -0.5), levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_PrimesでBalanceがプラス1ならRatio2と素数の積だけが鳴る()
    {
        var levels = Calculate(PartialTemplateKind.Primes, 2, 1.0, 0.0);

        Assert.Equal(0.0, levels[0], Tolerance);
        Assert.Equal(0.0, levels[1], Tolerance);
        Assert.Equal(1.0, levels[3], Tolerance);
        Assert.Equal(4.0 / 6.0, levels[5], Tolerance);
        Assert.Equal(0.0, levels[7], Tolerance);
        Assert.Equal(4.0 / 10.0, levels[9], Tolerance);
    }

    [Fact]
    public static void Calculate_PrimesでBalanceがマイナス1ならRatio2番目の倍音は残る()
    {
        var levels = Calculate(PartialTemplateKind.Primes, 2, -1.0, 0.0);

        Assert.Equal(1.0, levels[0], Tolerance);
        Assert.Equal(0.5, levels[1], Tolerance);
        Assert.Equal(0.0, levels[3], Tolerance);
        Assert.Equal(0.0, levels[5], Tolerance);
        Assert.Equal(1.0 / 8.0, levels[7], Tolerance);
    }

    [Fact]
    public static void Calculate_FmでBalanceが0なら基音だけが鳴る()
    {
        var levels = Calculate(PartialTemplateKind.Fm, 3, 0.0, 0.0);

        Assert.Equal(1.0, levels[0], FmTolerance);
        for (var i = 1; i < PartialCount; i++)
        {
            Assert.Equal(0.0, levels[i], FmTolerance);
        }
    }

    [Fact]
    public static void Calculate_Fmの倍音の振幅はベッセル関数に従う()
    {
        // sin(θ + I sin 2θ) = Σ J_k(I) sin((1 + 2k)θ) であり、k < 0 の成分は J_-k = (-1)^k J_k と sin(-x) = -sin x により正の周波数側へ折り返される
        var levels = Calculate(PartialTemplateKind.Fm, 2, 0.1, 0.0);
        var index = 2.0 * Math.PI * 0.1;

        var j0 = Bessel(0, index);
        var j1 = Bessel(1, index);
        var j2 = Bessel(2, index);
        var j3 = Bessel(3, index);
        var fundamental = j0 + j1;
        Assert.Equal(1.0, levels[0], FmTolerance);
        Assert.Equal(Math.Abs(j1 - j2) / fundamental, levels[2], FmTolerance);
        Assert.Equal(Math.Abs(j2 + j3) / fundamental, levels[4], FmTolerance);
        Assert.Equal(0.0, levels[1], FmTolerance);
    }

    [Fact]
    public static void Calculate_Fmは全倍音にnのColor乗を掛ける()
    {
        var plain = Calculate(PartialTemplateKind.Fm, 2, 0.1, 0.0);
        var colored = Calculate(PartialTemplateKind.Fm, 2, 0.1, 1.0);

        Assert.Equal(1.0, colored[0], FmTolerance);
        Assert.Equal(plain[2] * 3.0, colored[2], FmTolerance);
        Assert.Equal(plain[4] * 5.0, colored[4], FmTolerance);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(16)]
    public static void Calculate_PulseでBalanceがプラス1ならRatio2の倍数の倍音が厳密に0になる(int ratio)
    {
        var levels = Calculate(PartialTemplateKind.Pulse, ratio, 1.0, 0.0);

        for (var i = ratio - 1; i < PartialCount; i += ratio)
        {
            Assert.Equal(0.0, levels[i]);
        }
    }

    [Theory]
    [InlineData(2, 1.0)]
    [InlineData(1, 0.0)]
    public static void Calculate_Pulseでデューティー比が2分の1なら矩形波になる(int ratio, double balance)
    {
        var levels = Calculate(PartialTemplateKind.Pulse, ratio, balance, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            Assert.Equal(n % 2 == 1 ? 1.0 / n : 0.0, levels[i], Tolerance);
        }
    }

    [Theory]
    [InlineData(3, -1.0)]
    [InlineData(1, 1.0)]
    public static void Calculate_Pulseでデューティー比が0か1なら全倍音が0になる(int ratio, double balance)
    {
        var levels = Calculate(PartialTemplateKind.Pulse, ratio, balance, 0.0);

        Assert.All(levels, level => Assert.Equal(0.0, level));
    }

    [Fact]
    public static void Calculate_OctavesでBalanceがプラス1ならRatio2の累乗の倍音だけが鳴る()
    {
        var levels = Calculate(PartialTemplateKind.Octaves, 3, 1.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            var isPower = n is 1 or 3 or 9 or 27 or 81 or 243;
            Assert.Equal(isPower ? 1.0 / n : 0.0, levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_OctavesでBalanceがマイナス1ならRatio2の累乗以外の倍音だけが鳴る()
    {
        var levels = Calculate(PartialTemplateKind.Octaves, 2, -1.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            var isPower = (n & (n - 1)) == 0;
            Assert.Equal(isPower ? 0.0 : 3.0 / n, levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_OctavesでBalanceが0ならのこぎり波になる()
    {
        var levels = Calculate(PartialTemplateKind.Octaves, 2, 0.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            Assert.Equal(1.0 / (i + 1), levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_OctavesでRatio2が1なら累乗列は基音だけになる()
    {
        var levels = Calculate(PartialTemplateKind.Octaves, 1, 1.0, 0.0);

        Assert.Equal(1.0, levels[0]);
        for (var i = 1; i < PartialCount; i++)
        {
            Assert.Equal(0.0, levels[i]);
        }
    }

    [Fact]
    public static void Calculate_RandomでBalanceがマイナス1ならのこぎり波になる()
    {
        var levels = Calculate(PartialTemplateKind.Random, 5, -1.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            Assert.Equal(1.0 / (i + 1), levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_Randomは同じRatio2なら同じ値になりRatio2が違えば違う値になる()
    {
        var first = Calculate(PartialTemplateKind.Random, 4, 1.0, 0.0);
        var second = Calculate(PartialTemplateKind.Random, 4, 1.0, 0.0);
        var other = Calculate(PartialTemplateKind.Random, 5, 1.0, 0.0);

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
    }

    [Theory]
    [InlineData((int)PartialTemplateKind.Harmonics, 2, 3, -0.5, 0.2)]
    [InlineData((int)PartialTemplateKind.Octaves, 3, 2, 0.5, -0.3)]
    [InlineData((int)PartialTemplateKind.Primes, 2, 1, 0.7, 0.0)]
    [InlineData((int)PartialTemplateKind.Pulse, 5, 4, 0.3, 0.1)]
    [InlineData((int)PartialTemplateKind.Random, 16, 7, 0.8, 0.5)]
    public static void Calculate_Fm以外ではテンプレートのn番目の倍音がnとRatio1の積の倍音に移る(int kind, int ratio1, int ratio2, double balance, double color)
    {
        var template = new double[PartialCount / ratio1];
        PartialTemplateCalculator.Calculate((PartialTemplateKind)kind, 1, ratio2, balance, color, template);

        var levels = Calculate((PartialTemplateKind)kind, ratio1, ratio2, balance, color);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            Assert.Equal(n % ratio1 == 0 ? template[n / ratio1 - 1] : 0.0, levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_FmではRatio1がキャリアの周波数比になりモジュレーターの周波数比はRatio2のまま変わらない()
    {
        // sin(2θ + I sin 3θ) = Σ J_k(I) sin((2 + 3k)θ) であり、k = -1, -2 の成分は 1, 4 倍音へ折り返される
        var levels = Calculate(PartialTemplateKind.Fm, 2, 3, 0.1, 0.0);
        var index = 2.0 * Math.PI * 0.1;

        var j0 = Bessel(0, index);
        var j1 = Bessel(1, index);
        var j2 = Bessel(2, index);
        Assert.Equal(j1 / j0, levels[0], FmTolerance);
        Assert.Equal(1.0, levels[1], FmTolerance);
        Assert.Equal(0.0, levels[2], FmTolerance);
        Assert.Equal(j2 / j0, levels[3], FmTolerance);
        Assert.Equal(j1 / j0, levels[4], FmTolerance);
        Assert.Equal(0.0, levels[5], FmTolerance);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-3)]
    [InlineData(0.3)]
    [InlineData(2.0 * Math.PI)]
    [InlineData(-2.0 * Math.PI)]
    public static void BesselJ_各次数の値が級数展開と一致する(double x)
    {
        var values = new double[273];
        PartialTemplateCalculator.BesselJ(x, values);

        for (var order = 0; order < values.Length; order++)
        {
            var expected = order <= 30 ? Bessel(order, x) : 0.0;
            Assert.Equal(expected, values[order], 1e-12);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(16)]
    public static void GetRandomUnit_0以上1未満の値を返す(int ratio)
    {
        for (var n = 1; n <= PartialCount; n++)
        {
            Assert.InRange(PartialTemplateCalculator.GetRandomUnit(ratio, n), 0.0, Math.BitDecrement(1.0));
        }
    }

    [Theory]
    [InlineData((int)PartialTemplateKind.Pulse, 3, -1.0)]
    [InlineData((int)PartialTemplateKind.Pulse, 1, 1.0)]
    [InlineData((int)PartialTemplateKind.Harmonics, 1, -1.0)]
    public static void Calculate_全ての倍音が0でもNaNにならない(int kind, int ratio, double balance)
    {
        var levels = Calculate((PartialTemplateKind)kind, ratio, balance, 0.0);

        Assert.All(levels, level => Assert.False(double.IsNaN(level)));
    }

    [Fact]
    public static void Calculate_全ての倍音が0なら0のままにする()
    {
        var levels = Calculate(PartialTemplateKind.Harmonics, 1, -1.0, 0.0);

        Assert.All(levels, level => Assert.Equal(0.0, level));
    }

    [Fact]
    public static void GetBalanceWeights_Balanceが0なら両方が1になる()
    {
        Assert.Equal((1.0, 1.0), PartialTemplateCalculator.GetBalanceWeights(0.0));
    }

    private static double Bessel(int order, double x)
    {
        var sum = 0.0;
        for (var m = 0; m < 30; m++)
        {
            sum += Math.Pow(-1, m) / (Factorial(m) * Factorial(m + order)) * Math.Pow(x / 2.0, 2 * m + order);
        }

        return sum;
    }

    private static double Factorial(int value)
    {
        var result = 1.0;
        for (var i = 2; i <= value; i++)
        {
            result *= i;
        }

        return result;
    }
}
