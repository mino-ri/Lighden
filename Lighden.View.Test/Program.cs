using System.Diagnostics;
using Lighden.Core;
using Lighden.View;
using Lighden.View.Win;
using VpBridge;

// OLE のドラッグ & ドロップは STA のスレッドでしか登録できないが、
// トップレベルステートメントのエントリポイントには STAThread 属性を付けられないため、明示的に Main を定義する
internal static class Program
{
    // コンテンツスケール 1 のときのクライアント領域の大きさ
    private const int BaseWidth = 1024;
    private const int BaseHeight = 640;
    private const float StandardDpi = 96f;

    [STAThread]
    private static void Main()
    {
        // プラグインのホストと同様に、モニターごとの DPI に応じて物理ピクセル単位で描画する
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        using var form = new Form
        {
            Text = "Lighden",
            MinimizeBox = false,
            MaximizeBox = false,
            BackColor = Color.FromArgb(47, 61, 76),
        };

        void ApplyContentScale(Size clientSize, float scale)
        {
            form.MinimumSize = Size.Empty;
            form.MaximumSize = Size.Empty;
            form.ClientSize = clientSize;
            var nonClientSize = form.Size - form.ClientSize;
            form.MinimumSize = new Size((int)MathF.Round(BaseWidth * scale), (int)MathF.Round(BaseHeight * scale)) + nonClientSize;
            form.MaximumSize = new Size((int)MathF.Round(BaseWidth * scale * 2f), (int)MathF.Round(BaseHeight * scale * 2f)) + nonClientSize;
        }

        // ハンドル作成前の DeviceDpi は表示先のモニターの DPI を反映しない場合があるため、先にハンドルを作成する
        _ = form.Handle;
        var initialScale = form.DeviceDpi / StandardDpi;
        ApplyContentScale(new Size((int)MathF.Round(BaseWidth * initialScale), (int)MathF.Round(BaseHeight * initialScale)), initialScale);

        LighdenPage? page = null;
        ILighdenCanvas? canvas = null;
        try
        {
            form.Resize += (_, _) =>
            {
                var clientSize = form.ClientSize;
                var newRect = new ViewRect
                {
                    Right = clientSize.Width,
                    Bottom = clientSize.Height,
                };
                canvas?.Resize(newRect);
            };

            // モニター間の移動や表示設定の変更で DPI が変わった場合は、見た目の大きさを保ったままクライアント領域を拡大縮小する
            form.DpiChanged += (_, e) =>
            {
                e.Cancel = true;
                var ratio = (float)e.DeviceDpiNew / e.DeviceDpiOld;
                var clientSize = form.ClientSize;
                form.Location = e.SuggestedRectangle.Location;
                ApplyContentScale(
                    new Size((int)MathF.Round(clientSize.Width * ratio), (int)MathF.Round(clientSize.Height * ratio)),
                    e.DeviceDpiNew / StandardDpi);
            };

            form.Shown += (_, _) =>
            {
                var model = new LighdenModel();
                page = LighdenPage.Create(model, new SpectrumMonitor(model, Stopwatch.GetTimestamp()), new TemplateSettings(), new TemplateSettings());
                model.ParameterValueChanged += parameters =>
                {
                    foreach (var parameter in parameters)
                    {
                        page.OnParameterChanged(parameter.Sender.ParameterId);
                    }
                };
                var clientSize = form.ClientSize;
                canvas = LighdenCanvas.Create(form.Handle, new ViewRect { Right = clientSize.Width, Bottom = clientSize.Height }, page);
            };

            // キャンバスの子ウィンドウが処理しなかった WM_MOUSEWHEEL は親であるフォームへ転送されるため、
            // プラグインのホストと同様にフォームで受け取ってページへ渡す
            form.MouseWheel += (_, e) =>
            {
                page?.OnWheel((float)e.Delta / SystemInformation.MouseWheelScrollDelta);
            };

            Application.Run(form);
        }
        finally
        {
            canvas?.Dispose();
        }
    }
}
