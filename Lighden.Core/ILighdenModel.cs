using VpBridge.Metadata;

namespace Lighden.Core;

public interface ILighdenModel
{
    [VstUnit(2, 0)]
    IPrimaryUnit Primary { get; }

    [VstUnit(3, 20)]
    IEnvelopeUnit Envelope { get; }

    [VstUnit(4, 100)]
    IOscillatorUnit OscillatorA { get; }

    [VstUnit(5, 150)]
    IOscillatorUnit OscillatorB { get; }

    [VstUnit(6, 200)]
    IOscillatorSpectrumUnit OscillatorSpectrumA { get; }

    [VstUnit(7, 500)]
    IOscillatorSpectrumUnit OscillatorSpectrumB { get; }

    [VstUnit(8, 1000)]
    ITuningUnit Tuning { get; }
}

public interface IPrimaryUnit
{
    [VstParameter(2, 0, -1, 100, StepCount = 101, DigitCount = 0)]
    int Glide { get; set; }

    [VstParameter(3, 0, 0, 1)]
    double VibratoWidth { get; set; }

    [VstParameter(4, 5.0, 0.0, 32.0, Units = "Hz")]
    double VibratoRate { get; set; }

    [VstParameter(5, 0, 0, 128, StepCount = 128, DigitCount = 0)]
    int Stereo { get; set; }

    [VstParameter(6, 0, -8, 8, StepCount = 16, DigitCount = 0)]
    int Octave { get; set; }

    [VstParameter(7, 0.0, -1.0, 1.0)]
    float Pan { get; set; }

    [VstParameter(8, 1.0, 0.0, 1.0)]
    float Expression { get; set; }

    [VstParameter(9, 0.2, 0.0, 1.0)]
    float Volume { get; set; }

    [VstParameter(10, 0.0, -1.0, 1.0)]
    float PitchBend { get; set; }
}

public interface IEnvelopeUnit
{
    [VstStringListParameter(0)]
    EnvelopLoopType EnvelopLoopType { get; set; }

    [VstParameter(1, 40, 0, 80, StepCount = 80, DigitCount = 0)]
    int AttackTime { get; set; }

    [VstParameter(2, 40, 0, 80, StepCount = 80, DigitCount = 0)]
    int DecayTime { get; set; }

    [VstParameter(3, 40, 0, 80, StepCount = 80, DigitCount = 0)]
    int LoopTime { get; set; }

    [VstParameter(4, 40, 0, 80, StepCount = 80, DigitCount = 0)]
    int ReleaseTime { get; set; }

    // ======== レベル ========
    [VstParameter(11, 1.0, 0.0, 1.0)]
    double AttackLevel { get; set; }

    [VstParameter(12, 0.5, 0.0, 1.0)]
    double SustainLevel { get; set; }

    [VstParameter(13, 0.5, 0.0, 1.0)]
    double LoopLevel { get; set; }

    // ======== A/B バランス ========
    [VstParameter(20, 1.0, 0.0, 1.0)]
    double InitialBalance { get; set; }

    [VstParameter(21, 1.0, 0.0, 1.0)]
    double AttackBalance { get; set; }

    [VstParameter(22, 1.0, 0.0, 1.0)]
    double SustainBalance { get; set; }

    [VstParameter(23, 1.0, 0.0, 1.0)]
    double LoopBalance { get; set; }

    [VstParameter(24, 1.0, 0.0, 1.0)]
    double ReleaseBalance { get; set; }

    [VstBoolParameter(25, false)]
    bool AttackBalanceEnable { get; set; }

    [VstBoolParameter(26, false)]
    bool SustainBalanceEnable { get; set; }

    [VstBoolParameter(27, false)]
    bool LoopBalanceEnable { get; set; }

    [VstBoolParameter(28, false)]
    bool ReleaseBalanceEnable { get; set; }

    // ======== ピッチ ========
    [VstParameter(30, 0.0, -64.0, 64.0)]
    double InitialPitch { get; set; }

    [VstParameter(31, 0.0, -64.0, 64.0)]
    double AttackPitch { get; set; }

    [VstParameter(32, 0.0, -64.0, 64.0)]
    double SustainPitch { get; set; }

    [VstParameter(33, 0.0, -64.0, 64.0)]
    double LoopPitch { get; set; }

    [VstParameter(34, 0.0, -64.0, 64.0)]
    double ReleasePitch { get; set; }

    [VstBoolParameter(35, false)]
    bool AttackPitchEnable { get; set; }

    [VstBoolParameter(36, false)]
    bool SustainPitchEnable { get; set; }

    [VstBoolParameter(37, false)]
    bool LoopPitchEnable { get; set; }

    [VstBoolParameter(38, false)]
    bool ReleasePitchEnable { get; set; }
}

public enum EnvelopLoopType
{
    Straight = 0,
    Loop = 1,
    Turn = 2,
    Sin = 3,
}

public interface IOscillatorUnit
{
    [VstParameter(1, 48, 0, 96)]
    float FilterCutoff { get; set; }

    [VstParameter(2, 1.0, 0.0, 1.0)]
    float FilterLevel { get; set; }

    [VstParameter(3, 0.0, 0.0, 1.0)]
    float LowCut { get; set; }

    [VstParameter(4, 0.0, 0.0, 1.0)]
    float HighCut { get; set; }
}

