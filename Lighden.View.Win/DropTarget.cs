using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lighden.View.Win;

[StructLayout(LayoutKind.Sequential)]
internal struct PointL
{
    public int X;
    public int Y;
}

[GeneratedComInterface]
[Guid("00000122-0000-0000-C000-000000000046")]
internal partial interface IDropTarget
{
    // IDataObject は RCW を作らずに参照カウントを即座に解放できるよう、生ポインターで受け取る
    [PreserveSig]
    int DragEnter(nint dataObject, uint keyState, PointL point, ref uint effect);

    [PreserveSig]
    int DragOver(uint keyState, PointL point, ref uint effect);

    [PreserveSig]
    int DragLeave();

    [PreserveSig]
    int Drop(nint dataObject, uint keyState, PointL point, ref uint effect);
}

/// <summary>キャンバスのウィンドウに対する OLE ドラッグ＆ドロップを受け付けます。</summary>
[GeneratedComClass]
internal sealed partial class DropTarget(LighdenCanvas canvas) : IDropTarget
{
    private const int SOk = 0;
    private const uint DropEffectNone = 0;
    private const uint DropEffectCopy = 1;

    private readonly LighdenCanvas _canvas = canvas;
    private bool _hasText;

    public int DragEnter(nint dataObject, uint keyState, PointL point, ref uint effect)
    {
        _hasText = OleDataObject.HasText(dataObject);
        return DragOver(keyState, point, ref effect);
    }

    public int DragOver(uint keyState, PointL point, ref uint effect)
    {
        var isAccepted = _hasText && (effect & DropEffectCopy) != 0 && _canvas.OnDragOver(point.X, point.Y);
        effect = isAccepted ? DropEffectCopy : DropEffectNone;
        return SOk;
    }

    public int DragLeave()
    {
        _hasText = false;
        _canvas.OnDragLeave();
        return SOk;
    }

    public int Drop(nint dataObject, uint keyState, PointL point, ref uint effect)
    {
        var isAccepted = _hasText
            && (effect & DropEffectCopy) != 0
            && OleDataObject.TryGetText(dataObject, out var text)
            && _canvas.OnDropText(point.X, point.Y, text);
        if (!isAccepted)
        {
            _canvas.OnDragLeave();
        }

        _hasText = false;
        effect = isAccepted ? DropEffectCopy : DropEffectNone;
        return SOk;
    }
}

/// <summary>ウィンドウへの <see cref="DropTarget"/> の登録を管理します。</summary>
internal sealed partial class DropTargetRegistration : IDisposable
{
    private static readonly StrategyBasedComWrappers ComWrappers = new();
    private static readonly Guid DropTargetInterfaceId = new("00000122-0000-0000-C000-000000000046");

    private readonly nint _hwnd;
    private bool _isDisposed;

    private DropTargetRegistration(nint hwnd)
    {
        _hwnd = hwnd;
    }

    /// <summary>ウィンドウにドロップターゲットを登録します。登録できなかった場合は <see langword="null"/> を返します。</summary>
    public static DropTargetRegistration? Register(nint hwnd, LighdenCanvas canvas)
    {
        // S_FALSE (既に初期化済み) の場合も OleUninitialize との対応が必要
        if (OleInitialize(0) < 0) return null;

        var unknown = ComWrappers.GetOrCreateComInterfaceForObject(new DropTarget(canvas), CreateComInterfaceFlags.None);
        try
        {
            if (Marshal.QueryInterface(unknown, in DropTargetInterfaceId, out var dropTarget) < 0)
            {
                OleUninitialize();
                return null;
            }

            try
            {
                if (RegisterDragDrop(hwnd, dropTarget) < 0)
                {
                    OleUninitialize();
                    return null;
                }
            }
            finally
            {
                Marshal.Release(dropTarget);
            }
        }
        finally
        {
            Marshal.Release(unknown);
        }

        return new DropTargetRegistration(hwnd);
    }

    public void Dispose()
    {
        if (_isDisposed) return;

        RevokeDragDrop(_hwnd);
        OleUninitialize();
        _isDisposed = true;
    }

    [LibraryImport("ole32.dll")]
    private static partial int OleInitialize(nint reserved);

    [LibraryImport("ole32.dll")]
    private static partial void OleUninitialize();

    [LibraryImport("ole32.dll")]
    private static partial int RegisterDragDrop(nint hwnd, nint dropTarget);

    [LibraryImport("ole32.dll")]
    private static partial int RevokeDragDrop(nint hwnd);
}

