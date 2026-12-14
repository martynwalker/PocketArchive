using System.Security.Principal;
using PocketArchive.Core;

namespace PocketArchive.Tray;

public sealed class SettingsForm : Form
{
    private readonly TextBox _archive = new() { Dock = DockStyle.Fill };
    private readonly TextBox _key = new() { Dock = DockStyle.Fill, UseSystemPasswordChar = true };
    private readonly NumericUpDown _minutes = new() { Minimum = 1, Maximum = 1440, Width = 100 };
    private readonly CheckBox _history = new() { Text = "Keep previous versions", AutoSize = true };
    private readonly SecurityIdentifier? _user;
    private readonly string _documents;
    private readonly ArchiveSettings? _original;

    public SettingsForm(SecurityIdentifier? user, string documents)
    {
        _user = user;
        _documents = documents;
        Text = user is null ? "Pocket Archive Settings" : "Pocket Archive — Change settings";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = SystemFonts.MessageBoxFont;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        ClientSize = new Size(660, 340);
        MinimumSize = new Size(560, 320);
        MaximizeBox = false;
        MinimizeBox = false;
        var editable = user is not null;
        var view = editable ? null : SettingsAccess.ReadView();
        if (editable) _original = ArchiveSettings.Load();
        _archive.Text = editable
            ? (SettingsAccess.IsLegacyDefault(_original!.ArchiveRoot) ? documents : _original.ArchiveRoot)
            : view?.ArchiveRoot ?? documents;
        _minutes.Value = Math.Clamp(_original?.PollMinutes ?? view?.PollMinutes ?? 15, 1, 1440);
        _history.Checked = _original?.KeepHistory ?? view?.KeepHistory ?? true;
        _archive.ReadOnly = !editable;
        _minutes.Enabled = editable;
        _history.Enabled = editable;
        _key.Enabled = editable;
        var keyConfigured = editable ? File.Exists(AppPaths.SecretFile) : view?.KeyConfigured == true;
        _key.PlaceholderText = keyConfigured ? "Configured — leave blank to retain existing key" : "Enter your Pocket API key";
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 3, RowCount = 7,
            AutoScroll = true
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (int i = 0; i < 6; i++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var intro = new Label
        {
            Text = editable
                ? "Choose a dedicated archive folder. Documents is recommended for local cloud backup."
                : view is null
                    ? "Choose Change settings once to configure Documents and grant access to your Windows account. Existing recordings are retained."
                    : "Your archive and logs can be opened without administrator approval. Changing service settings requires approval.",
            AutoSize = true, MaximumSize = new Size(565, 0), Margin = new Padding(3, 3, 3, 14)
        };
        table.Controls.Add(intro, 0, 0); table.SetColumnSpan(intro, 3);
        table.Controls.Add(new Label { Text = "Archive folder:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        table.Controls.Add(_archive, 1, 1);
        var browse = new Button { Text = "Browse…", AutoSize = true, Enabled = editable };
        browse.Click += (_, _) => Browse();
        table.Controls.Add(browse, 2, 1);
        table.Controls.Add(new Label { Text = "Pocket API key:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        table.Controls.Add(_key, 1, 2); table.SetColumnSpan(_key, 2);
        table.Controls.Add(new Label { Text = "Poll every:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        var poll = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false };
        poll.Controls.Add(_minutes); poll.Controls.Add(new Label { Text = "minutes", AutoSize = true, Padding = new Padding(0, 5, 0, 0) });
        table.Controls.Add(poll, 1, 3); table.SetColumnSpan(poll, 2);
        table.Controls.Add(_history, 1, 4); table.SetColumnSpan(_history, 2);
        var note = new Label { AutoSize = true, MaximumSize = new Size(565, 0), Margin = new Padding(3, 10, 3, 10),
            Text = editable && _original is not null && SettingsAccess.IsLegacyDefault(_original.ArchiveRoot)
                ? "Existing archive: " + _original.ArchiveRoot + ". Saving to Documents copies and verifies it; the original is retained."
                : "Credentials and service state remain protected in ProgramData. The archive itself is separate." };
        table.Controls.Add(note, 0, 5); table.SetColumnSpan(note, 3);
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Bottom, AutoSize = true, WrapContents = false, Padding = new Padding(8) };
        var close = new Button { Text = editable ? "Cancel" : "Close", AutoSize = true, DialogResult = DialogResult.Cancel };
        buttons.Controls.Add(close);
        var apply = new Button { Text = editable ? "Save" : "Change settings…", AutoSize = true };
        apply.Click += (_, _) =>
        {
            if (editable) Save();
            else { Program.Configure(); Close(); }
        };
        buttons.Controls.Add(apply);
        if (editable)
        {
            var useDocs = new Button { Text = "Use Documents", AutoSize = true };
            useDocs.Click += (_, _) => _archive.Text = _documents;
            buttons.Controls.Add(useDocs);
        }
        Controls.Add(table);
        Controls.Add(buttons);
        AcceptButton = apply;
        CancelButton = close;
    }

    private void Browse()
    {
        using var dialog = new FolderBrowserDialog { SelectedPath = _archive.Text, ShowNewFolderButton = true };
        if (dialog.ShowDialog() == DialogResult.OK) _archive.Text = dialog.SelectedPath;
    }

    private void Save()
    {
        try
        {
            var path = _archive.Text.Trim();
            if (string.IsNullOrWhiteSpace(path)) throw new InvalidOperationException("Choose an archive folder.");
            var key = _key.Text.Trim();
            if (key.Length > 0 && !key.StartsWith("pk_", StringComparison.Ordinal))
                throw new InvalidOperationException("Pocket API keys normally begin with pk_. Please check the key.");
            var changed = !string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(_original!.ArchiveRoot)), StringComparison.OrdinalIgnoreCase);
            if (changed && MessageBox.Show("Copy existing archive files to the selected folder, verify them, and retain the original copies?\n\n" + path,
                "Move Pocket Archive", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            var proposed = new ArchiveSettings { ArchiveRoot = path, PollMinutes = (int)_minutes.Value, KeepHistory = _history.Checked,
                RequestTimeoutSeconds = _original.RequestTimeoutSeconds };
            UseWaitCursor = true;
            var count = SettingsAccess.Apply(_user!, proposed, key, changed);
            MessageBox.Show(changed ? $"Archive location updated. {count} new file copies verified. Original archive retained." : "Settings saved and folder access configured.",
                "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Pocket Archive", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        finally { UseWaitCursor = false; }
    }
}
