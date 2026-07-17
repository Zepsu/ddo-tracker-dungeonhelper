using System.Diagnostics;
using DungeonTracker.Models;
using DungeonTracker.Services;

namespace DungeonTracker;

/// <summary>
/// Configure / export page hosted inside <see cref="IngameUI"/> (not a popup Form).
/// </summary>
public sealed class DdoTrackerConfigPanel : UserControl
{
    private readonly DdoTrackerSyncService _cloudSync;
    private readonly QuestTrackerService _tracker;
    private readonly Label _lblAccount;
    private readonly Label _lblStatus;
    private readonly Label _lblGameChars;
    private readonly Label _lblWebsiteChars;
    private readonly Label _lblPending;
    private readonly ComboBox _cmbCharacter;
    private readonly CheckBox _chkAutoSync;
    private readonly Button _btnAccount;
    private readonly Button _btnSyncCharacters;
    private readonly Button _btnFlushPending;
    private readonly Button _btnRefresh;
    private readonly Button _btnOpenSite;
    private readonly Button _btnSheetDebug;
    private readonly Button _btnBack;
    private readonly Panel _pnlLogin;
    private readonly TextBox _txtIdentifier;
    private readonly TextBox _txtPassword;
    private readonly Button _btnLogin;
    private readonly RadioButton _rbBbCode;
    private readonly RadioButton _rbMarkdown;
    private readonly RadioButton _rbCsv;
    private readonly CheckBox _chkCopyClipboard;
    private readonly CheckBox _chkSaveFile;
    private readonly Button _btnDoExport;
    private readonly Label _lblExportHint;
    private bool _suppressCharacterEvents;
    private bool _suppressAutoSyncEvents;
    private bool _busy;

    public event Action? BackRequested;

    public DdoTrackerConfigPanel(DdoTrackerSyncService cloudSync, QuestTrackerService tracker)
    {
        _cloudSync = cloudSync;
        _tracker = tracker;

        Dock = DockStyle.Fill;
        BackColor = UiTheme.PanelBack;
        ForeColor = UiTheme.TextPrimary;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        Padding = new Padding(12, 0, 12, 0);

        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = UiTheme.PanelBack
        };

