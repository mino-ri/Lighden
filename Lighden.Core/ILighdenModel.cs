using Lighden.Metadata;

namespace Lighden.Core;

public interface ILighdenModel
{
    [VstRangeParameter(2, -1, 100, 0, StepCount = 101)]
    int Glide { get; set; }

    [VstParameter(3, 0)]
    double VibratoWidth { get; set; }

    [VstRangeParameter(4, 0.0, 32.0, 5.0, Units = "Hz")]
    double VibratoRate { get; set; }

    [VstRangeParameter(5, 0, 128, 0, StepCount = 128)]
    int Stereo { get; set; }

    [VstRangeParameter(6, -8, 8, 0, StepCount = 16)]
    int Octave { get; set; }

    [VstRangeParameter(7, -1.0, 1.0, 0.0)]
    float Pan { get; set; }

    [VstParameter(8, 1.0)]
    float Expression { get; set; }

    [VstRangeParameter(9, 0.0, 1.0, 0.2)]
    float Volume { get; set; }

    [VstRangeParameter(10, -1.0, 1.0, 0.0)]
    float PitchBend { get; set; }

    [VstUnit(3, 20)]
    IEnvelopeUnit Envelope { get; }

    [VstUnit(4, 100)]
    IOscillatorUnit OscillatorA { get; }

    [VstUnit(5, 500)]
    IOscillatorUnit OscillatorB { get; }

    [VstUnit(6, 1000)]
    ITuningUnit Tuning { get; }
}

public interface IEnvelopeUnit
{
    [VstStringListParameter(0, typeof(EnvelopLoopType))]
    EnvelopLoopType EnvelopLoopType { get; set; }

    [VstRangeParameter(1, 0, 80, 40, StepCount = 80)]
    int AttackTime { get; set; }

    [VstRangeParameter(2, 0, 80, 40, StepCount = 80)]
    int DecayTime { get; set; }

    [VstRangeParameter(3, 0, 80, 40, StepCount = 80)]
    int LoopTime { get; set; }

    [VstRangeParameter(4, 0, 80, 40, StepCount = 80)]
    int ReleaseTime { get; set; }

    // ======== レベル ========
    [VstRangeParameter(11, 0.0, 1.0, 1.0)]
    double AttackLevel { get; set; }

    [VstRangeParameter(12, 0.0, 1.0, 0.5)]
    double SustainLevel { get; set; }

    [VstRangeParameter(13, 0.0, 1.0, 0.5)]
    double LoopLevel { get; set; }

    // ======== A/B バランス ========
    [VstRangeParameter(20, 0.0, 1.0, 1.0)]
    double InitialBalance { get; set; }

    [VstRangeParameter(21, 0.0, 1.0, 1.0)]
    double AttackBalance { get; set; }

    [VstRangeParameter(22, 0.0, 1.0, 1.0)]
    double SustainBalance { get; set; }

    [VstRangeParameter(23, 0.0, 1.0, 1.0)]
    double LoopBalance { get; set; }

    [VstRangeParameter(24, 0.0, 1.0, 1.0)]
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
    [VstRangeParameter(30, -64.0, 64.0, 0.0)]
    double InitialPitch { get; set; }

    [VstRangeParameter(31, -64.0, 64.0, 0.0)]
    double AttackPitch { get; set; }

    [VstRangeParameter(32, -64.0, 64.0, 0.0)]
    double SustainPitch { get; set; }

    [VstRangeParameter(33, -64.0, 64.0, 0.0)]
    double LoopPitch { get; set; }

