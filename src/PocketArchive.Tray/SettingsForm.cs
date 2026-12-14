using PocketArchive.Core;

namespace PocketArchive.Tray;

public sealed class SettingsForm : Form
{
    private readonly TextBox _archive = new() { Width = 360 };
    private readonly TextBox _key = new() { Width = 360, UseSystemPasswordChar = true };
    private readonly NumericUpDown _minutes = new() { Minimum = 1, Maximum = 1440, Width = 90 };
    private readonly CheckBox _history = new() { Text = "Keep previous versions when Pocket content changes", AutoSize = true };

    public SettingsForm()
    {
        Text = "Pocket Archive Settings";
        Width = 560;
        Height = 300;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var settings = ArchiveSettings.Load();
        _archive.Text = settings.ArchiveRoot;
        _minutes.Value = Math.Clamp(settings.PollMinutes, 1, 1440);
        _history.Checked = settings.KeepHistory;

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 3,
            RowCount = 5,
            AutoSize = true
        };

        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        table.Controls.Add(new Label { Text = "Archive folder:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        table.Controls.Add(_archive, 1, 0);
        var browse = new Button { Text = "Browse…" };
        browse.Click += (_, _) => Browse();
        table.Controls.Add(browse, 2, 0);

        table.Controls.Add(new Label { Text = "Pocket API key:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        table.Controls.Add(_key, 1, 1);
        table.SetColumnSpan(_key, 2);

        table.Controls.Add(new Label { Text = "Poll every:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        var pollPanel = new FlowLayoutPanel { AutoSize = true };
        pollPanel.Controls.Add(_minutes);
        pollPanel.Controls.Add(new Label { Text = "minutes", AutoSize = true, Padding = new Padding(0, 5, 0, 0) });
        table.Controls.Add(pollPanel, 1, 2);
        table.SetColumnSpan(pollPanel, 2);

        table.Controls.Add(_history, 1, 3);
        table.SetColumnSpan(_history, 2);

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            AutoSize = true
        };

        var save = new Button { Text = "Save", DialogResult = DialogResult.OK };
        save.Click += (_, _) => Save();
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };

        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);

        table.Controls.Add(buttons, 1, 4);
        table.SetColumnSpan(buttons, 2);

        Controls.Add(table);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private void Browse()
    {
        using var dialog = new FolderBrowserDialog
        {
            SelectedPath = _archive.Text,
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog() == DialogResult.OK)
            _archive.Text = dialog.SelectedPath;
    }

    private void Save()
    {
        var settings = ArchiveSettings.Load();
        settings.ArchiveRoot = _archive.Text.Trim();
        settings.PollMinutes = (int)_minutes.Value;
        settings.KeepHistory = _history.Checked;
        settings.Save();

        if (!string.IsNullOrWhiteSpace(_key.Text))
        {
            if (!_key.Text.Trim().StartsWith("pk_", StringComparison.Ordinal))
            {
                MessageBox.Show(
                    "Pocket API keys normally begin with pk_. Please check the key.",
                    "Pocket Archive",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            DpapiSecretStore.SaveApiKey(_key.Text.Trim());
        }

        Directory.CreateDirectory(settings.ArchiveRoot);
    }
}
