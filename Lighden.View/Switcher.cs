using VpBridge;

namespace Lighden.View;

internal class Switcher(StringListAudioParameter data, RectF control, RectF? baseTexture, RectF hoveredTexture, RectF activeTexture)
    : SwitcherBase<StringListAudioParameter>(data, data.List.Length, control, baseTexture, hoveredTexture, activeTexture, false)
{
    protected override int ActiveIndex
    {
        get => (int)Data.PlainValue;
        set
        {
            using var _ = Data.BeginEdit();
            Data.PlainValue = value;
        }
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (Data.ParameterId == parameterId)
        {
            RequestRender();
        }
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = Data.ParameterId;
        return true;
    }
}