        var content = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(480, 560),
            BackColor = UiTheme.PanelBack
        };

        var y = 0;
        var lblTitle = new Label
        {
            Text = "Cloud sync & characters",
            Location = new Point(0, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = Color.White
        };
        y += 28;

        _lblAccount = new Label
        {
            Location = new Point(0, y),
            Size = new Size(340, 18),
            ForeColor = UiTheme.TextMuted
        };

        _btnAccount = MakeButton("Sign in", new Point(352, y - 2), new Size(94, 26));
        _btnAccount.Click += async (_, _) => await OnAccountClickAsync().ConfigureAwait(true);
        y += 28;

        _lblStatus = new Label
        {
            Location = new Point(0, y),
            Size = new Size(446, 32),
            ForeColor = Color.FromArgb(150, 200, 160)
        };
        y += 36;

        _pnlLogin = new Panel
        {
            Location = new Point(0, y),
            Size = new Size(446, 100),
            BackColor = Color.FromArgb(34, 38, 48),
            Visible = false
        };
        var lblId = new Label
        {
            Text = "Email or username",
            Location = new Point(8, 4),
            AutoSize = true,
            ForeColor = UiTheme.TextMuted
        };
        _txtIdentifier = new TextBox
        {
            Location = new Point(8, 22),
            Size = new Size(300, 23),
            BackColor = Color.FromArgb(18, 20, 26),
            ForeColor = UiTheme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle
        };
        var lblPw = new Label
        {
            Text = "Password",
            Location = new Point(8, 48),
            AutoSize = true,
            ForeColor = UiTheme.TextMuted
        };
        _txtPassword = new TextBox
        {
            Location = new Point(8, 66),
            Size = new Size(300, 23),
            UseSystemPasswordChar = true,
            BackColor = Color.FromArgb(18, 20, 26),
            ForeColor = UiTheme.TextPrimary,
            BorderStyle = BorderStyle.FixedSingle
        };
        _btnLogin = MakeButton("Sign in", new Point(320, 64), new Size(110, 26));
        _btnLogin.Click += async (_, _) => await OnLoginSubmitAsync().ConfigureAwait(true);
        _pnlLogin.Controls.Add(lblId);
        _pnlLogin.Controls.Add(_txtIdentifier);
        _pnlLogin.Controls.Add(lblPw);
        _pnlLogin.Controls.Add(_txtPassword);
        _pnlLogin.Controls.Add(_btnLogin);

        // Base Y for character section when login panel is hidden (= top of login slot).
        var loginBottom = y;

        var lblCharacter = new Label
        {
            Text = "Website character for completions",
            Location = new Point(0, loginBottom),
            AutoSize = true,
            ForeColor = UiTheme.TextPrimary
        };

        _cmbCharacter = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(0, loginBottom + 20),
            Size = new Size(446, 23),
            BackColor = Color.FromArgb(18, 20, 26),
            ForeColor = UiTheme.TextPrimary,
            FlatStyle = FlatStyle.Flat
        };
        _cmbCharacter.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressCharacterEvents)
                return;
            if (_cmbCharacter.SelectedItem is DdoTrackerCharacter character)
                _cloudSync.SelectCharacter(character.Id);
            RefreshDetails();
        };

        _chkAutoSync = new CheckBox
        {
            Text = "Auto-sync completions when a dungeon finishes",
            Location = new Point(0, loginBottom + 52),
            AutoSize = true
        };
        UiTheme.StyleOption(_chkAutoSync);
        _chkAutoSync.CheckedChanged += (_, _) =>
        {
            if (_suppressAutoSyncEvents)
                return;
            _cloudSync.AutoSync = _chkAutoSync.Checked;
        };

        _lblGameChars = new Label
        {
            Location = new Point(0, loginBottom + 78),
            Size = new Size(446, 18),
            ForeColor = UiTheme.TextMuted
        };
        _lblWebsiteChars = new Label
        {
            Location = new Point(0, loginBottom + 98),
            Size = new Size(446, 18),
            ForeColor = UiTheme.TextMuted
        };
        _lblPending = new Label
        {
            Location = new Point(0, loginBottom + 118),
            Size = new Size(446, 18),
            ForeColor = UiTheme.TextMuted
        };

        var actionsY = loginBottom + 148;
        _btnSyncCharacters = MakeButton("Sync characters", new Point(0, actionsY), new Size(218, 28));
        _btnSyncCharacters.Click += async (_, _) => await OnSyncCharactersClickAsync().ConfigureAwait(true);

        _btnFlushPending = MakeButton("Sync all quests", new Point(228, actionsY), new Size(218, 28));
        _btnFlushPending.Click += async (_, _) => await OnSyncAllQuestsClickAsync().ConfigureAwait(true);

        _btnRefresh = MakeButton("Refresh session", new Point(0, actionsY + 36), new Size(218, 28));
        _btnRefresh.Click += async (_, _) => await OnRefreshClickAsync().ConfigureAwait(true);

        _btnOpenSite = MakeButton("Open website", new Point(228, actionsY + 36), new Size(218, 28));
        _btnOpenSite.Click += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://ddotracker.zepsu.com/",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                ShowMessage(ex.Message, MessageBoxIcon.Warning);
            }
        };

        _btnSheetDebug = MakeButton("Sheet debug — view data sent to API", new Point(0, actionsY + 72), new Size(446, 28));
        _btnSheetDebug.Click += (_, _) => OnSheetDebugClick();

        var exportY = actionsY + 116;
        var lblExport = new Label
        {
            Text = "Export",
            Location = new Point(0, exportY),
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = Color.White
        };

        _rbBbCode = new RadioButton
        {
            Text = "Forum — XenForo BBCode",
            Location = new Point(0, exportY + 26),
            AutoSize = true,
            Checked = true
        };
        UiTheme.StyleOption(_rbBbCode);

        _rbMarkdown = new RadioButton
        {
            Text = "Forum — Markdown",
            Location = new Point(0, exportY + 48),
            AutoSize = true
        };
        UiTheme.StyleOption(_rbMarkdown);

        _rbCsv = new RadioButton
        {
            Text = "CSV — catalog + history",
            Location = new Point(0, exportY + 70),
            AutoSize = true
        };
        UiTheme.StyleOption(_rbCsv);

        _chkCopyClipboard = new CheckBox
        {
            Text = "Copy forum text to clipboard",
            Location = new Point(0, exportY + 96),
            AutoSize = true,
            Checked = true
        };
        UiTheme.StyleOption(_chkCopyClipboard);

        _chkSaveFile = new CheckBox
        {
            Text = "Save to file…",
            Location = new Point(0, exportY + 118),
            AutoSize = true,
            Checked = false
        };
        UiTheme.StyleOption(_chkSaveFile);

        _lblExportHint = new Label
        {
            Location = new Point(0, exportY + 140),
            Size = new Size(446, 32),
            ForeColor = UiTheme.TextMuted,
            Text = "BBCode uses XenForo [TABLE] tags. Paste in BB code mode on the forums."
        };

        _btnDoExport = MakeButton("Export", new Point(0, exportY + 176), new Size(140, 28));
        _btnDoExport.Click += (_, _) => OnExportClick();

        _btnBack = MakeButton("← Back to tracker", new Point(152, exportY + 176), new Size(160, 28));
        _btnBack.Click += (_, _) => BackRequested?.Invoke();

        void UpdateExportHint(object? sender, EventArgs e)
        {
            if (_rbCsv.Checked)
            {
                _lblExportHint.Text = "Saves quests-catalog.csv and quest-history.csv next to the file you pick.";
                _chkCopyClipboard.Enabled = false;
                _chkCopyClipboard.Checked = false;
                _chkSaveFile.Enabled = false;
                _chkSaveFile.Checked = true;
            }
            else
            {
                _lblExportHint.Text = _rbBbCode.Checked
                    ? "BBCode uses XenForo [TABLE] tags. Paste in BB code mode on the forums."
                    : "Markdown tables — prefer BBCode on DDO forums (XenForo).";
                _chkCopyClipboard.Enabled = true;
                _chkSaveFile.Enabled = true;
                if (!_chkCopyClipboard.Checked && !_chkSaveFile.Checked)
                    _chkCopyClipboard.Checked = true;
            }

            _chkCopyClipboard.ForeColor = _chkCopyClipboard.Enabled ? UiTheme.TextPrimary : UiTheme.ButtonDisabledText;
            _chkSaveFile.ForeColor = _chkSaveFile.Enabled ? UiTheme.TextPrimary : UiTheme.ButtonDisabledText;
        }

        _rbBbCode.CheckedChanged += UpdateExportHint;
        _rbMarkdown.CheckedChanged += UpdateExportHint;
        _rbCsv.CheckedChanged += UpdateExportHint;
        _chkCopyClipboard.CheckedChanged += UpdateExportHint;
        _chkSaveFile.CheckedChanged += UpdateExportHint;

        content.Controls.Add(lblTitle);
        content.Controls.Add(_lblAccount);
        content.Controls.Add(_btnAccount);
        content.Controls.Add(_lblStatus);
        content.Controls.Add(_pnlLogin);
        content.Controls.Add(lblCharacter);
        content.Controls.Add(_cmbCharacter);
        content.Controls.Add(_chkAutoSync);
        content.Controls.Add(_lblGameChars);
        content.Controls.Add(_lblWebsiteChars);
        content.Controls.Add(_lblPending);
        content.Controls.Add(_btnSyncCharacters);
        content.Controls.Add(_btnFlushPending);
        content.Controls.Add(_btnRefresh);
        content.Controls.Add(_btnOpenSite);
        content.Controls.Add(_btnSheetDebug);
        content.Controls.Add(lblExport);
        content.Controls.Add(_rbBbCode);
        content.Controls.Add(_rbMarkdown);
        content.Controls.Add(_rbCsv);
        content.Controls.Add(_chkCopyClipboard);
        content.Controls.Add(_chkSaveFile);
        content.Controls.Add(_lblExportHint);
        content.Controls.Add(_btnDoExport);
        content.Controls.Add(_btnBack);

        _layoutCharacter = lblCharacter;
        _layoutExportTitle = lblExport;
        _layoutLoginBottomBase = loginBottom;

        scroll.Controls.Add(content);
        Controls.Add(scroll);

        _contentPanel = content;
        _scrollPanel = scroll;

        _cloudSync.StateChanged += OnCloudStateChanged;
        Disposed += (_, _) => _cloudSync.StateChanged -= OnCloudStateChanged;

        RelayoutForLogin(showLogin: false);
        RefreshAll();
    }

    private readonly Panel _contentPanel;
    private readonly Panel _scrollPanel;
    private readonly Label _layoutCharacter;
    private readonly Label _layoutExportTitle;
    private readonly int _layoutLoginBottomBase;

    public void Activate()
    {
        RelayoutForLogin(!_cloudSync.IsSignedIn);
        RefreshAll();
        if (!_cloudSync.IsSignedIn)
        {
            _txtIdentifier.Text = _cloudSync.Email ?? string.Empty;
            _txtPassword.Clear();
        }
    }

    private void RelayoutForLogin(bool showLogin)
    {
        _pnlLogin.Visible = showLogin;
        var loginBottom = _layoutLoginBottomBase + (showLogin ? 108 : 0);

        _layoutCharacter.Location = new Point(0, loginBottom);
        _cmbCharacter.Location = new Point(0, loginBottom + 20);
        _chkAutoSync.Location = new Point(0, loginBottom + 52);
        _lblGameChars.Location = new Point(0, loginBottom + 78);
        _lblWebsiteChars.Location = new Point(0, loginBottom + 98);
        _lblPending.Location = new Point(0, loginBottom + 118);

        var actionsY = loginBottom + 148;
        _btnSyncCharacters.Location = new Point(0, actionsY);
        _btnFlushPending.Location = new Point(228, actionsY);
        _btnRefresh.Location = new Point(0, actionsY + 36);
        _btnOpenSite.Location = new Point(228, actionsY + 36);
        _btnSheetDebug.Location = new Point(0, actionsY + 72);

        var exportY = actionsY + 116;
        _layoutExportTitle.Location = new Point(0, exportY);
        _rbBbCode.Location = new Point(0, exportY + 26);
        _rbMarkdown.Location = new Point(0, exportY + 48);
        _rbCsv.Location = new Point(0, exportY + 70);
        _chkCopyClipboard.Location = new Point(0, exportY + 96);
        _chkSaveFile.Location = new Point(0, exportY + 118);
        _lblExportHint.Location = new Point(0, exportY + 140);
        _btnDoExport.Location = new Point(0, exportY + 176);
        _btnBack.Location = new Point(152, exportY + 176);

        _contentPanel.Height = exportY + 220;
        _contentPanel.Width = Math.Max(480, _scrollPanel.ClientSize.Width - 4);
    }

    private static Button MakeButton(string text, Point location, Size size)
    {
        var btn = new Button
        {
            Text = text,
            Location = location,
            Size = size
        };
        UiTheme.StyleButton(btn);
        return btn;
    }

    private void OnCloudStateChanged()
    {
        if (IsDisposed)
            return;

        if (InvokeRequired)
        {
            BeginInvoke(() =>
            {
                RelayoutForLogin(!_cloudSync.IsSignedIn);
                RefreshAll();
            });
            return;
        }

        RelayoutForLogin(!_cloudSync.IsSignedIn);
        RefreshAll();
    }

    private void RefreshAll()
    {
        RefreshDetails();
        RefreshCharacterList();
        UpdateEnabledState();
    }

    private void RefreshDetails()
    {
        _lblAccount.Text = _cloudSync.IsSignedIn
            ? $"Signed in as {_cloudSync.Email ?? "account"}"
            : "Not signed in";

        _lblStatus.Text = _cloudSync.StatusMessage;
        _btnAccount.Text = _cloudSync.IsSignedIn ? "Sign out" : "Show sign-in";

        _suppressAutoSyncEvents = true;
        _chkAutoSync.Checked = _cloudSync.AutoSync;
        _suppressAutoSyncEvents = false;

        var gameChars = _cloudSync.DiscoverGameCharacters();
        _lblGameChars.Text = gameChars.Count == 0
            ? "Game characters found: none (visit character select once for full roster)"
            : $"Game characters found: {gameChars.Count} — {string.Join(", ", gameChars.Select(c => c.Name))}";

        var website = _cloudSync.Characters
            .Where(c => GameCharacterDiscovery.IsPlausibleCharacterName(c.Name))
            .ToList();
        _lblWebsiteChars.Text = website.Count == 0
            ? "Website characters: none (plausible)"
            : $"Website characters: {website.Count} — {string.Join(", ", website.Select(c => c.Name))}";

        var pending = _cloudSync.PendingCount;
        var historyCount = _tracker.History.Count;
        _lblPending.Text = pending == 0
            ? $"Local history: {historyCount} run(s) · pending queue: none"
            : $"Local history: {historyCount} run(s) · pending queue: {pending}";
    }

    private void RefreshCharacterList()
    {
        _suppressCharacterEvents = true;
        _cmbCharacter.Items.Clear();

        if (_cloudSync.IsSignedIn)
        {
            foreach (var character in _cloudSync.Characters
                         .Where(c => GameCharacterDiscovery.IsPlausibleCharacterName(c.Name)))
                _cmbCharacter.Items.Add(character);

            var selectedId = _cloudSync.SelectedCharacterId;
            if (!string.IsNullOrWhiteSpace(selectedId))
            {
                for (var i = 0; i < _cmbCharacter.Items.Count; i++)
                {
                    if (_cmbCharacter.Items[i] is DdoTrackerCharacter item
                        && string.Equals(item.Id, selectedId, StringComparison.OrdinalIgnoreCase))
                    {
                        _cmbCharacter.SelectedIndex = i;
                        break;
                    }
                }
            }
        }

        _suppressCharacterEvents = false;
    }

    private void UpdateEnabledState()
    {
        var signedIn = _cloudSync.IsSignedIn;
        var hasCharacter = !string.IsNullOrWhiteSpace(_cloudSync.SelectedCharacterId)
            && GameCharacterDiscovery.IsPlausibleCharacterName(_cloudSync.SelectedCharacterName);
        var canSyncHistory = signedIn && hasCharacter && !_busy;

        _cmbCharacter.Enabled = signedIn && !_busy;
        _chkAutoSync.Enabled = signedIn && !_busy;
        _btnSyncCharacters.Enabled = signedIn && !_busy;
        _btnFlushPending.Enabled = canSyncHistory;
        _btnRefresh.Enabled = signedIn && !_busy;
        _btnAccount.Enabled = !_busy;
        _btnOpenSite.Enabled = !_busy;
        _btnSheetDebug.Enabled = !_busy;
        _btnDoExport.Enabled = !_busy;
        _btnBack.Enabled = !_busy;
        _btnLogin.Enabled = !_busy;
        _txtIdentifier.Enabled = !_busy;
        _txtPassword.Enabled = !_busy;
    }

    private async Task OnAccountClickAsync()
    {
        if (_cloudSync.IsSignedIn)
        {
            var result = MessageBox.Show(
                FindForm(),
                "Sign out of DDO Tracker? Completions will stay local until you sign in again.",
                "DDO Tracker",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
                return;

            await RunBusyAsync(async () => await _cloudSync.LogoutAsync().ConfigureAwait(true)).ConfigureAwait(true);
            RelayoutForLogin(true);
            return;
        }

        RelayoutForLogin(!_pnlLogin.Visible);
        if (_pnlLogin.Visible)
        {
            _txtIdentifier.Text = _cloudSync.Email ?? string.Empty;
            _txtPassword.Clear();
            _txtIdentifier.Focus();
        }
    }

    private async Task OnLoginSubmitAsync()
    {
        var identifier = _txtIdentifier.Text.Trim();
        var password = _txtPassword.Text;
        if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrWhiteSpace(password))
        {
            ShowMessage("Enter email or username, and password.", MessageBoxIcon.Information);
            return;
        }

        await RunBusyAsync(async () =>
        {
            await _cloudSync.LoginAsync(identifier, password).ConfigureAwait(true);
            _cloudSync.BindToCurrentGameCharacter();
            _txtPassword.Clear();
            RelayoutForLogin(false);
        }).ConfigureAwait(true);
    }

    private void OnSheetDebugClick()
    {
        try
        {
            var form = new LiveSheetDebugForm(() => _cloudSync.BuildLiveSheetDebugReport());
            form.Show(FindForm());
        }
        catch (Exception ex)
        {
            ShowMessage($"Could not open sheet debug window: {ex.Message}", MessageBoxIcon.Warning);
        }
    }

    private async Task OnSyncCharactersClickAsync()
    {
        await RunBusyAsync(async () =>
        {
            await _cloudSync.SyncAccountCharactersAsync().ConfigureAwait(true);
            ShowMessage(
                "Character sync finished. Existing website characters were linked and updated; missing ones were created.",
                MessageBoxIcon.Information);
        }).ConfigureAwait(true);
    }

    private async Task OnSyncAllQuestsClickAsync()
    {
        var characterId = _cloudSync.SelectedCharacterId;
        var characterName = _cloudSync.SelectedCharacterName;
        if (string.IsNullOrWhiteSpace(characterId)
            || !GameCharacterDiscovery.IsPlausibleCharacterName(characterName))
        {
            ShowMessage("Select a website character first.", MessageBoxIcon.Information);
            return;
        }

        var history = _tracker.History;
        var pending = _cloudSync.PendingCount;
        if (history.Count == 0 && pending == 0)
        {
            ShowMessage("No local quest history or pending completions to sync.", MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(
            FindForm(),
            $"Re-upload {history.Count} local run(s) to '{characterName}' on the website?\n\n"
            + "This also pushes any pending queue items. The API upserts existing completions, so duplicates are safe.",
            "Sync all quests",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes)
            return;

        await RunBusyAsync(async () =>
        {
            if (pending > 0)
                await _cloudSync.FlushPendingAsync().ConfigureAwait(true);

            var (synced, skipped) = await _cloudSync
                .PushHistoryCompletionsAsync(characterId, history)
                .ConfigureAwait(true);

            ShowMessage(
                $"Synced {synced} quest(s) to {characterName}.\nSkipped {skipped} (adventure areas, unknown difficulty, or API errors).",
                MessageBoxIcon.Information);
        }).ConfigureAwait(true);
    }

    private void OnExportClick()
    {
        try
        {
            if (_rbCsv.Checked)
            {
                ExportCsv();
                return;
            }

            ExportForum(_rbBbCode.Checked ? ForumExportFormat.BbCode : ForumExportFormat.Markdown);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, MessageBoxIcon.Error);
        }
    }

    private void ExportCsv()
    {
        var folder = PromptSaveFolder(
            "quest-history.csv",
            "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            "Save quest CSV exports");
        if (folder == null)
            return;

        var catalogPath = QuestCsvExporter.ExportCatalog(_tracker.QuestCatalog.Entries, folder);
        var historyPath = QuestCsvExporter.ExportHistory(_tracker.History, folder);
        ShowMessage($"Exported:\n{catalogPath}\n{historyPath}", MessageBoxIcon.Information);
    }

    private void ExportForum(ForumExportFormat format)
    {
        if (!_chkCopyClipboard.Checked && !_chkSaveFile.Checked)
        {
            ShowMessage("Choose clipboard and/or save to file.", MessageBoxIcon.Information);
            return;
        }

        var latest = _tracker.History
            .OrderByDescending(r => r.CompletedAtUtc)
            .FirstOrDefault();
        var character = FirstNonEmpty(
            _cloudSync.SelectedCharacterName,
            latest?.CharacterName,
            _tracker.ActiveRun?.CharacterName);
        var server = FirstNonEmpty(latest?.ServerName, _tracker.ActiveRun?.ServerName);

        var text = QuestForumExporter.Build(_tracker.History, format, character, server);
        var messages = new List<string>();

        if (_chkCopyClipboard.Checked)
        {
            try
            {
                StaClipboard.SetText(text);
                messages.Add("Copied to clipboard.");
            }
            catch (Exception ex)
            {
                ShowMessage("Could not copy to clipboard: " + ex.Message, MessageBoxIcon.Warning);
            }
        }

        if (_chkSaveFile.Checked)
        {
            var isMd = format == ForumExportFormat.Markdown;
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var defaultName = isMd
                ? $"quest-completions-markdown-{stamp}.md"
                : $"quest-completions-bbcode-{stamp}.txt";
            var filter = isMd
                ? "Markdown (*.md)|*.md|Text files (*.txt)|*.txt|All files (*.*)|*.*"
                : "Text files (*.txt)|*.txt|All files (*.*)|*.*";

            var path = PromptSaveFile(defaultName, filter, "Save forum export");
            if (path != null)
            {
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(path, text);
                messages.Add($"Saved:\n{path}");
            }
            else if (!_chkCopyClipboard.Checked)
            {
                return;
            }
        }

        if (messages.Count == 0)
            return;

        ShowMessage(string.Join("\n\n", messages), MessageBoxIcon.Information);
    }

    private string? PromptSaveFolder(string defaultFileName, string filter, string title)
    {
        var path = PromptSaveFile(defaultFileName, filter, title);
        if (path == null)
            return null;

        var folder = Path.GetDirectoryName(path);
        if (string.IsNullOrWhiteSpace(folder))
            return null;

        Directory.CreateDirectory(folder);
        return folder;
    }

    private string? PromptSaveFile(string defaultFileName, string filter, string title)
    {
        var defaultFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "DungeonTracker",
            "exports");
        try
        {
            Directory.CreateDirectory(defaultFolder);
        }
        catch
        {
            defaultFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        // SaveFileDialog requires STA/OLE — DH hosts plugins on MTA, so use StaSaveFileDialog.
        return StaSaveFileDialog.Show(title, filter, defaultFileName, defaultFolder);
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }

        return null;
    }

    private async Task OnRefreshClickAsync()
    {
        await RunBusyAsync(async () =>
        {
            await _cloudSync.RefreshSessionAsync(syncCharacters: false).ConfigureAwait(true);
            _cloudSync.BindToCurrentGameCharacter();
        }).ConfigureAwait(true);
    }

    private async Task RunBusyAsync(Func<Task> action)
    {
        _busy = true;
        UpdateEnabledState();
        try
        {
            await action().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            ShowMessage(ex.Message, MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            RefreshAll();
        }
    }

    private void ShowMessage(string text, MessageBoxIcon icon)
    {
        MessageBox.Show(FindForm(), text, "DDO Tracker", MessageBoxButtons.OK, icon);
    }
}
