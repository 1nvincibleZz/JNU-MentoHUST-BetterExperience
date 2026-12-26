using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text;

namespace MentoHUST.Desktop
{
    // Keep only fixed descriptions. Never fall back to copying arbitrary server or exception text.
    internal sealed class DiagnosticLog
    {
        internal const string Region = "当前账号不允许在此区域接入网络";
        private readonly Queue<string> history = new Queue<string>();
        private string lastFailure, context, failureContext, failureSource;
        private AuthenticationState? lastStage;
        private DateTime failedAt;
        internal string LastFailure { get { return lastFailure; } }

        internal void Clear()
        {
            history.Clear();
            lastFailure = context = failureContext = failureSource = null;
            lastStage = null;
        }

        internal void Begin(SessionDraft options, AdapterInfo adapter, bool automatic, bool retry)
        {
            string[] dhcp = { "不使用", "二次认证", "认证后", "认证前" };
            string kind = adapter == null ? "未选网卡" :
                adapter.InterfaceType == NetworkInterfaceType.Ethernet ? "以太网" :
                adapter.InterfaceType == NetworkInterfaceType.Wireless80211 ? "无线网卡" : "其他网卡";
            context = (retry ? "自动重连" : automatic ? "自动认证" : "手动认证") +
                " · " + kind +
                " · 组播 " + (options.Multicast == 1 ? "私有" : "标准") +
                " · DHCP " + (options.Dhcp >= 0 && options.Dhcp < dhcp.Length ? dhcp[options.Dhcp] : "未知") +
                " · " + (options.UsePackage ? "自选数据包" : "内置数据包");
            lastStage = null;
            Append(DateTime.Now, retry ? "开始自动重连" : automatic ? "开始自动认证" : "开始手动认证");
        }

        private void Append(DateTime time, string label)
        {
            history.Enqueue(time.ToString("HH:mm:ss") + "  " + label);
            while (history.Count > 40) history.Dequeue();
        }

        private static string Recognize(string text)
        {
            if (text.Contains("不允许在此区域接入网络") || text.Contains("不允许在该区域接入网络")) return Region;
            if (text.Contains("找不到服务器")) return "找不到认证服务器";
            if (text.Contains("发送用户名超时")) return "发送用户名超时";
            if (text.Contains("发送密码超时")) return "密码验证超时";
            if (text.Contains("密码错误") || text.Contains("密码不正确")) return "账号或密码错误";
            if (text.Contains("认证掉线")) return "认证掉线";
            if (text.Contains("抓包驱动不可用")) return "抓包驱动不可用";
            if (text.Contains("找不到网卡") || text.Contains("请正确选择网卡")) return "网卡不可用";
            if (text.Contains("所选数据包无效")) return "所选数据包无效，已改用内置数据";
            if (text.Contains("打开网卡失败")) return "打开网卡失败";
            if (text.Contains("捕获数据包失败")) return "捕获数据包失败";
            if (text.Contains("发送数据包失败")) return "发送数据包失败";
            if (text.Contains("设置过滤器失败")) return "设置过滤器失败";
            if (text.Contains("获取网络地址失败")) return "获取网络地址失败";
            if (text.Contains("等待网卡就绪超时")) return "等待网卡就绪超时";
            if (text.Contains("自动认证未启动")) return "自动认证未启动";
            if (text.Contains("后台不可用") || text.Contains("认证后台已退出")) return "认证后台不可用";
            if (text.Contains("本次重连未完成")) return "本次重连未完成";
            if (text.Contains("自动重连监测已停止")) return "自动重连监测已停止";
            if (text.Contains("认证后热点操作失败")) return "认证后热点操作失败";
            return null;
        }

        internal bool Record(string message, AuthenticationState? state)
        {
            var now = DateTime.Now;
            string error = Recognize(message);
            // The native engine sends a generic failure and then the more specific reason.
            // Further informational messages can carry the same Failed state.
            bool systemPrompt = message.StartsWith("$$ 系统提示", StringComparison.Ordinal);
            if (error == null && systemPrompt && state == AuthenticationState.Failed && (lastStage != state || lastFailure == "认证失败"))
                error = "认证失败（未识别的系统提示，原文已省略）";
            if (error == null && state == AuthenticationState.Failed && lastStage != state)
                error = "认证失败";
            if (error != null) {
                lastFailure = error; failedAt = now; failureContext = context;
                failureSource = systemPrompt ? "系统提示" : state.HasValue ? "认证日志" : "客户端";
                if (state == AuthenticationState.Failed) lastStage = state;
                Append(now, error);
                return true;
            }
            if (state.HasValue) {
                if (lastStage != state) { lastStage = state; Append(now, Stage(state.Value)); }
            } else if (message.StartsWith("检测到连接中断")) Append(now, "检测到连接中断");
            else if (message.StartsWith("连接已恢复")) Append(now, "连接已恢复");
            else if (message.StartsWith("已手动断开")) Append(now, "手动断开");
            else if (message.StartsWith("已准备就绪") || message.StartsWith("认证后台已准备就绪")) Append(now, "认证后台就绪");
            return false;
        }

        internal static string Stage(AuthenticationState state)
        {
            switch (state) {
                case AuthenticationState.Starting: return "寻找服务器";
                case AuthenticationState.Identity: return "发送账号";
                case AuthenticationState.Challenge: return "验证中";
                case AuthenticationState.Dhcp: return "获取 IP";
                case AuthenticationState.Connected: return "已认证";
                case AuthenticationState.Failed: return "认证失败";
                default: return "未认证";
            }
        }

        internal string Snapshot(AuthenticationState current, bool available, AdapterInfo adapter)
        {
            var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            var body = new StringBuilder();
            body.AppendLine("MentoHUST4JNU " + version.InformationalVersion + " · 诊断反馈");
            if (lastFailure != null) {
                body.AppendLine("最近报错  " + lastFailure + "（" + failureSource + "）");
                body.AppendLine("发生时间  " + failedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                if (failureContext != null) body.AppendLine("当时设置  " + failureContext);
            } else body.AppendLine("本次运行尚未识别到报错");
            body.AppendLine("当前状态  " + Stage(current) + " · 后台" + (available ? "可用" : "未就绪") +
                " · " + (adapter == null ? "未选网卡" : adapter.CaptureAvailable ? "已列出抓包网卡" : "抓包网卡不可用"));
            body.AppendLine().AppendLine("近期事件（由早到晚）");
            body.Append(history.Count == 0 ? "暂无认证记录" : string.Join(Environment.NewLine, history.ToArray()));
            return body.ToString();
        }
    }
}