public interface IOscillatorSpectrumUnit
{
    [VstParameter(1, 1.0 / 1.0, 0.0, 1.0)] float Level001 { get; set; }
    [VstParameter(2, 1.0 / 2.0, 0.0, 1.0)] float Level002 { get; set; }
    [VstParameter(3, 1.0 / 3.0, 0.0, 1.0)] float Level003 { get; set; }
    [VstParameter(4, 1.0 / 4.0, 0.0, 1.0)] float Level004 { get; set; }
    [VstParameter(5, 1.0 / 5.0, 0.0, 1.0)] float Level005 { get; set; }
    [VstParameter(6, 1.0 / 6.0, 0.0, 1.0)] float Level006 { get; set; }
    [VstParameter(7, 1.0 / 7.0, 0.0, 1.0)] float Level007 { get; set; }
    [VstParameter(8, 1.0 / 8.0, 0.0, 1.0)] float Level008 { get; set; }
    [VstParameter(9, 1.0 / 9.0, 0.0, 1.0)] float Level009 { get; set; }
    [VstParameter(10, 1.0 / 10.0, 0.0, 1.0)] float Level010 { get; set; }
    [VstParameter(11, 1.0 / 11.0, 0.0, 1.0)] float Level011 { get; set; }
    [VstParameter(12, 1.0 / 12.0, 0.0, 1.0)] float Level012 { get; set; }
    [VstParameter(13, 1.0 / 13.0, 0.0, 1.0)] float Level013 { get; set; }
    [VstParameter(14, 1.0 / 14.0, 0.0, 1.0)] float Level014 { get; set; }
    [VstParameter(15, 1.0 / 15.0, 0.0, 1.0)] float Level015 { get; set; }
    [VstParameter(16, 1.0 / 16.0, 0.0, 1.0)] float Level016 { get; set; }
    [VstParameter(17, 1.0 / 17.0, 0.0, 1.0)] float Level017 { get; set; }
    [VstParameter(18, 1.0 / 18.0, 0.0, 1.0)] float Level018 { get; set; }
    [VstParameter(19, 1.0 / 19.0, 0.0, 1.0)] float Level019 { get; set; }
    [VstParameter(20, 1.0 / 20.0, 0.0, 1.0)] float Level020 { get; set; }
    [VstParameter(21, 1.0 / 21.0, 0.0, 1.0)] float Level021 { get; set; }
    [VstParameter(22, 1.0 / 22.0, 0.0, 1.0)] float Level022 { get; set; }
    [VstParameter(23, 1.0 / 23.0, 0.0, 1.0)] float Level023 { get; set; }
    [VstParameter(24, 1.0 / 24.0, 0.0, 1.0)] float Level024 { get; set; }
    [VstParameter(25, 1.0 / 25.0, 0.0, 1.0)] float Level025 { get; set; }
    [VstParameter(26, 1.0 / 26.0, 0.0, 1.0)] float Level026 { get; set; }
    [VstParameter(27, 1.0 / 27.0, 0.0, 1.0)] float Level027 { get; set; }
    [VstParameter(28, 1.0 / 28.0, 0.0, 1.0)] float Level028 { get; set; }
    [VstParameter(29, 1.0 / 29.0, 0.0, 1.0)] float Level029 { get; set; }
    [VstParameter(30, 1.0 / 30.0, 0.0, 1.0)] float Level030 { get; set; }
    [VstParameter(31, 1.0 / 31.0, 0.0, 1.0)] float Level031 { get; set; }
    [VstParameter(32, 1.0 / 32.0, 0.0, 1.0)] float Level032 { get; set; }
    [VstParameter(33, 1.0 / 33.0, 0.0, 1.0)] float Level033 { get; set; }
    [VstParameter(34, 1.0 / 34.0, 0.0, 1.0)] float Level034 { get; set; }
    [VstParameter(35, 1.0 / 35.0, 0.0, 1.0)] float Level035 { get; set; }
    [VstParameter(36, 1.0 / 36.0, 0.0, 1.0)] float Level036 { get; set; }
    [VstParameter(37, 1.0 / 37.0, 0.0, 1.0)] float Level037 { get; set; }
    [VstParameter(38, 1.0 / 38.0, 0.0, 1.0)] float Level038 { get; set; }
    [VstParameter(39, 1.0 / 39.0, 0.0, 1.0)] float Level039 { get; set; }
    [VstParameter(40, 1.0 / 40.0, 0.0, 1.0)] float Level040 { get; set; }
    [VstParameter(41, 1.0 / 41.0, 0.0, 1.0)] float Level041 { get; set; }
    [VstParameter(42, 1.0 / 42.0, 0.0, 1.0)] float Level042 { get; set; }
    [VstParameter(43, 1.0 / 43.0, 0.0, 1.0)] float Level043 { get; set; }
    [VstParameter(44, 1.0 / 44.0, 0.0, 1.0)] float Level044 { get; set; }
    [VstParameter(45, 1.0 / 45.0, 0.0, 1.0)] float Level045 { get; set; }
    [VstParameter(46, 1.0 / 46.0, 0.0, 1.0)] float Level046 { get; set; }
    [VstParameter(47, 1.0 / 47.0, 0.0, 1.0)] float Level047 { get; set; }
    [VstParameter(48, 1.0 / 48.0, 0.0, 1.0)] float Level048 { get; set; }
    [VstParameter(49, 1.0 / 49.0, 0.0, 1.0)] float Level049 { get; set; }
    [VstParameter(50, 1.0 / 50.0, 0.0, 1.0)] float Level050 { get; set; }
    [VstParameter(51, 1.0 / 51.0, 0.0, 1.0)] float Level051 { get; set; }
    [VstParameter(52, 1.0 / 52.0, 0.0, 1.0)] float Level052 { get; set; }
    [VstParameter(53, 1.0 / 53.0, 0.0, 1.0)] float Level053 { get; set; }
    [VstParameter(54, 1.0 / 54.0, 0.0, 1.0)] float Level054 { get; set; }
    [VstParameter(55, 1.0 / 55.0, 0.0, 1.0)] float Level055 { get; set; }
    [VstParameter(56, 1.0 / 56.0, 0.0, 1.0)] float Level056 { get; set; }
    [VstParameter(57, 1.0 / 57.0, 0.0, 1.0)] float Level057 { get; set; }
    [VstParameter(58, 1.0 / 58.0, 0.0, 1.0)] float Level058 { get; set; }
    [VstParameter(59, 1.0 / 59.0, 0.0, 1.0)] float Level059 { get; set; }
    [VstParameter(60, 1.0 / 60.0, 0.0, 1.0)] float Level060 { get; set; }
    [VstParameter(61, 1.0 / 61.0, 0.0, 1.0)] float Level061 { get; set; }
    [VstParameter(62, 1.0 / 62.0, 0.0, 1.0)] float Level062 { get; set; }
    [VstParameter(63, 1.0 / 63.0, 0.0, 1.0)] float Level063 { get; set; }
    [VstParameter(64, 1.0 / 64.0, 0.0, 1.0)] float Level064 { get; set; }
    [VstParameter(65, 1.0 / 65.0, 0.0, 1.0)] float Level065 { get; set; }
    [VstParameter(66, 1.0 / 66.0, 0.0, 1.0)] float Level066 { get; set; }
    [VstParameter(67, 1.0 / 67.0, 0.0, 1.0)] float Level067 { get; set; }
    [VstParameter(68, 1.0 / 68.0, 0.0, 1.0)] float Level068 { get; set; }
    [VstParameter(69, 1.0 / 69.0, 0.0, 1.0)] float Level069 { get; set; }
    [VstParameter(70, 1.0 / 70.0, 0.0, 1.0)] float Level070 { get; set; }
    [VstParameter(71, 1.0 / 71.0, 0.0, 1.0)] float Level071 { get; set; }
    [VstParameter(72, 1.0 / 72.0, 0.0, 1.0)] float Level072 { get; set; }
    [VstParameter(73, 1.0 / 73.0, 0.0, 1.0)] float Level073 { get; set; }
    [VstParameter(74, 1.0 / 74.0, 0.0, 1.0)] float Level074 { get; set; }
    [VstParameter(75, 1.0 / 75.0, 0.0, 1.0)] float Level075 { get; set; }
    [VstParameter(76, 1.0 / 76.0, 0.0, 1.0)] float Level076 { get; set; }
    [VstParameter(77, 1.0 / 77.0, 0.0, 1.0)] float Level077 { get; set; }
    [VstParameter(78, 1.0 / 78.0, 0.0, 1.0)] float Level078 { get; set; }
    [VstParameter(79, 1.0 / 79.0, 0.0, 1.0)] float Level079 { get; set; }
    [VstParameter(80, 1.0 / 80.0, 0.0, 1.0)] float Level080 { get; set; }
    [VstParameter(81, 1.0 / 81.0, 0.0, 1.0)] float Level081 { get; set; }
    [VstParameter(82, 1.0 / 82.0, 0.0, 1.0)] float Level082 { get; set; }
    [VstParameter(83, 1.0 / 83.0, 0.0, 1.0)] float Level083 { get; set; }
    [VstParameter(84, 1.0 / 84.0, 0.0, 1.0)] float Level084 { get; set; }
    [VstParameter(85, 1.0 / 85.0, 0.0, 1.0)] float Level085 { get; set; }
    [VstParameter(86, 1.0 / 86.0, 0.0, 1.0)] float Level086 { get; set; }
    [VstParameter(87, 1.0 / 87.0, 0.0, 1.0)] float Level087 { get; set; }
    [VstParameter(88, 1.0 / 88.0, 0.0, 1.0)] float Level088 { get; set; }
    [VstParameter(89, 1.0 / 89.0, 0.0, 1.0)] float Level089 { get; set; }
    [VstParameter(90, 1.0 / 90.0, 0.0, 1.0)] float Level090 { get; set; }
    [VstParameter(91, 1.0 / 91.0, 0.0, 1.0)] float Level091 { get; set; }
    [VstParameter(92, 1.0 / 92.0, 0.0, 1.0)] float Level092 { get; set; }
    [VstParameter(93, 1.0 / 93.0, 0.0, 1.0)] float Level093 { get; set; }
    [VstParameter(94, 1.0 / 94.0, 0.0, 1.0)] float Level094 { get; set; }
    [VstParameter(95, 1.0 / 95.0, 0.0, 1.0)] float Level095 { get; set; }
    [VstParameter(96, 1.0 / 96.0, 0.0, 1.0)] float Level096 { get; set; }
    [VstParameter(97, 1.0 / 97.0, 0.0, 1.0)] float Level097 { get; set; }
    [VstParameter(98, 1.0 / 98.0, 0.0, 1.0)] float Level098 { get; set; }
    [VstParameter(99, 1.0 / 99.0, 0.0, 1.0)] float Level099 { get; set; }
    [VstParameter(100, 1.0 / 100.0, 0.0, 1.0)] float Level100 { get; set; }
    [VstParameter(101, 1.0 / 101.0, 0.0, 1.0)] float Level101 { get; set; }
    [VstParameter(102, 1.0 / 102.0, 0.0, 1.0)] float Level102 { get; set; }
    [VstParameter(103, 1.0 / 103.0, 0.0, 1.0)] float Level103 { get; set; }
    [VstParameter(104, 1.0 / 104.0, 0.0, 1.0)] float Level104 { get; set; }
    [VstParameter(105, 1.0 / 105.0, 0.0, 1.0)] float Level105 { get; set; }
    [VstParameter(106, 1.0 / 106.0, 0.0, 1.0)] float Level106 { get; set; }
    [VstParameter(107, 1.0 / 107.0, 0.0, 1.0)] float Level107 { get; set; }
    [VstParameter(108, 1.0 / 108.0, 0.0, 1.0)] float Level108 { get; set; }
    [VstParameter(109, 1.0 / 109.0, 0.0, 1.0)] float Level109 { get; set; }
    [VstParameter(110, 1.0 / 110.0, 0.0, 1.0)] float Level110 { get; set; }
    [VstParameter(111, 1.0 / 111.0, 0.0, 1.0)] float Level111 { get; set; }
    [VstParameter(112, 1.0 / 112.0, 0.0, 1.0)] float Level112 { get; set; }
    [VstParameter(113, 1.0 / 113.0, 0.0, 1.0)] float Level113 { get; set; }
    [VstParameter(114, 1.0 / 114.0, 0.0, 1.0)] float Level114 { get; set; }
    [VstParameter(115, 1.0 / 115.0, 0.0, 1.0)] float Level115 { get; set; }
    [VstParameter(116, 1.0 / 116.0, 0.0, 1.0)] float Level116 { get; set; }
    [VstParameter(117, 1.0 / 117.0, 0.0, 1.0)] float Level117 { get; set; }
    [VstParameter(118, 1.0 / 118.0, 0.0, 1.0)] float Level118 { get; set; }
    [VstParameter(119, 1.0 / 119.0, 0.0, 1.0)] float Level119 { get; set; }
    [VstParameter(120, 1.0 / 120.0, 0.0, 1.0)] float Level120 { get; set; }
    [VstParameter(121, 1.0 / 121.0, 0.0, 1.0)] float Level121 { get; set; }
    [VstParameter(122, 1.0 / 122.0, 0.0, 1.0)] float Level122 { get; set; }
    [VstParameter(123, 1.0 / 123.0, 0.0, 1.0)] float Level123 { get; set; }
    [VstParameter(124, 1.0 / 124.0, 0.0, 1.0)] float Level124 { get; set; }
    [VstParameter(125, 1.0 / 125.0, 0.0, 1.0)] float Level125 { get; set; }
    [VstParameter(126, 1.0 / 126.0, 0.0, 1.0)] float Level126 { get; set; }
    [VstParameter(127, 1.0 / 127.0, 0.0, 1.0)] float Level127 { get; set; }
    [VstParameter(128, 1.0 / 128.0, 0.0, 1.0)] float Level128 { get; set; }
    [VstParameter(129, 1.0 / 129.0, 0.0, 1.0)] float Level129 { get; set; }
    [VstParameter(130, 1.0 / 130.0, 0.0, 1.0)] float Level130 { get; set; }
    [VstParameter(131, 1.0 / 131.0, 0.0, 1.0)] float Level131 { get; set; }
    [VstParameter(132, 1.0 / 132.0, 0.0, 1.0)] float Level132 { get; set; }
    [VstParameter(133, 1.0 / 133.0, 0.0, 1.0)] float Level133 { get; set; }
    [VstParameter(134, 1.0 / 134.0, 0.0, 1.0)] float Level134 { get; set; }
    [VstParameter(135, 1.0 / 135.0, 0.0, 1.0)] float Level135 { get; set; }
    [VstParameter(136, 1.0 / 136.0, 0.0, 1.0)] float Level136 { get; set; }
    [VstParameter(137, 1.0 / 137.0, 0.0, 1.0)] float Level137 { get; set; }
    [VstParameter(138, 1.0 / 138.0, 0.0, 1.0)] float Level138 { get; set; }
    [VstParameter(139, 1.0 / 139.0, 0.0, 1.0)] float Level139 { get; set; }
    [VstParameter(140, 1.0 / 140.0, 0.0, 1.0)] float Level140 { get; set; }
    [VstParameter(141, 1.0 / 141.0, 0.0, 1.0)] float Level141 { get; set; }
    [VstParameter(142, 1.0 / 142.0, 0.0, 1.0)] float Level142 { get; set; }
    [VstParameter(143, 1.0 / 143.0, 0.0, 1.0)] float Level143 { get; set; }
    [VstParameter(144, 1.0 / 144.0, 0.0, 1.0)] float Level144 { get; set; }
    [VstParameter(145, 1.0 / 145.0, 0.0, 1.0)] float Level145 { get; set; }
    [VstParameter(146, 1.0 / 146.0, 0.0, 1.0)] float Level146 { get; set; }
    [VstParameter(147, 1.0 / 147.0, 0.0, 1.0)] float Level147 { get; set; }
    [VstParameter(148, 1.0 / 148.0, 0.0, 1.0)] float Level148 { get; set; }
    [VstParameter(149, 1.0 / 149.0, 0.0, 1.0)] float Level149 { get; set; }
    [VstParameter(150, 1.0 / 150.0, 0.0, 1.0)] float Level150 { get; set; }
    [VstParameter(151, 1.0 / 151.0, 0.0, 1.0)] float Level151 { get; set; }
    [VstParameter(152, 1.0 / 152.0, 0.0, 1.0)] float Level152 { get; set; }
    [VstParameter(153, 1.0 / 153.0, 0.0, 1.0)] float Level153 { get; set; }
    [VstParameter(154, 1.0 / 154.0, 0.0, 1.0)] float Level154 { get; set; }
    [VstParameter(155, 1.0 / 155.0, 0.0, 1.0)] float Level155 { get; set; }
    [VstParameter(156, 1.0 / 156.0, 0.0, 1.0)] float Level156 { get; set; }
    [VstParameter(157, 1.0 / 157.0, 0.0, 1.0)] float Level157 { get; set; }
    [VstParameter(158, 1.0 / 158.0, 0.0, 1.0)] float Level158 { get; set; }
    [VstParameter(159, 1.0 / 159.0, 0.0, 1.0)] float Level159 { get; set; }
    [VstParameter(160, 1.0 / 160.0, 0.0, 1.0)] float Level160 { get; set; }
    [VstParameter(161, 1.0 / 161.0, 0.0, 1.0)] float Level161 { get; set; }
    [VstParameter(162, 1.0 / 162.0, 0.0, 1.0)] float Level162 { get; set; }
    [VstParameter(163, 1.0 / 163.0, 0.0, 1.0)] float Level163 { get; set; }
    [VstParameter(164, 1.0 / 164.0, 0.0, 1.0)] float Level164 { get; set; }
    [VstParameter(165, 1.0 / 165.0, 0.0, 1.0)] float Level165 { get; set; }
    [VstParameter(166, 1.0 / 166.0, 0.0, 1.0)] float Level166 { get; set; }
    [VstParameter(167, 1.0 / 167.0, 0.0, 1.0)] float Level167 { get; set; }
    [VstParameter(168, 1.0 / 168.0, 0.0, 1.0)] float Level168 { get; set; }
    [VstParameter(169, 1.0 / 169.0, 0.0, 1.0)] float Level169 { get; set; }
    [VstParameter(170, 1.0 / 170.0, 0.0, 1.0)] float Level170 { get; set; }
    [VstParameter(171, 1.0 / 171.0, 0.0, 1.0)] float Level171 { get; set; }
    [VstParameter(172, 1.0 / 172.0, 0.0, 1.0)] float Level172 { get; set; }
    [VstParameter(173, 1.0 / 173.0, 0.0, 1.0)] float Level173 { get; set; }
    [VstParameter(174, 1.0 / 174.0, 0.0, 1.0)] float Level174 { get; set; }
    [VstParameter(175, 1.0 / 175.0, 0.0, 1.0)] float Level175 { get; set; }
    [VstParameter(176, 1.0 / 176.0, 0.0, 1.0)] float Level176 { get; set; }
    [VstParameter(177, 1.0 / 177.0, 0.0, 1.0)] float Level177 { get; set; }
    [VstParameter(178, 1.0 / 178.0, 0.0, 1.0)] float Level178 { get; set; }
    [VstParameter(179, 1.0 / 179.0, 0.0, 1.0)] float Level179 { get; set; }
    [VstParameter(180, 1.0 / 180.0, 0.0, 1.0)] float Level180 { get; set; }
    [VstParameter(181, 1.0 / 181.0, 0.0, 1.0)] float Level181 { get; set; }
    [VstParameter(182, 1.0 / 182.0, 0.0, 1.0)] float Level182 { get; set; }
    [VstParameter(183, 1.0 / 183.0, 0.0, 1.0)] float Level183 { get; set; }
    [VstParameter(184, 1.0 / 184.0, 0.0, 1.0)] float Level184 { get; set; }
    [VstParameter(185, 1.0 / 185.0, 0.0, 1.0)] float Level185 { get; set; }
    [VstParameter(186, 1.0 / 186.0, 0.0, 1.0)] float Level186 { get; set; }
    [VstParameter(187, 1.0 / 187.0, 0.0, 1.0)] float Level187 { get; set; }
    [VstParameter(188, 1.0 / 188.0, 0.0, 1.0)] float Level188 { get; set; }
    [VstParameter(189, 1.0 / 189.0, 0.0, 1.0)] float Level189 { get; set; }
    [VstParameter(190, 1.0 / 190.0, 0.0, 1.0)] float Level190 { get; set; }
    [VstParameter(191, 1.0 / 191.0, 0.0, 1.0)] float Level191 { get; set; }
    [VstParameter(192, 1.0 / 192.0, 0.0, 1.0)] float Level192 { get; set; }
    [VstParameter(193, 1.0 / 193.0, 0.0, 1.0)] float Level193 { get; set; }
    [VstParameter(194, 1.0 / 194.0, 0.0, 1.0)] float Level194 { get; set; }
    [VstParameter(195, 1.0 / 195.0, 0.0, 1.0)] float Level195 { get; set; }
    [VstParameter(196, 1.0 / 196.0, 0.0, 1.0)] float Level196 { get; set; }
    [VstParameter(197, 1.0 / 197.0, 0.0, 1.0)] float Level197 { get; set; }
    [VstParameter(198, 1.0 / 198.0, 0.0, 1.0)] float Level198 { get; set; }
    [VstParameter(199, 1.0 / 199.0, 0.0, 1.0)] float Level199 { get; set; }
    [VstParameter(200, 1.0 / 200.0, 0.0, 1.0)] float Level200 { get; set; }
    [VstParameter(201, 1.0 / 201.0, 0.0, 1.0)] float Level201 { get; set; }
    [VstParameter(202, 1.0 / 202.0, 0.0, 1.0)] float Level202 { get; set; }
    [VstParameter(203, 1.0 / 203.0, 0.0, 1.0)] float Level203 { get; set; }
    [VstParameter(204, 1.0 / 204.0, 0.0, 1.0)] float Level204 { get; set; }
    [VstParameter(205, 1.0 / 205.0, 0.0, 1.0)] float Level205 { get; set; }
    [VstParameter(206, 1.0 / 206.0, 0.0, 1.0)] float Level206 { get; set; }
    [VstParameter(207, 1.0 / 207.0, 0.0, 1.0)] float Level207 { get; set; }
    [VstParameter(208, 1.0 / 208.0, 0.0, 1.0)] float Level208 { get; set; }
    [VstParameter(209, 1.0 / 209.0, 0.0, 1.0)] float Level209 { get; set; }
    [VstParameter(210, 1.0 / 210.0, 0.0, 1.0)] float Level210 { get; set; }
    [VstParameter(211, 1.0 / 211.0, 0.0, 1.0)] float Level211 { get; set; }
    [VstParameter(212, 1.0 / 212.0, 0.0, 1.0)] float Level212 { get; set; }
    [VstParameter(213, 1.0 / 213.0, 0.0, 1.0)] float Level213 { get; set; }
    [VstParameter(214, 1.0 / 214.0, 0.0, 1.0)] float Level214 { get; set; }
    [VstParameter(215, 1.0 / 215.0, 0.0, 1.0)] float Level215 { get; set; }
    [VstParameter(216, 1.0 / 216.0, 0.0, 1.0)] float Level216 { get; set; }
    [VstParameter(217, 1.0 / 217.0, 0.0, 1.0)] float Level217 { get; set; }
    [VstParameter(218, 1.0 / 218.0, 0.0, 1.0)] float Level218 { get; set; }
    [VstParameter(219, 1.0 / 219.0, 0.0, 1.0)] float Level219 { get; set; }
    [VstParameter(220, 1.0 / 220.0, 0.0, 1.0)] float Level220 { get; set; }
    [VstParameter(221, 1.0 / 221.0, 0.0, 1.0)] float Level221 { get; set; }
    [VstParameter(222, 1.0 / 222.0, 0.0, 1.0)] float Level222 { get; set; }
    [VstParameter(223, 1.0 / 223.0, 0.0, 1.0)] float Level223 { get; set; }
    [VstParameter(224, 1.0 / 224.0, 0.0, 1.0)] float Level224 { get; set; }
    [VstParameter(225, 1.0 / 225.0, 0.0, 1.0)] float Level225 { get; set; }
    [VstParameter(226, 1.0 / 226.0, 0.0, 1.0)] float Level226 { get; set; }
    [VstParameter(227, 1.0 / 227.0, 0.0, 1.0)] float Level227 { get; set; }
    [VstParameter(228, 1.0 / 228.0, 0.0, 1.0)] float Level228 { get; set; }
    [VstParameter(229, 1.0 / 229.0, 0.0, 1.0)] float Level229 { get; set; }
    [VstParameter(230, 1.0 / 230.0, 0.0, 1.0)] float Level230 { get; set; }
    [VstParameter(231, 1.0 / 231.0, 0.0, 1.0)] float Level231 { get; set; }
    [VstParameter(232, 1.0 / 232.0, 0.0, 1.0)] float Level232 { get; set; }
    [VstParameter(233, 1.0 / 233.0, 0.0, 1.0)] float Level233 { get; set; }
    [VstParameter(234, 1.0 / 234.0, 0.0, 1.0)] float Level234 { get; set; }
    [VstParameter(235, 1.0 / 235.0, 0.0, 1.0)] float Level235 { get; set; }
    [VstParameter(236, 1.0 / 236.0, 0.0, 1.0)] float Level236 { get; set; }
    [VstParameter(237, 1.0 / 237.0, 0.0, 1.0)] float Level237 { get; set; }
    [VstParameter(238, 1.0 / 238.0, 0.0, 1.0)] float Level238 { get; set; }
    [VstParameter(239, 1.0 / 239.0, 0.0, 1.0)] float Level239 { get; set; }
    [VstParameter(240, 1.0 / 240.0, 0.0, 1.0)] float Level240 { get; set; }
    [VstParameter(241, 1.0 / 241.0, 0.0, 1.0)] float Level241 { get; set; }
    [VstParameter(242, 1.0 / 242.0, 0.0, 1.0)] float Level242 { get; set; }
    [VstParameter(243, 1.0 / 243.0, 0.0, 1.0)] float Level243 { get; set; }
    [VstParameter(244, 1.0 / 244.0, 0.0, 1.0)] float Level244 { get; set; }
    [VstParameter(245, 1.0 / 245.0, 0.0, 1.0)] float Level245 { get; set; }
    [VstParameter(246, 1.0 / 246.0, 0.0, 1.0)] float Level246 { get; set; }
    [VstParameter(247, 1.0 / 247.0, 0.0, 1.0)] float Level247 { get; set; }
    [VstParameter(248, 1.0 / 248.0, 0.0, 1.0)] float Level248 { get; set; }
    [VstParameter(249, 1.0 / 249.0, 0.0, 1.0)] float Level249 { get; set; }
    [VstParameter(250, 1.0 / 250.0, 0.0, 1.0)] float Level250 { get; set; }
    [VstParameter(251, 1.0 / 251.0, 0.0, 1.0)] float Level251 { get; set; }
    [VstParameter(252, 1.0 / 252.0, 0.0, 1.0)] float Level252 { get; set; }
    [VstParameter(253, 1.0 / 253.0, 0.0, 1.0)] float Level253 { get; set; }
    [VstParameter(254, 1.0 / 254.0, 0.0, 1.0)] float Level254 { get; set; }
    [VstParameter(255, 1.0 / 255.0, 0.0, 1.0)] float Level255 { get; set; }
    [VstParameter(256, 1.0 / 256.0, 0.0, 1.0)] float Level256 { get; set; }
}

