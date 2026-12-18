// Fork addition (2026-12-17, DeepSeek ds1214): code-behind for one game card in the
// standalone ns布局mod tab, reusing GameGlyphPatchService for both games.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Y700Switch2V60Viiper;

public partial class GameModCardView : System.Windows.Controls.UserControl
{
    private readonly GameModProfile profile;
    private readonly GameGlyphPatchService service;
    private GameGlyphPatchSnapshot? snapshot;
    private bool busy, initialized;

    public GameModProfile Profile => profile;
    public GameGlyphPatchSnapshot? Snapshot => snapshot;
    public bool IsOperationBusy => busy;
    public GameGlyphPatchService Service => service;

    private string LastPathFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PRO2ControllerAssistant", "NsLayoutMod", "last-path-" + profile.Key + ".txt");

    public GameModCardView() : this(GameModProfiles.PhantomBladeZero)
    {
    }

    public GameModCardView(GameModProfile profile) : this(profile, CreateService(profile))
    {
    }

    public GameModCardView(GameModProfile profile, GameGlyphPatchService service)
    {
        this.profile = profile;
        this.service = service;
        InitializeComponent();
        TitleText.Text = "《" + profile.DisplayName + "》";
        ModTitleText.Text = profile.ModTitle;
        SummaryText.Text = profile.Summary;
        ApplyButton.Content = profile.ApplyButtonLabel;
        RestoreButton.Content = profile.RestoreButtonLabel;
        initialized = true;
        // UI smoke/preview runs stay deterministic and never inspect a real game install.
        if (Environment.GetEnvironmentVariable("V60_UI_SMOKE") != "1")
            Loaded += async (_, _) => await DiscoverAsync();
    }

    public static GameGlyphPatchService CreateService(GameModProfile profile) =>
        profile.Key == GameModProfiles.SilentHillF.Key
            ? new GameGlyphPatchService(NsLayoutModPackageLoader.LoadSilentHillF(), profile: profile)
            : new GameGlyphPatchService(profile: profile);

    private void SetBusy(bool value, string? text = null)
    {
        busy = value;
        PathControls.IsEnabled = !value;
        InspectButton.IsEnabled = !value;
        ApplyButton.IsEnabled = !value && snapshot?.CanInstall == true;
        ApplyButton.Content = snapshot?.Status == GameGlyphPatchStatus.Installed && snapshot.CanInstall
            ? profile.UpdateButtonLabel : profile.ApplyButtonLabel;
        RestoreButton.IsEnabled = !value && snapshot?.CanRestore == true;
        if (text != null)
        {
            StatusHeading.Text = value ? "正在处理" : "检测结果";
            StatusMessage.Text = text;
        }
    }

    public async Task DiscoverAsync()
    {
        if (busy) return;
        SetBusy(true, "正在查找 Steam 游戏库…");
        try
        {
            var paths = await Task.Run(() => service.DiscoverSteamInstallations());
            InstallationsBox.ItemsSource = paths;
            InstallationsBox.Visibility = paths.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
            string previous = "";
            try { if (File.Exists(LastPathFile) && new FileInfo(LastPathFile).Length < 32768) previous = File.ReadAllText(LastPathFile); } catch { }
            if (!string.IsNullOrWhiteSpace(GamePathBox.Text)) previous = GamePathBox.Text;
            var selected = paths.FirstOrDefault(path => path.GameRoot.Equals(previous, StringComparison.OrdinalIgnoreCase)) ?? paths.FirstOrDefault();
            if (selected != null) { InstallationsBox.SelectedItem = selected; GamePathBox.Text = selected.GameRoot; }
            else if (!string.IsNullOrWhiteSpace(previous)) GamePathBox.Text = previous;
            else
            {
                snapshot = null;
                StatusHeading.Text = "未找到游戏";
                StatusMessage.Text = $"请选择《{profile.DisplayName}》的游戏目录，再点击检测。";
            }
        }
        catch (Exception ex) { snapshot = null; StatusHeading.Text = "查找未完成"; StatusMessage.Text = ex.Message; }
        finally { SetBusy(false); }
        if (!string.IsNullOrWhiteSpace(GamePathBox.Text)) await InspectAsync();
    }

