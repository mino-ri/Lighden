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

    private const int SyncInterval = 2;
    private const int SpectrumValueCount = 256;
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
    private readonly IResourceTexture _sourceTexture;
    private (int width, int height)? _changedSize;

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
                _visuals.Clear();
                _visuals.Enqueue(_rootVisual);
                Clear();
            }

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

    public void Dispose()
    {
        _imagePixelShader.Dispose();
        _spectrumPixelShader.Dispose();
        _logSpectrumPixelShader.Dispose();
        _sourceTexture.Dispose();
        _graphics.Dispose();
    }
}
