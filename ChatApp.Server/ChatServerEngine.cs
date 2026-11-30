using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using ChatApp.Core.Models;
using ChatApp.Core.Protocol;

namespace ChatApp.Server;

/// <summary>
/// Asynchronous TCP chat server supporting multiple clients in one room
/// plus direct private messages between connected users.
/// </summary>
public sealed class ChatServerEngine : IDisposable
{
    private sealed class ClientSession
    {
        public required string Username { get; init; }
        public required string EndPoint { get; init; }
        public required DateTime ConnectedAt { get; init; }
        public required TcpClient Tcp { get; init; }
        public required StreamReader Reader { get; init; }
        public required StreamWriter Writer { get; init; }
        public SemaphoreSlim WriteLock { get; } = new(1, 1);

        public ConnectedClientInfo ToInfo() => new(Username, EndPoint, ConnectedAt);
    }

    private readonly ConcurrentDictionary<string, ClientSession> _clients =
        new(StringComparer.OrdinalIgnoreCase);

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;

    public bool IsRunning { get; private set; }
    public int Port { get; private set; }

    public event Action<ChatMessage>? MessageLogged;
    public event Action<IReadOnlyList<ConnectedClientInfo>>? ClientsChanged;
    public event Action<bool>? StateChanged;

    public IReadOnlyList<ConnectedClientInfo> GetClients() =>
        _clients.Values
            .OrderBy(c => c.ConnectedAt)
            .Select(c => c.ToInfo())
            .ToList();

    public void Start(int port)
    {
        if (IsRunning) return;

        Port = port;
        _cts = new CancellationTokenSource();
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();

        IsRunning = true;
        StateChanged?.Invoke(true);
        Log(ChatMessageKind.System, "SERVER", $"Server started on port {port}. Waiting for clients...");

        _ = AcceptLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        if (!IsRunning) return;

        IsRunning = false;
        _cts?.Cancel();

        try { _listener?.Stop(); } catch { /* ignore on shutdown */ }

        foreach (var session in _clients.Values)
        {
            try { session.Tcp.Close(); } catch { /* ignore */ }
        }
        _clients.Clear();

        NotifyClientsChanged();
        StateChanged?.Invoke(false);
        Log(ChatMessageKind.System, "SERVER", "Server stopped.");
    }

    public async Task BroadcastSystemAsync(string text)
    {
        if (!IsRunning || string.IsNullOrWhiteSpace(text)) return;

        var packet = new ChatPacket
        {
            Type = PacketType.SystemNotice,
            Sender = "SERVER",
            Text = text.Trim(),
            Timestamp = DateTime.Now
        };
        Log(ChatMessageKind.System, "SERVER", packet.Text);
        await BroadcastPacketAsync(packet);
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener is not null)
        {
            try
            {
                var tcp = await _listener.AcceptTcpClientAsync(ct);
                _ = HandleClientAsync(tcp, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception ex)
            {
                if (!ct.IsCancellationRequested)
                    Log(ChatMessageKind.Error, "SERVER", $"Accept error: {ex.Message}");
            }
        }
    }

