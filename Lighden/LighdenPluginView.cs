using System;
using Lighden.View;
using Lighden.View.Win;
using VpBridge;

namespace Lighden;

public class LighdenPluginView(Core.LighdenModel model) : IPlugView, IPlugViewContentScaleSupport, IParameterFinder
{
    private const string HwndPlatformType = "HWND";
    // 描画領域の縦横比は 8:5 に固定される
    private const int AspectWidth = 8;
    private const int AspectHeight = 5;
    private const int MinWidth = 1024;
    private const int MinHeight = 640;
    private const int MaxWidth = 2048;
    private const int MaxHeight = 1280;

    private LighdenPage? _page;
    private ILighdenCanvas? _canvas;
    private ViewRect _size = new() { Right = MinWidth, Bottom = MinHeight };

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
            _canvas = LighdenCanvas.Create(parent, _size, _page ??= LighdenPage.Create(model));
            return _canvas is null ? HResult.False : HResult.Ok;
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

    HResult IPlugView.SetFrame(IPlugFrame frame) => HResult.Ok;

    HResult IPlugView.CanResize() => HResult.True;

    HResult IPlugView.CheckSizeConstraint(ref ViewRect rect)
    {
        var requestedWidth = rect.Width;
        var requestedHeight = rect.Height;
        var clampedWidth = Math.Clamp(requestedWidth, MinWidth, MaxWidth);
        var clampedHeight = Math.Clamp(requestedHeight, MinHeight, MaxHeight);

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
        return HResult.Ok;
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
