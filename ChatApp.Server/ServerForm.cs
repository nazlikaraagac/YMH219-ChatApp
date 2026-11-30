using ChatApp.Core.Models;
using ChatApp.Core.Services;
using ChatApp.Core.UI;

namespace ChatApp.Server;

/// <summary>Main window for the TCP Chat Server.</summary>
public sealed class ServerForm : Form
{
    private readonly ChatServerEngine _engine = new();
    private readonly List<ChatMessage> _logs = new();

    private readonly GroovyHeader _header = new()
    {
        HeaderTitle = "GROOVY CHAT SERVER",
        Subtitle    = "YMH 219  \u2022  TCP/IP Multi-Client Room & Private Message Router",
        StatusText  = "Stopped",
        StatusColor = RetroPalette.Crimson
    };

    private readonly NumericUpDown _portInput = new()
    {
        Minimum   = 1024,
        Maximum   = 65535,
        Value     = 5000,
        Width     = 84,
        Font      = new Font("Segoe UI Semibold", 10f),
        BackColor = RetroPalette.Surface,
        ForeColor = RetroPalette.PlumInk
    };

    private readonly RetroButton _startBtn = new()
        { Text = "\u25B6  Start Server", BaseColor = RetroPalette.Berry, Size = new Size(134, 36) };
    private readonly RetroButton _stopBtn = new()
        { Text = "\u25A0  Stop Server", BaseColor = RetroPalette.Crimson, Size = new Size(134, 36), Enabled = false };
    private readonly RetroButton _saveBtn = new()
        { Text = "Save Log .txt", BaseColor = RetroPalette.Marigold, TextColor = RetroPalette.PlumInk, Size = new Size(124, 36) };
    private readonly RetroButton _clearBtn = new()
        { Text = "Clear Log", BaseColor = RetroPalette.Orchid, TextColor = RetroPalette.PlumInk, Size = new Size(108, 36) };

    private readonly ChatListBox _logList = new() { Dock = DockStyle.Fill };
    private readonly ListBox _clientsList = new()
    {
        Dock          = DockStyle.Fill,
        BorderStyle   = BorderStyle.None,
        BackColor     = RetroPalette.Surface,
        ForeColor     = RetroPalette.PlumInk,
        Font          = new Font("Segoe UI", 9.5f),
        ItemHeight    = 26,
        IntegralHeight = false
    };

    private readonly Label _clientsTitle = new()
    {
        Text      = "CONNECTED CLIENTS (0)",
        Dock      = DockStyle.Top,
        Height    = 32,
        Font      = new Font("Segoe UI Semibold", 9.5f),
        ForeColor = RetroPalette.Berry,
        BackColor = RetroPalette.Cream,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding   = new Padding(10, 0, 0, 0)
    };

    private readonly TextBox _announceBox = new()
    {
        Dock        = DockStyle.Fill,
        BorderStyle = BorderStyle.FixedSingle,
        Font        = new Font("Segoe UI", 10f),
        BackColor   = RetroPalette.Surface,
        ForeColor   = RetroPalette.PlumInk,
        PlaceholderText = "Broadcast a server announcement..."
    };

    private readonly RetroButton _sendNoticeBtn = new()
        { Text = "Broadcast", BaseColor = RetroPalette.Orange, Size = new Size(106, 32), Enabled = false };

    public ServerForm()
    {
        Text          = "Groovy Chat Server - YMH 219";
        BackColor     = RetroPalette.Cream;
        Font          = new Font("Segoe UI", 9.5f);
        ClientSize    = new Size(980, 660);
        MinimumSize   = new Size(860, 560);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        WireEvents();
    }

    private void BuildLayout()
    {
        var toolbar = new FlowLayoutPanel
        {
            Dock      = DockStyle.Top,
            Height    = 56,
            Padding   = new Padding(18, 10, 18, 8),
            BackColor = RetroPalette.Cream
        };

        var portLabel = new Label
        {
            Text      = "Port:",
            AutoSize  = true,
            ForeColor = RetroPalette.PlumInk,
            Font      = new Font("Segoe UI Semibold", 10f),
            Margin    = new Padding(0, 7, 6, 0)
        };
        _portInput.Margin = new Padding(0, 5, 16, 0);
        foreach (var b in new[] { _startBtn, _stopBtn, _saveBtn, _clearBtn })
            b.Margin = new Padding(0, 0, 10, 0);

        toolbar.Controls.AddRange(new Control[] { portLabel, _portInput, _startBtn, _stopBtn, _saveBtn, _clearBtn });

        // Main split area
        var body = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 1,
            Padding     = new Padding(18, 4, 18, 16),
            BackColor   = RetroPalette.Cream
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Left: Server log + broadcast bar
        var leftCard = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = RetroPalette.Surface,
            Margin    = new Padding(0, 0, 10, 0),
            Padding   = new Padding(1)
        };
        var logTitle = new Label
        {
            Text        = "SERVER ACTIVITY & MESSAGE LOG",
            UseMnemonic = false,
            Dock        = DockStyle.Top,
            Height    = 32,
            Font      = new Font("Segoe UI Semibold", 9.5f),
            ForeColor = RetroPalette.Orange,
            BackColor = RetroPalette.Cream,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding   = new Padding(10, 0, 0, 0)
        };

