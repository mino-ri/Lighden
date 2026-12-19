using Lighden.Core;
using Lighden.View;
using static Lighden.Preset.PresetEditor;

namespace Lighden.Preset;

/// <summary>1 つのプリセットの定義。</summary>
/// <param name="Category">プリセットを置くフォルダー名。</param>
/// <param name="Name">プリセット名 (ファイル名)。</param>
/// <param name="Configure">既定値のモデルとテンプレートの設定に対して、プリセットのパラメーターを設定する処理。</param>
internal sealed record LighdenPreset(string Category, string Name, Action<LighdenModel, PresetTemplates> Configure)
{
    public string RelativePath => Path.Combine(Category, Name + ".vstpreset");

    /// <param name="model">プロセッサーの状態として保存するパラメーターを持つモデル。</param>
    /// <param name="templateSettingsA">コントローラーの状態として保存する、オシレーター A のテンプレートの設定。</param>
    /// <param name="templateSettingsB">コントローラーの状態として保存する、オシレーター B のテンプレートの設定。</param>
    public void Apply(LighdenModel model, TemplateSettings templateSettingsA, TemplateSettings templateSettingsB)
    {
        Configure(model, new PresetTemplates(model, templateSettingsA, templateSettingsB));
    }

    public override string ToString() => $"{Category}/{Name}";
}

/// <summary>テンプレートを適用する、1 つのオシレーターの partial とテンプレートの設定。</summary>
internal sealed record PresetTemplateTarget(OscillatorSpectrumUnitUnit Spectrum, TemplateSettings Settings);

/// <summary>プリセットでテンプレートを適用する、オシレーター A と B の対象。</summary>
internal sealed class PresetTemplates(LighdenModel model, TemplateSettings templateSettingsA, TemplateSettings templateSettingsB)
{
    public PresetTemplateTarget A { get; } = new(model.OscillatorSpectrumA, templateSettingsA);

    public PresetTemplateTarget B { get; } = new(model.OscillatorSpectrumB, templateSettingsB);
}

/// <summary>同梱するプリセットの一覧。</summary>
/// <remarks>
/// エンベロープの時間は秒で指定し、パラメーターの段階 (10^(値 / 20 - 3) 秒) に丸めて設定します。
/// A/B のバランスは 1 で A のみ、0 で B のみです。
/// </remarks>
internal static class LighdenPresets
{
    private const string Keys = "Keys";
    private const string MalletsAndBells = "Mallets & Bells";
    private const string Pads = "Pads";
    private const string Leads = "Leads";
    private const string BrassAndWinds = "Brass & Winds";
    private const string Basses = "Basses";
    private const string PercussionAndEffects = "Percussion & Effects";
    private const string Microtonal = "Microtonal";

    /// <summary>glide の最小値。ポリフォニック (8 音) になる。既定値の 0 はグライドなしのモノフォニック。</summary>
    private const int Polyphonic = -1;

    public static IReadOnlyList<LighdenPreset> All { get; } =
    [
        new(Keys, "Drawbar Organ", DrawbarOrgan),
        new(Keys, "Pipe Organ", PipeOrgan),
        new(Keys, "FM Electric Piano", FmElectricPiano),
        new(Keys, "Clavinet", Clavinet),
        new(Keys, "Music Box", MusicBox),
        new(MalletsAndBells, "Marimba", Marimba),
        new(MalletsAndBells, "Xylophone", Xylophone),
        new(MalletsAndBells, "Vibraphone", Vibraphone),
        new(MalletsAndBells, "Harmonic Bell", HarmonicBell),
        new(MalletsAndBells, "Tubular Bell", TubularBell),
        new(Pads, "Vowel Choir", VowelChoir),
        new(Pads, "String Pad", StringPad),
        new(Pads, "Evolving Pad", EvolvingPad),
        new(Pads, "Spectral Sweep Pad", SpectralSweepPad),
        new(Pads, "Hollow Pad", HollowPad),
        new(Pads, "Random Texture", RandomTexture),
        new(Pads, "Quint Pad", QuintPad),
        new(Leads, "Glide Lead", GlideLead),
        new(Leads, "Sync Lead", SyncLead),
        new(Leads, "Resonance Lead", ResonanceLead),
        new(Leads, "Whistle", Whistle),
        new(BrassAndWinds, "Synth Brass", SynthBrass),
        new(BrassAndWinds, "Clarinet", Clarinet),
        new(BrassAndWinds, "Flute", Flute),
        new(BrassAndWinds, "Bassoon", Bassoon),
        new(BrassAndWinds, "FM Reed", FmReed),
        new(BrassAndWinds, "Formant Brass", FormantBrass),
        new(Basses, "Sub Bass", SubBass),
        new(Basses, "Acid Bass", AcidBass),
        new(Basses, "FM Bass", FmBass),
        new(Basses, "Wobble Bass", WobbleBass),
        new(Basses, "Sub-Osc Bass", SubOscBass),
        new(PercussionAndEffects, "Kick", Kick),
        new(PercussionAndEffects, "Harp Pluck", HarpPluck),
        new(PercussionAndEffects, "Gate Pad", GatePad),
        new(PercussionAndEffects, "Siren", Siren),
        new(Microtonal, "Bohlen-Pierce Odd", BohlenPierceOdd),
    ];

