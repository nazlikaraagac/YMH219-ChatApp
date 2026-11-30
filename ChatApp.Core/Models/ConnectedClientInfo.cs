namespace ChatApp.Core.Models;

/// <summary>Basic information about a client connected to the server.</summary>
public sealed record ConnectedClientInfo(
    string Username,
    string EndPoint,
    DateTime ConnectedAt)
{
    public string ConnectedTimeText => ConnectedAt.ToString("HH:mm:ss");

    public override string ToString() => $"{Username}  ({EndPoint})  •  {ConnectedTimeText}";
}
