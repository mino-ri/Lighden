using System;
using System.Collections.Generic;
using System.Text;
using VpBridge;

namespace Lighden;

public class LighdenController : ModelEditController<LighdenModel>, IPluginClassInfoProvider
{
    public static PluginClassInfo ClassInfo { get; } = new PluginClassInfo
    {
        Category = PluginCategory.Controller,
        Name = "Lighden Controller",
        ClassId = new("0586733e-57cd-47a4-8e54-9dd4bc0148a6"),
        Vendor = "Minori",
    };

    // private LighdenViewModel? _viewModel;
    // private LighdenPluginView? _view;
    private Dictionary<ControllerNumber, uint> _controllerAssignments;

    public LighdenController() : base()
    {
        _controllerAssignments = new()
        {
            [ControllerNumber.PitchBend] = Model.Primary.PitchBendParameter.ParameterId,
            [ControllerNumber.CtrlModWheel] = Model.Primary.VibratoWidthParameter.ParameterId,
            [ControllerNumber.CtrlExpression] = Model.Primary.ExpressionParameter.ParameterId,
            [ControllerNumber.CtrlPan] = Model.Primary.PanParameter.ParameterId,
        };
    }

    protected override bool TryGetMidiControllerAssignment(int busIndex, short channel, ControllerNumber midiControllerNumber, out uint parameterId)
    {
        return _controllerAssignments.TryGetValue(midiControllerNumber, out parameterId);
    }

    // UI 実装後にコメントアウト解除
    // protected override IAudioPluginView? CreateView()
    // {
    //     _viewModel ??= new LighdenViewModel(Model, this);
    //     return _view ??= new LighdenPluginView(_viewModel);
    // }
    // 
    // protected override void OnParameterValueChanged(AudioParameter parameter, bool parameterValueChangedFromHost)
    // {
    //     base.OnParameterValueChanged(parameter, parameterValueChangedFromHost);
    //     _view?.OnParameterChanged(parameter.Id.Value);
    // }

    internal void OnLoaded(Dictionary<ushort, double> valueDictionary)
    {
        // if (_view is { } view)
        // {
        //     foreach (var (key, _) in valueDictionary)
        //     {
        //         view.OnParameterChanged(key);
        //     }
        // }
    }
}