        var announceBar = new TableLayoutPanel
        {
            Dock        = DockStyle.Bottom,
            Height      = 44,
            ColumnCount = 2,
            Padding     = new Padding(8, 6, 8, 6),
            BackColor   = RetroPalette.Cream
        };
        announceBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        announceBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116));
        _announceBox.Margin = new Padding(0, 2, 8, 0);
        announceBar.Controls.Add(_announceBox, 0, 0);
        announceBar.Controls.Add(_sendNoticeBtn, 1, 0);

        leftCard.Controls.Add(_logList);
        leftCard.Controls.Add(logTitle);
        leftCard.Controls.Add(announceBar);

        // Right: Connected clients
        var rightCard = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = RetroPalette.Surface,
            Margin    = new Padding(10, 0, 0, 0),
            Padding   = new Padding(1)
        };
        rightCard.Controls.Add(_clientsList);
        rightCard.Controls.Add(_clientsTitle);

        body.Controls.Add(leftCard, 0, 0);
        body.Controls.Add(rightCard, 1, 0);

        Controls.Add(body);
        Controls.Add(toolbar);
        Controls.Add(_header);
    }

    private void WireEvents()
    {
        _startBtn.Click += (_, _) => StartServer();
        _stopBtn.Click  += (_, _) => _engine.Stop();
        _clearBtn.Click += (_, _) => { _logs.Clear(); _logList.Items.Clear(); };
        _saveBtn.Click  += OnSaveLog;

        _sendNoticeBtn.Click += async (_, _) => await SendAnnouncementAsync();
        _announceBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendAnnouncementAsync();
            }
        };

        _engine.MessageLogged += msg => BeginInvoke(() => AppendLog(msg));
        _engine.ClientsChanged += clients => BeginInvoke(() => RefreshClients(clients));
        _engine.StateChanged   += running => BeginInvoke(() => ApplyState(running));

        FormClosed += (_, _) => _engine.Dispose();
    }

    private void StartServer()
    {
        try
        {
            _engine.Start((int)_portInput.Value);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Server could not start on port {_portInput.Value}:\n{ex.Message}",
                "Server Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task SendAnnouncementAsync()
    {
        string text = _announceBox.Text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        _announceBox.Clear();
        await _engine.BroadcastSystemAsync(text);
    }

    private void AppendLog(ChatMessage msg)
    {
        _logs.Add(msg);
        _logList.Items.Add(msg);
        int visible = Math.Max(1, _logList.ClientSize.Height / 48);
        _logList.TopIndex = Math.Max(0, _logList.Items.Count - visible);
    }

    private void RefreshClients(IReadOnlyList<ConnectedClientInfo> clients)
    {
        _clientsTitle.Text = $"CONNECTED CLIENTS ({clients.Count})";
        _clientsList.BeginUpdate();
        _clientsList.Items.Clear();
        foreach (var c in clients)
            _clientsList.Items.Add(c.ToString());
        _clientsList.EndUpdate();
    }

    private void ApplyState(bool running)
    {
        _startBtn.Enabled      = !running;
        _portInput.Enabled     = !running;
        _stopBtn.Enabled       = running;
        _sendNoticeBtn.Enabled = running;

        _header.StatusText  = running ? $"Listening :{_engine.Port}" : "Stopped";
        _header.StatusColor = running ? RetroPalette.Orange : RetroPalette.Crimson;
    }

    private void OnSaveLog(object? sender, EventArgs e)
    {
        if (_logs.Count == 0)
        {
            MessageBox.Show(this, "No log entries to save yet.", "Save Log",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Filter   = "Text files (*.txt)|*.txt",
            FileName = $"server_log_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var (ok, msg) = ChatHistoryService.TrySave(dlg.FileName, "Groovy Chat Server Log", _logs);
        MessageBox.Show(this, msg, ok ? "Saved" : "Error",
            MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
    }
}
