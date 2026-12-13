using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using IndirectX;
using IndirectX.D3D11;
using IndirectX.Dxgi;
using IndirectX.Helper;

namespace Lighden.View.Win;

internal sealed class Renderer : IDisposable, IDrawingContext
{
    [StructLayout(LayoutKind.Sequential)]
    private struct ConstantBuffer
    {
        public Vector4 Scale;
        public Vector4 Location;
    }

    [InlineArray(SpectrumValueCount)]
    private struct SpectrumValues
    {
        private float _element;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SpectrumParameters
    {
        public Vector4 EvenBarColor;
        public Vector4 OddBarColor;
        public SpectrumValues Values;
    }

    [InlineArray(MaxPolylinePointCount)]
    private struct PolylinePoints
    {
        private Vector2 _element;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ShapeParameters
    {
        public Vector4 Color;
        public Vector2 ViewSize;
        public float LineThickness;
        public uint PolylinePointCount;
        public PolylinePoints Points;
    }

    private const int SyncInterval = 2;
    private const int SpectrumValueCount = 256;
    private const int MaxPolylinePointCount = 16;
    private readonly RectF _graphUvRect = new(0f, 1f, 1f, 0f);
    private readonly Color _background = new(0xFF2F3D4C);
    private readonly ConcurrentQueue<IVisual> _visuals = new();
    private readonly HashSet<IVisual> _renderedVisuals = [];
    private readonly Queue<IVisual> _prevVisuals = new();
    private readonly Graphics _graphics;
    private readonly IVisual _rootVisual;
    private readonly ArrayBuffer<Vertex> _vertexBuffer;
    private readonly ValueBuffer<SpectrumParameters> _spectrumBuffer;
    private readonly PixelShader _imagePixelShader;
    private readonly PixelShader _spectrumPixelShader;
    private readonly PixelShader _logSpectrumPixelShader;
    private readonly ValueBuffer<ShapeParameters> _shapeBuffer;
    private readonly PixelShader _solidPixelShader;
    private readonly PixelShader _polylinePixelShader;
    private readonly IResourceTexture _sourceTexture;
    private (int width, int height)? _changedSize;
    private Vector2 _viewSize;

    public Renderer(nint hwnd, int width, int height, IVisual rootVisual)
    {
        _graphics = new Graphics(hwnd, width, height,
            windowed: true,
            refreshRate: 60,
            syncInterval: SyncInterval,
            useZBuffer: false);

        _imagePixelShader = ShaderSource.LoadImagePixelShader(_graphics.Device);
        _spectrumPixelShader = ShaderSource.LoadSpectrumPixelShader(_graphics.Device);
        _logSpectrumPixelShader = ShaderSource.LoadLogSpectrumPixelShader(_graphics.Device);
        _solidPixelShader = ShaderSource.LoadSolidPixelShader(_graphics.Device);
        _polylinePixelShader = ShaderSource.LoadPolylinePixelShader(_graphics.Device);
        _viewSize = new Vector2(width, height);
        _graphics.SetVertexShader(ShaderSource.LoadVertexShader);
        _graphics.PixelShader = _imagePixelShader;
        _graphics.SetInputLayout(ShaderSource.LoadInputLayout,
            new InputElementDesc { SemanticName = "POSITION", Format = Format.R32G32B32A32Float },
            new InputElementDesc { SemanticName = "TEXCOORD", Format = Format.R32G32Float, AlignedByteOffset = 16 });

        _vertexBuffer = _graphics.RegisterVertexBuffer<Vertex>(0, 4);
        _vertexBuffer.Buffer[0] = new Vertex(0f, 0f, 0.5f, 1f, new Vector2(0f, 0f));
        _vertexBuffer.Buffer[1] = new Vertex(1f, 0f, 0.5f, 1f, new Vector2(0.75f, 0f));
        _vertexBuffer.Buffer[2] = new Vertex(0f, 1f, 0.5f, 1f, new Vector2(0f, 1f));
        _vertexBuffer.Buffer[3] = new Vertex(1f, 1f, 0.5f, 1f, new Vector2(0.75f, 1f));
        _graphics.RegisterConstantBuffer<ConstantBuffer>(0, ShaderStages.VertexShader).WriteByRef(
            new ConstantBuffer
            {
                Scale = new Vector4(2f, -2f, 1f, 1f),
                Location = new Vector4(-1f, 1f, 0f, 0f),
            });
        _spectrumBuffer = _graphics.RegisterConstantBuffer<SpectrumParameters>(1, ShaderStages.PixelShader);
        _shapeBuffer = _graphics.RegisterConstantBuffer<ShapeParameters>(2, ShaderStages.PixelShader);

        _sourceTexture = Resources.ImageResource.LoadMain(_graphics);
        _graphics.SetTexture(0, _sourceTexture);
        _graphics.SetBorderSampler(0);
        using var alphaBlendState = _graphics.CreateAlphaBlendState();
        _graphics.SetBlendState(alphaBlendState);
        _graphics.Context.InputAssembler.PrimitiveTopology = PrimitiveTopology.TriangleStrip;
        _rootVisual = rootVisual;
        _visuals.Enqueue(_rootVisual);
        Clear();
    }

