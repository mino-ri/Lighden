using System;
using System.Collections.Generic;
using NPlug;

namespace Lighden;

public class LighdenController : AudioController<LighdenModel>
{
    // private LighdenViewModel? _viewModel;
    // private LighdenPluginView? _view;

    public static readonly Guid ClassId = new("0586733e-57cd-47a4-8e54-9dd4bc0148a6");

    public LighdenController()
    {
        Model.Controller = this;
        SetMidiCCMapping(AudioMidiControllerNumber.PitchBend, Model.PitchBendParameter);
        SetMidiCCMapping(AudioMidiControllerNumber.ModWheel, Model.VibratoWidthParameter);
        SetMidiCCMapping(AudioMidiControllerNumber.Expression, Model.ExpressionParameter);
        SetMidiCCMapping(AudioMidiControllerNumber.Pan, Model.PanParameter);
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
