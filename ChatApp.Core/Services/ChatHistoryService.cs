using System.Text;
using ChatApp.Core.Models;

namespace ChatApp.Core.Services;

/// <summary>Exports chat or server log history to a local .txt file.</summary>
public static class ChatHistoryService
{
    public static (bool Success, string Message) TrySave(string path, string title, IReadOnlyCollection<ChatMessage> messages)
    {
        try
        {
            using var writer = new StreamWriter(path, append: false, new UTF8Encoding(false));
            writer.WriteLine($"# {title} - YMH 219");
            writer.WriteLine($"# Saved at: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"# Total messages: {messages.Count}");
            writer.WriteLine("# -------------------------------------------------------------------");

            foreach (var msg in messages)
                writer.WriteLine(msg.ToExportLine());

            return (true, $"Saved {messages.Count} messages to {Path.GetFileName(path)}.");
        }
        catch (Exception ex) when (ex is IOException
                                       or UnauthorizedAccessException
                                       or ArgumentException
                                       or NotSupportedException)
        {
            return (false, $"Could not save file: {ex.Message}");
        }
    }
}
