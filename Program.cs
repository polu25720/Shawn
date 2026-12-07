using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

// 今夜观星（Windows 版）：把内置的 index.html 放进一个窗口里运行。
static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.Run(new MainForm());
    }
}

class MainForm : Form
{
    private readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };

    public MainForm()
    {
        Text = "今夜观星";
        Width = 1040;
        Height = 820;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(10, 15, 31);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Controls.Add(web);
        Load += async (s, e) => await Start();
    }

    private async Task Start()
    {
        try
        {
            // 设置、位置和上次的天气都保存在这个文件夹里
            string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StargazingTonight");
            string appDir = Path.Combine(baseDir, "app");
            Directory.CreateDirectory(appDir);
            using (Stream src = Assembly.GetExecutingAssembly().GetManifestResourceStream("index.html"))
            using (FileStream dst = File.Create(Path.Combine(appDir, "index.html")))
            {
                src.CopyTo(dst);
            }

            CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(baseDir, "data"));
            await web.EnsureCoreWebView2Async(env);
            CoreWebView2 core = web.CoreWebView2;

            // 把本地文件夹当作一个安全网址来打开，这样定位和保存设置都能正常工作
            core.SetVirtualHostNameToFolderMapping("stargazing.example", appDir, CoreWebView2HostResourceAccessKind.Allow);
            core.PermissionRequested += (s, a) =>
            {
                if (a.PermissionKind == CoreWebView2PermissionKind.Geolocation) a.State = CoreWebView2PermissionState.Allow;
            };
            // Windy 等外部链接交给系统默认浏览器
            core.NewWindowRequested += (s, a) =>
            {
                a.Handled = true;
                try { Process.Start(new ProcessStartInfo(a.Uri) { UseShellExecute = true }); } catch { }
            };
            // 已经是独立程序了，不需要网页里的“安装到桌面”按钮
            await core.AddScriptToExecuteOnDocumentCreatedAsync(
                "window.addEventListener('DOMContentLoaded',function(){var b=document.getElementById('btnInstall');if(b)b.remove();});");
            core.Navigate("https://stargazing.example/index.html");
        }
        catch (Exception ex)
        {
            MessageBox.Show("无法启动。这台电脑可能缺少 Microsoft Edge WebView2 运行库，请先安装或更新 Microsoft Edge 浏览器后再试。\n\n" + ex.Message,
                "今夜观星", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Close();
        }
    }
}
