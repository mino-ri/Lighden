using System.Runtime.Intrinsics;
using Lighden.Metadata;

namespace Lighden.Core;

public static class LighdenModelExtensions
{
    [AudioTiming]
    public static IChannelTuningUnit Channel(this ITuningUnit unit, int index)
    {
        return index switch
        {
            1 => unit.Channel2,
            2 => unit.Channel3,
            3 => unit.Channel4,
            4 => unit.Channel5,
            5 => unit.Channel6,
            6 => unit.Channel7,
            7 => unit.Channel8,
            8 => unit.Channel9,
            9 => unit.Channel10,
            10 => unit.Channel11,
            11 => unit.Channel12,
            12 => unit.Channel13,
            13 => unit.Channel14,
            14 => unit.Channel15,
            15 => unit.Channel16,
            _ => unit.Channel1,
        };
    }

    /// <summary>MIDI ノートに適用するピッチを取得します。MPE モードではチャンネル 1 のチューニングを全チャンネルに適用します。</summary>
    [AudioTiming]
    public static double GetNotePitch(this ITuningUnit unit, in MidiNote note)
    {
        var channelIndex = unit.Mpe.MpeMode ? 0 : note.Channel;
        return unit.Channel(channelIndex).GetPitch(note.Pitch) + note.Tuning * 0.01;
    }

    /// <summary>MPE モードのメンバーチャンネルのピッチベンドを取得します。</summary>
    /// <param name="unit">取得元のユニット。</param>
    /// <param name="channelIndex">0 から始まるチャンネル番号。マスターチャンネル (0) では 0 を返します。</param>
    [EventTiming]
    public static double GetMemberPitchBend(this IMpeUnit unit, int channelIndex)
    {
        return channelIndex switch
        {
            1 => unit.PitchBendChannel2,
            2 => unit.PitchBendChannel3,
            3 => unit.PitchBendChannel4,
            4 => unit.PitchBendChannel5,
            5 => unit.PitchBendChannel6,
            6 => unit.PitchBendChannel7,
            7 => unit.PitchBendChannel8,
            8 => unit.PitchBendChannel9,
            9 => unit.PitchBendChannel10,
            10 => unit.PitchBendChannel11,
            11 => unit.PitchBendChannel12,
            12 => unit.PitchBendChannel13,
            13 => unit.PitchBendChannel14,
            14 => unit.PitchBendChannel15,
            15 => unit.PitchBendChannel16,
            _ => 0.0,
        };
    }