    public void Frame()
    {
        try
        {
            if (_changedSize.HasValue)
            {
                var (width, height) = _changedSize.Value;
                _changedSize = null;
                _graphics.Resize(width, height);
                _viewSize = new Vector2(width, height);
                _visuals.Clear();
                _visuals.Enqueue(_rootVisual);
                Clear();
            }

            _rootVisual.UpdateFrame();

            while (_prevVisuals.TryDequeue(out var visual))
            {
                visual.Render(this);
            }

            _renderedVisuals.Clear();
            while (_visuals.TryDequeue(out var visual))
            {
                if (_renderedVisuals.Add(visual))
                {
                    visual.Render(this);
                    _prevVisuals.Enqueue(visual);
                }
            }

            _graphics.SwapChain.TryPresent(SyncInterval, PresentFlags.None);
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }
    }

    public void Resize(int width, int height)
    {
        _changedSize = (width, height);
    }

    internal void RegisterVisual(IVisual visual)
    {
        _visuals.Enqueue(visual);
    }

    public void Clear()
    {
        _graphics.ClearRenderTarget(_background);
    }

    public void DrawImage(in RectF clientRange, in RectF imageRange)
    {
        _vertexBuffer.Buffer[0].Vector.X = clientRange.Left;
        _vertexBuffer.Buffer[0].Vector.Y = clientRange.Top;
        _vertexBuffer.Buffer[0].Texture.X = imageRange.Left;
        _vertexBuffer.Buffer[0].Texture.Y = imageRange.Top;
        _vertexBuffer.Buffer[1].Vector.X = clientRange.Right;
        _vertexBuffer.Buffer[1].Vector.Y = clientRange.Top;
        _vertexBuffer.Buffer[1].Texture.X = imageRange.Right;
        _vertexBuffer.Buffer[1].Texture.Y = imageRange.Top;
        _vertexBuffer.Buffer[2].Vector.X = clientRange.Left;
        _vertexBuffer.Buffer[2].Vector.Y = clientRange.Bottom;
        _vertexBuffer.Buffer[2].Texture.X = imageRange.Left;
        _vertexBuffer.Buffer[2].Texture.Y = imageRange.Bottom;
        _vertexBuffer.Buffer[3].Vector.X = clientRange.Right;
        _vertexBuffer.Buffer[3].Vector.Y = clientRange.Bottom;
        _vertexBuffer.Buffer[3].Texture.X = imageRange.Right;
        _vertexBuffer.Buffer[3].Texture.Y = imageRange.Bottom;
        _vertexBuffer.Flush();
        _graphics.Draw(4);
    }

