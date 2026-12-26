using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace MentoHUST.Desktop
{
    public sealed partial class DesktopController
    {
        private readonly DiagnosticLog diagnostics = new DiagnosticLog();
        private static readonly string[] ReportFields = { "ReportCampus", "ReportLocation", "ReportOfficial" };
        private string reportSnapshot, reportFailure;
        private bool ReportVisible { get { return Get<Grid>("ReportPage").Visibility == Visibility.Visible; } }

        private void BindReport()
        {
            Click("ClearLog", delegate {
                Get<ListBox>("LogList").Items.Clear();
                diagnostics.Clear();
                Get<System.Windows.Shapes.Ellipse>("ErrorDot").Visibility = Visibility.Collapsed;
                foreach (var name in ReportFields) Get<ComboBox>(name).SelectedIndex = 0;
            });
            Click("OpenReport", delegate {
                automaticMinimizeVersion++;
                Get<Grid>("MainContent").Visibility = Visibility.Collapsed;
                Get<Grid>("ReportPage").Visibility = Visibility.Visible;
                RefreshReport();
                Get<Button>("CloseReport").Focus();
            });
            Click("CloseReport", delegate { CloseReport(); });
            Click("RefreshReport", delegate { RefreshReport(); });
            foreach (var name in ReportFields)
                Get<ComboBox>(name).SelectionChanged += delegate { if (ReportVisible) RenderReport(); };
            Click("CopyReport", delegate {
                try {
                    Clipboard.SetText(Get<TextBox>("ReportPreview").Text);
                    Get<TextBlock>("ReportStatus").Text = "已复制，可粘贴到聊天窗口发给维护者。";
                } catch (ExternalException) {
                    Get<TextBlock>("ReportStatus").Text = "剪贴板正忙，请重试或保存为 TXT。";
                }
            });
            Click("SaveReport", delegate {
                var dialog = new SaveFileDialog {
                    FileName = "MentoHUST4JNU-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt",
                    Filter = "文本文件 (*.txt)|*.txt", DefaultExt = ".txt", OverwritePrompt = true
                };
                try {
                    if (dialog.ShowDialog(window) != true) return;
                    if (!string.Equals(Path.GetExtension(dialog.FileName), ".txt", StringComparison.OrdinalIgnoreCase)) {
                        Get<TextBlock>("ReportStatus").Text = "请选择以 .txt 结尾的文件名。"; return;
                    }
                    SaveReport(dialog.FileName);
                    Get<TextBlock>("ReportStatus").Text = "已保存，可将 TXT 文件发给维护者。";
                } catch (Exception) {
                    Get<TextBlock>("ReportStatus").Text = "保存失败，请换个文件夹或复制反馈内容。";
                }
            });
        }

        private void SaveReport(string path)
        {
            File.WriteAllText(path, Get<TextBox>("ReportPreview").Text, new UTF8Encoding(true));
        }

        private void CheckFeedback(string directory)
        {
            var click = new Action<string>(name => Get<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
            var list = Get<ListBox>("LogList");
            var original = list.Items.Cast<object>().ToArray();
            var previousState = currentState;
            var previousClient = authentication;
            currentState = AuthenticationState.Failed;
            authentication = new ReconnectionCheckClient();
            click("ClearLog");
            diagnostics.Begin(committed, new AdapterInfo { InterfaceType = System.Net.NetworkInformation.NetworkInterfaceType.Ethernet }, false, false);
            Log(">> 寻找服务器...", AuthenticationState.Starting);
            Log(">> 发送用户名... demo_student", AuthenticationState.Identity);
            Log(">> 发送密码... preview_only", AuthenticationState.Challenge);
            Log(">> 认证失败!", AuthenticationState.Failed);
            Log("$$ 系统提示: 当前账号不允许在此区域接入网络。用户 209912345678", AuthenticationState.Failed);
            Log(@"** 网关 192.0.2.1  00-AA-BB-CC-DD-EE  C:\Users\PrivateName", AuthenticationState.Failed);
            UpdateAuthenticationControls();
            Require(Get<System.Windows.Shapes.Ellipse>("ErrorDot").IsVisible, "Missing failure indicator");
            click("OpenReport");
            Get<ComboBox>("ReportCampus").SelectedIndex = 3;
            Get<ComboBox>("ReportLocation").SelectedIndex = 1;
            Get<ComboBox>("ReportOfficial").SelectedIndex = 1;
            var preview = Get<TextBox>("ReportPreview");
            string text = preview.Text;
            Require(text.Contains("珠海校区 · 宿舍 · 官方锐捷 可以联网") && text.Contains("最近报错  " + DiagnosticLog.Region + "（系统提示）")
                && text.Contains("以太网") && text.Contains("寻找服务器") && text.IndexOf("寻找服务器") < text.IndexOf("发送账号") && text.Contains("验证中"), "Incomplete report");
            foreach (var secret in new[] { "demo_student", "preview_only", "209912345678", "192.0.2.1", "00-AA", "PrivateName" })
                Require(!text.Contains(secret), "Report leaked sensitive data");
            Capture(directory, "feedback-region");
            Require(preview.ActualHeight > 100 && Get<Button>("CopyReport").IsVisible, "Report too small");
            for (int i = 0; i < 205; i++) Log("other", i % 2 == 0 ? AuthenticationState.Starting : AuthenticationState.Identity);
            Require(preview.Text == text, "Preview changed while reading");
            string path = Path.Combine(directory, "feedback.txt");
            SaveReport(path);
            Require(File.ReadAllText(path) == text, "Saved text differs from preview");
            click("RefreshReport");
            Require(preview.Text.Contains(DiagnosticLog.Region) && preview.Text != text, "Lost failure after history rolled over");
            Log("$$ 系统提示: 未知拒绝原因 PRIVATE_TOKEN", AuthenticationState.Failed);
            Require(Get<TextBlock>("ReportStatus").Text.Contains("刷新日志"), "New errors must prompt refresh");
            click("RefreshReport");
            Require(preview.Text.Contains("原文已省略") && !preview.Text.Contains("PRIVATE_TOKEN"), "Unknown prompt leaked");
            click("CloseReport");
            click("ClearLog");
            click("OpenReport");
            Require(!preview.Text.Contains(DiagnosticLog.Region) && !preview.Text.Contains("珠海") &&
                preview.Text.Contains("暂无认证记录"), "Clear must remove diagnostics");
            click("CloseReport");
            currentState = previousState;
            authentication = previousClient;
            UpdateAuthenticationControls();
            foreach (var item in original) list.Items.Add(item);
        }

        private void CloseReport()
        {
            Get<Grid>("ReportPage").Visibility = Visibility.Collapsed;
            Get<Grid>("MainContent").Visibility = Visibility.Visible;
            Get<TextBox>("ReportPreview").Clear();
            reportSnapshot = reportFailure = null;
            Get<Button>("OpenReport").Focus();
        }

        private void RefreshReport()
        {
            reportSnapshot = diagnostics.Snapshot(currentState, authentication.IsAvailable, Get<ComboBox>("AdapterChoice").SelectedItem as AdapterInfo);
            reportFailure = diagnostics.LastFailure;
            Get<TextBlock>("ReportTitle").Text = reportFailure == null ? "尚未识别到报错" : "最近报错 · " + reportFailure;
            Get<System.Windows.Shapes.Ellipse>("ErrorDot").Visibility = Visibility.Collapsed;
            RenderReport();
        }

        private void RenderReport()
        {
            var official = Get<ComboBox>("ReportOfficial").SelectedIndex;
            string hint = "请确认预览内容，再复制给维护者。可选填下方三项，帮助定位问题。";
            if (reportFailure == DiagnosticLog.Region) {
                hint = official == 1 ? "官方锐捷能联网，建议对比两个客户端的设置。反馈时请另附官方锐捷版本号。" :
                    official == 2 ? "两个客户端提示相同，建议联系校园网服务中心核实账号权限与网口所属区域。" :
                    "先退出本程序，再用同一账号和网口测试官方锐捷。退出前请先保存这份反馈，避免丢失记录。";
            } else if (reportFailure == null) hint = "可以先复制当前状态，也可以返回首页，等问题出现后再打开反馈。";
            else if (reportFailure == "抓包驱动不可用") hint = "请检查 Npcap 是否已安装，并确认安装时已勾选 WinPcap 兼容模式。";
            else if (reportFailure.Contains("原文已省略")) hint = "这条提示还无法自动归类。可另附去掉账号、地址等个人信息后的报错文字。";
            Get<TextBlock>("ReportHint").Text = hint;
            var fields = ReportFields.Select(name => Get<ComboBox>(name)).Select(box =>
                box.SelectedIndex <= 0 ? null : (string)((ComboBoxItem)box.SelectedItem).Content).ToArray();
            var summary = new[] { fields[0] == null ? null : fields[0] + "校区", fields[1],
                "官方锐捷 " + (fields[2] ?? "未测试") };
            var preview = Get<TextBox>("ReportPreview");
            preview.Text = "使用环境  " + string.Join(" · ", summary.Where(item => item != null)) +
                Environment.NewLine + reportSnapshot;
            preview.ScrollToHome();
            Get<TextBlock>("ReportStatus").Text = Get<System.Windows.Shapes.Ellipse>("ErrorDot").Visibility == Visibility.Visible ?
                "有新的报错，点击「刷新日志」查看。" : "已排除账号、密码和网络地址。内容只在本机生成。";
        }
    }
}
