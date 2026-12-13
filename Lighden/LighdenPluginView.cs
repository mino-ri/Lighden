using System;
using Lighden.View;
using Lighden.View.Win;
using VpBridge;

namespace Lighden;

public class LighdenPluginView(Core.LighdenModel model, Core.SpectrumMonitor spectrumMonitor, TemplateSettings templateSettingsA, TemplateSettings templateSettingsB) : IPlugView, IPlugViewContentScaleSupport, IParameterFinder
{
    private const string HwndPlatformType = "HWND";
    // 描画領域の縦横比は 8:5 に固定される
    private const int AspectWidth = 8;
    private const int AspectHeight = 5;
    // コンテンツスケール 1 のときの縦横比 1 単位あたりのピクセル数の範囲 (1024x640 ～ 2048x1280)
    private const int MinUnit = 128;
    private const int MaxUnit = 256;

    private LighdenPage? _page;
    private ILighdenCanvas? _canvas;
    private ComRef<IPlugFrame>? _frame;
    private float _contentScale = 1f;
    private bool _isContentScaleSetByHost;
    private ViewRect _size = new() { Right = MinUnit * AspectWidth, Bottom = MinUnit * AspectHeight };

    private int ScaledMinUnit => (int)MathF.Ceiling(MinUnit * _contentScale);
    private int ScaledMaxUnit => Math.Max(ScaledMinUnit, (int)MathF.Floor(MaxUnit * _contentScale));

    public void OnParameterChanged(uint parameterId)
    {
        _page?.OnParameterChanged(parameterId);
    }

    HResult IPlugView.IsPlatformTypeSupported(string type)
    {
        LighdenLogger.WriteAccess([type]);
        return HResult.FromBool(type == HwndPlatformType);
    }

    HResult IPlugView.Attached(nint parent, string type)
    {
        LighdenLogger.WriteAccess([parent, type]);
        try
        {
            // ホストがスケールを通知しない場合は、親ウィンドウの DPI をスケールとして扱う
            var isSizeChanged = !_isContentScaleSetByHost && UpdateContentScale(LighdenCanvas.GetContentScale(parent));
            _canvas = LighdenCanvas.Create(parent, _size, _page ??= LighdenPage.Create(model, spectrumMonitor, templateSettingsA, templateSettingsB));
            if (_canvas is null)
            {
                return HResult.False;
            }

            _canvas.ContentScaleChanged += OnCanvasContentScaleChanged;
            if (isSizeChanged)
            {
                // ホストは DPI を反映する前のサイズでフレームを用意しているため、反映後のサイズへの変更を要求する
                RequestResize();
            }

            return HResult.Ok;
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return HResult.FromException(ex);
        }
    }

    HResult IPlugView.Removed()
    {
        LighdenLogger.WriteAccess([]);
        try
        {
            _canvas?.Dispose();
            _canvas = null;
            _page = null;
            ReleaseFrame();
            return HResult.Ok;
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return HResult.FromException(ex);
        }
    }

    HResult IPlugView.OnWheel(float distance)
    {
        return HResult.FromBool(_page?.OnWheel(distance) ?? false);
    }

    HResult IPlugView.OnKeyDown(char key, VirtualKeyCode keyCode, KeyModifier modifiers)
    {
        return HResult.FromBool(_page?.OnKeyDown(key, keyCode, modifiers) ?? false);
    }

    HResult IPlugView.OnKeyUp(char key, VirtualKeyCode keyCode, KeyModifier modifiers)
    {
        return HResult.FromBool(_page?.OnKeyUp(key, keyCode, modifiers) ?? false);
    }

    HResult IPlugView.GetSize(out ViewRect size)
    {
        size = _size;
        return HResult.Ok;
    }

    HResult IPlugView.OnSize(in ViewRect newSize)
    {
        LighdenLogger.WriteAccess([newSize.Left, newSize.Top, newSize.Right, newSize.Bottom]);
        try
        {
            var unit = Math.Min(newSize.Width / AspectWidth, newSize.Height / AspectHeight);
            _size = new ViewRect
            {
                Left = newSize.Left,
                Top = newSize.Top,
                Right = newSize.Left + unit * AspectWidth,
                Bottom = newSize.Top + unit * AspectHeight,
            };
            _canvas?.Resize(_size);
            return HResult.Ok;
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return HResult.FromException(ex);
        }
    }

    HResult IPlugView.OnFocus(bool state) => HResult.Ok;

