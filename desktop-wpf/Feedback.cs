using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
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
        private string reportTechnical, reportEnvironment;
        private bool detailed, environmentPage;
        private string inspectionHint;
        private Func<string, NetworkObservation> inspectNetwork = WindowsNetworkStatus.Read;
        private int reportGeneration;
        private bool ReportVisible { get { return Get<Grid>("ReportPage").Visibility == Visibility.Visible; } }

        private void BindReport()
        {
            Click("ClearLog", delegate {
                Get<ListBox>("LogList").Items.Clear();
                diagnostics.Clear();
                Get<System.Windows.Shapes.Ellipse>("ErrorDot").Visibility = Visibility.Collapsed;
                foreach (var name in ReportFields) Get<ComboBox>(name).SelectedIndex = 0;
            });
            Click("OpenReport", delegate { OpenReport(false); });
            Click("CheckEnvironment", delegate { OpenReport(true, true); });
            Click("CheckUpdates", async delegate { await CheckUpdatesAsync(); });
            Click("ReportDetail", delegate {
                if (environmentPage) { OpenReport(true); return; }
                detailed = !detailed; RenderReport();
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

        private void OpenReport(bool showTechnical, bool inspectOnly = false)
        {
            detailed = showTechnical;
            environmentPage = inspectOnly;
            Get<TextBlock>("ReportHeading").Text = environmentPage ? "环境检测" : "报错反馈";
            Get<Grid>("ReportContext").Visibility = environmentPage ? Visibility.Collapsed : Visibility.Visible;
            Get<TextBlock>("ReportCaption").Text = environmentPage ? "检测结果" : "反馈预览";
            Get<Button>("RefreshReport").Content = environmentPage ? "重新检测" : "刷新日志";
            automaticMinimizeVersion++;
            Get<Grid>("MainContent").Visibility = Visibility.Collapsed;
            Get<StackPanel>("QuickTools").Visibility = Visibility.Collapsed;
            Get<Grid>("ReportPage").Visibility = Visibility.Visible;
            RefreshReport();
            Get<Button>("CloseReport").Focus();
        }

        private void SaveReport(string path)
        {
            File.WriteAllText(path, Get<TextBox>("ReportPreview").Text, new UTF8Encoding(true));
        }

        private async Task CheckFeedbackAsync(string directory)
        {
            var click = new Action<string>(name => Get<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
            var list = Get<ListBox>("LogList");
            var original = list.Items.Cast<object>().ToArray();
            var previousState = currentState;
            var previousClient = authentication;
            var adapters = Get<ComboBox>("AdapterChoice");
            var priorAdapters = adapters.ItemsSource;
            var priorSelection = adapters.SelectedItem;
            adapters.ItemsSource = new[] { new AdapterInfo { Id = "test-private-id", Name = "Isolated test",
                InterfaceType = System.Net.NetworkInformation.NetworkInterfaceType.Ethernet, CaptureAvailable = true } };
            adapters.SelectedIndex = 0;
            inspectNetwork = id => new NetworkObservation { LinkUp = true, Internet = false };
            currentState = AuthenticationState.Failed;
            authentication = new ReconnectionCheckClient();
            click("ClearLog");
            diagnostics.Begin(committed, new AdapterInfo { InterfaceType = System.Net.NetworkInformation.NetworkInterfaceType.Ethernet }, false, false);
            Log(">> 寻找服务器...", AuthenticationState.Starting);
            Log(">> 发送用户名... demo_student", AuthenticationState.Identity);
            Log(">> 发送密码... preview_only", AuthenticationState.Challenge);
            await Task.Delay(75);
            diagnostics.Protocol(new AuthenticationEvent { Timestamp = DateTime.Now, Sequence = 11, ReceivedCode = 4 });
            Log(">> 认证失败!", AuthenticationState.Failed, new AuthenticationEvent { Sequence = 12, Timestamp = DateTime.Now });
            Log("$$ 系统提示: 当前账号不允许在此区域接入网络。用户 209912345678", AuthenticationState.Failed,
                new AuthenticationEvent { Sequence = 13, Timestamp = DateTime.Now });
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
            click("ReportDetail");
            for (int i = 0; i < 500 && !Get<Button>("SaveReport").IsEnabled; i++) await Task.Delay(10);
            Require(Get<Button>("SaveReport").IsEnabled && !preview.Text.Contains("检测中…"), "Environment did not finish");
            Require(preview.Text.Contains("Seq=11 Code=4 Failure") && preview.Text.Contains("Seq=13 State=6") &&
                preview.Text.Contains("JNU-AUTH-005") && preview.Text.Contains("LastStage=Challenge") &&
                preview.Text.Contains("FinalState=6 Failed") && !preview.Text.Contains("test-private-id") &&
                !preview.Text.Contains("209912345678"), "Technical details missing or unsafe");
            Capture(directory, "feedback-detail");
            SaveReport(Path.Combine(directory, "technical-example.txt"));
            click("ReportDetail");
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
            currentState = AuthenticationState.Connected;
            click("CheckEnvironment");
            for (int i = 0; i < 500 && !Get<Button>("SaveReport").IsEnabled; i++) await Task.Delay(10);
            Require(environmentPage && Get<TextBlock>("ReportTitle").Text == "已认证 · 未检测到互联网" &&
                Get<TextBlock>("ReportHint").Text.Contains("网页") && !Get<Grid>("ReportContext").IsVisible &&
                preview.Text.Contains("后台可用") && !preview.Text.Contains("近期事件") && !preview.Text.Contains("test-private-id"),
                "Independent environment results must show practical advice, without adapter ID or old errors");
            Capture(directory, "environment");
            inspectNetwork = id => new NetworkObservation { LinkUp = false };
            click("RefreshReport");
            for (int i = 0; i < 500 && !Get<Button>("SaveReport").IsEnabled; i++) await Task.Delay(10);
            Require(Get<TextBlock>("ReportHint").Text.Contains("网线"), "Unplugged Ethernet must suggest checking cable");
            click("ReportDetail");
            Require(!environmentPage && detailed && Get<Grid>("ReportContext").IsVisible, "Environment must link to full report");
            click("CloseReport");
            inspectNetwork = WindowsNetworkStatus.Read;
            adapters.ItemsSource = priorAdapters; adapters.SelectedItem = priorSelection;
            currentState = previousState;
            authentication = previousClient;
            UpdateAuthenticationControls();
            foreach (var item in original) list.Items.Add(item);
            var log = new DiagnosticLog();
            log.Record(">> 发送用户名超时", AuthenticationState.Failed);
            Require(log.ErrorId == "JNU-AUTH-002" && !log.Technical().Contains("[EAP RX]"), "Do not infer EAP codes from errors");
            try { throw new IOException(@"C:\Users\PrivateName\password.txt"); }
            catch (Exception error) { log.Fault(error); }
            Require(log.Technical().Contains("IOException") && !log.Technical().Contains("PrivateName"), "Stack contains private data");
            log.Clear();
            Require(!log.Technical().Contains("IOException") && log.ErrorId == null, "Technical data survived clear");
            using (var payload = new MemoryStream(Encoding.UTF8.GetBytes("{\"tag_name\":\"v1.2.3\"}")))
                Require(ClientTools.ReadVersion(payload) == new Version(1,2,3), "Update version parse failed");
            using (var payload = new MemoryStream(Encoding.UTF8.GetBytes("{\"tag_name\":\"v1.1\"}")))
                Require(ClientTools.ReadVersion(payload) == new Version(1,1), "Two-part release tag parse failed");
        }

        private void CloseReport()
        {
            Get<Grid>("ReportPage").Visibility = Visibility.Collapsed;
            Get<Grid>("MainContent").Visibility = Visibility.Visible;
            Get<StackPanel>("QuickTools").Visibility = Visibility.Visible;
            Get<TextBox>("ReportPreview").Clear();
            reportGeneration++;
            reportSnapshot = reportFailure = reportTechnical = reportEnvironment = null;
            Get<Button>(environmentPage ? "CheckEnvironment" : "OpenReport").Focus();
            environmentPage = false;
        }

        private async void RefreshReport()
        {
            int generation = ++reportGeneration;
            var adapter = Get<ComboBox>("AdapterChoice").SelectedItem as AdapterInfo;
            bool ready = authentication.IsAvailable;
            var observedState = currentState;
            reportSnapshot = diagnostics.Snapshot(observedState, ready, adapter, environmentPage);
            reportTechnical = diagnostics.Technical();
            reportEnvironment = "检测中…";
            reportFailure = diagnostics.LastFailure;
            inspectionHint = "正在读取所选网卡、认证后台和本机运行组件。";
            Get<TextBlock>("ReportTitle").Text = environmentPage ? "正在检查本机环境…" : reportFailure ?? "本次运行尚未识别到报错";
            Get<TextBlock>("ReportCode").Text = environmentPage ? "仅本机" : diagnostics.ErrorId ?? "本机诊断";
            if (!environmentPage) Get<System.Windows.Shapes.Ellipse>("ErrorDot").Visibility = Visibility.Collapsed;
            RenderReport();
            string environment, hint, title;
            try {
                var inspection = Task.Run(delegate {
                    var network = adapter == null || string.IsNullOrEmpty(adapter.Id) ? null : inspectNetwork(adapter.Id);
                    string link = network == null ? "未选可用网卡" : ClientTools.NetworkLabel(network);
                    return new {
                        Title = !ready ? "认证后台未就绪" : adapter == null || !adapter.CaptureAvailable ? "请检查网卡" :
                            DiagnosticLog.Stage(observedState) + " · " + link,
                        Hint = ClientTools.NetworkAdvice(adapter, network, ready, observedState == AuthenticationState.Connected),
                        Text = ClientTools.Platform() + " · " + link + Environment.NewLine + ClientTools.CaptureVersion() +
                            Environment.NewLine + ClientTools.RuntimeVersion()
                    };
                });
                if (await Task.WhenAny(inspection, Task.Delay(4000)) != inspection) throw new TimeoutException();
                var result = await inspection;
                title = result.Title; hint = result.Hint; environment = result.Text;
            } catch (Exception error) {
                title = environment = error is TimeoutException ? "环境检测超时" : "暂时无法读取本机环境";
                hint = "请检查所选网卡，稍后重新检测。已有的认证记录仍然可以导出。";
            }
            if (generation != reportGeneration || closing || !ReportVisible) return;
            reportEnvironment = environment;
            inspectionHint = hint;
            if (environmentPage) Get<TextBlock>("ReportTitle").Text = title;
            if (detailed) RenderReport();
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
            else if (reportFailure == "账号或密码错误") hint = "自动重试已暂停。请回到设置，检查账号和密码，保存后再手动认证。";
            else if (reportFailure == "账号状态异常") hint = "请先在校园网服务平台核实账号状态，恢复正常后再手动认证。";
            else if (reportFailure == "网卡链路中断" || reportFailure == "网卡不可用" || reportFailure == "等待网卡就绪超时")
                hint = "请检查网线和网卡是否启用。可以回到首页点「环境检测」进一步确认。";
            else if (reportFailure.Contains("原文已省略")) hint = "这条提示还无法自动归类。可另附去掉账号、地址等个人信息后的报错文字。";
            Get<TextBlock>("ReportHint").Text = environmentPage ? inspectionHint : hint;
            var fields = ReportFields.Select(name => Get<ComboBox>(name)).Select(box =>
                box.SelectedIndex <= 0 ? null : (string)((ComboBoxItem)box.SelectedItem).Content).ToArray();
            var summary = new[] { fields[0] == null ? null : fields[0] + "校区", fields[1],
                "官方锐捷 " + (fields[2] ?? "未测试") };
            var preview = Get<TextBox>("ReportPreview");
            Get<Button>("ReportDetail").Content = environmentPage ? "查看详细诊断" : detailed ? "返回简洁报告" : "查看详细诊断";
            Get<Button>("CopyReport").Content = environmentPage ? "复制检测结果" : detailed ? "复制完整诊断" : "复制反馈内容";
            bool ready = !detailed || reportEnvironment != "检测中…";
            Get<Button>("CopyReport").IsEnabled = Get<Button>("SaveReport").IsEnabled = ready;
            preview.Text = environmentPage ? reportSnapshot + Environment.NewLine + Environment.NewLine + reportEnvironment :
                "使用环境  " + string.Join(" · ", summary.Where(item => item != null)) +
                Environment.NewLine + (detailed ? reportEnvironment + "\n\n" + reportTechnical + "\n\n" : "") + reportSnapshot;
            preview.ScrollToHome();
            Get<TextBlock>("ReportStatus").Text = !environmentPage && Get<System.Windows.Shapes.Ellipse>("ErrorDot").Visibility == Visibility.Visible ?
                "有新的报错，点击「刷新日志」查看。" : "已排除账号、密码和网络地址。内容只在本机生成。";
        }
    }
}
