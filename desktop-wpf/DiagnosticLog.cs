using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text;
using System.Diagnostics;
using System.Linq;

namespace MentoHUST.Desktop
{
    // Keep only fixed descriptions. Never fall back to copying arbitrary server or exception text.
    internal sealed class DiagnosticLog
    {
        internal const string Region = "当前账号不允许在此区域接入网络";
        private readonly Queue<string> history = new Queue<string>();
        private readonly Queue<string> details = new Queue<string>();
        private readonly Stopwatch attempt = new Stopwatch();
        private long phaseStart;
        private string failureTrace, failureTiming, parameters, failureParameters;
        private AuthenticationState? lastProgress;
        internal string ErrorId { get; private set; }
        internal bool IsDenied { get { return ErrorId == "JNU-AUTH-004" || ErrorId == "JNU-AUTH-005" || ErrorId == "JNU-AUTH-006"; } }
        private void Detail(DateTime stamp, string value)
        {
            details.Enqueue(stamp.ToString("HH:mm:ss.fff") + "  " + value);
            while (details.Count > 100) details.Dequeue();
        }
        internal void Protocol(AuthenticationEvent e)
        {
            if (!e.ReceivedCode.HasValue || e.ReceivedCode < 1 || e.ReceivedCode > 4) return;
            Detail(e.Timestamp, "[EAP RX] Seq=" + e.Sequence + " Code=" + e.ReceivedCode +
                " " + new[] { "", "Request", "Response", "Success", "Failure" }[e.ReceivedCode.Value]);
        }

        private static string Classify(string error)
        {
            switch (error) {
                case "抓包驱动不可用": return "JNU-ENV-001";
                case "网卡不可用": case "打开网卡失败": case "设置过滤器失败": return "JNU-ENV-002";
                case "网卡链路中断": return "JNU-NET-001";
                case "获取网络地址失败": return "JNU-NET-002";
                case "等待网卡就绪超时": return "JNU-NET-003";
                case "捕获数据包失败": case "发送数据包失败": return "JNU-NET-004";
                case "找不到认证服务器": return "JNU-AUTH-001";
                case "发送用户名超时": return "JNU-AUTH-002";
                case "密码验证超时": return "JNU-AUTH-003";
                case "账号或密码错误": return "JNU-AUTH-004";
                case Region: return "JNU-AUTH-005";
                case "账号状态异常": return "JNU-AUTH-006";
                case "认证掉线": return "JNU-AUTH-007";
                case "认证后台不可用": return "JNU-CORE-001";
                case "后台通信异常": return "JNU-CORE-002";
                case "本次重连未完成": case "自动重连监测已停止": return "JNU-RECON-001";
                case "认证后热点操作失败": return "JNU-POST-001";
                case "所选数据包无效，已改用内置数据": return "JNU-CONFIG-001";
                default: return "JNU-AUTH-999";
            }
        }

        internal void Fault(Exception error)
        {
            // No exception messages, arguments, paths, file names or arbitrary user strings.
            var stack = new StackTrace(error, false).GetFrames() ?? new StackFrame[0];
            var names = stack.Select(f => f.GetMethod()).Where(m => m != null && m.DeclaringType != null &&
                m.DeclaringType.Assembly == typeof(DiagnosticLog).Assembly).Take(5)
                .Select(m => m.DeclaringType.Name + "." + m.Name);
            Detail(DateTime.Now, "[EXCEPTION] " + error.GetType().Name + " HResult=0x" + error.HResult.ToString("X8") +
                " " + string.Join(" > ", names));
        }
        private string lastFailure, context, failureContext, failureSource;
        private AuthenticationState? lastStage;
        private DateTime failedAt;
        internal string LastFailure { get { return lastFailure; } }

        internal void Clear()
        {
            history.Clear();
            details.Clear(); attempt.Reset(); phaseStart = 0; lastProgress = null;
            ErrorId = failureTrace = failureTiming = parameters = failureParameters = null;
            lastFailure = context = failureContext = failureSource = null;
            lastStage = null;
        }

