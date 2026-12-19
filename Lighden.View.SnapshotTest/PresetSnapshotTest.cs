using Lighden.Core;
using Lighden.Preset;
using Lighden.View.SnapshotTest.Rendering;

namespace Lighden.View.SnapshotTest;

/// <summary>
/// 同梱プリセット (Lighden.Preset) の音色の形を 1 枚の画像にまとめて撮影するテスト。
/// 上から順に、ノートオンから 20 ms と 300 ms の monitor、A と B の filter タブ (partial の値とフィルターの設定)、エンベロープ (level タブ) です。
/// 基準画像は Snapshots/Presets に置きます。
/// </summary>
public static class PresetSnapshotTest
{
    private const float SpectrumTabX = 140f;
    private const float MonitorTabY = 100f;
    private const float ATabY = 220f;
    private const float BTabY = 340f;
    private const float OscillatorTabX = 1913f;
    private const float FilterTabY = 340f;

    // 撮影範囲 (left, top, width, height)。デザイン上のピクセル座標で、GuideSnapshotTest と同じ範囲
    private static readonly (int Left, int Top, int Width, int Height) SpectrumArea = (0, 20, 2048, 580);
    private static readonly (int Left, int Top, int Width, int Height) EnvelopeArea = (0, 590, 2048, 470);

    public static TheoryData<string> PresetNames => [.. LighdenPresets.All.Select(preset => preset.ToString())];

    private static RgbaImage Capture(LighdenPageFixture fixture, (int Left, int Top, int Width, int Height) area)
    {
        // 撮影範囲はデザイン上の座標なので、キャンバスの大きさに合わせて縮める
        var scale = fixture.Canvas.Width / LighdenPageFixture.DesignWidth;
        return fixture.Frame().Crop(
            (int)(area.Left * scale), (int)(area.Top * scale), (int)(area.Width * scale), (int)(area.Height * scale));
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void プリセットの音色の形(string name)
    {
        var preset = LighdenPresets.All.Single(preset => preset.ToString() == name);
        using var fixture = new LighdenPageFixture();
        preset.Apply(fixture.Model, fixture.TemplateSettingsA, fixture.TemplateSettingsB);
        fixture.RenderUntilIdle();

        fixture.SpectrumMonitor.AddNote(new MidiNote(0, 60, 1f), fixture.TimeProvider.GetTimestamp());
        fixture.TimeProvider.Advance(TimeSpan.FromMilliseconds(20));
        var earlyMonitor = Capture(fixture, SpectrumArea);
        fixture.TimeProvider.Advance(TimeSpan.FromMilliseconds(280));
        var lateMonitor = Capture(fixture, SpectrumArea);
        var envelope = Capture(fixture, EnvelopeArea);

        fixture.Click(SpectrumTabX, ATabY);
        fixture.RenderUntilIdle();
        fixture.Click(OscillatorTabX, FilterTabY);
        fixture.RenderUntilIdle();
        var filterA = Capture(fixture, SpectrumArea);
        fixture.Click(SpectrumTabX, BTabY);
        fixture.RenderUntilIdle();
        fixture.Click(OscillatorTabX, FilterTabY);
        fixture.RenderUntilIdle();
        var filterB = Capture(fixture, SpectrumArea);
        fixture.Click(SpectrumTabX, MonitorTabY);

        Snapshot.Match(RgbaImage.StackVertically(earlyMonitor, lateMonitor, filterA, filterB, envelope), "Presets/" + preset.Name.Replace(" ", ""));
    }
}
