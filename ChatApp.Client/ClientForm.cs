using ChatApp.Core.Models;
using ChatApp.Core.Services;
using ChatApp.Core.UI;

namespace ChatApp.Client;

/// <summary>Main window for the TCP Chat Client.</summary>
public sealed class ClientForm : Form
{
    private const string AllRoomLabel = "All (Room)";

    private readonly ChatClientEngine _engine = new();
    private readonly List<ChatMessage> _history = new();

    private readonly GroovyHeader _header = new()
    {
        HeaderTitle = "GROOVY CHAT CLIENT",
        Subtitle    = "YMH 219  \u2022  Public Room & Private Messaging  (/w user msg)",
        StatusText  = "Disconnected",
        StatusColor = RetroPalette.Crimson
    };

    private readonly TextBox _hostBox = new()
    {
        Text = "127.0.0.1", Width = 118, BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 9.5f), BackColor = RetroPalette.Surface, ForeColor = RetroPalette.PlumInk
    };
    private readonly NumericUpDown _portInput = new()
    {
        Minimum = 1024, Maximum = 65535, Value = 5000, Width = 72,
        Font = new Font("Segoe UI", 9.5f), BackColor = RetroPalette.Surface, ForeColor = RetroPalette.PlumInk
    };
    private readonly TextBox _userBox = new()
    {
        Text = "Nazli", Width = 116, BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 9.5f), BackColor = RetroPalette.Surface, ForeColor = RetroPalette.PlumInk
    };

    private readonly RetroButton _connectBtn = new()
        { Text = "Connect", BaseColor = RetroPalette.Berry, Size = new Size(104, 34) };
    private readonly RetroButton _disconnectBtn = new()
        { Text = "Disconnect", BaseColor = RetroPalette.Crimson, Size = new Size(108, 34), Enabled = false };
    private readonly RetroButton _saveBtn = new()
        { Text = "Save .txt", BaseColor = RetroPalette.Marigold, TextColor = RetroPalette.PlumInk, Size = new Size(96, 34) };

    private readonly ChatListBox _chatList = new() { Dock = DockStyle.Fill };

    private readonly ComboBox _targetCombo = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Width         = 148,
        Font          = new Font("Segoe UI Semibold", 9f),
        BackColor     = RetroPalette.Surface,
        ForeColor     = RetroPalette.PlumInk
    };

    private readonly TextBox _messageBox = new()
    {
        Dock            = DockStyle.Fill,
        BorderStyle     = BorderStyle.FixedSingle,
        Font            = new Font("Segoe UI", 10f),
        BackColor       = RetroPalette.Surface,
        ForeColor       = RetroPalette.PlumInk,
        PlaceholderText = "Type a message (or /w username message for PM)...",
        Enabled         = false
    };

    private readonly RetroButton _sendBtn = new()
        { Text = "Send", BaseColor = RetroPalette.Orange, Size = new Size(96, 34), Enabled = false };

    private readonly Label _usersTitle = new()
    {
        Text      = "ONLINE USERS (0)",
        Dock      = DockStyle.Top,
        Height    = 32,
        Font      = new Font("Segoe UI Semibold", 9.5f),
        ForeColor = RetroPalette.Berry,
        BackColor = RetroPalette.Cream,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding   = new Padding(10, 0, 0, 0)
    };

    private readonly ListBox _usersList = new()
    {
        Dock          = DockStyle.Fill,
        BorderStyle   = BorderStyle.None,
        BackColor     = RetroPalette.Surface,
        ForeColor     = RetroPalette.PlumInk,
        Font          = new Font("Segoe UI Semibold", 9.5f),
        ItemHeight    = 26,
        IntegralHeight = false
    };

    public ClientForm()
    {
        Text          = "Groovy Chat Client - YMH 219";
        BackColor     = RetroPalette.Cream;
        Font          = new Font("Segoe UI", 9.5f);
        ClientSize    = new Size(940, 650);
        MinimumSize   = new Size(820, 540);
        StartPosition = FormStartPosition.CenterScreen;

        _targetCombo.Items.Add(AllRoomLabel);
        _targetCombo.SelectedIndex = 0;

        BuildLayout();
        WireEvents();
    }

    private void BuildLayout()
    {
        // Connection toolbar
        var bar = new FlowLayoutPanel
        {
            Dock         = DockStyle.Top,
            Height       = 54,
            Padding      = new Padding(18, 10, 18, 6),
            BackColor    = RetroPalette.Cream,
            WrapContents = false
        };

        Label Lbl(string t) => new()
        {
            Text      = t,
            AutoSize  = true,
            ForeColor = RetroPalette.PlumInk,
            Font      = new Font("Segoe UI Semibold", 9.5f),
            Margin    = new Padding(0, 7, 5, 0)
        };

        _hostBox.Margin      = new Padding(0, 4, 12, 0);
        _portInput.Margin    = new Padding(0, 4, 12, 0);
        _userBox.Margin      = new Padding(0, 4, 14, 0);
        _connectBtn.Margin   = new Padding(0, 0, 8, 0);
        _disconnectBtn.Margin = new Padding(0, 0, 8, 0);

        bar.Controls.AddRange(new Control[]
        {
            Lbl("Host:"), _hostBox,
            Lbl("Port:"), _portInput,
            Lbl("User:"), _userBox,
            _connectBtn, _disconnectBtn, _saveBtn
        });

        // Main split area
        var body = new TableLayoutPanel
        {
            Dock        = DockStyle.Fill,
            ColumnCount = 2,
            RowCount    = 1,
            Padding     = new Padding(18, 4, 18, 16),
            BackColor   = RetroPalette.Cream
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 73));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 27));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Left: Chat messages + compose bar
        var chatCard = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = RetroPalette.Surface,
            Margin    = new Padding(0, 0, 10, 0),
            Padding   = new Padding(1)
        };

        var chatTitle = new Label
        {
            Text      = "CHAT ROOM",
            Dock      = DockStyle.Top,
            Height    = 32,
            Font      = new Font("Segoe UI Semibold", 9.5f),
            ForeColor = RetroPalette.Orange,
            BackColor = RetroPalette.Cream,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding   = new Padding(10, 0, 0, 0)
        };

        var composeBar = new TableLayoutPanel
        {
            Dock        = DockStyle.Bottom,
            Height      = 48,
            ColumnCount = 3,
            Padding     = new Padding(8, 7, 8, 7),
            BackColor   = RetroPalette.Cream
        };
        composeBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 156));
        composeBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        composeBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));

        _targetCombo.Margin = new Padding(0, 4, 8, 0);
        _messageBox.Margin  = new Padding(0, 4, 8, 0);
        composeBar.Controls.Add(_targetCombo, 0, 0);
        composeBar.Controls.Add(_messageBox,  1, 0);
        composeBar.Controls.Add(_sendBtn,     2, 0);

        chatCard.Controls.Add(_chatList);
        chatCard.Controls.Add(chatTitle);
        chatCard.Controls.Add(composeBar);

        // Right: Online users
        var usersCard = new Panel
        {
            Dock      = DockStyle.Fill,
            BackColor = RetroPalette.Surface,
            Margin    = new Padding(10, 0, 0, 0),
            Padding   = new Padding(1)
        };
        usersCard.Controls.Add(_usersList);
        usersCard.Controls.Add(_usersTitle);

        body.Controls.Add(chatCard,  0, 0);
        body.Controls.Add(usersCard, 1, 0);

        Controls.Add(body);
        Controls.Add(bar);
        Controls.Add(_header);
    }

    private void WireEvents()
    {
        _connectBtn.Click    += async (_, _) => await ConnectAsync();
        _disconnectBtn.Click += (_, _) => _engine.Disconnect("You disconnected from the server.");
        _saveBtn.Click       += OnSaveHistory;
        _sendBtn.Click       += async (_, _) => await SendAsync();

        _messageBox.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendAsync();
            }
        };

        _usersList.SelectedIndexChanged += (_, _) =>
        {
            if (_usersList.SelectedItem is string user &&
                !string.Equals(user, _engine.Username, StringComparison.OrdinalIgnoreCase))
            {
                int idx = _targetCombo.Items.IndexOf(user);
                if (idx >= 0) _targetCombo.SelectedIndex = idx;
            }
        };

        _engine.MessageReceived   += msg => BeginInvoke(() => AppendMessage(msg));
        _engine.UsersUpdated      += users => BeginInvoke(() => RefreshUsers(users));
        _engine.ConnectionChanged += connected => BeginInvoke(() => ApplyConnectionState(connected));

        FormClosed += (_, _) => _engine.Dispose();
    }

    private async Task ConnectAsync()
    {
        _connectBtn.Enabled = false;
        var (ok, error) = await _engine.ConnectAsync(_hostBox.Text, (int)_portInput.Value, _userBox.Text);
        if (!ok)
        {
            _connectBtn.Enabled = true;
            AppendMessage(new ChatMessage(DateTime.Now, "CLIENT", "", error, ChatMessageKind.Error));
            MessageBox.Show(this, error, "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else
        {
            _messageBox.Focus();
        }
    }

    private async Task SendAsync()
    {
        string raw = _messageBox.Text.Trim();
        if (string.IsNullOrEmpty(raw)) return;

        _messageBox.Clear();

        // /w username message shortcut
        if (raw.StartsWith("/w ", StringComparison.OrdinalIgnoreCase))
        {
            var parts = raw.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3)
            {
                AppendMessage(new ChatMessage(DateTime.Now, "CLIENT", "",
                    "Usage: /w <username> <message>", ChatMessageKind.Error));
                return;
            }
            await _engine.SendPrivateAsync(parts[1], parts[2]);
            return;
        }

        string? selected = _targetCombo.SelectedItem as string;
        if (!string.IsNullOrEmpty(selected) && selected != AllRoomLabel)
            await _engine.SendPrivateAsync(selected, raw);
        else
            await _engine.SendPublicAsync(raw);
    }

    private void AppendMessage(ChatMessage msg)
    {
        _history.Add(msg);
        _chatList.Items.Add(msg);
        int visible = Math.Max(1, _chatList.ClientSize.Height / 48);
        _chatList.TopIndex = Math.Max(0, _chatList.Items.Count - visible);
    }

    private void RefreshUsers(string[] users)
    {
        _usersTitle.Text = $"ONLINE USERS ({users.Length})";

        _usersList.BeginUpdate();
        _usersList.Items.Clear();
        foreach (var u in users)
            _usersList.Items.Add(u);
        _usersList.EndUpdate();

        string? prev = _targetCombo.SelectedItem as string;
        _targetCombo.BeginUpdate();
        _targetCombo.Items.Clear();
        _targetCombo.Items.Add(AllRoomLabel);
        foreach (var u in users)
        {
            if (!string.Equals(u, _engine.Username, StringComparison.OrdinalIgnoreCase))
                _targetCombo.Items.Add(u);
        }
        int keep = prev is not null ? _targetCombo.Items.IndexOf(prev) : -1;
        _targetCombo.SelectedIndex = keep >= 0 ? keep : 0;
        _targetCombo.EndUpdate();
    }

    private void ApplyConnectionState(bool connected)
    {
        _connectBtn.Enabled    = !connected;
        _hostBox.Enabled       = !connected;
        _portInput.Enabled     = !connected;
        _userBox.Enabled       = !connected;

        _disconnectBtn.Enabled = connected;
        _messageBox.Enabled    = connected;
        _sendBtn.Enabled       = connected;

        _header.StatusText  = connected ? $"Online: {_engine.Username}" : "Disconnected";
        _header.StatusColor = connected ? RetroPalette.Orange : RetroPalette.Crimson;
    }

    private void OnSaveHistory(object? sender, EventArgs e)
    {
        if (_history.Count == 0)
        {
            MessageBox.Show(this, "No messages to save yet.", "Save Chat History",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Filter   = "Text files (*.txt)|*.txt",
            FileName = $"chat_history_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var (ok, msg) = ChatHistoryService.TrySave(dlg.FileName, $"Groovy Chat History ({_engine.Username})", _history);
        MessageBox.Show(this, msg, ok ? "Saved" : "Error",
            MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
    }
}
