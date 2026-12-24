using System.Buffers.Binary;
using Lighden.Preset;
using VpBridge;

namespace Lighden.View.SnapshotTest;

/// <summary>
/// 操作のたびに、再描画を要求された部分だけを描き直した結果が、全体を描き直した結果と一致することを確認するテスト。
/// 一致しない場合は、再描画の要求が漏れているか、要求された部分だけでは正しく描き直せない表示があります。
/// </summary>
public static class IncrementalRenderTest
{
    public static TheoryData<string, Action<LighdenPageFixture>> Operations => new()
    {
        { "TabA", fixture => fixture.Click(140f, 220f) },
        { "TabATemplate", fixture => { fixture.Click(140f, 220f); fixture.RenderUntilIdle(); fixture.Click(1913f, 100f); } },
        { "TemplateSettingsLoaded", fixture =>
            {
                fixture.Click(140f, 220f);
                fixture.RenderUntilIdle();
                fixture.Click(1913f, 100f);
                fixture.RenderUntilIdle();
                LoadTemplateSettings(fixture.TemplateSettingsA);
                fixture.Page.OnTemplateSettingsLoaded();
            }
        },
        { "TabAFilter", fixture => { fixture.Click(140f, 220f); fixture.RenderUntilIdle(); fixture.Click(1913f, 340f); } },
        { "TabB", fixture => fixture.Click(140f, 340f) },
        { "TabTuning", fixture => fixture.Click(140f, 460f) },
        { "TabHoverAndLeave", fixture => { fixture.MouseMove(140f, 340f); fixture.RenderUntilIdle(); fixture.MouseMove(1000f, 1250f); } },
        { "EnvelopeBalance", fixture => fixture.Click(140f, 820f) },
        { "EnvelopePitch", fixture => fixture.Click(140f, 940f) },
        { "LoopType", fixture => fixture.Click(1909f, 760f) },
        { "KnobDrag", fixture => fixture.Drag(352f, 1150f, 352f, 1090f) },
        { "KnobWheel", fixture => fixture.Wheel(352f, 1150f, 3f) },
        { "KnobDoubleClick", fixture => { fixture.Drag(352f, 1150f, 352f, 1090f); fixture.RenderUntilIdle(); fixture.DoubleClick(352f, 1150f); } },
        { "EnvelopeTimeSliderDrag", fixture => fixture.Drag(280f + 24f, 1040f, 280f + 124f, 1040f) },
        { "EnvelopeLevelSliderDrag", fixture => fixture.Drag(480f, 670f, 480f, 900f) },
        { "TuningDrop", fixture =>
            {
                fixture.Click(140f, 460f);
                fixture.RenderUntilIdle();
                fixture.DragOver(352f, 184f);
                fixture.RenderUntilIdle();
                fixture.DropText(352f, 184f, "[Tuning]\nnote 60 = 6050");
            }
        },
        { "MpeOn", fixture => { fixture.Click(140f, 460f); fixture.RenderUntilIdle(); fixture.Click(1748f, 280f); } },
        { "MpeOff", fixture =>
            {
                fixture.Click(140f, 460f);
                fixture.Click(1748f, 280f);
                fixture.RenderUntilIdle();
                fixture.Click(1748f, 280f);
            }
        },
        // ホストの状態の読み込みと同様に、MPE モードとチャンネル 2 のチューニングが同じフレームで変わる場合
        { "MpeOnWithTuningChange", fixture =>
            {
                fixture.Click(140f, 460f);
                fixture.RenderUntilIdle();
                fixture.Model.Tuning.Mpe.MpeMode = true;
                fixture.Model.Tuning.Channel2.Pitch060 = 60.5;
            }
        },
    };

    /// <summary>コントローラーの状態の読み込みと同様に、テンプレートの種類とすべてのノブの値を既定から変えます。</summary>
    private static void LoadTemplateSettings(TemplateSettings settings)
    {
        var source = new TemplateSettings();
        source.Ratio1.Value = 4.0;
        source.Ratio2.Value = 12.0;
        source.Balance.Value = 0.8;
        source.Color.Value = -0.8;
        source.SelectedKind = PartialTemplateKind.Primes;
        var state = new MemoryBStream();
        source.SaveState(state);
        state.Seek(0, StreamSeekMode.Set, default);
        settings.LoadState(state);
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public static void 操作後の差分描画の結果が全体の描画と一致する(string name, Action<LighdenPageFixture> operate)
    {
        using var fixture = new LighdenPageFixture();

        operate(fixture);

        fixture.AssertIncrementalRenderMatchesFullRender("Incremental" + name);
    }

    [Fact]
    public static void リサイズすると縦横比8対5に収まる大きさで全体を描き直す()
    {
        using var fixture = new LighdenPageFixture();

        fixture.Canvas.Resize(new VpBridge.ViewRect { Right = 900, Bottom = 700 });

        fixture.AssertIncrementalRenderMatchesFullRender("IncrementalResize");
        Assert.Equal(896, fixture.Canvas.Width);
        Assert.Equal(560, fixture.Canvas.Height);
    }
}
