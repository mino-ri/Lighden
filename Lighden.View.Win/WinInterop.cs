using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using VpBridge;

namespace Lighden.View.Win;

internal static unsafe partial class WinInterop
{
    private const string ClassName = "LighdenPlugin";
    private static bool ClassRegistered = false;
    private static readonly Dictionary<nint, LighdenCanvas> ActiveCanvases = [];

    public static void AddCanvas(nint hwnd, LighdenCanvas canvas)
    {
        ActiveCanvases[hwnd] = canvas;
    }

    public static void RemoveCanvas(nint hwnd)
    {
        ActiveCanvases.Remove(hwnd);
    }

    public static void RegisterClass()
    {
        if (ClassRegistered) return;

        var instance = GetModuleHandleW(null);
        if (instance == 0) return;

        using var className = new InteropString(ClassName);
        RegisterClassExW(new WindowClassEx
        {
            Size = (uint)Marshal.SizeOf<WindowClassEx>(),
            Style = CsVRedraw | CsHRedraw | CsDoubleClick,
            WndProc = &WndProc,
            Instance = instance,
            Cursor = LoadImageW(0, "#32512", 2, 0, 0, 0x0040 | 0x8000),
            ClassName = className.NativePtr,
        });

        ClassRegistered = true;
    }

    const uint CsVRedraw = 0x0001;
    const uint CsHRedraw = 0x0002;
    const uint CsDoubleClick = 0x0008;

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint GetModuleHandleW(string? lpModuleName);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial ushort RegisterClassExW(in WindowClassEx wcx);