public interface ITuningUnit
{
    [VstUnit(31, 0)]
    IChannelTuningUnit Channel1 { get; }

    [VstUnit(32, 150)]
    IChannelTuningUnit Channel2 { get; }

    [VstUnit(33, 300)]
    IChannelTuningUnit Channel3 { get; }

    [VstUnit(34, 450)]
    IChannelTuningUnit Channel4 { get; }

    [VstUnit(35, 600)]
    IChannelTuningUnit Channel5 { get; }

    [VstUnit(36, 750)]
    IChannelTuningUnit Channel6 { get; }

    [VstUnit(37, 900)]
    IChannelTuningUnit Channel7 { get; }

    [VstUnit(38, 1050)]
    IChannelTuningUnit Channel8 { get; }

    [VstUnit(39, 1200)]
    IChannelTuningUnit Channel9 { get; }

    [VstUnit(40, 1350)]
    IChannelTuningUnit Channel10 { get; }

    [VstUnit(41, 1500)]
    IChannelTuningUnit Channel11 { get; }

    [VstUnit(42, 1650)]
    IChannelTuningUnit Channel12 { get; }

    [VstUnit(43, 1800)]
    IChannelTuningUnit Channel13 { get; }

    [VstUnit(44, 1950)]
    IChannelTuningUnit Channel14 { get; }

