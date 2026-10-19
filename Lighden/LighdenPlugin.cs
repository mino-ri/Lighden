using System;
using System.Runtime.CompilerServices;
using NPlug;

namespace Lighden;

public static class LighdenPlugin
{
    public static AudioPluginFactory GetFactory()
    {
        var factory = new AudioPluginFactory(new("Minori", "https://github.com/mino-ri/Lighden", "hojo.origami@gmail.com"));
        factory.RegisterPlugin(new AudioProcessorClassInfo(LighdenProcessor.ClassId, "Lighden", AudioProcessorCategory.Instrument), () => new LighdenProcessor());
        factory.RegisterPlugin(new AudioControllerClassInfo(LighdenController.ClassId, "Lighden Controller"), () => new LighdenController());
        return factory;
    }

    [ModuleInitializer]
    internal static void ExportThisPlugin()
    {
        try
        {
            AudioPluginFactoryExporter.Instance = GetFactory();
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteLog(ex.ToString());
        }
    }
}
