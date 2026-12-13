using Lighden.Core;
using Lighden.View;
using Lighden.View.Win;
using VpBridge;

var rect = new ViewRect
{
    Right = 1024,
    Bottom = 640,
};
using var form = new Form
{
    Text = "Lighden",
    ClientSize = new Size(rect.Width, rect.Height),
    MinimizeBox = false,
    MaximizeBox = false,
    BackColor = Color.FromArgb(47, 61, 76),
};
form.MinimumSize = new Size(form.Width, form.Height);
form.MaximumSize = new Size(form.Width + rect.Width, form.Height + rect.Height);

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

    form.Shown += (_, _) =>
    {
        var model = new LighdenModel();
        page = LighdenPage.Create(model);
        model.ParameterValueChanged += parameters =>
        {
            foreach (var parameter in parameters)
            {
                page.OnParameterChanged(parameter.Sender.ParameterId);
            }
        };
        canvas = LighdenCanvas.Create(form.Handle, rect, page);
    };

    form.KeyDown += (_, e) =>
    {
        if (e.KeyCode == Keys.Back)
        {
            page?.OnKeyDown(' ', VirtualKeyCode.Back, KeyModifier.None);
        }
    };

    form.KeyPress += (_, e) =>
    {
        page?.OnKeyDown(e.KeyChar, (VirtualKeyCode)e.KeyChar, KeyModifier.None);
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
