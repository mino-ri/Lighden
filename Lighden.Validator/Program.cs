using NPlug.Validator;
using Lighden;

var factory = LighdenPlugin.GetFactory();
if (!AudioPluginValidator.Validate(factory.Export, TextWriter.Null, Console.Error))
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("検証に失敗しました。");
}
else
{
    Console.WriteLine("検証成功");
}

Console.ReadLine();