    // ======== Keys ========

    /// <summary>octave -1 で倍音 1, 3, 2, 4, 6, 8, 10, 12, 16 を 16' ～ 1' のドローバーとし、レジストレーション 88 8600 404 を再現する。</summary>
    private static void DrawbarOrgan(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        int[] harmonics = [1, 3, 2, 4, 6, 8, 10, 12, 16];
        int[] registration = [8, 8, 8, 6, 0, 0, 4, 0, 4];
        var partials = new (int Harmonic, double Level)[harmonics.Length];
        for (var i = 0; i < harmonics.Length; i++)
        {
            partials[i] = (harmonics[i], Drawbar(registration[i]));
        }

        SetPartials(model.OscillatorSpectrumA, partials);
        // B: 全てのドローバーを引き出したフルオルガン (88 8888 888)
        SetPartials(model.OscillatorSpectrumB, [.. harmonics.Select(harmonic => (harmonic, Drawbar(8)))]);
        model.Primary.Octave = -1;
        // 約 6.3 Hz (往復で 0.16 秒) の正弦ループで、音量を 1 から 0.8 まで揺らす
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Sin;
        SetTimes(model.Envelope, attack: 0.005, decay: 0.01, loop: 0.08, release: 0.03);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 0.8);
        AdjustVolume(model);
    }

    /// <summary>ドローバーの段階 (0 ～ 8) を音量に変換します。1 段階ごとに 3 dB 下がり、0 は無音です。</summary>
    private static double Drawbar(int step) => step == 0 ? 0.0 : Math.Pow(10.0, -3.0 * (8 - step) / 20.0);

    private static void PipeOrgan(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // 8', 4', 2', 1' に当たる 2 のべき乗倍音を主にし、それ以外を弱く残す
        SetTemplate(templates.A, PartialTemplateKind.Octaves, ratio2: 2, amount: 0.75, color: 0.2);
        SetFilter(model.OscillatorA, cutoff: 48f, filterLevel: 1f, lowCut: 0f, highCut: 0.4f);
        // B: 3, 6, 12, 24, ... 倍音 (2 2/3', 1 1/3', 2/3', 1/3', ...) だけのミクスチャー。A と混ぜて使う
        SetTemplate(templates.B, PartialTemplateKind.Octaves, ratio2: 2, amount: 1.0, ratio1: 3);
        model.Primary.Stereo = 24;
        SetTimes(model.Envelope, attack: 0.08, decay: 0.1, loop: 0.1, release: 0.2);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        AdjustVolume(model);
    }

    private static void FmElectricPiano(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // A: 高い ratio2 の FM による打鍵のアタック成分、B: ratio2 1 の FM による胴鳴り
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 14, amount: 0.15);
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 1, amount: 0.2, color: -0.3);
        SetTimes(model.Envelope, attack: 0.002, decay: 0.1, loop: 2.0, release: 0.16);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.7, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, attack: 0.6, sustain: 0.3, loop: 0.0);
        model.Primary.Stereo = 32;
        AdjustVolume(model);
    }

    private static void Clavinet(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // 幅 1/16 のパルス波から LowCut で基音を削り、B では HighCut も加えて暗くする
        SetTemplate(templates.A, PartialTemplateKind.Pulse, ratio2: 8, amount: 0.0, color: 0.2);
        SetFilter(model.OscillatorA, cutoff: 12f, filterLevel: 1f, lowCut: 0.5f, highCut: 0f);
        SetTemplate(templates.B, PartialTemplateKind.Pulse, ratio2: 8, amount: 0.0, color: 0.2);
        SetFilter(model.OscillatorB, cutoff: 12f, filterLevel: 1f, lowCut: 0.5f, highCut: 0.35f);
        SetTimes(model.Envelope, attack: 0.001, decay: 0.3, loop: 1.5, release: 0.06);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.7, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        AdjustVolume(model);
    }

    private static void MusicBox(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // 櫛歯の高次モードに近い 6, 17, 34 倍音を A にだけ加え、ディケイの間に B (ほぼ基音のみ) へ移す
        SetPartials(model.OscillatorSpectrumA, (1, 1.0), (6, 0.45), (17, 0.25), (34, 0.1));
        SetPartials(model.OscillatorSpectrumB, (1, 1.0), (6, 0.1));
        model.Primary.Octave = 1;
        SetTimes(model.Envelope, attack: 0.001, decay: 0.3, loop: 1.8, release: 0.4);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.5, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        AdjustVolume(model);
    }

    // ======== Mallets & Bells ========

    private static void Marimba(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetPartials(model.OscillatorSpectrumA, (1, 1.0), (4, 0.5), (10, 0.08));
        SetPartials(model.OscillatorSpectrumB, (1, 1.0), (4, 0.1));
        SetTimes(model.Envelope, attack: 0.001, decay: 0.15, loop: 1.0, release: 0.15);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.4, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.2, loop: 0.0);
        AdjustVolume(model);
    }

    private static void Xylophone(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetPartials(model.OscillatorSpectrumA, (1, 1.0), (3, 0.7), (6, 0.15));
        SetPartials(model.OscillatorSpectrumB, (1, 1.0), (3, 0.25));
        model.Primary.Octave = 1;
        SetTimes(model.Envelope, attack: 0.001, decay: 0.06, loop: 0.4, release: 0.08);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.35, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        AdjustVolume(model);
    }

    private static void Vibraphone(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetPartials(model.OscillatorSpectrumA, (1, 1.0), (4, 0.35), (10, 0.08));
        SetPartials(model.OscillatorSpectrumB, (1, 1.0), (4, 0.12));
        // 約 4 Hz (往復で 0.25 秒) の正弦ループで、音量を 0.8 から 0.4 まで揺らす
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Sin;
        SetTimes(model.Envelope, attack: 0.001, decay: 0.15, loop: 0.126, release: 1.5);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.8, loop: 0.4);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        model.Primary.Stereo = 32;
        AdjustVolume(model);
    }

    private static void HarmonicBell(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // 2:5 の FM で 2・3, 7・8, 12・13, ... 倍音の近い組だけのスペクトルにし、変調の浅い B へ移して余韻を丸くする
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 5, amount: 0.4, ratio1: 2);
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 7, amount: 0.1);
        SetTimes(model.Envelope, attack: 0.001, decay: 0.4, loop: 4.0, release: 1.0);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.6, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.15, loop: 0.0);
        model.Primary.Stereo = 64;
        AdjustVolume(model);
    }

    private static void TubularBell(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 7, amount: 0.2, ratio1: 2);
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 9, amount: 0.08, ratio1: 2);
        SetTimes(model.Envelope, attack: 0.001, decay: 0.3, loop: 5.0, release: 1.5);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.6, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.5, loop: 0.0);
        model.Primary.Stereo = 48;
        model.Primary.Octave = -1;
        AdjustVolume(model);
    }

    // ======== Pads ========

    private static void VowelChoir(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // A3 (220 Hz) を基準に、「あ」(F1 800, F2 1200, F3 2600 Hz) と「お」(F1 500, F2 800, F3 2500 Hz) のフォルマントを倍音の位置に置く
        SetLevels(model.OscillatorSpectrumA, n => Vowel(n, 220.0, [(800.0, 1.0), (1200.0, 0.7), (2600.0, 0.25)]));
        SetLevels(model.OscillatorSpectrumB, n => Vowel(n, 220.0, [(500.0, 1.0), (800.0, 0.6), (2500.0, 0.15)]));
        // 往復で 3 秒の正弦ループで A と B を行き来させる
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Sin;
        SetTimes(model.Envelope, attack: 0.3, decay: 0.3, loop: 1.5, release: 0.5);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 1.0, loop: 0.0);
        model.Primary.VibratoWidth = 0.15;
        model.Primary.VibratoRate = 5.0;
        model.Primary.Stereo = 48;
        AdjustVolume(model);
    }

    /// <summary>フォルマントの中心付近の倍音を持ち上げた、母音の倍音構成を求めます。</summary>
    /// <param name="formants">フォルマントの中心周波数 (Hz) と強さ。</param>
    private static double Vowel(int harmonic, double fundamental, ReadOnlySpan<(double Frequency, double Gain)> formants)
    {
        const double FormantWidthOctave = 0.35;
        const double Floor = 0.03;
        var envelope = Floor;
        foreach (var (frequency, gain) in formants)
        {
            var distance = Math.Log2(harmonic * fundamental / frequency) / FormantWidthOctave;
            envelope += gain * Math.Exp(-distance * distance);
        }

        return envelope / Math.Sqrt(harmonic);
    }

    private static void StringPad(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 36f, filterLevel: 1f, lowCut: 0f, highCut: 0.3f);
        // B: 1 オクターブ上 (4') ののこぎり波
        SetTemplate(templates.B, PartialTemplateKind.Harmonics, ratio2: 2, amount: 0.0, ratio1: 2);
        SetFilter(model.OscillatorB, cutoff: 36f, filterLevel: 1f, lowCut: 0f, highCut: 0.3f);
        SetTimes(model.Envelope, attack: 0.6, decay: 0.5, loop: 0.5, release: 0.8);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        model.Primary.VibratoWidth = 0.08;
        model.Primary.VibratoRate = 5.5;
        model.Primary.Stereo = 96;
        AdjustVolume(model);
    }

    private static void EvolvingPad(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetTemplate(templates.A, PartialTemplateKind.Primes, ratio2: 1, amount: 0.4, color: 0.2);
        SetTemplate(templates.B, PartialTemplateKind.Octaves, ratio2: 2, amount: 0.7, color: 0.2);
        // 往復で 8 秒の三角波状のループで A と B を行き来させる
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Turn;
        SetTimes(model.Envelope, attack: 1.0, decay: 1.0, loop: 4.0, release: 2.0);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 1.0, loop: 0.0);
        model.Primary.Stereo = 80;
        AdjustVolume(model);
    }

    private static void SpectralSweepPad(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // A はカットオフ 1 オクターブ、B は 5 オクターブ。A/B の補間でカットオフが往復する
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 12f, filterLevel: 1f, lowCut: 0f, highCut: 0.6f);
        SetSawtooth(templates.B);
        SetFilter(model.OscillatorB, cutoff: 60f, filterLevel: 1f, lowCut: 0f, highCut: 0.6f);
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Sin;
        SetTimes(model.Envelope, attack: 0.5, decay: 0.5, loop: 2.0, release: 1.0);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 1.0, loop: 0.0);
        model.Primary.Stereo = 64;
        AdjustVolume(model);
    }

    private static void HollowPad(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetTemplate(templates.A, PartialTemplateKind.Harmonics, ratio2: 2, amount: -1.0);
        SetFilter(model.OscillatorA, cutoff: 30f, filterLevel: 1f, lowCut: 0f, highCut: 0.4f);
        // B: 3 の倍数の倍音を除いた、別の種類の中空な音
        SetTemplate(templates.B, PartialTemplateKind.Harmonics, ratio2: 3, amount: -1.0);
        SetFilter(model.OscillatorB, cutoff: 30f, filterLevel: 1f, lowCut: 0f, highCut: 0.4f);
        SetTimes(model.Envelope, attack: 0.4, decay: 0.5, loop: 0.5, release: 0.7);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        model.Primary.VibratoWidth = 0.05;
        model.Primary.VibratoRate = 4.5;
        model.Primary.Stereo = 48;
        AdjustVolume(model);
    }

    private static void RandomTexture(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetTemplate(templates.A, PartialTemplateKind.Random, ratio2: 3, amount: 0.6);
        SetFilter(model.OscillatorA, cutoff: 48f, filterLevel: 1f, lowCut: 0f, highCut: 0.25f);
        SetTemplate(templates.B, PartialTemplateKind.Random, ratio2: 11, amount: 0.6, ratio1: 2);
        SetFilter(model.OscillatorB, cutoff: 48f, filterLevel: 1f, lowCut: 0f, highCut: 0.25f);
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Turn;
        SetTimes(model.Envelope, attack: 0.3, decay: 0.3, loop: 1.2, release: 1.0);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 1.0, loop: 0.0);
        model.Primary.Stereo = 112;
        AdjustVolume(model);
    }

    private static void QuintPad(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 36f, filterLevel: 1f, lowCut: 0f, highCut: 0.3f);
        // B: 3 倍音 (1 オクターブと 5 度上) を基音にしたのこぎり波。往復で 6 秒の三角波状のループで A に重ねる
        SetTemplate(templates.B, PartialTemplateKind.Harmonics, ratio2: 2, amount: 0.0, ratio1: 3);
        SetFilter(model.OscillatorB, cutoff: 36f, filterLevel: 1f, lowCut: 0f, highCut: 0.3f);
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Turn;
        SetTimes(model.Envelope, attack: 0.5, decay: 0.5, loop: 3.0, release: 0.8);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 1.0, loop: 0.5);
        model.Primary.VibratoWidth = 0.06;
        model.Primary.VibratoRate = 5.0;
        model.Primary.Stereo = 80;
        AdjustVolume(model);
    }

    // ======== Leads ========

    private static void GlideLead(LighdenModel model, PresetTemplates templates)
    {
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 36f, filterLevel: 1f, lowCut: 0f, highCut: 0.35f);
        // B: 同じフィルターの、1 オクターブ上ののこぎり波
        SetTemplate(templates.B, PartialTemplateKind.Harmonics, ratio2: 2, amount: 0.0, ratio1: 2);
        SetFilter(model.OscillatorB, cutoff: 36f, filterLevel: 1f, lowCut: 0f, highCut: 0.35f);
        model.Primary.Glide = 15;
        model.Primary.VibratoWidth = 0.25;
        model.Primary.VibratoRate = 5.5;
        SetTimes(model.Envelope, attack: 0.005, decay: 0.3, loop: 0.3, release: 0.1);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.9, loop: 0.9);
        AdjustVolume(model);
    }

    private static void SyncLead(LighdenModel model, PresetTemplates templates)
    {
        // 狭いバンドパスを、発音直後に 5 オクターブ上から 1.5 オクターブ上まで掃引する
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 60f, filterLevel: 0.95f, lowCut: 0.5f, highCut: 0.5f);
        SetSawtooth(templates.B);
        SetFilter(model.OscillatorB, cutoff: 18f, filterLevel: 0.95f, lowCut: 0.5f, highCut: 0.5f);
        model.Primary.Glide = 0;
        model.Primary.VibratoWidth = 0.2;
        model.Primary.VibratoRate = 5.5;
        SetTimes(model.Envelope, attack: 0.003, decay: 0.5, loop: 0.5, release: 0.1);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.9, loop: 0.9);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        AdjustVolume(model);
    }

    private static void ResonanceLead(LighdenModel model, PresetTemplates templates)
    {
        // filter level 0.7 でカットオフ (2.5 オクターブ上) から離れた倍音を 0.3 倍に残し、カットオフ付近を相対的に持ち上げる
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 30f, filterLevel: 0.7f, lowCut: 0.45f, highCut: 0.45f);
        // B: 持ち上げる位置を 4.5 オクターブ上に移した明るい音
        SetSawtooth(templates.B);
        SetFilter(model.OscillatorB, cutoff: 54f, filterLevel: 0.7f, lowCut: 0.45f, highCut: 0.45f);
        model.Primary.Glide = 8;
        model.Primary.VibratoWidth = 0.15;
        model.Primary.VibratoRate = 5.0;
        SetTimes(model.Envelope, attack: 0.003, decay: 0.3, loop: 0.3, release: 0.12);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        AdjustVolume(model);
    }

    private static void Whistle(LighdenModel model, PresetTemplates templates)
    {
        SetPartials(model.OscillatorSpectrumA, (1, 1.0), (2, 0.08), (3, 0.05));
        // B: 奇数倍音を少し加えたオカリナ風の音
        SetPartials(model.OscillatorSpectrumB, (1, 1.0), (3, 0.12), (5, 0.04));
        model.Primary.Octave = 1;
        model.Primary.Glide = 5;
        model.Primary.VibratoWidth = 0.2;
        model.Primary.VibratoRate = 4.5;
        SetTimes(model.Envelope, attack: 0.08, decay: 0.2, loop: 0.2, release: 0.12);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.9, loop: 0.9);
        AdjustVolume(model);
    }

    // ======== Brass & Winds ========

    private static void SynthBrass(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // B (暗い) から始まり、アタックで A (明るい) まで開いた後、ディケイで中間に落ち着く
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 72f, filterLevel: 1f, lowCut: 0f, highCut: 0.25f);
        SetSawtooth(templates.B);
        SetFilter(model.OscillatorB, cutoff: 24f, filterLevel: 1f, lowCut: 0f, highCut: 0.5f);
        SetTimes(model.Envelope, attack: 0.06, decay: 0.4, loop: 0.4, release: 0.15);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.85, loop: 0.85);
        SetBalancePoints(model.Envelope, initial: 0.0, attack: 1.0, sustain: 0.35);
        model.Primary.VibratoWidth = 0.05;
        model.Primary.VibratoRate = 5.0;
        model.Primary.Stereo = 32;
        AdjustVolume(model);
    }

    private static void Clarinet(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = 0;
        // Chowning のクラリネット: 3:2 の FM で奇数倍音だけにし、変調指数を 4 (A) から 2 (B) へ下げる
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 2, amount: 0.64, ratio1: 3);
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 2, amount: 0.32, ratio1: 3);
        SetTimes(model.Envelope, attack: 0.04, decay: 0.2, loop: 0.2, release: 0.08);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.95, loop: 0.95);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        AdjustVolume(model);
    }

    private static void Flute(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = 0;
        SetPartials(model.OscillatorSpectrumA, (1, 1.0), (2, 0.35), (3, 0.12), (4, 0.05), (5, 0.02));
        // B: 強く吹いたときの、倍音の多い明るい音
        SetPartials(model.OscillatorSpectrumB, (1, 1.0), (2, 0.6), (3, 0.3), (4, 0.15), (5, 0.08), (6, 0.04));
        model.Primary.Octave = 1;
        model.Primary.VibratoWidth = 0.12;
        model.Primary.VibratoRate = 5.0;
        SetTimes(model.Envelope, attack: 0.15, decay: 0.2, loop: 0.2, release: 0.15);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.9, loop: 0.9);
        AdjustVolume(model);
    }

    /// <summary>Chowning のファゴット: 5:1 の FM で 5 倍音付近にフォルマントを作り、変調指数を 0.75 (B) から 1.5 (A) まで開く。</summary>
    private static void Bassoon(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = 0;
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 1, amount: 0.24, ratio1: 5);
        // 変調指数 0 では 5 倍音だけになり音高が変わるため、B にも側波帯が残る程度の変調をかける
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 1, amount: 0.12, ratio1: 5);
        model.Primary.Octave = -1;
        model.Primary.VibratoWidth = 0.06;
        model.Primary.VibratoRate = 5.0;
        SetTimes(model.Envelope, attack: 0.05, decay: 0.2, loop: 0.2, release: 0.1);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.9, loop: 0.9);
        SetBalancePoints(model.Envelope, initial: 0.0, attack: 1.0, sustain: 0.6);
        AdjustVolume(model);
    }

    private static void FmReed(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = 0;
        // 3:1 の FM。アタックの間に変調指数を 0 (B) から 2 (A) まで上げる
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 1, amount: 0.32, ratio1: 3);
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 1, amount: 0.0, ratio1: 3);
        model.Primary.VibratoWidth = 0.1;
        model.Primary.VibratoRate = 5.0;
        SetTimes(model.Envelope, attack: 0.04, decay: 0.2, loop: 0.2, release: 0.08);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.9, loop: 0.9);
        SetBalancePoints(model.Envelope, initial: 0.0, attack: 1.0);
        AdjustVolume(model);
    }

    private static void FormantBrass(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // A: 1:1 の FM による低次の倍音、B: 7:1 の FM による 7 倍音付近のフォルマント。固定の比率で混ぜる
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 1, amount: 0.8);
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 1, amount: 0.2, ratio1: 7);
        SetTimes(model.Envelope, attack: 0.06, decay: 0.3, loop: 0.3, release: 0.15);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.85, loop: 0.85);
        SetBalancePoints(model.Envelope, initial: 0.6);
        model.Primary.VibratoWidth = 0.05;
        model.Primary.VibratoRate = 5.0;
        model.Primary.Stereo = 32;
        AdjustVolume(model);
    }

    // ======== Basses ========

    private static void SubBass(LighdenModel model, PresetTemplates templates)
    {
        SetPartials(model.OscillatorSpectrumA, (1, 1.0), (2, 0.5), (3, 0.3));
        // B: のこぎり波を 2 オクターブ上で丸めた、うなりのある音
        SetSawtooth(templates.B);
        SetFilter(model.OscillatorB, cutoff: 24f, filterLevel: 1f, lowCut: 0f, highCut: 0.5f);
        model.Primary.Octave = -1;
        model.Primary.Glide = 0;
        SetTimes(model.Envelope, attack: 0.003, decay: 0.2, loop: 0.2, release: 0.06);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        AdjustVolume(model);
    }

    private static void AcidBass(LighdenModel model, PresetTemplates templates)
    {
        // A (開いたバンドパス) から B (閉じたバンドパス) へ速く移し、filter level を高くしてカットオフ付近を強調する
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 48f, filterLevel: 0.95f, lowCut: 0.5f, highCut: 0.6f);
        SetSawtooth(templates.B);
        SetFilter(model.OscillatorB, cutoff: 6f, filterLevel: 0.95f, lowCut: 0.5f, highCut: 0.6f);
        model.Primary.Octave = -1;
        model.Primary.Glide = 6;
        SetTimes(model.Envelope, attack: 0.001, decay: 0.18, loop: 0.5, release: 0.05);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.7, loop: 0.7);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        AdjustVolume(model);
    }

    private static void FmBass(LighdenModel model, PresetTemplates templates)
    {
        SetTemplate(templates.A, PartialTemplateKind.Fm, ratio2: 1, amount: 0.35);
        SetTemplate(templates.B, PartialTemplateKind.Fm, ratio2: 1, amount: 0.05);
        model.Primary.Octave = -1;
        model.Primary.Glide = 0;
        SetTimes(model.Envelope, attack: 0.001, decay: 0.3, loop: 0.5, release: 0.06);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.8, loop: 0.8);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        AdjustVolume(model);
    }

    private static void WobbleBass(LighdenModel model, PresetTemplates templates)
    {
        // 約 4 Hz (往復で 0.25 秒) の正弦ループで、閉じた A と開いた B を行き来させる
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 6f, filterLevel: 0.95f, lowCut: 0.4f, highCut: 0.6f);
        SetSawtooth(templates.B);
        SetFilter(model.OscillatorB, cutoff: 54f, filterLevel: 0.95f, lowCut: 0.4f, highCut: 0.6f);
        model.Primary.Octave = -1;
        model.Primary.Glide = 0;
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Sin;
        SetTimes(model.Envelope, attack: 0.003, decay: 0.05, loop: 0.126, release: 0.08);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 1.0, loop: 0.0);
        AdjustVolume(model);
    }

    private static void SubOscBass(LighdenModel model, PresetTemplates templates)
    {
        // octave -1 で、A を 1 オクターブ上 (元の音高) ののこぎり波、B を 1 オクターブ下の矩形波 (サブオシレーター) にして半分ずつ混ぜる
        SetTemplate(templates.A, PartialTemplateKind.Harmonics, ratio2: 2, amount: 0.0, ratio1: 2);
        SetFilter(model.OscillatorA, cutoff: 42f, filterLevel: 1f, lowCut: 0f, highCut: 0.4f);
        SetTemplate(templates.B, PartialTemplateKind.Harmonics, ratio2: 2, amount: -1.0);
        SetFilter(model.OscillatorB, cutoff: 30f, filterLevel: 1f, lowCut: 0f, highCut: 0.4f);
        model.Primary.Octave = -1;
        model.Primary.Glide = 0;
        SetTimes(model.Envelope, attack: 0.003, decay: 0.25, loop: 0.3, release: 0.08);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.85, loop: 0.85);
        SetBalancePoints(model.Envelope, initial: 0.5);
        AdjustVolume(model);
    }

    // ======== Percussion & Effects ========

    private static void Kick(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // サイン波の音高を、ディケイの 60 ms で +30 半音から元の音高まで下げる
        SetPartials(model.OscillatorSpectrumA, (1, 1.0));
        // B: 低次の倍音を加えた、タム寄りの胴鳴りのある音
        SetPartials(model.OscillatorSpectrumB, (1, 1.0), (2, 0.5), (3, 0.25), (4, 0.12));
        model.Primary.Octave = -1;
        SetTimes(model.Envelope, attack: 0.001, decay: 0.06, loop: 0.3, release: 0.1);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.6, loop: 0.0);
        SetPitchPoints(model.Envelope, initial: 30.0, sustain: 0.0);
        AdjustVolume(model);
    }

    private static void HarpPluck(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetSawtooth(templates.A, color: 0.1);
        SetFilter(model.OscillatorA, cutoff: 48f, filterLevel: 1f, lowCut: 0f, highCut: 0.2f);
        SetSawtooth(templates.B, color: 0.1);
        SetFilter(model.OscillatorB, cutoff: 6f, filterLevel: 1f, lowCut: 0f, highCut: 0.6f);
        SetTimes(model.Envelope, attack: 0.001, decay: 0.25, loop: 1.5, release: 0.3);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.45, loop: 0.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 0.0);
        model.Primary.Stereo = 40;
        AdjustVolume(model);
    }

    private static void GatePad(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        // のこぎり波状のループで、125 ms (120 BPM の 16 分音符) ごとに音量を 1 から 0 へ刻む
        SetSawtooth(templates.A);
        SetFilter(model.OscillatorA, cutoff: 42f, filterLevel: 1f, lowCut: 0f, highCut: 0.3f);
        // B: 同じフィルターの、1 オクターブ上ののこぎり波
        SetTemplate(templates.B, PartialTemplateKind.Harmonics, ratio2: 2, amount: 0.0, ratio1: 2);
        SetFilter(model.OscillatorB, cutoff: 42f, filterLevel: 1f, lowCut: 0f, highCut: 0.3f);
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Loop;
        SetTimes(model.Envelope, attack: 0.005, decay: 0.01, loop: 0.125, release: 0.2);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 0.0);
        model.Primary.Stereo = 64;
        AdjustVolume(model);
    }

    private static void Siren(LighdenModel model, PresetTemplates templates)
    {
        // 音高を 0 から +12 半音の間で往復させ、同じ周期でランダムな 2 つのスペクトルを行き来させる
        SetTemplate(templates.A, PartialTemplateKind.Random, ratio2: 7, amount: 0.5, color: 0.3);
        SetTemplate(templates.B, PartialTemplateKind.Random, ratio2: 5, amount: 0.5, color: -0.3);
        model.Envelope.EnvelopLoopType = EnvelopLoopType.Turn;
        SetTimes(model.Envelope, attack: 0.05, decay: 0.1, loop: 0.2, release: 0.4);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 1.0, loop: 1.0);
        SetBalancePoints(model.Envelope, initial: 1.0, sustain: 1.0, loop: 0.0);
        SetPitchPoints(model.Envelope, initial: 0.0, sustain: 0.0, loop: 12.0);
        model.Primary.Glide = 0;
        AdjustVolume(model);
    }

    // ======== Microtonal ========

    /// <summary>ボーレン=ピアス音階 (3:1 を 13 等分) と協和しやすい、奇数倍音のみの音色。チューニングは tuning タブで別に設定します。</summary>
    private static void BohlenPierceOdd(LighdenModel model, PresetTemplates templates)
    {
        model.Primary.Glide = Polyphonic;
        SetTemplate(templates.A, PartialTemplateKind.Harmonics, ratio2: 2, amount: -1.0, color: -0.15);
        // B: 奇数倍音のみのまま、3:1 (トリターブ) のべき乗倍音 (1, 3, 9, 27, ...) を強めた音
        SetLevels(model.OscillatorSpectrumB, n => n % 2 == 0 ? 0.0 : (IsPowerOfThree(n) ? 1.0 : 0.3) * Math.Pow(n, -1.15));
        SetTimes(model.Envelope, attack: 0.01, decay: 0.3, loop: 0.3, release: 0.2);
        SetLevelPoints(model.Envelope, attack: 1.0, sustain: 0.9, loop: 0.9);
        AdjustVolume(model);
    }

    private static bool IsPowerOfThree(int value)
    {
        while (value % 3 == 0)
        {
            value /= 3;
        }

        return value == 1;
    }
}
