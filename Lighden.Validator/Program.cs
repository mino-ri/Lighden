using NPlug.Validator;
using Lighden;

var factory = LighdenPlugin.GetFactory();
if (!AudioPluginValidator.Validate(factory.Export, Console.Out, Console.Error))
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("検証に失敗しました。");
}
