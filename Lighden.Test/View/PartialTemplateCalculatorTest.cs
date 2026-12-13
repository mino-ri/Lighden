using Lighden.View;

namespace Lighden.Test.View;

public static class PartialTemplateCalculatorTest
{
    private const int PartialCount = 256;
    private const double Tolerance = 1e-9;
    private const double FmTolerance = 1e-6;

    private static double[] Calculate(PartialTemplateKind kind, int ratio, double balance, double color)
    {
        var levels = new double[PartialCount];
        new PartialTemplateCalculator().Calculate(kind, ratio, balance, color, levels);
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
    public static void Calculate_HarmonicsでRatioが2でBalanceがマイナス1なら矩形波になる()
    {
        var levels = Calculate(PartialTemplateKind.Harmonics, 2, -1.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            Assert.Equal(n % 2 == 1 ? 1.0 / n : 0.0, levels[i], Tolerance);
        }
    }

    [Fact]
    public static void Calculate_HarmonicsでBalanceがプラス1ならRatioの倍数だけが鳴り最大値が1になる()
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
    public static void Calculate_PrimesでBalanceがプラス1ならRatioと素数の積だけが鳴る()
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
    public static void Calculate_PrimesでBalanceがマイナス1ならRatio番目の倍音は残る()
    {
        var levels = Calculate(PartialTemplateKind.Primes, 2, -1.0, 0.0);

        Assert.Equal(1.0, levels[0], Tolerance);
        Assert.Equal(0.5, levels[1], Tolerance);
        Assert.Equal(0.0, levels[3], Tolerance);
        Assert.Equal(0.0, levels[5], Tolerance);
        Assert.Equal(1.0 / 8.0, levels[7], Tolerance);
    }

    [Fact]
    public static void Calculate_DuoSawでBalanceが0なら重なる倍音の振幅を足す()
    {
        var levels = Calculate(PartialTemplateKind.DuoSaw, 2, 0.0, 0.0);

        // 1 倍音は 1 つ目の波のみ (1)、2 倍音は 1/2 + 1 = 1.5 で最大になる
        Assert.Equal(1.0 / 1.5, levels[0], Tolerance);
        Assert.Equal(1.0, levels[1], Tolerance);
        Assert.Equal(1.0 / 3.0 / 1.5, levels[2], Tolerance);
        Assert.Equal((1.0 / 4.0 + 1.0 / 2.0) / 1.5, levels[3], Tolerance);
    }

    [Fact]
    public static void Calculate_DuoSawでBalanceがプラス1ならRatio倍ののこぎり波だけになる()
    {
        var levels = Calculate(PartialTemplateKind.DuoSaw, 3, 1.0, 0.0);

        for (var i = 0; i < PartialCount; i++)
        {
            var n = i + 1;
            Assert.Equal(n % 3 == 0 ? 3.0 / n : 0.0, levels[i], Tolerance);
        }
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
