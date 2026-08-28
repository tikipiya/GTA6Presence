using System.Diagnostics;

namespace GTA6Presence;

internal sealed class SettingsForm : Form
{
    private readonly TextBox _applicationId = new();
    private readonly TextBox _largeImage = new();
    private readonly TextBox _largeImageText = new();

    public AppSettings Settings { get; }
    public bool WasSaved { get; private set; }

    public SettingsForm(AppSettings settings)
    {
        Settings = settings;
        Text = "Grand Theft Auto VI Presence 設定";
        Width = 620;
        Height = 460;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Yu Gothic UI", 10F);

        var title = new Label
        {
            Text = "Discordで「Grand Theft Auto VI」をプレイ中にする",
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Left = 22,
            Top = 20
        };

        var help = new Label
        {
            Text = "Discord Developer Portalで名前を Grand Theft Auto VI にしたアプリを作成し、\n" +
                   "公式ロゴをApp Iconに設定して、Application IDを貼り付けてください。",
            AutoSize = true,
            Left = 22,
            Top = 58
        };

        var openPortal = new LinkLabel
        {
            Text = "Discord Developer Portalを開く",
            AutoSize = true,
            Left = 22,
            Top = 111
        };
        openPortal.LinkClicked += (_, _) => OpenUrl("https://discord.com/developers/applications");

        var openLogo = new LinkLabel
        {
            Text = "使用する公式ロゴPNGを開く",
            AutoSize = true,
            Left = 260,
            Top = 111
        };
        openLogo.LinkClicked += (_, _) =>
        {
            var path = Path.Combine(AppContext.BaseDirectory, "assets", "poster_logo.png");
            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            else
            {
                OpenUrl("https://www.rockstargames.com/VI");
            }
        };

        AddField("Application ID（必須）", _applicationId, 150, settings.ApplicationId);
        AddField("Rich Presence画像キー（通常は空欄）", _largeImage, 225, settings.LargeImage);
        AddField("画像にマウスを重ねた時の文字", _largeImageText, 300, settings.LargeImageText);

        var note = new Label
        {
            Text = "※ 画像キーが空欄ならDeveloper PortalのApp Iconが表示されます。",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Left = 22,
            Top = 350
        };

        var save = new Button
        {
            Text = "保存して開始",
            Width = 135,
            Height = 34,
            Left = 446,
            Top = 375,
            DialogResult = DialogResult.None
        };
        save.Click += SaveClicked;

        var cancel = new Button
        {
            Text = "キャンセル",
            Width = 100,
            Height = 34,
            Left = 335,
            Top = 375,
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = save;
        CancelButton = cancel;
        Controls.AddRange([title, help, openPortal, openLogo, note, save, cancel]);
    }

    private void AddField(string labelText, TextBox textBox, int top, string value)
    {
        var label = new Label
        {
            Text = labelText,
            AutoSize = true,
            Left = 22,
            Top = top
        };
        textBox.Left = 22;
        textBox.Top = top + 25;
        textBox.Width = 558;
        textBox.Text = value;
        Controls.Add(label);
        Controls.Add(textBox);
    }

    private void SaveClicked(object? sender, EventArgs e)
    {
        var applicationId = _applicationId.Text.Trim();
        if (applicationId.Length is < 17 or > 20 || !applicationId.All(char.IsDigit))
        {
            MessageBox.Show(
                "Application IDは17～20桁の数字です。\nDeveloper PortalのGeneral Informationからコピーしてください。",
                "Application IDを確認してください",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            _applicationId.Focus();
            return;
        }

        Settings.ApplicationId = applicationId;
        Settings.LargeImage = _largeImage.Text.Trim();
        Settings.LargeImageText = _largeImageText.Text.Trim();

        try
        {
            Settings.Save();
            WasSaved = true;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"設定を保存できませんでした。\n{ex.Message}",
                "保存エラー",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static void OpenUrl(string url)
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}
