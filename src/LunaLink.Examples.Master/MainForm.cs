using LunaLink;
using LunaLink.Examples;

namespace LunaLink.Examples.Master;

internal sealed class MainForm : Form
{
    private readonly LunaLinkNodeTracker _tracker;
    private readonly UiLogBuffer _logBuffer;
    private readonly System.Windows.Forms.Timer _poll = new() { Interval = 1000 };
    private readonly Label _status = UiTheme.Label("●  STOPPED", 9, true, UiTheme.Muted);
    private readonly Label _node = UiTheme.Label("No node connected", 9, false, UiTheme.Muted);
    private readonly Label _tagCount = UiTheme.Label("0", 20, true);
    private readonly Button _start = UiTheme.Button("Start listening", true);
    private readonly Button _stop = UiTheme.Button("Stop listening");
    private readonly Button _browse = UiTheme.Button("Browse tags");
    private readonly NumericUpDown _setpoint = new() {
        Minimum = (decimal)DemoTags.SetpointMin, Maximum = (decimal)DemoTags.SetpointMax,
        Value = (decimal)DemoTags.DefaultSetpoint, DecimalPlaces = 1, Increment = 0.5m, Width = 84,
        BackColor = UiTheme.SurfaceAlt, ForeColor = UiTheme.Text, BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 11), Margin = new Padding(0, 4, 8, 0), TextAlign = HorizontalAlignment.Right
    };
    private readonly Button _write = UiTheme.Button("Write setpoint", true);
    private readonly Label _writeResult = UiTheme.Label("No write sent yet", 9, false, UiTheme.Muted);
    private readonly DataGridView _grid = new();
    private readonly RichTextBox _logs = UiTheme.LogBox();
    private readonly Dictionary<Guid, int> _rows = [];
    private readonly Dictionary<Guid, LunaLinkTagInventory> _metadata = [];
    private bool _listening;
    private bool _writing;
    private NodeState? _connectedNode;

    public MainForm(MasterEvents events, UiLogBuffer logs, MasterServerController server, LunaLinkNodeTracker tracker)
    {
        _tracker = tracker;
        _logBuffer = logs;
        UiTheme.Configure(this, "LunaLink · Master Example", new Size(1080, 760));
        _stop.Enabled = false;
        _browse.Enabled = false;
        SetWriteEnabled(false);
        ConfigureGrid();

        var root = new TableLayoutPanel {
            Dock = DockStyle.Fill, Padding = new Padding(28), ColumnCount = 1, RowCount = 5,
            BackColor = UiTheme.Window
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildToolbar(), 0, 1);
        root.Controls.Add(BuildWritePanel(), 0, 2);
        root.Controls.Add(BuildDataPanel(), 0, 3);
        root.Controls.Add(BuildLogPanel(), 0, 4);
        Controls.Add(root);

        _start.Click += async (_, _) => await ChangeListeningAsync(server, true, logs);
        _stop.Click += async (_, _) => await ChangeListeningAsync(server, false, logs);
        _write.Click += async (_, _) => await WriteSetpointAsync();
        _browse.Click += async (_, _) => await BrowseAsync();
        _poll.Tick += (_, _) => RefreshNodeStatus();
        _poll.Start();
        events.TagReceived += reading => OnUi(() => ShowReading(reading));
        logs.MessageAdded += message => OnUi(() => AppendLog(message));
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = UiTheme.Window };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var titles = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        titles.Controls.Add(UiTheme.Label("LUNALINK  /  EXAMPLES", 8.5f, true, UiTheme.Accent));
        titles.Controls.Add(UiTheme.Label("Master station", 22, true));
        header.Controls.Add(titles, 0, 0);
        var status = UiTheme.Card(new Padding(14, 10, 14, 10));
        status.AutoSize = true;
        status.Controls.Add(_status);
        header.Controls.Add(status, 1, 0);
        return header;
    }

    private Control BuildToolbar()
    {
        var card = UiTheme.Card(new Padding(18, 14, 18, 14));
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 0, 12);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Left, AutoSize = true, WrapContents = false };
        buttons.Controls.Add(_start);
        buttons.Controls.Add(_stop);
        buttons.Controls.Add(_browse);
        card.Controls.Add(buttons);
        var details = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false };
        _node.Margin = new Padding(0, 10, 20, 0);
        details.Controls.Add(_node);
        var endpoint = UiTheme.Label("TCP  •  0.0.0.0:7788", 9, true, UiTheme.Muted);
        endpoint.Margin = new Padding(0, 10, 0, 0);
        details.Controls.Add(endpoint);
        card.Controls.Add(details);
        return card;
    }

    private Control BuildWritePanel()
    {
        var card = UiTheme.Card(new Padding(18, 14, 18, 14));
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 0, 12);
        var row = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        var title = UiTheme.Label("REMOTE WRITE", 8.5f, true, UiTheme.Muted);
        title.Margin = new Padding(0, 12, 18, 0);
        row.Controls.Add(title);
        var tag = UiTheme.Label(DemoTags.SetpointName, 9.5f);
        tag.Margin = new Padding(0, 10, 12, 0);
        row.Controls.Add(tag);
        row.Controls.Add(_setpoint);
        var unit = UiTheme.Label("°C", 9.5f, false, UiTheme.Muted);
        unit.Margin = new Padding(0, 10, 16, 0);
        row.Controls.Add(unit);
        row.Controls.Add(_write);
        _writeResult.Margin = new Padding(8, 10, 0, 0);
        row.Controls.Add(_writeResult);
        card.Controls.Add(row);
        return card;
    }

    private Control BuildDataPanel()
    {
        var card = UiTheme.Card(new Padding(1));
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 0, 12);
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, BackColor = UiTheme.Border };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var header = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Surface };
        var title = UiTheme.Label("LIVE TAGS", 8.5f, true, UiTheme.Muted);
        title.Location = new Point(14, 16);
        header.Controls.Add(title);
        _tagCount.Dock = DockStyle.Right;
        _tagCount.Padding = new Padding(0, 7, 16, 0);
        header.Controls.Add(_tagCount);
        shell.Controls.Add(header, 0, 0);
        shell.Controls.Add(_grid, 0, 1);
        card.Controls.Add(shell);
        return card;
    }

    private Control BuildLogPanel()
    {
        var card = UiTheme.Card(new Padding(1));
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 0, 0);
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, BackColor = UiTheme.Border };
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var title = UiTheme.Label("ACTIVITY LOG", 8.5f, true, UiTheme.Muted);
        title.Dock = DockStyle.Fill;
        title.BackColor = UiTheme.Surface;
        title.Padding = new Padding(14, 12, 0, 0);
        shell.Controls.Add(title, 0, 0);
        shell.Controls.Add(_logs, 0, 1);
        card.Controls.Add(shell);
        return card;
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = UiTheme.Surface;
        _grid.BorderStyle = BorderStyle.None;
        _grid.GridColor = UiTheme.Border;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 40;
        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle {
            BackColor = UiTheme.SurfaceAlt, ForeColor = UiTheme.Muted, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            SelectionBackColor = UiTheme.SurfaceAlt, Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        _grid.DefaultCellStyle = new DataGridViewCellStyle {
            BackColor = UiTheme.Surface, ForeColor = UiTheme.Text, SelectionBackColor = Color.FromArgb(29, 78, 125),
            SelectionForeColor = UiTheme.Text, Padding = new Padding(5)
        };
        _grid.RowTemplate.Height = 38;
        _grid.Columns.Add("Name", "TAG");
        _grid.Columns.Add("Value", "VALUE");
        _grid.Columns.Add("Unit", "UNIT");
        _grid.Columns.Add("Quality", "QUALITY");
        _grid.Columns.Add("DataType", "TYPE");
        _grid.Columns.Add("Timestamp", "TIMESTAMP (UTC)");
        _grid.Columns.Add("Description", "DESCRIPTION");
        _grid.Columns[0].FillWeight = 130;
        _grid.Columns[2].FillWeight = 50;
        _grid.Columns[5].FillWeight = 120;
        _grid.Columns[6].FillWeight = 220;
    }

    private async Task ChangeListeningAsync(MasterServerController server, bool start, UiLogBuffer logs)
    {
        _start.Enabled = false;
        _stop.Enabled = false;
        try
        {
            if (start) await server.StartAsync(); else await server.StopAsync();
            _listening = start;
            _start.Enabled = !start;
            _stop.Enabled = start;
            RefreshNodeStatus();
        }
        catch (Exception ex)
        {
            SetStatus("LISTENER FAILED", UiTheme.Danger);
            _start.Enabled = true;
            logs.Add($"{DateTime.Now:HH:mm:ss} [Error] UI: {ex.Message}");
        }
    }

    /// <summary>
    /// Reads the live node list from <see cref="LunaLinkNodeTracker"/>. The tracker removes a node when its
    /// connection drops, and keeps a node that reconnected before its old connection was detected as dead.
    /// </summary>
    private void RefreshNodeStatus()
    {
        _connectedNode = _listening
            ? _tracker.GetAllNodes().FirstOrDefault(n => n.Connection.IsAlive)
            : null;

        _node.Text = _connectedNode is { } node
            ? $"{node.NodeName} ({node.NodeId})  •  {node.Connection.RemoteEndpoint}"
            : "No node connected";

        if (!_listening) SetStatus("STOPPED", UiTheme.Muted);
        else if (_connectedNode is null) SetStatus("LISTENING  •  7788", UiTheme.Accent);
        else SetStatus("NODE CONNECTED", UiTheme.Success);

        SetWriteEnabled(_connectedNode is not null && !_writing);
        _browse.Enabled = _connectedNode is not null;
    }

    /// <summary>
    /// Reads the tag list of the connected node with its units, ranges and descriptions (protocol 2.0, capability
    /// <c>browse-v1</c>). The Master needs no tag configuration of its own: the node describes its tags.
    /// </summary>
    private async Task BrowseAsync()
    {
        if (_connectedNode is not { } node) return;
        _browse.Enabled = false;
        try
        {
            var tags = await _tracker.BrowseAsync(node.NodeId);
            foreach (var tag in tags)
            {
                if (!Guid.TryParse(tag.Id, out var id)) continue;
                _metadata[id] = tag;
                if (!_rows.TryGetValue(id, out var row))
                {
                    row = _grid.Rows.Add();
                    _rows[id] = row;
                    _grid.Rows[row].Cells["Name"].Value = tag.Name;
                    _grid.Rows[row].Cells["DataType"].Value = tag.DataType;
                }
                ShowMetadata(row, tag);
            }
            _tagCount.Text = _rows.Count.ToString();
            _logBuffer.Add($"{DateTime.Now:HH:mm:ss} [Information] UI: Browse {node.NodeId} -> {tags.Count} tags");
        }
        catch (Exception ex)
        {
            _logBuffer.Add($"{DateTime.Now:HH:mm:ss} [Error] UI: Browse failed: {ex.Message}");
        }
        finally
        {
            RefreshNodeStatus();
        }
    }

    private void ShowMetadata(int row, LunaLinkTagInventory tag)
    {
        var range = tag.RangeLow is { } low && tag.RangeHigh is { } high
            ? $" (range {low:G} to {high:G}{(tag.Writable ? ", writable" : "")})"
            : "";
        _grid.Rows[row].Cells["Unit"].Value = tag.Unit;
        _grid.Rows[row].Cells["Description"].Value = tag.Description + range;
    }

    // A flat WinForms button keeps its background when disabled, so dim it explicitly.
    private void SetWriteEnabled(bool enabled)
    {
        _write.Enabled = enabled;
        _write.BackColor = enabled ? UiTheme.Accent : UiTheme.SurfaceAlt;
        _write.FlatAppearance.BorderColor = enabled ? UiTheme.Accent : UiTheme.Border;
    }

    private async Task WriteSetpointAsync()
    {
        if (_connectedNode is not { } node) return;
        var value = (double)_setpoint.Value;
        _writing = true;
        SetWriteEnabled(false);
        ShowWriteResult($"Writing {value:F1} °C…", UiTheme.Muted);
        try
        {
            // LunaLink assigns a command ID and a 30 second expiry. The node executes each command ID once and
            // reports Succeeded, Failed (rejected by the node), Expired, or Unknown (no answer within 5 seconds).
            var result = await _tracker.SendWriteCommandWithResultAsync(node.NodeId, new TagWriteCmdMessage
            {
                TagId = LunaLinkSerializer.GuidToBytes(DemoTags.SetpointId),
                TagName = DemoTags.SetpointName,
                DataType = (byte)LunaLinkDataType.Float64,
                ValueBytes = LunaLinkValueEncoder.Encode(value, LunaLinkDataType.Float64)
            });

            var color = result.Status switch
            {
                LunaLinkWriteStatus.Succeeded => UiTheme.Success,
                LunaLinkWriteStatus.Unknown => UiTheme.Muted,
                _ => UiTheme.Danger
            };
            ShowWriteResult($"{result.Status}  •  {value:F1} °C  •  command {result.CommandId?[..8]}", color);
            var detail = result.ErrorMessage is { } error && error != result.Status.ToString() ? $" ({error})" : "";
            _logBuffer.Add($"{DateTime.Now:HH:mm:ss} [Information] UI: Write {DemoTags.SetpointName}={value:F1} -> {result.Status}{detail}");
        }
        catch (Exception ex)
        {
            ShowWriteResult("Write failed", UiTheme.Danger);
            _logBuffer.Add($"{DateTime.Now:HH:mm:ss} [Error] UI: {ex.Message}");
        }
        finally
        {
            _writing = false;
            RefreshNodeStatus();
        }
    }

    private void ShowWriteResult(string text, Color color) { _writeResult.Text = text; _writeResult.ForeColor = color; }

    private void SetStatus(string text, Color color) { _status.Text = $"●  {text}"; _status.ForeColor = color; }

    private void AppendLog(string message)
    {
        _logs.AppendText(message + Environment.NewLine);
        _logs.SelectionStart = _logs.TextLength;
        _logs.ScrollToCaret();
    }

    private void ShowReading(TagReading reading)
    {
        if (!_rows.TryGetValue(reading.Id, out var index))
        {
            index = _grid.Rows.Add();
            _rows[reading.Id] = index;
            if (_metadata.TryGetValue(reading.Id, out var tag)) ShowMetadata(index, tag);
        }
        var cells = _grid.Rows[index].Cells;
        cells["Name"].Value = reading.Name;
        cells["Value"].Value = reading.Value ?? string.Empty;
        cells["Quality"].Value = reading.Quality;
        cells["DataType"].Value = reading.DataType;
        cells["Timestamp"].Value = reading.Timestamp.UtcDateTime.ToString("HH:mm:ss.fff");
        _tagCount.Text = _rows.Count.ToString();
    }

    private void OnUi(Action action)
    {
        if (IsDisposed) return;
        if (InvokeRequired) BeginInvoke(action); else action();
    }
}