    [VstUnit(45, 2100)]
    IChannelTuningUnit Channel15 { get; }

    [VstUnit(46, 2250)]
    IChannelTuningUnit Channel16 { get; }

    /// <summary>
    /// MPE モードの ON/OFF。ON の場合は、チャンネル 1 のチューニングを全チャンネルに適用し、ピッチベンドをチャンネルごとに受け取ります。
    /// 演奏環境に依存する設定であり、チューニングと同様にプリセットの読み込みで変わらないよう、このユニットに置きます。
    /// </summary>
    [VstBoolParameter(2400, false)]
    bool MpeMode { get; set; }

    [VstUnit(47, 2410)]
    IMpePitchBendUnit MpePitchBend { get; }
}

/// <summary>
/// MPE モードで、メンバーチャンネル (2 ～ 16) ごとに受け取るピッチベンド。
/// マスターチャンネル (1) のピッチベンドは <see cref="IPrimaryUnit.PitchBend"/> で受け取ります。
/// </summary>
public interface IMpePitchBendUnit
{
    [VstParameter(2, 0.0, -1.0, 1.0)] float PitchBendChannel2 { get; set; }
    [VstParameter(3, 0.0, -1.0, 1.0)] float PitchBendChannel3 { get; set; }
    [VstParameter(4, 0.0, -1.0, 1.0)] float PitchBendChannel4 { get; set; }
    [VstParameter(5, 0.0, -1.0, 1.0)] float PitchBendChannel5 { get; set; }
    [VstParameter(6, 0.0, -1.0, 1.0)] float PitchBendChannel6 { get; set; }
    [VstParameter(7, 0.0, -1.0, 1.0)] float PitchBendChannel7 { get; set; }
    [VstParameter(8, 0.0, -1.0, 1.0)] float PitchBendChannel8 { get; set; }
    [VstParameter(9, 0.0, -1.0, 1.0)] float PitchBendChannel9 { get; set; }
    [VstParameter(10, 0.0, -1.0, 1.0)] float PitchBendChannel10 { get; set; }
    [VstParameter(11, 0.0, -1.0, 1.0)] float PitchBendChannel11 { get; set; }
    [VstParameter(12, 0.0, -1.0, 1.0)] float PitchBendChannel12 { get; set; }
    [VstParameter(13, 0.0, -1.0, 1.0)] float PitchBendChannel13 { get; set; }
    [VstParameter(14, 0.0, -1.0, 1.0)] float PitchBendChannel14 { get; set; }
    [VstParameter(15, 0.0, -1.0, 1.0)] float PitchBendChannel15 { get; set; }
    [VstParameter(16, 0.0, -1.0, 1.0)] float PitchBendChannel16 { get; set; }
}