    [VstRangeParameter(34, -64.0, 64.0, 0.0)]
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
    [VstRangeParameter(1, 0.0, 1.0, 1.0 / 1.0)] float Level001 { get; set; }
    [VstRangeParameter(2, 0.0, 1.0, 1.0 / 2.0)] float Level002 { get; set; }
    [VstRangeParameter(3, 0.0, 1.0, 1.0 / 3.0)] float Level003 { get; set; }
    [VstRangeParameter(4, 0.0, 1.0, 1.0 / 4.0)] float Level004 { get; set; }
    [VstRangeParameter(5, 0.0, 1.0, 1.0 / 5.0)] float Level005 { get; set; }
    [VstRangeParameter(6, 0.0, 1.0, 1.0 / 6.0)] float Level006 { get; set; }
    [VstRangeParameter(7, 0.0, 1.0, 1.0 / 7.0)] float Level007 { get; set; }
    [VstRangeParameter(8, 0.0, 1.0, 1.0 / 8.0)] float Level008 { get; set; }
    [VstRangeParameter(9, 0.0, 1.0, 1.0 / 9.0)] float Level009 { get; set; }
    [VstRangeParameter(10, 0.0, 1.0, 1.0 / 10.0)] float Level010 { get; set; }
    [VstRangeParameter(11, 0.0, 1.0, 1.0 / 11.0)] float Level011 { get; set; }
    [VstRangeParameter(12, 0.0, 1.0, 1.0 / 12.0)] float Level012 { get; set; }
    [VstRangeParameter(13, 0.0, 1.0, 1.0 / 13.0)] float Level013 { get; set; }
    [VstRangeParameter(14, 0.0, 1.0, 1.0 / 14.0)] float Level014 { get; set; }
    [VstRangeParameter(15, 0.0, 1.0, 1.0 / 15.0)] float Level015 { get; set; }
    [VstRangeParameter(16, 0.0, 1.0, 1.0 / 16.0)] float Level016 { get; set; }
    [VstRangeParameter(17, 0.0, 1.0, 1.0 / 17.0)] float Level017 { get; set; }
    [VstRangeParameter(18, 0.0, 1.0, 1.0 / 18.0)] float Level018 { get; set; }
    [VstRangeParameter(19, 0.0, 1.0, 1.0 / 19.0)] float Level019 { get; set; }
    [VstRangeParameter(20, 0.0, 1.0, 1.0 / 20.0)] float Level020 { get; set; }
    [VstRangeParameter(21, 0.0, 1.0, 1.0 / 21.0)] float Level021 { get; set; }
    [VstRangeParameter(22, 0.0, 1.0, 1.0 / 22.0)] float Level022 { get; set; }
    [VstRangeParameter(23, 0.0, 1.0, 1.0 / 23.0)] float Level023 { get; set; }
    [VstRangeParameter(24, 0.0, 1.0, 1.0 / 24.0)] float Level024 { get; set; }
    [VstRangeParameter(25, 0.0, 1.0, 1.0 / 25.0)] float Level025 { get; set; }
    [VstRangeParameter(26, 0.0, 1.0, 1.0 / 26.0)] float Level026 { get; set; }
    [VstRangeParameter(27, 0.0, 1.0, 1.0 / 27.0)] float Level027 { get; set; }
    [VstRangeParameter(28, 0.0, 1.0, 1.0 / 28.0)] float Level028 { get; set; }
    [VstRangeParameter(29, 0.0, 1.0, 1.0 / 29.0)] float Level029 { get; set; }
    [VstRangeParameter(30, 0.0, 1.0, 1.0 / 30.0)] float Level030 { get; set; }
    [VstRangeParameter(31, 0.0, 1.0, 1.0 / 31.0)] float Level031 { get; set; }
    [VstRangeParameter(32, 0.0, 1.0, 1.0 / 32.0)] float Level032 { get; set; }
    [VstRangeParameter(33, 0.0, 1.0, 1.0 / 33.0)] float Level033 { get; set; }
    [VstRangeParameter(34, 0.0, 1.0, 1.0 / 34.0)] float Level034 { get; set; }
    [VstRangeParameter(35, 0.0, 1.0, 1.0 / 35.0)] float Level035 { get; set; }
    [VstRangeParameter(36, 0.0, 1.0, 1.0 / 36.0)] float Level036 { get; set; }
    [VstRangeParameter(37, 0.0, 1.0, 1.0 / 37.0)] float Level037 { get; set; }
    [VstRangeParameter(38, 0.0, 1.0, 1.0 / 38.0)] float Level038 { get; set; }
    [VstRangeParameter(39, 0.0, 1.0, 1.0 / 39.0)] float Level039 { get; set; }
    [VstRangeParameter(40, 0.0, 1.0, 1.0 / 40.0)] float Level040 { get; set; }
    [VstRangeParameter(41, 0.0, 1.0, 1.0 / 41.0)] float Level041 { get; set; }
    [VstRangeParameter(42, 0.0, 1.0, 1.0 / 42.0)] float Level042 { get; set; }
    [VstRangeParameter(43, 0.0, 1.0, 1.0 / 43.0)] float Level043 { get; set; }
    [VstRangeParameter(44, 0.0, 1.0, 1.0 / 44.0)] float Level044 { get; set; }
    [VstRangeParameter(45, 0.0, 1.0, 1.0 / 45.0)] float Level045 { get; set; }
    [VstRangeParameter(46, 0.0, 1.0, 1.0 / 46.0)] float Level046 { get; set; }
    [VstRangeParameter(47, 0.0, 1.0, 1.0 / 47.0)] float Level047 { get; set; }
    [VstRangeParameter(48, 0.0, 1.0, 1.0 / 48.0)] float Level048 { get; set; }
    [VstRangeParameter(49, 0.0, 1.0, 1.0 / 49.0)] float Level049 { get; set; }
    [VstRangeParameter(50, 0.0, 1.0, 1.0 / 50.0)] float Level050 { get; set; }
    [VstRangeParameter(51, 0.0, 1.0, 1.0 / 51.0)] float Level051 { get; set; }
    [VstRangeParameter(52, 0.0, 1.0, 1.0 / 52.0)] float Level052 { get; set; }
    [VstRangeParameter(53, 0.0, 1.0, 1.0 / 53.0)] float Level053 { get; set; }
    [VstRangeParameter(54, 0.0, 1.0, 1.0 / 54.0)] float Level054 { get; set; }
    [VstRangeParameter(55, 0.0, 1.0, 1.0 / 55.0)] float Level055 { get; set; }
    [VstRangeParameter(56, 0.0, 1.0, 1.0 / 56.0)] float Level056 { get; set; }
    [VstRangeParameter(57, 0.0, 1.0, 1.0 / 57.0)] float Level057 { get; set; }
    [VstRangeParameter(58, 0.0, 1.0, 1.0 / 58.0)] float Level058 { get; set; }
    [VstRangeParameter(59, 0.0, 1.0, 1.0 / 59.0)] float Level059 { get; set; }
    [VstRangeParameter(60, 0.0, 1.0, 1.0 / 60.0)] float Level060 { get; set; }
    [VstRangeParameter(61, 0.0, 1.0, 1.0 / 61.0)] float Level061 { get; set; }
    [VstRangeParameter(62, 0.0, 1.0, 1.0 / 62.0)] float Level062 { get; set; }
    [VstRangeParameter(63, 0.0, 1.0, 1.0 / 63.0)] float Level063 { get; set; }
    [VstRangeParameter(64, 0.0, 1.0, 1.0 / 64.0)] float Level064 { get; set; }
    [VstRangeParameter(65, 0.0, 1.0, 1.0 / 65.0)] float Level065 { get; set; }
    [VstRangeParameter(66, 0.0, 1.0, 1.0 / 66.0)] float Level066 { get; set; }
    [VstRangeParameter(67, 0.0, 1.0, 1.0 / 67.0)] float Level067 { get; set; }
    [VstRangeParameter(68, 0.0, 1.0, 1.0 / 68.0)] float Level068 { get; set; }
    [VstRangeParameter(69, 0.0, 1.0, 1.0 / 69.0)] float Level069 { get; set; }
    [VstRangeParameter(70, 0.0, 1.0, 1.0 / 70.0)] float Level070 { get; set; }
    [VstRangeParameter(71, 0.0, 1.0, 1.0 / 71.0)] float Level071 { get; set; }
    [VstRangeParameter(72, 0.0, 1.0, 1.0 / 72.0)] float Level072 { get; set; }
    [VstRangeParameter(73, 0.0, 1.0, 1.0 / 73.0)] float Level073 { get; set; }
    [VstRangeParameter(74, 0.0, 1.0, 1.0 / 74.0)] float Level074 { get; set; }
    [VstRangeParameter(75, 0.0, 1.0, 1.0 / 75.0)] float Level075 { get; set; }
    [VstRangeParameter(76, 0.0, 1.0, 1.0 / 76.0)] float Level076 { get; set; }
    [VstRangeParameter(77, 0.0, 1.0, 1.0 / 77.0)] float Level077 { get; set; }
    [VstRangeParameter(78, 0.0, 1.0, 1.0 / 78.0)] float Level078 { get; set; }
    [VstRangeParameter(79, 0.0, 1.0, 1.0 / 79.0)] float Level079 { get; set; }
    [VstRangeParameter(80, 0.0, 1.0, 1.0 / 80.0)] float Level080 { get; set; }
    [VstRangeParameter(81, 0.0, 1.0, 1.0 / 81.0)] float Level081 { get; set; }
    [VstRangeParameter(82, 0.0, 1.0, 1.0 / 82.0)] float Level082 { get; set; }
    [VstRangeParameter(83, 0.0, 1.0, 1.0 / 83.0)] float Level083 { get; set; }
    [VstRangeParameter(84, 0.0, 1.0, 1.0 / 84.0)] float Level084 { get; set; }
    [VstRangeParameter(85, 0.0, 1.0, 1.0 / 85.0)] float Level085 { get; set; }
    [VstRangeParameter(86, 0.0, 1.0, 1.0 / 86.0)] float Level086 { get; set; }
    [VstRangeParameter(87, 0.0, 1.0, 1.0 / 87.0)] float Level087 { get; set; }
    [VstRangeParameter(88, 0.0, 1.0, 1.0 / 88.0)] float Level088 { get; set; }
    [VstRangeParameter(89, 0.0, 1.0, 1.0 / 89.0)] float Level089 { get; set; }
    [VstRangeParameter(90, 0.0, 1.0, 1.0 / 90.0)] float Level090 { get; set; }
    [VstRangeParameter(91, 0.0, 1.0, 1.0 / 91.0)] float Level091 { get; set; }
    [VstRangeParameter(92, 0.0, 1.0, 1.0 / 92.0)] float Level092 { get; set; }
    [VstRangeParameter(93, 0.0, 1.0, 1.0 / 93.0)] float Level093 { get; set; }
    [VstRangeParameter(94, 0.0, 1.0, 1.0 / 94.0)] float Level094 { get; set; }
    [VstRangeParameter(95, 0.0, 1.0, 1.0 / 95.0)] float Level095 { get; set; }
    [VstRangeParameter(96, 0.0, 1.0, 1.0 / 96.0)] float Level096 { get; set; }
    [VstRangeParameter(97, 0.0, 1.0, 1.0 / 97.0)] float Level097 { get; set; }
    [VstRangeParameter(98, 0.0, 1.0, 1.0 / 98.0)] float Level098 { get; set; }
    [VstRangeParameter(99, 0.0, 1.0, 1.0 / 99.0)] float Level099 { get; set; }
    [VstRangeParameter(100, 0.0, 1.0, 1.0 / 100.0)] float Level100 { get; set; }
    [VstRangeParameter(101, 0.0, 1.0, 1.0 / 101.0)] float Level101 { get; set; }
    [VstRangeParameter(102, 0.0, 1.0, 1.0 / 102.0)] float Level102 { get; set; }
    [VstRangeParameter(103, 0.0, 1.0, 1.0 / 103.0)] float Level103 { get; set; }
    [VstRangeParameter(104, 0.0, 1.0, 1.0 / 104.0)] float Level104 { get; set; }
    [VstRangeParameter(105, 0.0, 1.0, 1.0 / 105.0)] float Level105 { get; set; }
    [VstRangeParameter(106, 0.0, 1.0, 1.0 / 106.0)] float Level106 { get; set; }
    [VstRangeParameter(107, 0.0, 1.0, 1.0 / 107.0)] float Level107 { get; set; }
    [VstRangeParameter(108, 0.0, 1.0, 1.0 / 108.0)] float Level108 { get; set; }
    [VstRangeParameter(109, 0.0, 1.0, 1.0 / 109.0)] float Level109 { get; set; }
    [VstRangeParameter(110, 0.0, 1.0, 1.0 / 110.0)] float Level110 { get; set; }
    [VstRangeParameter(111, 0.0, 1.0, 1.0 / 111.0)] float Level111 { get; set; }
    [VstRangeParameter(112, 0.0, 1.0, 1.0 / 112.0)] float Level112 { get; set; }
    [VstRangeParameter(113, 0.0, 1.0, 1.0 / 113.0)] float Level113 { get; set; }
    [VstRangeParameter(114, 0.0, 1.0, 1.0 / 114.0)] float Level114 { get; set; }
    [VstRangeParameter(115, 0.0, 1.0, 1.0 / 115.0)] float Level115 { get; set; }
    [VstRangeParameter(116, 0.0, 1.0, 1.0 / 116.0)] float Level116 { get; set; }
    [VstRangeParameter(117, 0.0, 1.0, 1.0 / 117.0)] float Level117 { get; set; }
    [VstRangeParameter(118, 0.0, 1.0, 1.0 / 118.0)] float Level118 { get; set; }
    [VstRangeParameter(119, 0.0, 1.0, 1.0 / 119.0)] float Level119 { get; set; }
    [VstRangeParameter(120, 0.0, 1.0, 1.0 / 120.0)] float Level120 { get; set; }
    [VstRangeParameter(121, 0.0, 1.0, 1.0 / 121.0)] float Level121 { get; set; }
    [VstRangeParameter(122, 0.0, 1.0, 1.0 / 122.0)] float Level122 { get; set; }
    [VstRangeParameter(123, 0.0, 1.0, 1.0 / 123.0)] float Level123 { get; set; }
    [VstRangeParameter(124, 0.0, 1.0, 1.0 / 124.0)] float Level124 { get; set; }
    [VstRangeParameter(125, 0.0, 1.0, 1.0 / 125.0)] float Level125 { get; set; }
    [VstRangeParameter(126, 0.0, 1.0, 1.0 / 126.0)] float Level126 { get; set; }
    [VstRangeParameter(127, 0.0, 1.0, 1.0 / 127.0)] float Level127 { get; set; }
    [VstRangeParameter(128, 0.0, 1.0, 1.0 / 128.0)] float Level128 { get; set; }
    [VstRangeParameter(129, 0.0, 1.0, 1.0 / 129.0)] float Level129 { get; set; }
    [VstRangeParameter(130, 0.0, 1.0, 1.0 / 130.0)] float Level130 { get; set; }
    [VstRangeParameter(131, 0.0, 1.0, 1.0 / 131.0)] float Level131 { get; set; }
    [VstRangeParameter(132, 0.0, 1.0, 1.0 / 132.0)] float Level132 { get; set; }
    [VstRangeParameter(133, 0.0, 1.0, 1.0 / 133.0)] float Level133 { get; set; }
    [VstRangeParameter(134, 0.0, 1.0, 1.0 / 134.0)] float Level134 { get; set; }
    [VstRangeParameter(135, 0.0, 1.0, 1.0 / 135.0)] float Level135 { get; set; }
    [VstRangeParameter(136, 0.0, 1.0, 1.0 / 136.0)] float Level136 { get; set; }
    [VstRangeParameter(137, 0.0, 1.0, 1.0 / 137.0)] float Level137 { get; set; }
    [VstRangeParameter(138, 0.0, 1.0, 1.0 / 138.0)] float Level138 { get; set; }
    [VstRangeParameter(139, 0.0, 1.0, 1.0 / 139.0)] float Level139 { get; set; }
    [VstRangeParameter(140, 0.0, 1.0, 1.0 / 140.0)] float Level140 { get; set; }
    [VstRangeParameter(141, 0.0, 1.0, 1.0 / 141.0)] float Level141 { get; set; }
    [VstRangeParameter(142, 0.0, 1.0, 1.0 / 142.0)] float Level142 { get; set; }
    [VstRangeParameter(143, 0.0, 1.0, 1.0 / 143.0)] float Level143 { get; set; }
    [VstRangeParameter(144, 0.0, 1.0, 1.0 / 144.0)] float Level144 { get; set; }
    [VstRangeParameter(145, 0.0, 1.0, 1.0 / 145.0)] float Level145 { get; set; }
    [VstRangeParameter(146, 0.0, 1.0, 1.0 / 146.0)] float Level146 { get; set; }
    [VstRangeParameter(147, 0.0, 1.0, 1.0 / 147.0)] float Level147 { get; set; }
    [VstRangeParameter(148, 0.0, 1.0, 1.0 / 148.0)] float Level148 { get; set; }
    [VstRangeParameter(149, 0.0, 1.0, 1.0 / 149.0)] float Level149 { get; set; }
    [VstRangeParameter(150, 0.0, 1.0, 1.0 / 150.0)] float Level150 { get; set; }
    [VstRangeParameter(151, 0.0, 1.0, 1.0 / 151.0)] float Level151 { get; set; }
    [VstRangeParameter(152, 0.0, 1.0, 1.0 / 152.0)] float Level152 { get; set; }
    [VstRangeParameter(153, 0.0, 1.0, 1.0 / 153.0)] float Level153 { get; set; }
    [VstRangeParameter(154, 0.0, 1.0, 1.0 / 154.0)] float Level154 { get; set; }
    [VstRangeParameter(155, 0.0, 1.0, 1.0 / 155.0)] float Level155 { get; set; }
    [VstRangeParameter(156, 0.0, 1.0, 1.0 / 156.0)] float Level156 { get; set; }
    [VstRangeParameter(157, 0.0, 1.0, 1.0 / 157.0)] float Level157 { get; set; }
    [VstRangeParameter(158, 0.0, 1.0, 1.0 / 158.0)] float Level158 { get; set; }
    [VstRangeParameter(159, 0.0, 1.0, 1.0 / 159.0)] float Level159 { get; set; }
    [VstRangeParameter(160, 0.0, 1.0, 1.0 / 160.0)] float Level160 { get; set; }
    [VstRangeParameter(161, 0.0, 1.0, 1.0 / 161.0)] float Level161 { get; set; }
    [VstRangeParameter(162, 0.0, 1.0, 1.0 / 162.0)] float Level162 { get; set; }
    [VstRangeParameter(163, 0.0, 1.0, 1.0 / 163.0)] float Level163 { get; set; }
    [VstRangeParameter(164, 0.0, 1.0, 1.0 / 164.0)] float Level164 { get; set; }
    [VstRangeParameter(165, 0.0, 1.0, 1.0 / 165.0)] float Level165 { get; set; }
    [VstRangeParameter(166, 0.0, 1.0, 1.0 / 166.0)] float Level166 { get; set; }
    [VstRangeParameter(167, 0.0, 1.0, 1.0 / 167.0)] float Level167 { get; set; }
    [VstRangeParameter(168, 0.0, 1.0, 1.0 / 168.0)] float Level168 { get; set; }
    [VstRangeParameter(169, 0.0, 1.0, 1.0 / 169.0)] float Level169 { get; set; }
    [VstRangeParameter(170, 0.0, 1.0, 1.0 / 170.0)] float Level170 { get; set; }
    [VstRangeParameter(171, 0.0, 1.0, 1.0 / 171.0)] float Level171 { get; set; }
    [VstRangeParameter(172, 0.0, 1.0, 1.0 / 172.0)] float Level172 { get; set; }
    [VstRangeParameter(173, 0.0, 1.0, 1.0 / 173.0)] float Level173 { get; set; }
    [VstRangeParameter(174, 0.0, 1.0, 1.0 / 174.0)] float Level174 { get; set; }
    [VstRangeParameter(175, 0.0, 1.0, 1.0 / 175.0)] float Level175 { get; set; }
    [VstRangeParameter(176, 0.0, 1.0, 1.0 / 176.0)] float Level176 { get; set; }
    [VstRangeParameter(177, 0.0, 1.0, 1.0 / 177.0)] float Level177 { get; set; }
    [VstRangeParameter(178, 0.0, 1.0, 1.0 / 178.0)] float Level178 { get; set; }
    [VstRangeParameter(179, 0.0, 1.0, 1.0 / 179.0)] float Level179 { get; set; }
    [VstRangeParameter(180, 0.0, 1.0, 1.0 / 180.0)] float Level180 { get; set; }
    [VstRangeParameter(181, 0.0, 1.0, 1.0 / 181.0)] float Level181 { get; set; }
    [VstRangeParameter(182, 0.0, 1.0, 1.0 / 182.0)] float Level182 { get; set; }
    [VstRangeParameter(183, 0.0, 1.0, 1.0 / 183.0)] float Level183 { get; set; }
    [VstRangeParameter(184, 0.0, 1.0, 1.0 / 184.0)] float Level184 { get; set; }
    [VstRangeParameter(185, 0.0, 1.0, 1.0 / 185.0)] float Level185 { get; set; }
    [VstRangeParameter(186, 0.0, 1.0, 1.0 / 186.0)] float Level186 { get; set; }
    [VstRangeParameter(187, 0.0, 1.0, 1.0 / 187.0)] float Level187 { get; set; }
    [VstRangeParameter(188, 0.0, 1.0, 1.0 / 188.0)] float Level188 { get; set; }
    [VstRangeParameter(189, 0.0, 1.0, 1.0 / 189.0)] float Level189 { get; set; }
    [VstRangeParameter(190, 0.0, 1.0, 1.0 / 190.0)] float Level190 { get; set; }
    [VstRangeParameter(191, 0.0, 1.0, 1.0 / 191.0)] float Level191 { get; set; }
    [VstRangeParameter(192, 0.0, 1.0, 1.0 / 192.0)] float Level192 { get; set; }
    [VstRangeParameter(193, 0.0, 1.0, 1.0 / 193.0)] float Level193 { get; set; }
    [VstRangeParameter(194, 0.0, 1.0, 1.0 / 194.0)] float Level194 { get; set; }
    [VstRangeParameter(195, 0.0, 1.0, 1.0 / 195.0)] float Level195 { get; set; }
    [VstRangeParameter(196, 0.0, 1.0, 1.0 / 196.0)] float Level196 { get; set; }
    [VstRangeParameter(197, 0.0, 1.0, 1.0 / 197.0)] float Level197 { get; set; }
    [VstRangeParameter(198, 0.0, 1.0, 1.0 / 198.0)] float Level198 { get; set; }
    [VstRangeParameter(199, 0.0, 1.0, 1.0 / 199.0)] float Level199 { get; set; }
    [VstRangeParameter(200, 0.0, 1.0, 1.0 / 200.0)] float Level200 { get; set; }
    [VstRangeParameter(201, 0.0, 1.0, 1.0 / 201.0)] float Level201 { get; set; }
    [VstRangeParameter(202, 0.0, 1.0, 1.0 / 202.0)] float Level202 { get; set; }
    [VstRangeParameter(203, 0.0, 1.0, 1.0 / 203.0)] float Level203 { get; set; }
    [VstRangeParameter(204, 0.0, 1.0, 1.0 / 204.0)] float Level204 { get; set; }
    [VstRangeParameter(205, 0.0, 1.0, 1.0 / 205.0)] float Level205 { get; set; }
    [VstRangeParameter(206, 0.0, 1.0, 1.0 / 206.0)] float Level206 { get; set; }
    [VstRangeParameter(207, 0.0, 1.0, 1.0 / 207.0)] float Level207 { get; set; }
    [VstRangeParameter(208, 0.0, 1.0, 1.0 / 208.0)] float Level208 { get; set; }
    [VstRangeParameter(209, 0.0, 1.0, 1.0 / 209.0)] float Level209 { get; set; }
    [VstRangeParameter(210, 0.0, 1.0, 1.0 / 210.0)] float Level210 { get; set; }
    [VstRangeParameter(211, 0.0, 1.0, 1.0 / 211.0)] float Level211 { get; set; }
    [VstRangeParameter(212, 0.0, 1.0, 1.0 / 212.0)] float Level212 { get; set; }
    [VstRangeParameter(213, 0.0, 1.0, 1.0 / 213.0)] float Level213 { get; set; }
    [VstRangeParameter(214, 0.0, 1.0, 1.0 / 214.0)] float Level214 { get; set; }
    [VstRangeParameter(215, 0.0, 1.0, 1.0 / 215.0)] float Level215 { get; set; }
    [VstRangeParameter(216, 0.0, 1.0, 1.0 / 216.0)] float Level216 { get; set; }
    [VstRangeParameter(217, 0.0, 1.0, 1.0 / 217.0)] float Level217 { get; set; }
    [VstRangeParameter(218, 0.0, 1.0, 1.0 / 218.0)] float Level218 { get; set; }
    [VstRangeParameter(219, 0.0, 1.0, 1.0 / 219.0)] float Level219 { get; set; }
    [VstRangeParameter(220, 0.0, 1.0, 1.0 / 220.0)] float Level220 { get; set; }
    [VstRangeParameter(221, 0.0, 1.0, 1.0 / 221.0)] float Level221 { get; set; }
    [VstRangeParameter(222, 0.0, 1.0, 1.0 / 222.0)] float Level222 { get; set; }
    [VstRangeParameter(223, 0.0, 1.0, 1.0 / 223.0)] float Level223 { get; set; }
    [VstRangeParameter(224, 0.0, 1.0, 1.0 / 224.0)] float Level224 { get; set; }
    [VstRangeParameter(225, 0.0, 1.0, 1.0 / 225.0)] float Level225 { get; set; }
    [VstRangeParameter(226, 0.0, 1.0, 1.0 / 226.0)] float Level226 { get; set; }
    [VstRangeParameter(227, 0.0, 1.0, 1.0 / 227.0)] float Level227 { get; set; }
    [VstRangeParameter(228, 0.0, 1.0, 1.0 / 228.0)] float Level228 { get; set; }
    [VstRangeParameter(229, 0.0, 1.0, 1.0 / 229.0)] float Level229 { get; set; }
    [VstRangeParameter(230, 0.0, 1.0, 1.0 / 230.0)] float Level230 { get; set; }
    [VstRangeParameter(231, 0.0, 1.0, 1.0 / 231.0)] float Level231 { get; set; }
    [VstRangeParameter(232, 0.0, 1.0, 1.0 / 232.0)] float Level232 { get; set; }
    [VstRangeParameter(233, 0.0, 1.0, 1.0 / 233.0)] float Level233 { get; set; }
    [VstRangeParameter(234, 0.0, 1.0, 1.0 / 234.0)] float Level234 { get; set; }
    [VstRangeParameter(235, 0.0, 1.0, 1.0 / 235.0)] float Level235 { get; set; }
    [VstRangeParameter(236, 0.0, 1.0, 1.0 / 236.0)] float Level236 { get; set; }
    [VstRangeParameter(237, 0.0, 1.0, 1.0 / 237.0)] float Level237 { get; set; }
    [VstRangeParameter(238, 0.0, 1.0, 1.0 / 238.0)] float Level238 { get; set; }
    [VstRangeParameter(239, 0.0, 1.0, 1.0 / 239.0)] float Level239 { get; set; }
    [VstRangeParameter(240, 0.0, 1.0, 1.0 / 240.0)] float Level240 { get; set; }
    [VstRangeParameter(241, 0.0, 1.0, 1.0 / 241.0)] float Level241 { get; set; }
    [VstRangeParameter(242, 0.0, 1.0, 1.0 / 242.0)] float Level242 { get; set; }
    [VstRangeParameter(243, 0.0, 1.0, 1.0 / 243.0)] float Level243 { get; set; }
    [VstRangeParameter(244, 0.0, 1.0, 1.0 / 244.0)] float Level244 { get; set; }
    [VstRangeParameter(245, 0.0, 1.0, 1.0 / 245.0)] float Level245 { get; set; }
    [VstRangeParameter(246, 0.0, 1.0, 1.0 / 246.0)] float Level246 { get; set; }
    [VstRangeParameter(247, 0.0, 1.0, 1.0 / 247.0)] float Level247 { get; set; }
    [VstRangeParameter(248, 0.0, 1.0, 1.0 / 248.0)] float Level248 { get; set; }
    [VstRangeParameter(249, 0.0, 1.0, 1.0 / 249.0)] float Level249 { get; set; }
    [VstRangeParameter(250, 0.0, 1.0, 1.0 / 250.0)] float Level250 { get; set; }
    [VstRangeParameter(251, 0.0, 1.0, 1.0 / 251.0)] float Level251 { get; set; }
    [VstRangeParameter(252, 0.0, 1.0, 1.0 / 252.0)] float Level252 { get; set; }
    [VstRangeParameter(253, 0.0, 1.0, 1.0 / 253.0)] float Level253 { get; set; }
    [VstRangeParameter(254, 0.0, 1.0, 1.0 / 254.0)] float Level254 { get; set; }
    [VstRangeParameter(255, 0.0, 1.0, 1.0 / 255.0)] float Level255 { get; set; }
    [VstRangeParameter(256, 0.0, 1.0, 1.0 / 256.0)] float Level256 { get; set; }

