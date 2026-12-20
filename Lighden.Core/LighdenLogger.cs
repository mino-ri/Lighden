using System.Runtime.CompilerServices;
using System.Text;

namespace Lighden;
public static class LighdenLogger
{
    private static readonly DateTimeOffset StartTime = DateTimeOffset.Now;
    private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "lighden.txt");

    public static void WriteAccess(object[] args, [CallerMemberName] string caller = "")
    {
        try
        {
            var writer = new StringBuilder();
            var now = DateTimeOffset.Now;
            writer.Append($"{now} ({now - StartTime})  {caller}");
            foreach (var arg in args)
            {
                writer.Append($" {arg}");
            }
            writer.AppendLine();
            File.AppendAllText(LogPath, writer.ToString());
        }
        catch { }
    }

    public static void WriteLog(string message)
    {
        try
        {
            var writer = new StringBuilder();
            var now = DateTimeOffset.Now;
            writer.AppendLine($"{now} ({now - StartTime})  {message}");
            File.AppendAllText(LogPath, writer.ToString());
        }
        catch { }
    }

    public static void WriteException(Exception ex,
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string caller = "")
    {
        try
        {
            var writer = new StringBuilder();
            var now = DateTimeOffset.Now;
            writer.AppendLine($"{now} ({now - StartTime})  Error on {caller} [{filePath}:{lineNumber}]");
            writer.AppendLine(ex.ToString());
            File.AppendAllText(LogPath, writer.ToString());
        }
        catch { }
    }
}
