using System;
using System.Runtime.InteropServices;
using VpBridge;

namespace Lighden;

public static class LighdenFactory
{
    [UnmanagedCallersOnly(EntryPoint = "GetPluginFactory")]
    public static nint GetPluginFactory()
    {
        try
        {
            var factory = new AudioPluginFactory(new PFactoryInfo
            {
                Vendor = "Minori",
                Email = "hojo.origami@gmail.com",
                Url = "https://github.com/mino-ri/Lighden",
            });
            factory.Register<LighdenProcessor>();
            factory.Register<LighdenController>();
            return factory.ExportToNative();
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return 0;
        }
    }
}