    HResult IPlugView.SetFrame(IPlugFrame frame)
    {
        LighdenLogger.WriteAccess([frame is not null]);
        try
        {
            ReleaseFrame();
            // 引数の参照は SetFrame の呼び出し中しか有効でないため、参照カウントを増やして保持する
            _frame = frame is null ? null : ComRef.Retain(frame);
            return HResult.Ok;
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return HResult.FromException(ex);
        }
    }

    private void ReleaseFrame()
    {
        _frame?.Dispose();
        _frame = null;
    }

    HResult IPlugView.CanResize() => HResult.True;

    HResult IPlugView.CheckSizeConstraint(ref ViewRect rect)
    {
        var requestedWidth = rect.Width;
        var requestedHeight = rect.Height;
        var minUnit = ScaledMinUnit;
        var maxUnit = ScaledMaxUnit;
        var clampedWidth = Math.Clamp(requestedWidth, minUnit * AspectWidth, maxUnit * AspectWidth);
        var clampedHeight = Math.Clamp(requestedHeight, minUnit * AspectHeight, maxUnit * AspectHeight);

        // 縮小中は小さい方に、拡大中は大きい方に合わせることで、ドラッグ方向に追従させる
        var isShrinking = clampedWidth <= _size.Width && clampedHeight <= _size.Height;
        var unit = isShrinking
            ? Math.Min(clampedWidth / AspectWidth, clampedHeight / AspectHeight)
            : Math.Max((clampedWidth + AspectWidth - 1) / AspectWidth, (clampedHeight + AspectHeight - 1) / AspectHeight);
        var actualWidth = unit * AspectWidth;
        var actualHeight = unit * AspectHeight;

        if (actualWidth == requestedWidth && actualHeight == requestedHeight)
        {
            return HResult.True;
        }

        rect = new ViewRect
        {
            Left = rect.Left,
            Top = rect.Top,
            Right = rect.Left + actualWidth,
            Bottom = rect.Top + actualHeight,
        };
        return HResult.False;
    }

    HResult IPlugViewContentScaleSupport.SetContentScaleFactor(float factor)
    {
        LighdenLogger.WriteAccess([factor]);
        try
        {
            if (factor <= 0f || !float.IsFinite(factor))
            {
                return HResult.InvalidArgument;
            }

            _isContentScaleSetByHost = true;
            if (UpdateContentScale(factor) && _canvas is not null)
            {
                RequestResize();
            }

            return HResult.Ok;
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return HResult.FromException(ex);
        }
    }

    private void OnCanvasContentScaleChanged(float scale)
    {
        LighdenLogger.WriteAccess([scale]);
        try
        {
            // ホストが通知するスケールを優先する
            if (!_isContentScaleSetByHost && UpdateContentScale(scale))
            {
                RequestResize();
            }
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }
    }

    /// <summary>コンテンツスケールを変更し、見た目の大きさが変わらないように <see cref="_size"/> を更新します。</summary>
    /// <returns><see cref="_size"/> が変わった場合は <see langword="true"/>。</returns>
    private bool UpdateContentScale(float scale)
    {
        if (scale == _contentScale)
        {
            return false;
        }

        var currentUnit = _size.Width / AspectWidth;
        var ratio = scale / _contentScale;
        _contentScale = scale;
        var unit = Math.Clamp((int)MathF.Round(currentUnit * ratio), ScaledMinUnit, ScaledMaxUnit);
        if (unit == currentUnit)
        {
            return false;
        }

        _size = new ViewRect
        {
            Left = _size.Left,
            Top = _size.Top,
            Right = _size.Left + unit * AspectWidth,
            Bottom = _size.Top + unit * AspectHeight,
        };
        return true;
    }

    private void RequestResize()
    {
        try
        {
            if (_frame?.Value.ResizeView(this, _size) is { IsFailure: true } result)
            {
                LighdenLogger.WriteLog($"ResizeView failed: {(int)result}");
            }
        }
        finally
        {
            // ResizeView の中で OnSize を呼ばないホストや ResizeView が失敗した場合でも、描画範囲をスケールに追従させる
            _canvas?.Resize(_size);
        }
    }

    HResult IParameterFinder.FindParameter(int xPos, int yPos, out uint resultTag)
    {
        var width = _size.Width;
        var height = _size.Height;
        if (_page is { } page && width > 0 && height > 0 &&
            page.TryFindParameter((float)xPos / width, (float)yPos / height, out resultTag))
        {
            return HResult.True;
        }

        resultTag = 0;
        return HResult.False;
    }
}
