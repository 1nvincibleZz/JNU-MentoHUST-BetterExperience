using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace MentoHUST.Desktop
{
    internal static class ClientTools
    {
        internal static readonly string CurrentVersion =
            Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
        internal const string Releases = "https://github.com/1nvincibleZz/JNU-MentoHUST-BetterExperience/releases";
        private const string Endpoint = "https://api.github.com/repos/1nvincibleZz/JNU-MentoHUST-BetterExperience/releases/latest";
        [DataContract]
        private sealed class Release
        {
            [DataMember(Name="tag_name")] public string Tag { get; set; }
        }
        internal static Version ReadVersion(Stream data)
        {
            var info = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(data);
            Version value;
            if (info == null || info.Tag == null || !Version.TryParse(info.Tag.TrimStart('v','V'), out value))
                throw new InvalidDataException("无法识别版本号。");
            return value;
        }
        internal static async Task<Version> LatestAsync()
        {
            // This legacy Framework executable otherwise negotiates TLS 1.0 by default.
            using (var handler = new HttpClientHandler { SslProtocols = System.Security.Authentication.SslProtocols.Tls12 })
            using (var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = 512000 }) {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("MentoHUST4JNU/" + CurrentVersion);
                using (var data = new MemoryStream(await client.GetByteArrayAsync(Endpoint)))
                    return ReadVersion(data);
            }
        }
        internal static string Platform()
        {
            string release = "Windows";
            try {
                int build;
                if (int.TryParse(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                    "CurrentBuildNumber", "") as string, out build)) release += " Build " + build;
            } catch (Exception) { }
            return release + (Environment.Is64BitOperatingSystem ? " · 64 位" : " · 32 位");
        }

        private static string VersionOf(string file)
        {
            if (!File.Exists(file)) return null;
            var info = FileVersionInfo.GetVersionInfo(file);
            return info.FileMajorPart + "." + info.FileMinorPart + "." + info.FileBuildPart + "." + info.FilePrivatePart;
        }

        internal static string CaptureVersion()
        {
            try {
                string system = Environment.GetFolderPath(Environment.SpecialFolder.System);
                string engineDir = Environment.Is64BitOperatingSystem ?
                    Environment.GetFolderPath(Environment.SpecialFolder.SystemX86) : system;
                string dll = VersionOf(Path.Combine(engineDir, "Npcap", "wpcap.dll")) ??
                    VersionOf(Path.Combine(engineDir, "wpcap.dll"));
                string driver = VersionOf(Path.Combine(system, "drivers", "npcap.sys"));
                return "Npcap 驱动  " + (driver ?? "未检测到") + " · x86 wpcap  " + (dll ?? "未检测到");
            } catch (Exception) { return "无法读取抓包组件版本"; }
        }

        internal static string NetworkLabel(NetworkObservation n)
        {
            if (n == null || !n.LinkUp.HasValue) return "链路未知";
            if (!n.LinkUp.Value) return "网卡未连接";
            return n.Internet == true ? "互联网可用" : n.Internet == false ? "未检测到互联网" : "联网状态未知";
        }

        internal static string NetworkAdvice(AdapterInfo adapter, NetworkObservation network, bool ready, bool connected)
        {
            if (adapter == null) return "请回到首页，选择实际连接校园网的网卡。插网线通常选「以太网」。";
            if (!adapter.CaptureAvailable) return "当前网卡不能用于认证。请检查网卡是否启用，确认已安装支持 WinPcap 兼容模式的 Npcap。";
            if (!ready) return "认证后台尚未就绪。请检查抓包驱动和下方运行组件，稍后重新检测。";
            if (network == null || !network.LinkUp.HasValue) return "Windows 暂时无法确定链路状态，请确认所选网卡正确，稍后重新检测。";
            if (network.LinkUp == false)
                return adapter.InterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 ?
                    "请先连接校园无线网络，再重新检测。" : "请检查网线和墙上的网口，确认网卡已启用，并在首页选择对应的以太网网卡。";
            if (!connected) return "网卡已连接，认证后台已就绪。请回到首页确认账号并开始认证。";
            if (network.Internet == false) return "已通过认证，Windows 暂未检测到互联网。可先打开网页确认，再检查账号状态或联系校园网服务中心。";
            return network.Internet == true ? "已通过认证，Windows 检测到所选网卡可以访问互联网。" :
                "已通过认证，Windows 未提供互联网状态。可打开网页确认是否能正常上网。";
        }

        internal static string RuntimeVersion()
        {
            try {
                string dir = Environment.GetFolderPath(Environment.Is64BitOperatingSystem ?
                    Environment.SpecialFolder.SystemX86 : Environment.SpecialFolder.System);
                return "x86 运行库  " + (VersionOf(Path.Combine(dir, "vcruntime140.dll")) ?? "系统目录未检出") +
                    " · MFC  " + (VersionOf(Path.Combine(dir, "mfc140u.dll")) ?? "系统目录未检出");
            } catch (Exception) { return "无法读取运行库版本"; }
        }
    }

    public sealed partial class DesktopController
    {
        private async Task CheckUpdatesAsync()
        {
            var button = Get<Button>("CheckUpdates");
            button.IsEnabled = false; button.Content = "正在检查…";
            try {
                var current = ClientTools.CurrentVersion;
                string message;
                try {
                    Version latest = await ClientTools.LatestAsync();
                    var version = new Version(current.Split('-')[0]);
                    bool available = latest > version || (latest == version && current.Contains("-"));
                    message = "当前版本  " + current + "\n最新正式版  " + latest +
                        (available ? "\n\n发现新版本，打开下载页吗？" : "\n\n暂无更新的正式版。打开发布页吗？");
                } catch (Exception) { message = "暂时无法查询 GitHub。要在浏览器打开发布页吗？"; }
                if (!closing && MessageBox.Show(window, message, "检查更新", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                    Process.Start(new ProcessStartInfo(ClientTools.Releases) { UseShellExecute = true });
            } catch (Exception) { Log("无法打开浏览器，请从项目的 Releases 页面下载。"); }
            finally { button.Content = "检查更新"; button.IsEnabled = true; }
        }
    }
}
