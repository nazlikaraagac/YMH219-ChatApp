namespace ChatApp.Core.Models;

/// <summary>Kind of message displayed in the chat or server log.</summary>
public enum ChatMessageKind
{
    Public,
    Private,
    System,
    Error
}

/// <summary>Represents one chat or system message with timestamp.</summary>
public sealed record ChatMessage(
    DateTime Timestamp,
    string Sender,
    string Recipient,
    string Text,
    ChatMessageKind Kind,
    bool IsOwn = false)
{
    public string TimeText => Timestamp.ToString("HH:mm:ss");

    public string ToExportLine() => Kind switch
    {
        ChatMessageKind.Private => $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] [PM {Sender} -> {Recipient}] {Text}",
        ChatMessageKind.System  => $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] [SYSTEM] {Text}",
        ChatMessageKind.Error   => $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] [ERROR] {Text}",
        _                       => $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] {Sender}: {Text}"
    };
}