    public async Task InspectAsync()
    {
        if (busy) return;
        SetBusy(true, "正在检查游戏目录和模组文件…");
        try
        {
            snapshot = await service.InspectAsync(GamePathBox.Text.Trim());
            RenderSnapshot();
            if (Directory.Exists(snapshot.GameRoot))
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(LastPathFile)!);
                    File.WriteAllText(LastPathFile, snapshot.GameRoot);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }
        catch (Exception ex) { snapshot = null; StatusHeading.Text = "检测未完成"; StatusMessage.Text = ex.Message; }
        finally { SetBusy(false); }
    }

    private void RenderSnapshot()
    {
        if (snapshot == null) return;
        bool isPbz = profile.Key == GameModProfiles.PhantomBladeZero.Key;
        StatusHeading.Text = snapshot.Status switch
        {
            GameGlyphPatchStatus.Installed => isPbz ? "已安装 Pro2 图标" : "已安装 NS 布局 MOD",
            GameGlyphPatchStatus.NotInstalled => isPbz ? "尚未安装图标补丁" : "尚未安装 NS 布局 MOD",
            GameGlyphPatchStatus.Partial => isPbz ? "补丁文件不完整" : "MOD 文件不完整",
            GameGlyphPatchStatus.Conflict => "检测到文件冲突",
            GameGlyphPatchStatus.UnsupportedVersion => isPbz ? "当前游戏版本尚未适配" : "当前游戏版本未适配",
            GameGlyphPatchStatus.Busy => "请先退出游戏",
            GameGlyphPatchStatus.MissingGame => "未找到有效游戏目录",
            _ => "检测结果"
        };
        StatusMessage.Text = snapshot.Message;
    }

    public async Task RunOperationAsync(bool restore)
    {
        if (busy) return;
        string path = GamePathBox.Text.Trim();
        SetBusy(true, restore ? (profile.Key == "PBZ" ? "正在恢复原图标…" : "正在卸载 MOD…") : "正在安装经过校验的独立模组…");
        try
        {
            var result = restore ? await service.RestoreAsync(path) : await service.ApplyAsync(path);
            if (result.RequiresElevation)
            {
                StatusMessage.Text = "此游戏目录需要管理员授权。请在系统弹窗中确认。";
                var elevated = await GameGlyphPatchCommand.LaunchElevatedAsync(path, restore, profile);
                StatusMessage.Text = elevated.Message;
            }
            else StatusMessage.Text = result.Message;
            string operationMessage = StatusMessage.Text;
            snapshot = await service.InspectAsync(path);
            RenderSnapshot();
            StatusMessage.Text = operationMessage + (string.IsNullOrWhiteSpace(snapshot.Message) ? "" : "\n" + snapshot.Message);
        }
        catch (Exception ex) { snapshot = null; StatusHeading.Text = "操作未完成"; StatusMessage.Text = ex.Message; }
        finally { SetBusy(false); }
    }

    private async void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { Title = $"选择《{profile.DisplayName}》游戏根目录", Multiselect = false };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true) { GamePathBox.Text = dialog.FolderName; await InspectAsync(); }
    }

    private void Path_Changed(object sender, TextChangedEventArgs e)
    {
        if (!initialized || busy) return;
        snapshot = null;
        ApplyButton.IsEnabled = false;
        RestoreButton.IsEnabled = false;
        StatusHeading.Text = "等待检测";
        StatusMessage.Text = "路径已修改，请点击重新检测。";
    }

    private async void Installation_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!initialized || busy || InstallationsBox.SelectedItem is not GameGlyphInstallation selected) return;
        GamePathBox.Text = selected.GameRoot;
        await InspectAsync();
    }

    private async void Discover_Click(object sender, RoutedEventArgs e) => await DiscoverAsync();
    private async void Inspect_Click(object sender, RoutedEventArgs e) => await InspectAsync();
    private async void Apply_Click(object sender, RoutedEventArgs e) => await RunOperationAsync(false);
    private async void Restore_Click(object sender, RoutedEventArgs e) => await RunOperationAsync(true);
}
