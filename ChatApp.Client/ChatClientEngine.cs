using System.Net.Sockets;
using System.Text;
using ChatApp.Core.Models;
using ChatApp.Core.Protocol;

namespace ChatApp.Client;

/// <summary>
/// Asynchronous TCP chat client handling connection, reconnection safety,
/// public room messages, private messages, and user list updates.
/// </summary>
public sealed class ChatClientEngine : IDisposable
{
    private TcpClient? _tcp;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cts;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public bool IsConnected { get; private set; }
    public string Username { get; private set; } = string.Empty;

    public event Action<ChatMessage>? MessageReceived;
    public event Action<string[]>? UsersUpdated;
    public event Action<bool>? ConnectionChanged;

    public async Task<(bool Success, string Error)> ConnectAsync(string host, int port, string username)
    {
        if (IsConnected) return (true, string.Empty);

        string trimmedUser = username.Trim();
        if (string.IsNullOrWhiteSpace(trimmedUser))
            return (false, "Please enter a username.");

        try
        {
            _tcp = new TcpClient();
            await _tcp.ConnectAsync(host.Trim(), port);

            var stream = _tcp.GetStream();
            _reader = new StreamReader(stream, new UTF8Encoding(false), leaveOpen: true);
            _writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

            await SendPacketAsync(new ChatPacket
            {
                Type = PacketType.Join,
                Sender = trimmedUser,
                Timestamp = DateTime.Now
            });

            string? ackLine = await _reader.ReadLineAsync();
            var ack = ackLine is null ? null : ChatPacket.Deserialize(ackLine);
            if (ack is null)
            {
                CleanupSocket();
                return (false, "Server closed the connection unexpectedly.");
            }

            if (ack.Type == PacketType.JoinError)
            {
                CleanupSocket();
                return (false, ack.Text);
            }

            Username = trimmedUser;
            IsConnected = true;
            _cts = new CancellationTokenSource();

            ConnectionChanged?.Invoke(true);
            UsersUpdated?.Invoke(ack.Users);
            MessageReceived?.Invoke(new ChatMessage(DateTime.Now, "SERVER", "", ack.Text, ChatMessageKind.System));

            _ = ReceiveLoopAsync(_cts.Token);
            return (true, string.Empty);
        }
        catch (Exception ex) when (ex is SocketException or IOException or ArgumentException)
        {
            CleanupSocket();
            return (false, $"Connection failed: {ex.Message}");
        }
    }

    public async Task SendPublicAsync(string text)
    {
        if (!IsConnected || string.IsNullOrWhiteSpace(text)) return;

        await SendPacketAsync(new ChatPacket
        {
            Type = PacketType.PublicMessage,
            Sender = Username,
            Text = text.Trim(),
            Timestamp = DateTime.Now
        });
    }

    public async Task SendPrivateAsync(string targetUser, string text)
    {
        if (!IsConnected || string.IsNullOrWhiteSpace(targetUser) || string.IsNullOrWhiteSpace(text)) return;

        await SendPacketAsync(new ChatPacket
        {
            Type = PacketType.PrivateMessage,
            Sender = Username,
            Target = targetUser.Trim(),
            Text = text.Trim(),
            Timestamp = DateTime.Now
        });
    }

    public void Disconnect(string reason = "Disconnected from server.")
    {
        if (!IsConnected) return;

        IsConnected = false;
        _cts?.Cancel();
        CleanupSocket();

        UsersUpdated?.Invoke(Array.Empty<string>());
        ConnectionChanged?.Invoke(false);
        MessageReceived?.Invoke(new ChatMessage(DateTime.Now, "SYSTEM", "", reason, ChatMessageKind.System));
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && _reader is not null)
            {
                string? line = await _reader.ReadLineAsync(ct);
                if (line is null) break;

                var packet = ChatPacket.Deserialize(line);
                if (packet is null) continue;

                switch (packet.Type)
                {
                    case PacketType.PublicMessage:
                        MessageReceived?.Invoke(new ChatMessage(
                            packet.Timestamp,
                            packet.Sender,
                            "",
                            packet.Text,
                            ChatMessageKind.Public,
                            string.Equals(packet.Sender, Username, StringComparison.OrdinalIgnoreCase)));
                        break;

                    case PacketType.PrivateMessage:
                        MessageReceived?.Invoke(new ChatMessage(
                            packet.Timestamp,
                            packet.Sender,
                            packet.Target,
                            packet.Text,
                            ChatMessageKind.Private,
                            string.Equals(packet.Sender, Username, StringComparison.OrdinalIgnoreCase)));
                        break;

                    case PacketType.SystemNotice:
                        MessageReceived?.Invoke(new ChatMessage(
                            packet.Timestamp,
                            packet.Sender,
                            "",
                            packet.Text,
                            ChatMessageKind.System));
                        break;

                    case PacketType.UserList:
                        UsersUpdated?.Invoke(packet.Users);
                        break;
                }
            }

            if (!ct.IsCancellationRequested)
                Disconnect("Connection lost: server closed the connection.");
        }
        catch (OperationCanceledException) { }
        catch (IOException ex)
        {
            if (!ct.IsCancellationRequested)
                Disconnect($"Connection error: {ex.Message}");
        }
        catch (Exception ex)
        {
            if (!ct.IsCancellationRequested)
                Disconnect($"Unexpected error: {ex.Message}");
        }
    }

    private async Task SendPacketAsync(ChatPacket packet)
    {
        if (_writer is null) return;

        await _writeLock.WaitAsync();
        try
        {
            await _writer.WriteLineAsync(packet.Serialize());
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            Disconnect($"Could not send message: {ex.Message}");
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private void CleanupSocket()
    {
        try { _writer?.Dispose(); } catch { /* ignore */ }
        try { _reader?.Dispose(); } catch { /* ignore */ }
        try { _tcp?.Close(); }      catch { /* ignore */ }
        _writer = null;
        _reader = null;
        _tcp = null;
    }

    public void Dispose() => Disconnect("Client closed.");
}