    private async Task HandleClientAsync(TcpClient tcp, CancellationToken ct)
    {
        string endPoint = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown";
        ClientSession? session = null;

        try
        {
            var stream = tcp.GetStream();
            using var reader = new StreamReader(stream, new UTF8Encoding(false), leaveOpen: true);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

            // First packet must be Join
            string? firstLine = await reader.ReadLineAsync(ct);
            if (firstLine is null) return;

            var join = ChatPacket.Deserialize(firstLine);
            if (join is null || join.Type != PacketType.Join)
                return;

            string username = join.Sender.Trim();
            if (string.IsNullOrWhiteSpace(username) || username.Length > 24)
            {
                await SendRawAsync(writer, new ChatPacket
                {
                    Type = PacketType.JoinError,
                    Text = "Username must be between 1 and 24 characters."
                });
                return;
            }

            session = new ClientSession
            {
                Username = username,
                EndPoint = endPoint,
                ConnectedAt = DateTime.Now,
                Tcp = tcp,
                Reader = reader,
                Writer = writer
            };

            if (!_clients.TryAdd(username, session))
            {
                session = null;
                await SendRawAsync(writer, new ChatPacket
                {
                    Type = PacketType.JoinError,
                    Text = $"Username '{username}' is already connected."
                });
                return;
            }

            await SendPacketAsync(session, new ChatPacket
            {
                Type = PacketType.JoinAck,
                Sender = "SERVER",
                Text = $"Welcome to the room, {username}!",
                Users = GetUsernames()
            });

            NotifyClientsChanged();
            Log(ChatMessageKind.System, "SERVER", $"{username} ({endPoint}) joined.");

            await BroadcastPacketAsync(new ChatPacket
            {
                Type = PacketType.SystemNotice,
                Sender = "SERVER",
                Text = $"{username} joined the chat.",
                Timestamp = DateTime.Now
            });
            await BroadcastUserListAsync();

            // Main receive loop
            while (!ct.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(ct);
                if (line is null) break;

                var packet = ChatPacket.Deserialize(line);
                if (packet is null) continue;

                await ProcessPacketAsync(session, packet);
            }
        }
        catch (OperationCanceledException) { }
        catch (IOException) { /* client disconnected unexpectedly */ }
        catch (Exception ex)
        {
            Log(ChatMessageKind.Error, "SERVER", $"Client error ({endPoint}): {ex.Message}");
        }
        finally
        {
            if (session is not null && _clients.TryRemove(session.Username, out _))
            {
                NotifyClientsChanged();
                Log(ChatMessageKind.System, "SERVER", $"{session.Username} ({session.EndPoint}) disconnected.");

                if (IsRunning)
                {
                    await BroadcastPacketAsync(new ChatPacket
                    {
                        Type = PacketType.SystemNotice,
                        Sender = "SERVER",
                        Text = $"{session.Username} left the chat.",
                        Timestamp = DateTime.Now
                    });
                    await BroadcastUserListAsync();
                }
            }

            try { tcp.Close(); } catch { /* ignore */ }
        }
    }

    private async Task ProcessPacketAsync(ClientSession sender, ChatPacket packet)
    {
        string text = packet.Text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        packet.Sender = sender.Username;
        packet.Timestamp = DateTime.Now;

        if (packet.Type == PacketType.PrivateMessage)
        {
            string target = packet.Target.Trim();
            if (_clients.TryGetValue(target, out var recipient))
            {
                Log(ChatMessageKind.Private, sender.Username, text, recipient.Username);
                await SendPacketAsync(recipient, packet);
                if (!ReferenceEquals(recipient, sender))
                    await SendPacketAsync(sender, packet);
            }
            else
            {
                await SendPacketAsync(sender, new ChatPacket
                {
                    Type = PacketType.SystemNotice,
                    Sender = "SERVER",
                    Text = $"User '{target}' is not online.",
                    Timestamp = DateTime.Now
                });
            }
            return;
        }

        if (packet.Type == PacketType.PublicMessage)
        {
            Log(ChatMessageKind.Public, sender.Username, text);
            await BroadcastPacketAsync(packet);
        }
    }

    private string[] GetUsernames() =>
        _clients.Values.OrderBy(c => c.ConnectedAt).Select(c => c.Username).ToArray();

    private Task BroadcastUserListAsync() =>
        BroadcastPacketAsync(new ChatPacket
        {
            Type = PacketType.UserList,
            Users = GetUsernames(),
            Timestamp = DateTime.Now
        });

    private async Task BroadcastPacketAsync(ChatPacket packet)
    {
        foreach (var client in _clients.Values)
            await SendPacketAsync(client, packet);
    }

    private static async Task SendPacketAsync(ClientSession session, ChatPacket packet)
    {
        await session.WriteLock.WaitAsync();
        try
        {
            await session.Writer.WriteLineAsync(packet.Serialize());
        }
        catch { /* handled in read loop */ }
        finally
        {
            session.WriteLock.Release();
        }
    }

    private static async Task SendRawAsync(StreamWriter writer, ChatPacket packet)
    {
        try { await writer.WriteLineAsync(packet.Serialize()); } catch { /* ignore */ }
    }

    private void NotifyClientsChanged() => ClientsChanged?.Invoke(GetClients());

    private void Log(ChatMessageKind kind, string sender, string text, string recipient = "") =>
        MessageLogged?.Invoke(new ChatMessage(DateTime.Now, sender, recipient, text, kind));

    public void Dispose() => Stop();
}
