using Lighden.Core;
using Lighden.View.SnapshotTest.Rendering;

namespace Lighden.View.SnapshotTest;

/// <summary>
/// <see cref="LighdenPage"/> をプラグインのホストと同様に組み立て、<see cref="HeadlessCanvas"/> に描画するテスト用の環境。
/// 入力の座標は、<c>LighdenPage.UI.cs</c> の配置と同じデザイン上のピクセル座標 (幅 2048、高さ 1280) で指定します。
/// </summary>
public sealed class LighdenPageFixture : IDisposable
{
    public const float DesignWidth = 2048f;
    public const float DesignHeight = 1280f;

    public LighdenModel Model { get; }
    public SpectrumMonitor SpectrumMonitor { get; }
    public ManualTimeProvider TimeProvider { get; }
    /// <summary>ホスト (LighdenController) と同様に、ページの外で保持するオシレーター A のテンプレートの設定。</summary>
    public TemplateSettings TemplateSettingsA { get; } = new();

    /// <summary>ホスト (LighdenController) と同様に、ページの外で保持するオシレーター B のテンプレートの設定。</summary>
    public TemplateSettings TemplateSettingsB { get; } = new();

    public LighdenPage Page { get; }
    public HeadlessCanvas Canvas { get; }

    public LighdenPageFixture(int width = 1024, int height = 640)
    {
        TimeProvider = new ManualTimeProvider();
        Model = new LighdenModel();
        SpectrumMonitor = new SpectrumMonitor(Model, TimeProvider.GetTimestamp());
        Page = LighdenPage.Create(Model, SpectrumMonitor, TemplateSettingsA, TemplateSettingsB, TimeProvider);
        // ホスト (LighdenController) と同様に、パラメーターの変更をページへ通知する
        Model.ParameterValueChanged += parameters =>
        {
            foreach (var parameter in parameters)
            {
                Page.OnParameterChanged(parameter.Sender.ParameterId);
            }
        };
        Canvas = new HeadlessCanvas(Page, width, height);
        RenderUntilIdle();
    }

    private int ToCanvasX(float designX) => (int)MathF.Round(designX / DesignWidth * Canvas.Width);

    private int ToCanvasY(float designY) => (int)MathF.Round(designY / DesignHeight * Canvas.Height);

    public void MouseMove(float x, float y) => Canvas.MouseMove(ToCanvasX(x), ToCanvasY(y));

    /// <summary>指定位置へ移動してクリックします。</summary>
    public void Click(float x, float y)
    {
        MouseMove(x, y);
        Canvas.LeftButtonDown(ToCanvasX(x), ToCanvasY(y));
        Canvas.LeftButtonUp(ToCanvasX(x), ToCanvasY(y));
    }

    /// <summary>指定位置へ移動してダブルクリックします。実機と同様に、1 回目のクリックの後にダブルクリックが通知されます。</summary>
    public void DoubleClick(float x, float y)
    {
        Click(x, y);
        Canvas.LeftButtonDoubleClick(ToCanvasX(x), ToCanvasY(y));
        Canvas.LeftButtonUp(ToCanvasX(x), ToCanvasY(y));
    }

    /// <summary>左ボタンを押したまま移動します。</summary>
    /// <param name="steps">途中のマウス移動の回数。</param>
    public void Drag(float fromX, float fromY, float toX, float toY, int steps = 4)
    {
        MouseMove(fromX, fromY);
        Canvas.LeftButtonDown(ToCanvasX(fromX), ToCanvasY(fromY));
        for (var i = 1; i <= steps; i++)
        {
            var ratio = (float)i / steps;
            MouseMove(fromX + (toX - fromX) * ratio, fromY + (toY - fromY) * ratio);
        }

        Canvas.LeftButtonUp(ToCanvasX(toX), ToCanvasY(toY));
    }

    /// <summary>指定位置へ移動してホイールを回転させます。</summary>
    public bool Wheel(float x, float y, float distance)
    {
        MouseMove(x, y);
        return Canvas.Wheel(distance);
    }

    public bool DragOver(float x, float y) => Canvas.DragOver(ToCanvasX(x), ToCanvasY(y));

    public bool DropText(float x, float y, string text) => Canvas.DropText(ToCanvasX(x), ToCanvasY(y), text);

    /// <summary>1 フレームを描画し、その結果を返します。</summary>
    public RgbaImage Frame()
    {
        Canvas.Frame();
        return Canvas.Capture();
    }

    /// <summary>
    /// 再描画の要求が残らなくなるまで描画します。
    /// Renderer.Frame は前のフレームで描画した部分を次のフレームでも描き直すため、2 フレーム描画します。
    /// 前のフレームの描き直しが残っていると再描画の要求漏れが隠れるため、操作の前に呼び出します。
    /// </summary>
    public void RenderUntilIdle()
    {
        Canvas.Frame();
        Canvas.Frame();
    }

    /// <summary>1 フレームを描画し、基準画像と比較します。</summary>
    public void MatchSnapshot(string name) => Snapshot.Match(Frame(), name);

    /// <summary>1 フレームを描画し、差分描画の結果が全体を描き直した結果と一致することを確認します。</summary>
    public void AssertIncrementalRenderMatchesFullRender(string name)
    {
        var incremental = Frame();
        Snapshot.Equal(Canvas.RenderFull(), incremental, name);
    }

    public void Dispose() => Canvas.Dispose();
}