    [VstRangeParameter(300, 1, 256, 0)]
    int FilterCutoff { get; set; }

    [VstRangeParameter(301, -1.0, 1.0, 0.0)]
    float FilterLevel { get; set; }

    [VstRangeParameter(302, 0.0, 64.0, 6.0)]
    float FilterWidth { get; set; }

    [VstRangeParameter(303, -1.0, 1.0, 0.0)]
    float FilterMode { get; set; }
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
}

public interface IChannelTuningUnit
{
    [VstRangeParameter(0, 0.0, 128.0, 0.0, Flags = VstParameterFlags.IsHidden)] double Pitch000 { get; set; }
    [VstRangeParameter(1, 0.0, 128.0, 1.0, Flags = VstParameterFlags.IsHidden)] double Pitch001 { get; set; }
    [VstRangeParameter(2, 0.0, 128.0, 2.0, Flags = VstParameterFlags.IsHidden)] double Pitch002 { get; set; }
    [VstRangeParameter(3, 0.0, 128.0, 3.0, Flags = VstParameterFlags.IsHidden)] double Pitch003 { get; set; }
    [VstRangeParameter(4, 0.0, 128.0, 4.0, Flags = VstParameterFlags.IsHidden)] double Pitch004 { get; set; }
    [VstRangeParameter(5, 0.0, 128.0, 5.0, Flags = VstParameterFlags.IsHidden)] double Pitch005 { get; set; }
    [VstRangeParameter(6, 0.0, 128.0, 6.0, Flags = VstParameterFlags.IsHidden)] double Pitch006 { get; set; }
    [VstRangeParameter(7, 0.0, 128.0, 7.0, Flags = VstParameterFlags.IsHidden)] double Pitch007 { get; set; }
    [VstRangeParameter(8, 0.0, 128.0, 8.0, Flags = VstParameterFlags.IsHidden)] double Pitch008 { get; set; }
    [VstRangeParameter(9, 0.0, 128.0, 9.0, Flags = VstParameterFlags.IsHidden)] double Pitch009 { get; set; }
    [VstRangeParameter(10, 0.0, 128.0, 10.0, Flags = VstParameterFlags.IsHidden)] double Pitch010 { get; set; }
    [VstRangeParameter(11, 0.0, 128.0, 11.0, Flags = VstParameterFlags.IsHidden)] double Pitch011 { get; set; }
    [VstRangeParameter(12, 0.0, 128.0, 12.0, Flags = VstParameterFlags.IsHidden)] double Pitch012 { get; set; }
    [VstRangeParameter(13, 0.0, 128.0, 13.0, Flags = VstParameterFlags.IsHidden)] double Pitch013 { get; set; }
    [VstRangeParameter(14, 0.0, 128.0, 14.0, Flags = VstParameterFlags.IsHidden)] double Pitch014 { get; set; }
    [VstRangeParameter(15, 0.0, 128.0, 15.0, Flags = VstParameterFlags.IsHidden)] double Pitch015 { get; set; }
    [VstRangeParameter(16, 0.0, 128.0, 16.0, Flags = VstParameterFlags.IsHidden)] double Pitch016 { get; set; }
    [VstRangeParameter(17, 0.0, 128.0, 17.0, Flags = VstParameterFlags.IsHidden)] double Pitch017 { get; set; }
    [VstRangeParameter(18, 0.0, 128.0, 18.0, Flags = VstParameterFlags.IsHidden)] double Pitch018 { get; set; }
    [VstRangeParameter(19, 0.0, 128.0, 19.0, Flags = VstParameterFlags.IsHidden)] double Pitch019 { get; set; }
    [VstRangeParameter(20, 0.0, 128.0, 20.0, Flags = VstParameterFlags.IsHidden)] double Pitch020 { get; set; }
    [VstRangeParameter(21, 0.0, 128.0, 21.0, Flags = VstParameterFlags.IsHidden)] double Pitch021 { get; set; }
    [VstRangeParameter(22, 0.0, 128.0, 22.0, Flags = VstParameterFlags.IsHidden)] double Pitch022 { get; set; }
    [VstRangeParameter(23, 0.0, 128.0, 23.0, Flags = VstParameterFlags.IsHidden)] double Pitch023 { get; set; }
    [VstRangeParameter(24, 0.0, 128.0, 24.0, Flags = VstParameterFlags.IsHidden)] double Pitch024 { get; set; }
    [VstRangeParameter(25, 0.0, 128.0, 25.0, Flags = VstParameterFlags.IsHidden)] double Pitch025 { get; set; }
    [VstRangeParameter(26, 0.0, 128.0, 26.0, Flags = VstParameterFlags.IsHidden)] double Pitch026 { get; set; }
    [VstRangeParameter(27, 0.0, 128.0, 27.0, Flags = VstParameterFlags.IsHidden)] double Pitch027 { get; set; }
    [VstRangeParameter(28, 0.0, 128.0, 28.0, Flags = VstParameterFlags.IsHidden)] double Pitch028 { get; set; }
    [VstRangeParameter(29, 0.0, 128.0, 29.0, Flags = VstParameterFlags.IsHidden)] double Pitch029 { get; set; }
    [VstRangeParameter(30, 0.0, 128.0, 30.0, Flags = VstParameterFlags.IsHidden)] double Pitch030 { get; set; }
    [VstRangeParameter(31, 0.0, 128.0, 31.0, Flags = VstParameterFlags.IsHidden)] double Pitch031 { get; set; }
    [VstRangeParameter(32, 0.0, 128.0, 32.0, Flags = VstParameterFlags.IsHidden)] double Pitch032 { get; set; }
    [VstRangeParameter(33, 0.0, 128.0, 33.0, Flags = VstParameterFlags.IsHidden)] double Pitch033 { get; set; }
    [VstRangeParameter(34, 0.0, 128.0, 34.0, Flags = VstParameterFlags.IsHidden)] double Pitch034 { get; set; }
    [VstRangeParameter(35, 0.0, 128.0, 35.0, Flags = VstParameterFlags.IsHidden)] double Pitch035 { get; set; }
    [VstRangeParameter(36, 0.0, 128.0, 36.0, Flags = VstParameterFlags.IsHidden)] double Pitch036 { get; set; }
    [VstRangeParameter(37, 0.0, 128.0, 37.0, Flags = VstParameterFlags.IsHidden)] double Pitch037 { get; set; }
    [VstRangeParameter(38, 0.0, 128.0, 38.0, Flags = VstParameterFlags.IsHidden)] double Pitch038 { get; set; }
    [VstRangeParameter(39, 0.0, 128.0, 39.0, Flags = VstParameterFlags.IsHidden)] double Pitch039 { get; set; }
    [VstRangeParameter(40, 0.0, 128.0, 40.0, Flags = VstParameterFlags.IsHidden)] double Pitch040 { get; set; }
    [VstRangeParameter(41, 0.0, 128.0, 41.0, Flags = VstParameterFlags.IsHidden)] double Pitch041 { get; set; }
    [VstRangeParameter(42, 0.0, 128.0, 42.0, Flags = VstParameterFlags.IsHidden)] double Pitch042 { get; set; }
    [VstRangeParameter(43, 0.0, 128.0, 43.0, Flags = VstParameterFlags.IsHidden)] double Pitch043 { get; set; }
    [VstRangeParameter(44, 0.0, 128.0, 44.0, Flags = VstParameterFlags.IsHidden)] double Pitch044 { get; set; }
    [VstRangeParameter(45, 0.0, 128.0, 45.0, Flags = VstParameterFlags.IsHidden)] double Pitch045 { get; set; }
    [VstRangeParameter(46, 0.0, 128.0, 46.0, Flags = VstParameterFlags.IsHidden)] double Pitch046 { get; set; }
    [VstRangeParameter(47, 0.0, 128.0, 47.0, Flags = VstParameterFlags.IsHidden)] double Pitch047 { get; set; }
    [VstRangeParameter(48, 0.0, 128.0, 48.0, Flags = VstParameterFlags.IsHidden)] double Pitch048 { get; set; }
    [VstRangeParameter(49, 0.0, 128.0, 49.0, Flags = VstParameterFlags.IsHidden)] double Pitch049 { get; set; }
    [VstRangeParameter(50, 0.0, 128.0, 50.0, Flags = VstParameterFlags.IsHidden)] double Pitch050 { get; set; }
    [VstRangeParameter(51, 0.0, 128.0, 51.0, Flags = VstParameterFlags.IsHidden)] double Pitch051 { get; set; }
    [VstRangeParameter(52, 0.0, 128.0, 52.0, Flags = VstParameterFlags.IsHidden)] double Pitch052 { get; set; }
    [VstRangeParameter(53, 0.0, 128.0, 53.0, Flags = VstParameterFlags.IsHidden)] double Pitch053 { get; set; }
    [VstRangeParameter(54, 0.0, 128.0, 54.0, Flags = VstParameterFlags.IsHidden)] double Pitch054 { get; set; }
    [VstRangeParameter(55, 0.0, 128.0, 55.0, Flags = VstParameterFlags.IsHidden)] double Pitch055 { get; set; }
    [VstRangeParameter(56, 0.0, 128.0, 56.0, Flags = VstParameterFlags.IsHidden)] double Pitch056 { get; set; }
    [VstRangeParameter(57, 0.0, 128.0, 57.0, Flags = VstParameterFlags.IsHidden)] double Pitch057 { get; set; }
    [VstRangeParameter(58, 0.0, 128.0, 58.0, Flags = VstParameterFlags.IsHidden)] double Pitch058 { get; set; }
    [VstRangeParameter(59, 0.0, 128.0, 59.0, Flags = VstParameterFlags.IsHidden)] double Pitch059 { get; set; }
    [VstRangeParameter(60, 0.0, 128.0, 60.0, Flags = VstParameterFlags.IsHidden)] double Pitch060 { get; set; }
    [VstRangeParameter(61, 0.0, 128.0, 61.0, Flags = VstParameterFlags.IsHidden)] double Pitch061 { get; set; }
    [VstRangeParameter(62, 0.0, 128.0, 62.0, Flags = VstParameterFlags.IsHidden)] double Pitch062 { get; set; }
    [VstRangeParameter(63, 0.0, 128.0, 63.0, Flags = VstParameterFlags.IsHidden)] double Pitch063 { get; set; }
    [VstRangeParameter(64, 0.0, 128.0, 64.0, Flags = VstParameterFlags.IsHidden)] double Pitch064 { get; set; }
    [VstRangeParameter(65, 0.0, 128.0, 65.0, Flags = VstParameterFlags.IsHidden)] double Pitch065 { get; set; }
    [VstRangeParameter(66, 0.0, 128.0, 66.0, Flags = VstParameterFlags.IsHidden)] double Pitch066 { get; set; }
    [VstRangeParameter(67, 0.0, 128.0, 67.0, Flags = VstParameterFlags.IsHidden)] double Pitch067 { get; set; }
    [VstRangeParameter(68, 0.0, 128.0, 68.0, Flags = VstParameterFlags.IsHidden)] double Pitch068 { get; set; }
    [VstRangeParameter(69, 0.0, 128.0, 69.0, Flags = VstParameterFlags.IsHidden)] double Pitch069 { get; set; }
    [VstRangeParameter(70, 0.0, 128.0, 70.0, Flags = VstParameterFlags.IsHidden)] double Pitch070 { get; set; }
    [VstRangeParameter(71, 0.0, 128.0, 71.0, Flags = VstParameterFlags.IsHidden)] double Pitch071 { get; set; }
    [VstRangeParameter(72, 0.0, 128.0, 72.0, Flags = VstParameterFlags.IsHidden)] double Pitch072 { get; set; }
    [VstRangeParameter(73, 0.0, 128.0, 73.0, Flags = VstParameterFlags.IsHidden)] double Pitch073 { get; set; }
    [VstRangeParameter(74, 0.0, 128.0, 74.0, Flags = VstParameterFlags.IsHidden)] double Pitch074 { get; set; }
    [VstRangeParameter(75, 0.0, 128.0, 75.0, Flags = VstParameterFlags.IsHidden)] double Pitch075 { get; set; }
    [VstRangeParameter(76, 0.0, 128.0, 76.0, Flags = VstParameterFlags.IsHidden)] double Pitch076 { get; set; }
    [VstRangeParameter(77, 0.0, 128.0, 77.0, Flags = VstParameterFlags.IsHidden)] double Pitch077 { get; set; }
    [VstRangeParameter(78, 0.0, 128.0, 78.0, Flags = VstParameterFlags.IsHidden)] double Pitch078 { get; set; }
    [VstRangeParameter(79, 0.0, 128.0, 79.0, Flags = VstParameterFlags.IsHidden)] double Pitch079 { get; set; }
    [VstRangeParameter(80, 0.0, 128.0, 80.0, Flags = VstParameterFlags.IsHidden)] double Pitch080 { get; set; }
    [VstRangeParameter(81, 0.0, 128.0, 81.0, Flags = VstParameterFlags.IsHidden)] double Pitch081 { get; set; }
    [VstRangeParameter(82, 0.0, 128.0, 82.0, Flags = VstParameterFlags.IsHidden)] double Pitch082 { get; set; }
    [VstRangeParameter(83, 0.0, 128.0, 83.0, Flags = VstParameterFlags.IsHidden)] double Pitch083 { get; set; }
    [VstRangeParameter(84, 0.0, 128.0, 84.0, Flags = VstParameterFlags.IsHidden)] double Pitch084 { get; set; }
    [VstRangeParameter(85, 0.0, 128.0, 85.0, Flags = VstParameterFlags.IsHidden)] double Pitch085 { get; set; }
    [VstRangeParameter(86, 0.0, 128.0, 86.0, Flags = VstParameterFlags.IsHidden)] double Pitch086 { get; set; }
    [VstRangeParameter(87, 0.0, 128.0, 87.0, Flags = VstParameterFlags.IsHidden)] double Pitch087 { get; set; }
    [VstRangeParameter(88, 0.0, 128.0, 88.0, Flags = VstParameterFlags.IsHidden)] double Pitch088 { get; set; }
    [VstRangeParameter(89, 0.0, 128.0, 89.0, Flags = VstParameterFlags.IsHidden)] double Pitch089 { get; set; }
    [VstRangeParameter(90, 0.0, 128.0, 90.0, Flags = VstParameterFlags.IsHidden)] double Pitch090 { get; set; }
    [VstRangeParameter(91, 0.0, 128.0, 91.0, Flags = VstParameterFlags.IsHidden)] double Pitch091 { get; set; }
    [VstRangeParameter(92, 0.0, 128.0, 92.0, Flags = VstParameterFlags.IsHidden)] double Pitch092 { get; set; }
    [VstRangeParameter(93, 0.0, 128.0, 93.0, Flags = VstParameterFlags.IsHidden)] double Pitch093 { get; set; }
    [VstRangeParameter(94, 0.0, 128.0, 94.0, Flags = VstParameterFlags.IsHidden)] double Pitch094 { get; set; }
    [VstRangeParameter(95, 0.0, 128.0, 95.0, Flags = VstParameterFlags.IsHidden)] double Pitch095 { get; set; }
    [VstRangeParameter(96, 0.0, 128.0, 96.0, Flags = VstParameterFlags.IsHidden)] double Pitch096 { get; set; }
    [VstRangeParameter(97, 0.0, 128.0, 97.0, Flags = VstParameterFlags.IsHidden)] double Pitch097 { get; set; }
    [VstRangeParameter(98, 0.0, 128.0, 98.0, Flags = VstParameterFlags.IsHidden)] double Pitch098 { get; set; }
    [VstRangeParameter(99, 0.0, 128.0, 99.0, Flags = VstParameterFlags.IsHidden)] double Pitch099 { get; set; }
    [VstRangeParameter(100, 0.0, 128.0, 100.0, Flags = VstParameterFlags.IsHidden)] double Pitch100 { get; set; }
    [VstRangeParameter(101, 0.0, 128.0, 101.0, Flags = VstParameterFlags.IsHidden)] double Pitch101 { get; set; }
    [VstRangeParameter(102, 0.0, 128.0, 102.0, Flags = VstParameterFlags.IsHidden)] double Pitch102 { get; set; }
    [VstRangeParameter(103, 0.0, 128.0, 103.0, Flags = VstParameterFlags.IsHidden)] double Pitch103 { get; set; }
    [VstRangeParameter(104, 0.0, 128.0, 104.0, Flags = VstParameterFlags.IsHidden)] double Pitch104 { get; set; }
    [VstRangeParameter(105, 0.0, 128.0, 105.0, Flags = VstParameterFlags.IsHidden)] double Pitch105 { get; set; }
    [VstRangeParameter(106, 0.0, 128.0, 106.0, Flags = VstParameterFlags.IsHidden)] double Pitch106 { get; set; }
    [VstRangeParameter(107, 0.0, 128.0, 107.0, Flags = VstParameterFlags.IsHidden)] double Pitch107 { get; set; }
    [VstRangeParameter(108, 0.0, 128.0, 108.0, Flags = VstParameterFlags.IsHidden)] double Pitch108 { get; set; }
    [VstRangeParameter(109, 0.0, 128.0, 109.0, Flags = VstParameterFlags.IsHidden)] double Pitch109 { get; set; }
    [VstRangeParameter(110, 0.0, 128.0, 110.0, Flags = VstParameterFlags.IsHidden)] double Pitch110 { get; set; }
    [VstRangeParameter(111, 0.0, 128.0, 111.0, Flags = VstParameterFlags.IsHidden)] double Pitch111 { get; set; }
    [VstRangeParameter(112, 0.0, 128.0, 112.0, Flags = VstParameterFlags.IsHidden)] double Pitch112 { get; set; }
    [VstRangeParameter(113, 0.0, 128.0, 113.0, Flags = VstParameterFlags.IsHidden)] double Pitch113 { get; set; }
    [VstRangeParameter(114, 0.0, 128.0, 114.0, Flags = VstParameterFlags.IsHidden)] double Pitch114 { get; set; }
    [VstRangeParameter(115, 0.0, 128.0, 115.0, Flags = VstParameterFlags.IsHidden)] double Pitch115 { get; set; }
    [VstRangeParameter(116, 0.0, 128.0, 116.0, Flags = VstParameterFlags.IsHidden)] double Pitch116 { get; set; }
    [VstRangeParameter(117, 0.0, 128.0, 117.0, Flags = VstParameterFlags.IsHidden)] double Pitch117 { get; set; }
    [VstRangeParameter(118, 0.0, 128.0, 118.0, Flags = VstParameterFlags.IsHidden)] double Pitch118 { get; set; }
    [VstRangeParameter(119, 0.0, 128.0, 119.0, Flags = VstParameterFlags.IsHidden)] double Pitch119 { get; set; }
    [VstRangeParameter(120, 0.0, 128.0, 120.0, Flags = VstParameterFlags.IsHidden)] double Pitch120 { get; set; }
    [VstRangeParameter(121, 0.0, 128.0, 121.0, Flags = VstParameterFlags.IsHidden)] double Pitch121 { get; set; }
    [VstRangeParameter(122, 0.0, 128.0, 122.0, Flags = VstParameterFlags.IsHidden)] double Pitch122 { get; set; }
    [VstRangeParameter(123, 0.0, 128.0, 123.0, Flags = VstParameterFlags.IsHidden)] double Pitch123 { get; set; }
    [VstRangeParameter(124, 0.0, 128.0, 124.0, Flags = VstParameterFlags.IsHidden)] double Pitch124 { get; set; }
    [VstRangeParameter(125, 0.0, 128.0, 125.0, Flags = VstParameterFlags.IsHidden)] double Pitch125 { get; set; }
    [VstRangeParameter(126, 0.0, 128.0, 126.0, Flags = VstParameterFlags.IsHidden)] double Pitch126 { get; set; }
    [VstRangeParameter(127, 0.0, 128.0, 127.0, Flags = VstParameterFlags.IsHidden)] double Pitch127 { get; set; }
}