    [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint LoadImageW(nint instance, string name, uint uType, int cxDesired, int cyDesired, uint fuLoad);

    public static nint CreateWindow(nint parentHandle, ViewRect rect)
    {
        return CreateWindowExW(0, ClassName, "", WsChild | WsVisible, rect.Left, rect.Top, rect.Width, rect.Height, parentHandle, nint.Zero, nint.Zero, 0);
    }

    const uint WsChild = 0x40000000;
    const uint WsVisible = 0x10000000;

    [LibraryImport("user32.dll")]
    private static partial nint CreateWindowExW(uint dwExStyle, [MarshalAs(UnmanagedType.LPWStr)] string pszClassName, [MarshalAs(UnmanagedType.LPWStr)] string pszWindowName, uint dwStyle, int x, int y, int nWidth, int nHeight, nint hWndParent, nint hMenu, nint hInstance, nuint pParam);

    public static void ResizeWindow(nint hwnd, ViewRect rect)
    {
        SetWindowPos(hwnd, 0, rect.Left, rect.Top, rect.Width, rect.Height, SWP_NOZORDER | SWP_NOACTIVATE);
    }

    const uint SWP_NOZORDER = 0x0004;
    const uint SWP_NOACTIVATE = 0x0010;

    [LibraryImport("user32.dll")]
    private static partial nint SetWindowPos(nint hwnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    public static (int x, int y) ScreenToClient(nint hwnd, int screenX, int screenY)
    {
        var point = new Point { X = screenX, Y = screenY };
        ScreenToClient(hwnd, ref point);
        return (point.X, point.Y);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ScreenToClient(nint hwnd, ref Point point);

    public const uint StandardDpi = 96;

    /// <summary>ウィンドウの DPI を取得します。取得できない場合は <see cref="StandardDpi"/> を返します。</summary>
    public static uint GetDpi(nint hwnd)
    {
        var dpi = GetDpiForWindow(hwnd);
        return dpi == 0 ? StandardDpi : dpi;
    }

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint hwnd);

    public static void DisposeWindow(nint hwnd)
    {
        DestroyWindow(hwnd);
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyWindow(nint hwnd);

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct WindowClassEx
    {
        public uint Size;
        public uint Style;
        public delegate* unmanaged[Stdcall]<nint, WindowMessage, nint, nint, nint> WndProc;
        public int ClsExtra;
        public int WndExtra;
        public nint Instance;
        public nint Icon;
        public nint Cursor;
        public nint Background;
        public nint MenuName;
        public nint ClassName;
        public nint IconSm;
    }

    private readonly ref struct InteropString(string str)
    {
        public readonly nint NativePtr = Marshal.StringToHGlobalUni(str);
        public void Dispose() => Marshal.FreeHGlobal(NativePtr);
    }

    [LibraryImport("user32.dll")]
    private static partial nint DefWindowProcW(nint hWnd, WindowMessage uMsg, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    private static partial nint SetCapture(nint hWnd);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ReleaseCapture();

    private static void TrackMouseLeave(nint hwnd)
    {
        var trackMouseEvent = new TrackMouseEventInfo
        {
            Size = (uint)sizeof(TrackMouseEventInfo),
            Flags = TmeLeave,
            TrackWindow = hwnd,
        };
        TrackMouseEvent(ref trackMouseEvent);
    }

    const uint TmeLeave = 0x00000002;

    [StructLayout(LayoutKind.Sequential)]
    private struct TrackMouseEventInfo
    {
        public uint Size;
        public uint Flags;
        public nint TrackWindow;
        public uint HoverTime;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TrackMouseEvent(ref TrackMouseEventInfo eventTrack);

    private static (short x, short y) GetCoordinates(nint lParam)
    {
        var x = (short)(ushort)((uint)lParam & 0xffffu);
        var y = (short)(ushort)(((uint)lParam >> 16) & 0xffffu);
        return (x, y);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint WndProc(nint hWnd, WindowMessage message, nint wParam, nint lParam)
    {
        LighdenCanvas? canvas;
        switch (message)
        {
            // 子ウィンドウでは、Destroy に呼応して PostQuitMessage を送ってはいけない

            case WindowMessage.MouseMove:
                if (ActiveCanvases.TryGetValue(hWnd, out canvas))
                {
                    // WM_MOUSELEAVE を受け取るたびに監視が解除されるため、再び入ってきたときに監視し直す
                    if (!canvas.IsTrackingMouseLeave)
                    {
                        TrackMouseLeave(hWnd);
                        canvas.IsTrackingMouseLeave = true;
                    }

                    var (x, y) = GetCoordinates(lParam);
                    canvas.OnMouseMove(x, y);
                }
                return DefWindowProcW(hWnd, message, wParam, lParam);

            case WindowMessage.MouseLeave:
                if (ActiveCanvases.TryGetValue(hWnd, out canvas))
                {
                    canvas.IsTrackingMouseLeave = false;
                    canvas.OnMouseLeave();
                }
                return DefWindowProcW(hWnd, message, wParam, lParam);

            case WindowMessage.LeftButtonDown:
                SetCapture(hWnd);
                if (ActiveCanvases.TryGetValue(hWnd, out canvas))
                {
                    var (x, y) = GetCoordinates(lParam);
                    canvas.OnLeftButtonDown(x, y);
                }
                return DefWindowProcW(hWnd, message, wParam, lParam);

            case WindowMessage.LeftButtonUp:
                ReleaseCapture();
                if (ActiveCanvases.TryGetValue(hWnd, out canvas))
                {
                    var (x, y) = GetCoordinates(lParam);
                    canvas.OnLeftButtonUp(x, y);
                }
                return DefWindowProcW(hWnd, message, wParam, lParam);

            case WindowMessage.LeftButtonDoubleClick:
                if (ActiveCanvases.TryGetValue(hWnd, out canvas))
                {
                    var (x, y) = GetCoordinates(lParam);
                    canvas.OnLeftButtonDoubleClick(x, y);
                }
                return DefWindowProcW(hWnd, message, wParam, lParam);

            // 子ウィンドウには WM_DPICHANGED が届かず、親ウィンドウの DPI 変更後にこのメッセージが届く
            case WindowMessage.DpiChangedAfterParent:
                if (ActiveCanvases.TryGetValue(hWnd, out canvas))
                {
                    canvas.OnDpiChanged();
                }
                return DefWindowProcW(hWnd, message, wParam, lParam);

            default:
                return DefWindowProcW(hWnd, message, wParam, lParam);
        }
    }
}

public enum WindowMessage : uint
{
    Null = 0x0000,
    MouseMove = 0x0200,
    LeftButtonDown = 0x0201,
    LeftButtonUp = 0x0202,
    LeftButtonDoubleClick = 0x0203,
    MouseLeave = 0x02A3,
    DpiChangedAfterParent = 0x02E3,
    Mask = 0xFFFF,
}