    [AudioTiming]
    public static double GetPitch(this IChannelTuningUnit unit, int index)
    {
        return index switch
        {
            0 => unit.Pitch000,
            1 => unit.Pitch001,
            2 => unit.Pitch002,
            3 => unit.Pitch003,
            4 => unit.Pitch004,
            5 => unit.Pitch005,
            6 => unit.Pitch006,
            7 => unit.Pitch007,
            8 => unit.Pitch008,
            9 => unit.Pitch009,
            10 => unit.Pitch010,
            11 => unit.Pitch011,
            12 => unit.Pitch012,
            13 => unit.Pitch013,
            14 => unit.Pitch014,
            15 => unit.Pitch015,
            16 => unit.Pitch016,
            17 => unit.Pitch017,
            18 => unit.Pitch018,
            19 => unit.Pitch019,
            20 => unit.Pitch020,
            21 => unit.Pitch021,
            22 => unit.Pitch022,
            23 => unit.Pitch023,
            24 => unit.Pitch024,
            25 => unit.Pitch025,
            26 => unit.Pitch026,
            27 => unit.Pitch027,
            28 => unit.Pitch028,
            29 => unit.Pitch029,
            30 => unit.Pitch030,
            31 => unit.Pitch031,
            32 => unit.Pitch032,
            33 => unit.Pitch033,
            34 => unit.Pitch034,
            35 => unit.Pitch035,
            36 => unit.Pitch036,
            37 => unit.Pitch037,
            38 => unit.Pitch038,
            39 => unit.Pitch039,
            40 => unit.Pitch040,
            41 => unit.Pitch041,
            42 => unit.Pitch042,
            43 => unit.Pitch043,
            44 => unit.Pitch044,
            45 => unit.Pitch045,
            46 => unit.Pitch046,
            47 => unit.Pitch047,
            48 => unit.Pitch048,
            49 => unit.Pitch049,
            50 => unit.Pitch050,
            51 => unit.Pitch051,
            52 => unit.Pitch052,
            53 => unit.Pitch053,
            54 => unit.Pitch054,
            55 => unit.Pitch055,
            56 => unit.Pitch056,
            57 => unit.Pitch057,
            58 => unit.Pitch058,
            59 => unit.Pitch059,
            60 => unit.Pitch060,
            61 => unit.Pitch061,
            62 => unit.Pitch062,
            63 => unit.Pitch063,
            64 => unit.Pitch064,
            65 => unit.Pitch065,
            66 => unit.Pitch066,
            67 => unit.Pitch067,
            68 => unit.Pitch068,
            69 => unit.Pitch069,
            70 => unit.Pitch070,
            71 => unit.Pitch071,
            72 => unit.Pitch072,
            73 => unit.Pitch073,
            74 => unit.Pitch074,
            75 => unit.Pitch075,
            76 => unit.Pitch076,
            77 => unit.Pitch077,
            78 => unit.Pitch078,
            79 => unit.Pitch079,
            80 => unit.Pitch080,
            81 => unit.Pitch081,
            82 => unit.Pitch082,
            83 => unit.Pitch083,
            84 => unit.Pitch084,
            85 => unit.Pitch085,
            86 => unit.Pitch086,
            87 => unit.Pitch087,
            88 => unit.Pitch088,
            89 => unit.Pitch089,
            90 => unit.Pitch090,
            91 => unit.Pitch091,
            92 => unit.Pitch092,
            93 => unit.Pitch093,
            94 => unit.Pitch094,
            95 => unit.Pitch095,
            96 => unit.Pitch096,
            97 => unit.Pitch097,
            98 => unit.Pitch098,
            99 => unit.Pitch099,
            100 => unit.Pitch100,
            101 => unit.Pitch101,
            102 => unit.Pitch102,
            103 => unit.Pitch103,
            104 => unit.Pitch104,
            105 => unit.Pitch105,
            106 => unit.Pitch106,
            107 => unit.Pitch107,
            108 => unit.Pitch108,
            109 => unit.Pitch109,
            110 => unit.Pitch110,
            111 => unit.Pitch111,
            112 => unit.Pitch112,
            113 => unit.Pitch113,
            114 => unit.Pitch114,
            115 => unit.Pitch115,
            116 => unit.Pitch116,
            117 => unit.Pitch117,
            118 => unit.Pitch118,
            119 => unit.Pitch119,
            120 => unit.Pitch120,
            121 => unit.Pitch121,
            122 => unit.Pitch122,
            123 => unit.Pitch123,
            124 => unit.Pitch124,
            125 => unit.Pitch125,
            126 => unit.Pitch126,
            _ => unit.Pitch127,
        };
    }