    public void DrawImage(in RectF clientRange, in RectF imageRange, float rotation)
    {
        if (rotation == 0f)
        {
            DrawImage(in clientRange, in imageRange);
            return;
        }

        var dx = imageRange.Width / 2f;
        var dy = imageRange.Height / 2f;
        var centerX = imageRange.Left + dx;
        var centerY = imageRange.Top + dy;
        var sin = MathF.Sin(-rotation);
        var cos = MathF.Cos(-rotation);
        var sinX = dx * sin;
        var cosX = dx * cos;
        var sinY = dy * sin;
        var cosY = dy * cos;

        _vertexBuffer.Buffer[0].Vector.X = clientRange.Left;
        _vertexBuffer.Buffer[0].Vector.Y = clientRange.Top;
        _vertexBuffer.Buffer[0].Texture.X = centerX - cosX + sinY;
        _vertexBuffer.Buffer[0].Texture.Y = centerY - sinX - cosY;
        _vertexBuffer.Buffer[1].Vector.X = clientRange.Right;
        _vertexBuffer.Buffer[1].Vector.Y = clientRange.Top;
        _vertexBuffer.Buffer[1].Texture.X = centerX + cosX + sinY;
        _vertexBuffer.Buffer[1].Texture.Y = centerY + sinX - cosY;
        _vertexBuffer.Buffer[2].Vector.X = clientRange.Left;
        _vertexBuffer.Buffer[2].Vector.Y = clientRange.Bottom;
        _vertexBuffer.Buffer[2].Texture.X = centerX - cosX - sinY;
        _vertexBuffer.Buffer[2].Texture.Y = centerY - sinX + cosY;
        _vertexBuffer.Buffer[3].Vector.X = clientRange.Right;
        _vertexBuffer.Buffer[3].Vector.Y = clientRange.Bottom;
        _vertexBuffer.Buffer[3].Texture.X = centerX + cosX - sinY;
        _vertexBuffer.Buffer[3].Texture.Y = centerY + sinX + cosY;
        _vertexBuffer.Flush();
        _graphics.Draw(4);
    }

    public void DrawSpectrumGraph(in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values)
    {
        DrawSpectrumGraphCore(_spectrumPixelShader, in clientRange, in evenBarColor, in oddBarColor, values);
    }

    public void DrawLogSpectrumGraph(in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values)
    {
        DrawSpectrumGraphCore(_logSpectrumPixelShader, in clientRange, in evenBarColor, in oddBarColor, values);
    }

    private void DrawSpectrumGraphCore(PixelShader pixelShader, in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values)
    {
        _spectrumBuffer.Value.EvenBarColor = evenBarColor;
        _spectrumBuffer.Value.OddBarColor = oddBarColor;
        values.CopyTo(_spectrumBuffer.Value.Values);
        _spectrumBuffer.Flush();
        _graphics.PixelShader = pixelShader;
        DrawImage(in clientRange, in _graphUvRect);
        _graphics.PixelShader = _imagePixelShader;
    }

    public void FillRectangle(in RectF clientRange, in Vector4 color)
    {
        _shapeBuffer.Value.Color = color;
        _shapeBuffer.Flush();
        _graphics.PixelShader = _solidPixelShader;
        DrawImage(in clientRange, in clientRange);
        _graphics.PixelShader = _imagePixelShader;
    }

    public void DrawPolyline(ReadOnlySpan<PointF> points, in Vector4 color, float thickness)
    {
        if (points.Length < 2) return;
        if (points.Length > MaxPolylinePointCount)
        {
            throw new ArgumentException($"The number of points must not exceed {MaxPolylinePointCount}.", nameof(points));
        }

        ref var parameters = ref _shapeBuffer.Value;
        parameters.Color = color;
        parameters.ViewSize = _viewSize;
        parameters.LineThickness = thickness;
        parameters.PolylinePointCount = (uint)points.Length;

        var left = float.MaxValue;
        var top = float.MaxValue;
        var right = float.MinValue;
        var bottom = float.MinValue;
        for (var i = 0; i < points.Length; i++)
        {
            var point = points[i];
            parameters.Points[i] = new Vector2(point.X, point.Y);
            left = MathF.Min(left, point.X);
            top = MathF.Min(top, point.Y);
            right = MathF.Max(right, point.X);
            bottom = MathF.Max(bottom, point.Y);
        }

        _shapeBuffer.Flush();

        // 塗りつぶし範囲を、線の太さの半分とアンチエイリアス用の 1 ピクセルだけ頂点の外接矩形から広げる
        var marginPixels = thickness * _viewSize.Y / 2f + 1f;
        var marginX = marginPixels / _viewSize.X;
        var marginY = marginPixels / _viewSize.Y;
        var clientRange = new RectF(left - marginX, top - marginY, right + marginX, bottom + marginY);

        _graphics.PixelShader = _polylinePixelShader;
        DrawImage(in clientRange, in clientRange);
        _graphics.PixelShader = _imagePixelShader;
    }

    public void Dispose()
    {
        _imagePixelShader.Dispose();
        _spectrumPixelShader.Dispose();
        _logSpectrumPixelShader.Dispose();
        _solidPixelShader.Dispose();
        _polylinePixelShader.Dispose();
        _sourceTexture.Dispose();
        _graphics.Dispose();
    }
}