public interface IChannelTuningUnit
{
    [VstParameter(0, 0.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch000 { get; set; }
    [VstParameter(1, 1.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch001 { get; set; }
    [VstParameter(2, 2.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch002 { get; set; }
    [VstParameter(3, 3.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch003 { get; set; }
    [VstParameter(4, 4.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch004 { get; set; }
    [VstParameter(5, 5.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch005 { get; set; }
    [VstParameter(6, 6.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch006 { get; set; }
    [VstParameter(7, 7.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch007 { get; set; }
    [VstParameter(8, 8.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch008 { get; set; }
    [VstParameter(9, 9.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch009 { get; set; }
    [VstParameter(10, 10.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch010 { get; set; }
    [VstParameter(11, 11.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch011 { get; set; }
    [VstParameter(12, 12.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch012 { get; set; }
    [VstParameter(13, 13.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch013 { get; set; }
    [VstParameter(14, 14.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch014 { get; set; }
    [VstParameter(15, 15.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch015 { get; set; }
    [VstParameter(16, 16.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch016 { get; set; }
    [VstParameter(17, 17.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch017 { get; set; }
    [VstParameter(18, 18.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch018 { get; set; }
    [VstParameter(19, 19.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch019 { get; set; }
    [VstParameter(20, 20.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch020 { get; set; }
    [VstParameter(21, 21.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch021 { get; set; }
    [VstParameter(22, 22.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch022 { get; set; }
    [VstParameter(23, 23.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch023 { get; set; }
    [VstParameter(24, 24.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch024 { get; set; }
    [VstParameter(25, 25.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch025 { get; set; }
    [VstParameter(26, 26.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch026 { get; set; }
    [VstParameter(27, 27.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch027 { get; set; }
    [VstParameter(28, 28.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch028 { get; set; }
    [VstParameter(29, 29.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch029 { get; set; }
    [VstParameter(30, 30.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch030 { get; set; }
    [VstParameter(31, 31.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch031 { get; set; }
    [VstParameter(32, 32.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch032 { get; set; }
    [VstParameter(33, 33.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch033 { get; set; }
    [VstParameter(34, 34.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch034 { get; set; }
    [VstParameter(35, 35.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch035 { get; set; }
    [VstParameter(36, 36.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch036 { get; set; }
    [VstParameter(37, 37.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch037 { get; set; }
    [VstParameter(38, 38.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch038 { get; set; }
    [VstParameter(39, 39.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch039 { get; set; }
    [VstParameter(40, 40.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch040 { get; set; }
    [VstParameter(41, 41.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch041 { get; set; }
    [VstParameter(42, 42.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch042 { get; set; }
    [VstParameter(43, 43.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch043 { get; set; }
    [VstParameter(44, 44.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch044 { get; set; }
    [VstParameter(45, 45.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch045 { get; set; }
    [VstParameter(46, 46.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch046 { get; set; }
    [VstParameter(47, 47.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch047 { get; set; }
    [VstParameter(48, 48.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch048 { get; set; }
    [VstParameter(49, 49.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch049 { get; set; }
    [VstParameter(50, 50.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch050 { get; set; }
    [VstParameter(51, 51.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch051 { get; set; }
    [VstParameter(52, 52.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch052 { get; set; }
    [VstParameter(53, 53.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch053 { get; set; }
    [VstParameter(54, 54.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch054 { get; set; }
    [VstParameter(55, 55.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch055 { get; set; }
    [VstParameter(56, 56.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch056 { get; set; }
    [VstParameter(57, 57.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch057 { get; set; }
    [VstParameter(58, 58.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch058 { get; set; }
    [VstParameter(59, 59.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch059 { get; set; }
    [VstParameter(60, 60.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch060 { get; set; }
    [VstParameter(61, 61.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch061 { get; set; }
    [VstParameter(62, 62.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch062 { get; set; }
    [VstParameter(63, 63.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch063 { get; set; }
    [VstParameter(64, 64.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch064 { get; set; }
    [VstParameter(65, 65.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch065 { get; set; }
    [VstParameter(66, 66.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch066 { get; set; }
    [VstParameter(67, 67.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch067 { get; set; }
    [VstParameter(68, 68.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch068 { get; set; }
    [VstParameter(69, 69.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch069 { get; set; }
    [VstParameter(70, 70.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch070 { get; set; }
    [VstParameter(71, 71.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch071 { get; set; }
    [VstParameter(72, 72.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch072 { get; set; }
    [VstParameter(73, 73.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch073 { get; set; }
    [VstParameter(74, 74.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch074 { get; set; }
    [VstParameter(75, 75.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch075 { get; set; }
    [VstParameter(76, 76.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch076 { get; set; }
    [VstParameter(77, 77.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch077 { get; set; }
    [VstParameter(78, 78.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch078 { get; set; }
    [VstParameter(79, 79.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch079 { get; set; }
    [VstParameter(80, 80.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch080 { get; set; }
    [VstParameter(81, 81.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch081 { get; set; }
    [VstParameter(82, 82.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch082 { get; set; }
    [VstParameter(83, 83.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch083 { get; set; }
    [VstParameter(84, 84.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch084 { get; set; }
    [VstParameter(85, 85.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch085 { get; set; }
    [VstParameter(86, 86.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch086 { get; set; }
    [VstParameter(87, 87.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch087 { get; set; }
    [VstParameter(88, 88.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch088 { get; set; }
    [VstParameter(89, 89.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch089 { get; set; }
    [VstParameter(90, 90.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch090 { get; set; }
    [VstParameter(91, 91.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch091 { get; set; }
    [VstParameter(92, 92.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch092 { get; set; }
    [VstParameter(93, 93.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch093 { get; set; }
    [VstParameter(94, 94.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch094 { get; set; }
    [VstParameter(95, 95.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch095 { get; set; }
    [VstParameter(96, 96.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch096 { get; set; }
    [VstParameter(97, 97.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch097 { get; set; }
    [VstParameter(98, 98.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch098 { get; set; }
    [VstParameter(99, 99.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch099 { get; set; }
    [VstParameter(100, 100.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch100 { get; set; }
    [VstParameter(101, 101.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch101 { get; set; }
    [VstParameter(102, 102.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch102 { get; set; }
    [VstParameter(103, 103.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch103 { get; set; }
    [VstParameter(104, 104.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch104 { get; set; }
    [VstParameter(105, 105.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch105 { get; set; }
    [VstParameter(106, 106.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch106 { get; set; }
    [VstParameter(107, 107.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch107 { get; set; }
    [VstParameter(108, 108.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch108 { get; set; }
    [VstParameter(109, 109.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch109 { get; set; }
    [VstParameter(110, 110.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch110 { get; set; }
    [VstParameter(111, 111.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch111 { get; set; }
    [VstParameter(112, 112.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch112 { get; set; }
    [VstParameter(113, 113.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch113 { get; set; }
    [VstParameter(114, 114.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch114 { get; set; }
    [VstParameter(115, 115.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch115 { get; set; }
    [VstParameter(116, 116.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch116 { get; set; }
    [VstParameter(117, 117.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch117 { get; set; }
    [VstParameter(118, 118.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch118 { get; set; }
    [VstParameter(119, 119.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch119 { get; set; }
    [VstParameter(120, 120.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch120 { get; set; }
    [VstParameter(121, 121.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch121 { get; set; }
    [VstParameter(122, 122.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch122 { get; set; }
    [VstParameter(123, 123.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch123 { get; set; }
    [VstParameter(124, 124.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch124 { get; set; }
    [VstParameter(125, 125.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch125 { get; set; }
    [VstParameter(126, 126.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch126 { get; set; }
    [VstParameter(127, 127.0, 0.0, 128.0, Flags = VstParameterFlags.IsHidden)] double Pitch127 { get; set; }
}