    [EventTiming]
    public static void ReadPartials(this IOscillatorSpectrumUnit unit, Span<Vector256<float>> result)
    {
        result[0] = Vector256.Create(unit.Level001, unit.Level002, unit.Level003, unit.Level004, unit.Level005, unit.Level006, unit.Level007, unit.Level008);
        result[1] = Vector256.Create(unit.Level009, unit.Level010, unit.Level011, unit.Level012, unit.Level013, unit.Level014, unit.Level015, unit.Level016);
        result[2] = Vector256.Create(unit.Level017, unit.Level018, unit.Level019, unit.Level020, unit.Level021, unit.Level022, unit.Level023, unit.Level024);
        result[3] = Vector256.Create(unit.Level025, unit.Level026, unit.Level027, unit.Level028, unit.Level029, unit.Level030, unit.Level031, unit.Level032);
        result[4] = Vector256.Create(unit.Level033, unit.Level034, unit.Level035, unit.Level036, unit.Level037, unit.Level038, unit.Level039, unit.Level040);
        result[5] = Vector256.Create(unit.Level041, unit.Level042, unit.Level043, unit.Level044, unit.Level045, unit.Level046, unit.Level047, unit.Level048);
        result[6] = Vector256.Create(unit.Level049, unit.Level050, unit.Level051, unit.Level052, unit.Level053, unit.Level054, unit.Level055, unit.Level056);
        result[7] = Vector256.Create(unit.Level057, unit.Level058, unit.Level059, unit.Level060, unit.Level061, unit.Level062, unit.Level063, unit.Level064);
        result[8] = Vector256.Create(unit.Level065, unit.Level066, unit.Level067, unit.Level068, unit.Level069, unit.Level070, unit.Level071, unit.Level072);
        result[9] = Vector256.Create(unit.Level073, unit.Level074, unit.Level075, unit.Level076, unit.Level077, unit.Level078, unit.Level079, unit.Level080);
        result[10] = Vector256.Create(unit.Level081, unit.Level082, unit.Level083, unit.Level084, unit.Level085, unit.Level086, unit.Level087, unit.Level088);
        result[11] = Vector256.Create(unit.Level089, unit.Level090, unit.Level091, unit.Level092, unit.Level093, unit.Level094, unit.Level095, unit.Level096);
        result[12] = Vector256.Create(unit.Level097, unit.Level098, unit.Level099, unit.Level100, unit.Level101, unit.Level102, unit.Level103, unit.Level104);
        result[13] = Vector256.Create(unit.Level105, unit.Level106, unit.Level107, unit.Level108, unit.Level109, unit.Level110, unit.Level111, unit.Level112);
        result[14] = Vector256.Create(unit.Level113, unit.Level114, unit.Level115, unit.Level116, unit.Level117, unit.Level118, unit.Level119, unit.Level120);
        result[15] = Vector256.Create(unit.Level121, unit.Level122, unit.Level123, unit.Level124, unit.Level125, unit.Level126, unit.Level127, unit.Level128);
        result[16] = Vector256.Create(unit.Level129, unit.Level130, unit.Level131, unit.Level132, unit.Level133, unit.Level134, unit.Level135, unit.Level136);
        result[17] = Vector256.Create(unit.Level137, unit.Level138, unit.Level139, unit.Level140, unit.Level141, unit.Level142, unit.Level143, unit.Level144);
        result[18] = Vector256.Create(unit.Level145, unit.Level146, unit.Level147, unit.Level148, unit.Level149, unit.Level150, unit.Level151, unit.Level152);
        result[19] = Vector256.Create(unit.Level153, unit.Level154, unit.Level155, unit.Level156, unit.Level157, unit.Level158, unit.Level159, unit.Level160);
        result[20] = Vector256.Create(unit.Level161, unit.Level162, unit.Level163, unit.Level164, unit.Level165, unit.Level166, unit.Level167, unit.Level168);
        result[21] = Vector256.Create(unit.Level169, unit.Level170, unit.Level171, unit.Level172, unit.Level173, unit.Level174, unit.Level175, unit.Level176);
        result[22] = Vector256.Create(unit.Level177, unit.Level178, unit.Level179, unit.Level180, unit.Level181, unit.Level182, unit.Level183, unit.Level184);
        result[23] = Vector256.Create(unit.Level185, unit.Level186, unit.Level187, unit.Level188, unit.Level189, unit.Level190, unit.Level191, unit.Level192);
        result[24] = Vector256.Create(unit.Level193, unit.Level194, unit.Level195, unit.Level196, unit.Level197, unit.Level198, unit.Level199, unit.Level200);
        result[25] = Vector256.Create(unit.Level201, unit.Level202, unit.Level203, unit.Level204, unit.Level205, unit.Level206, unit.Level207, unit.Level208);
        result[26] = Vector256.Create(unit.Level209, unit.Level210, unit.Level211, unit.Level212, unit.Level213, unit.Level214, unit.Level215, unit.Level216);
        result[27] = Vector256.Create(unit.Level217, unit.Level218, unit.Level219, unit.Level220, unit.Level221, unit.Level222, unit.Level223, unit.Level224);
        result[28] = Vector256.Create(unit.Level225, unit.Level226, unit.Level227, unit.Level228, unit.Level229, unit.Level230, unit.Level231, unit.Level232);
        result[29] = Vector256.Create(unit.Level233, unit.Level234, unit.Level235, unit.Level236, unit.Level237, unit.Level238, unit.Level239, unit.Level240);
        result[30] = Vector256.Create(unit.Level241, unit.Level242, unit.Level243, unit.Level244, unit.Level245, unit.Level246, unit.Level247, unit.Level248);
        result[31] = Vector256.Create(unit.Level249, unit.Level250, unit.Level251, unit.Level252, unit.Level253, unit.Level254, unit.Level255, unit.Level256);
    }
}