        internal void Begin(SessionDraft options, AdapterInfo adapter, bool automatic, bool retry)
        {
            attempt.Restart(); phaseStart = 0; lastProgress = null;
            parameters = "Timeout=" + options.Timeout + "s Echo=" + options.EchoTime +
                "s AutoReconnect=" + options.AutoReconnect + " Wait=" + options.ReconnectDelaySeconds + "s";
            Detail(DateTime.Now, "[CLIENT] " + (retry ? "RETRY" : automatic ? "AUTO" : "START") + " " + parameters);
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

        internal static bool IsDenialMessage(string text)
        {
            string reason = Recognize(text ?? "");
            return reason == Region || reason == "账号或密码错误" || reason == "账号状态异常";
        }
        private static string Recognize(string text)
        {
            if (text.Contains("不允许在此区域接入网络") || text.Contains("不允许在该区域接入网络")) return Region;
            if (text.Contains("找不到服务器")) return "找不到认证服务器";
            if (text.Contains("发送用户名超时")) return "发送用户名超时";
            if (text.Contains("发送密码超时")) return "密码验证超时";
            if (text.Contains("密码错误") || text.Contains("密码不正确")) return "账号或密码错误";
            if (text.Contains("账号已停用") || text.Contains("账号被冻结") || text.Contains("账号已过期") ||
                text.Contains("帐号已停用") || text.Contains("账号状态异常")) return "账号状态异常";
            if (text.Contains("网卡链路中断")) return "网卡链路中断";
            if (text.Contains("后台协议") || text.Contains("后台响应超时") || text.Contains("后台消息") ||
                text.Contains("后台回复") || text.Contains("后台命令序号")) return "后台通信异常";
            if (text.Contains("认证掉线")) return "认证掉线";
            if (text.Contains("抓包驱动不可用")) return "抓包驱动不可用";
            if (text.Contains("找不到网卡") || text.Contains("请正确选择网卡") || text == "Selected capture device is unavailable") return "网卡不可用";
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

        internal bool Record(string message, AuthenticationState? state, AuthenticationEvent ev = null)
        {
            var now = ev == null ? DateTime.Now : ev.Timestamp;
            long elapsed = attempt.ElapsedMilliseconds;
            if (ev != null && ev.Fault != null) Fault(ev.Fault);
            string error = Recognize(message);
            // The native engine sends a generic failure and then the more specific reason.
            // Further informational messages can carry the same Failed state.
            bool systemPrompt = message.StartsWith("$$ 系统提示", StringComparison.Ordinal);
            if (ev != null && ev.Fault != null && error == null) error = "后台通信异常";
            if (error == null && systemPrompt && state == AuthenticationState.Failed && (lastStage != state || lastFailure == "认证失败"))
                error = "认证失败（未识别的系统提示，原文已省略）";
            if (error == null && state == AuthenticationState.Failed && lastStage != state)
                error = "认证失败";
            if (state.HasValue || error != null) {
                string line = (systemPrompt ? "[SYSTEM]" : ev == null ? "[CLIENT]" : "[ENGINE]") +
                    (ev != null && ev.Sequence > 0 ? " Seq=" + ev.Sequence : "") +
                    (state.HasValue ? " State=" + (int)state.Value + " " + state.Value : "") +
                    (error != null ? " " + Classify(error) : "");
                if (state.HasValue && state != lastStage && attempt.IsRunning) {
                    if (lastStage.HasValue) line += " " + lastStage + "=" + (elapsed-phaseStart) + "ms";
                    phaseStart = elapsed;
                    if (state == AuthenticationState.Failed || state == AuthenticationState.Connected ||
                        state == AuthenticationState.Disconnected) attempt.Stop();
                }
                Detail(now, line);
            }
            if (state == AuthenticationState.Starting && !attempt.IsRunning && state != lastStage) {
                attempt.Restart(); phaseStart = 0; lastProgress = null;
            }
            if (state.HasValue && state != AuthenticationState.Failed && state != AuthenticationState.Disconnected)
                lastProgress = state;
            if (error != null) {
                ErrorId = Classify(error);
                failureParameters = parameters;
                failureTiming = "LastStage=" + (lastProgress.HasValue ? lastProgress.Value.ToString() : "Unknown") +
                    " Elapsed=" + (context == null || lastProgress == AuthenticationState.Connected ? "N/A" : elapsed + "ms") +
                    (state.HasValue ? " FinalState=" + (int)state.Value + " " + state.Value : "");
                failureTrace = string.Join(Environment.NewLine, details.Reverse().Take(10).Reverse());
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

        internal string Snapshot(AuthenticationState current, bool available, AdapterInfo adapter, bool environmentOnly = false)
        {
            var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            var body = new StringBuilder();
            body.AppendLine("MentoHUST4JNU " + version.InformationalVersion + " · 诊断反馈");
            if (!environmentOnly && lastFailure != null) {
                body.AppendLine("最近报错  " + lastFailure + "（" + failureSource + "）");
                body.AppendLine("客户端分类  " + ErrorId);
                body.AppendLine("发生时间  " + failedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                if (failureContext != null) body.AppendLine("当时设置  " + failureContext);
            } else if (!environmentOnly) body.AppendLine("本次运行尚未识别到报错");
            body.AppendLine("当前状态  " + Stage(current) + " · 后台" + (available ? "可用" : "未就绪") +
                " · " + (adapter == null ? "未选网卡" : adapter.CaptureAvailable ? "已列出抓包网卡" : "抓包网卡不可用"));
            if (environmentOnly) return body.ToString().TrimEnd();
            body.AppendLine().AppendLine("近期事件（由早到晚）");
            body.Append(history.Count == 0 ? "暂无认证记录" : string.Join(Environment.NewLine, history.ToArray()));
            return body.ToString();
        }

        internal string Technical()
        {
            var result = new StringBuilder();
            result.AppendLine("详细诊断 · 客户端本地时间");
            result.AppendLine("JNU 编号为客户端分类。EAP RX 只记录实际收到的协议码。");
            if (lastFailure != null) {
                result.AppendLine("ErrorID=" + ErrorId + " Source=" + failureSource);
                result.AppendLine(failureTiming);
            }
            var options = lastFailure == null ? parameters : failureParameters;
            if (options != null) result.AppendLine(options);
            var recent = string.Join(Environment.NewLine, details.ToArray());
            if (!string.IsNullOrEmpty(failureTrace) && !recent.Contains(failureTrace))
                result.AppendLine("报错时的事件").AppendLine(failureTrace);
            result.AppendLine("最近事件").Append(recent.Length == 0 ? "暂无事件" : recent);
            return result.ToString();
        }
    }
}