/// <summary>OLE の IDataObject からテキストを取り出します。</summary>
internal static unsafe partial class OleDataObject
{
    private const ushort ClipboardFormatUnicodeText = 13;
    private const ushort ClipboardFormatHDrop = 15;
    private const uint DataAspectContent = 1;
    private const uint TypeMediumHGlobal = 1;

    // IDataObject の vtable 上の位置 (IUnknown の 3 メソッドに続く)
    private const int GetDataSlot = 3;
    private const int QueryGetDataSlot = 5;

    [StructLayout(LayoutKind.Sequential)]
    private struct FormatEtc
    {
        public ushort ClipboardFormat;
        public nint TargetDevice;
        public uint Aspect;
        public int Index;
        public uint TypeMedium;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StorageMedium
    {
        public uint TypeMedium;
        public nint Handle;
        public nint UnknownForRelease;
    }

    private static FormatEtc CreateFormat(ushort clipboardFormat) => new()
    {
        ClipboardFormat = clipboardFormat,
        Aspect = DataAspectContent,
        Index = -1,
        TypeMedium = TypeMediumHGlobal,
    };

    private static nint GetVirtualMethod(nint dataObject, int slot) => (*(nint**)dataObject)[slot];

    private static bool QueryGetData(nint dataObject, ushort clipboardFormat)
    {
        var format = CreateFormat(clipboardFormat);
        var queryGetData = (delegate* unmanaged[Stdcall]<nint, FormatEtc*, int>)GetVirtualMethod(dataObject, QueryGetDataSlot);
        return queryGetData(dataObject, &format) == 0;
    }

    private static bool TryGetData(nint dataObject, ushort clipboardFormat, out StorageMedium medium)
    {
        var format = CreateFormat(clipboardFormat);
        var getData = (delegate* unmanaged[Stdcall]<nint, FormatEtc*, StorageMedium*, int>)GetVirtualMethod(dataObject, GetDataSlot);
        StorageMedium result;
        var hresult = getData(dataObject, &format, &result);
        medium = result;
        return hresult >= 0 && result.TypeMedium == TypeMediumHGlobal && result.Handle != 0;
    }

    /// <summary>データがテキストまたはファイルを含むかどうかを判定します。</summary>
    public static bool HasText(nint dataObject)
    {
        return dataObject != 0
            && (QueryGetData(dataObject, ClipboardFormatUnicodeText) || QueryGetData(dataObject, ClipboardFormatHDrop));
    }

    /// <summary>
    /// データからテキストを取り出します。
    /// ファイルが含まれる場合は先頭のファイルの内容を、そうでなければテキストを取り出します。
    /// </summary>
    public static bool TryGetText(nint dataObject, out string text)
    {
        text = "";
        if (dataObject == 0) return false;

        return TryGetFileText(dataObject, ref text) || TryGetUnicodeText(dataObject, ref text);
    }

    private static bool TryGetUnicodeText(nint dataObject, ref string text)
    {
        if (!TryGetData(dataObject, ClipboardFormatUnicodeText, out var medium)) return false;

        try
        {
            var pointer = GlobalLock(medium.Handle);
            if (pointer == 0) return false;

            try
            {
                text = Marshal.PtrToStringUni(pointer) ?? "";
                return true;
            }
            finally
            {
                GlobalUnlock(medium.Handle);
            }
        }
        finally
        {
            ReleaseStgMedium(ref medium);
        }
    }

    private static bool TryGetFileText(nint dataObject, ref string text)
    {
        if (!TryGetData(dataObject, ClipboardFormatHDrop, out var medium)) return false;

        string path;
        try
        {
            var length = DragQueryFileW(medium.Handle, 0, null, 0);
            if (length == 0) return false;

            var buffer = new char[length + 1];
            fixed (char* bufferPointer = buffer)
            {
                if (DragQueryFileW(medium.Handle, 0, bufferPointer, (uint)buffer.Length) == 0) return false;
            }

            path = new string(buffer, 0, (int)length);
        }
        finally
        {
            ReleaseStgMedium(ref medium);
        }

        try
        {
            text = File.ReadAllText(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint GlobalLock(nint handle);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GlobalUnlock(nint handle);

    [LibraryImport("ole32.dll")]
    private static partial void ReleaseStgMedium(ref StorageMedium medium);

    [LibraryImport("shell32.dll")]
    private static partial uint DragQueryFileW(nint drop, uint fileIndex, char* fileName, uint fileNameLength);
}
