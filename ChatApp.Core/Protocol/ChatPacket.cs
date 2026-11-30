using System.Text.Json;

namespace ChatApp.Core.Protocol;

/// <summary>Line-delimited JSON packets exchanged over TCP between Server and Client.</summary>
public enum PacketType
{
    Join,
    JoinAck,
    JoinError,
    PublicMessage,
    PrivateMessage,
    SystemNotice,
    UserList
}

public sealed class ChatPacket
{
    public PacketType Type { get; set; }
    public string Sender { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string[] Users { get; set; } = Array.Empty<string>();

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string Serialize() => JsonSerializer.Serialize(this, JsonOpts);

    public static ChatPacket? Deserialize(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        return JsonSerializer.Deserialize<ChatPacket>(line, JsonOpts);
    }
}
