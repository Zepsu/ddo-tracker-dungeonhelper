using DungeonTracker.Services;

namespace DungeonTracker;

/// <summary>
/// Popup window showing exactly what the plugin sends to the DDO Tracker API,
/// plus the raw SDK data it was built from. Refreshable, copyable, saveable.
/// </summary>
public sealed class LiveSheetDebugForm : Form
{
    private readonly Func<string> _reportFactory;
    private readonly TextBox _txtReport;
    private readonly Button _btnRefresh;
    private readonly Button _btnCopy;
    private readonly Button _btnSave;
    private readonly Label _lblStatus;

    public LiveSheetDebugForm(Func<string> reportFactory)
    {
        _reportFactory = reportFactory;

        Text = "Character sheet debug — data sent to DDO Tracker";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(980, 700);
        MinimumSize = new Size(600, 400);
        BackColor = UiTheme.PanelBack;
        ForeColor = UiTheme.TextPrimary;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        ShowIcon = false;
        ShowInTaskbar = true;

        var toolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40,
            BackColor = UiTheme.PanelBack,
            Padding = new Padding(8, 6, 8, 6)
        };

        _btnRefresh = MakeButton("Refresh", new Point(8, 6));
        _btnRefresh.Click += async (_, _) => await RefreshReportAsync().ConfigureAwait(true);

        _btnCopy = MakeButton("Copy all", new Point(126, 6));
        _btnCopy.Click += (_, _) => OnCopyClick();

        _btnSave = MakeButton("Save…", new Point(244, 6));
        _btnSave.Click += (_, _) => OnSaveClick();

        _lblStatus = new Label
        {
            AutoSize = true,
            Location = new Point(370, 12),
            ForeColor = UiTheme.TextMuted,
            Text = string.Empty
        };

        toolbar.Controls.Add(_btnRefresh);
        toolbar.Controls.Add(_btnCopy);
        toolbar.Controls.Add(_btnSave);
        toolbar.Controls.Add(_lblStatus);

        _txtReport = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            WordWrap = false,
            ScrollBars = ScrollBars.Both,
            BackColor = Color.FromArgb(18, 20, 26),
            ForeColor = UiTheme.TextPrimary,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 9F, FontStyle.Regular, GraphicsUnit.Point),
            Text = "Generating report…"
        };

        Controls.Add(_txtReport);
        Controls.Add(toolbar);

        Shown += async (_, _) => await RefreshReportAsync().ConfigureAwait(true);
    }

    private static Button MakeButton(string text, Point location)
    {
        var button = new Button
        {
            Text = text,
            Location = location,
            Size = new Size(110, 28)
        };
        UiTheme.StyleButton(button);
        return button;
    }

    private async Task RefreshReportAsync()
    {
        _btnRefresh.Enabled = false;
        _lblStatus.Text = "Generating…";
        try
        {
            var report = await Task.Run(_reportFactory).ConfigureAwait(true);
            _txtReport.Text = report;
            _txtReport.SelectionStart = 0;
            _txtReport.SelectionLength = 0;
            _lblStatus.Text = $"Generated {DateTime.Now:HH:mm:ss} · {report.Length:N0} chars";
        }
        catch (Exception ex)
        {
            _txtReport.Text = $"Report generation failed:\r\n{ex}";
            _lblStatus.Text = "Failed";
        }
        finally
        {
            _btnRefresh.Enabled = true;
        }
    }

    private void OnCopyClick()
    {
        try
        {
            StaClipboard.SetText(_txtReport.Text);
            _lblStatus.Text = "Copied to clipboard";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Copy failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnSaveClick()
    {
        try
        {
            var path = StaSaveFileDialog.Show(
                "Save sheet debug report",
                "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                $"sheet-debug-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            if (path == null)
                return;

            File.WriteAllText(path, _txtReport.Text);
            _lblStatus.Text = $"Saved to {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
