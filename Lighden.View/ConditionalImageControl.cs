using VpBridge;

namespace Lighden.View;

internal class ConditionalImageControl<T> : Control<IAudioParameter<T>>
    where T : notnull
{
    private readonly Dictionary<T, RectF> _textureMap;
    private bool _drawTexture;
    private RectF _texture;

    public ConditionalImageControl(IAudioParameter<T> data, RectF rect, Dictionary<T, RectF> textureMap) : base(data, rect)
    {
        _textureMap = textureMap;
        _drawTexture = textureMap.TryGetValue(Data.Value, out _texture);
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (parameterId == Data.ParameterId)
        {
            _drawTexture = _textureMap.TryGetValue(Data.Value, out _texture);
            RequestRender();
        }
    }

    internal override void RenderCore(IDrawingContext context)
    {
        if (_drawTexture)
        {
            context.DrawImage(in GlobalRect, in _texture);
        }
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
