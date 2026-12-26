using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace MentoHUST.Desktop
{
    internal enum TrayNotice { None, Offline, Recovered }

    // Use a monotonic clock and a single notification per outage. An unknown
    // observation neither proves a recovery nor counts as continued loss.
    internal sealed class OutageTracker
    {
        private TimeSpan? started;
        private bool notified;
        internal void Reset() { started = null; notified = false; }
        internal TrayNotice Observe(TimeSpan now, bool lost, bool restored)
        {
            if (restored) {
                bool recovery = notified;
                Reset();
                return recovery ? TrayNotice.Recovered : TrayNotice.None;
            }
            if (!lost) { started = null; return TrayNotice.None; }
            if (!started.HasValue) started = now;
            if (notified || (now - started.Value).TotalSeconds < 30) return TrayNotice.None;
            notified = true;
            return TrayNotice.Offline;
        }
    }

    public sealed partial class DesktopController
    {
        private bool denied, retryInitial, initialMonitor, readingStatus;
        private string probeAdapter, trayState;
        private NetworkObservation network;
        private readonly Stopwatch online = new Stopwatch();
        private readonly Stopwatch trayClock = Stopwatch.StartNew();
        private readonly OutageTracker outage = new OutageTracker();
        private readonly Stopwatch sinceRead = new Stopwatch();
        private Drawing.Icon statusIcon;
        private int resumeGeneration;

        private void BindConnectionStatus()
        {
            Click("RetryNow", delegate {
                if (reconnection != null && !cancellingReconnection) reconnection.RequestNow();
            });
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += async delegate {
                if (closing) return;
                DisplayConnection();
                if (enableEngine && (!sinceRead.IsRunning || sinceRead.Elapsed.TotalSeconds >= 10))
                    await ReadStatusAsync();
            };
            if (enableEngine) {
                timer.Start();
                SystemEvents.PowerModeChanged += OnPower;
            }
            window.Closed += delegate {
                timer.Stop();
                if (enableEngine) SystemEvents.PowerModeChanged -= OnPower;
                if (statusIcon != null) statusIcon.Dispose();
            };
        }

        private async Task ReadStatusAsync()
        {
            if (readingStatus || activeRequest == null || currentState != AuthenticationState.Connected ||
                (reconnection != null && reconnection.IsActive)) return;
            var request = activeRequest;
            int generation = resumeGeneration;
            readingStatus = true; sinceRead.Restart();
            try {
                var reading = await reconnectionProbe(request.AdapterKey, CancellationToken.None);
                if (!closing && request == activeRequest && resumeGeneration == generation &&
                    currentState == AuthenticationState.Connected) ObserveNetwork(reading);
            } catch (Exception) { if (!closing && request == activeRequest) network = null; }
            finally { readingStatus = false; }
        }

        private void OnPower(object sender, PowerModeChangedEventArgs args)
        {
            if (args.Mode != PowerModes.Resume) return;
            window.Dispatcher.BeginInvoke(new Action(delegate {
                if (closing || activeRequest == null || denied || cancellingReconnection) return;
                resumeGeneration++; network = null; sinceRead.Reset();
                if (reconnection != null && reconnection.IsActive) reconnection.Resume();
                Log("系统已唤醒，等待所选网卡恢复");
                DisplayConnection();
            }));
        }

        private async Task PauseDeniedAsync()
        {
            if (denied || closing || cancellingReconnection || activeRequest == null) return;
            denied = true;
            await StopReconnectionSessionAsync(true);
        }

        private void ObserveNetwork(NetworkObservation reading)
        {
            if ((network == null || network.LinkUp != false) && reading.LinkUp == false)
                Log("网卡链路中断，等待恢复");
            network = reading;
            DisplayConnection();
        }

        private void DisplayConnection()
        {
            bool waiting = reconnection != null && reconnection.IsActive &&
                (reconnection.IsWaiting || !authentication.IsAvailable || currentState != AuthenticationState.Connected);
            bool connected = currentState == AuthenticationState.Connected && !denied;
            var status = Get<TextBlock>("EngineStatus");
            var duration = Get<TextBlock>("Elapsed");
            var retry = Get<Button>("RetryNow");
            if (connected && !online.IsRunning) online.Restart();
            if (!connected) online.Reset();
            var time = online.Elapsed;
            duration.Text = connected && !waiting ?
                ((int)time.TotalHours).ToString("00") + time.ToString(@"\:mm\:ss") : "";
            retry.Visibility = Visibility.Collapsed;
            if (waiting && !cancellingReconnection) {
                bool canRetry = reconnection.IsWaiting && reconnection.LinkReady && !reconnection.Retrying && !authenticationBusy;
                retry.Visibility = canRetry ? Visibility.Visible : Visibility.Collapsed;
                status.Text = reconnection.Retrying ? "正在重试…" :
                    !reconnection.IsWaiting ? "正在检查连接" :
                    !reconnection.LinkReady ? "等待网卡就绪" :
                    reconnection.SecondsLeft == 0 ? "正在检查连接" :
                    "第 " + (reconnection.AttemptCount + 1) + " 次 · " + reconnection.SecondsLeft + " 秒后重试";
            } else if (connected) status.Text = network == null ? "正在检查联网状态" : ClientTools.NetworkLabel(network);
            else if (denied) status.Text = "已暂停，请查看报错反馈";
            UpdateTray();
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);
        private static Drawing.Icon Badge(Drawing.Icon original, Drawing.Color color)
        {
            using (var bitmap = new Drawing.Bitmap(32,32))
            using (var g = Drawing.Graphics.FromImage(bitmap))
            using (var dot = new Drawing.SolidBrush(color)) {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawIcon(original, new Drawing.Rectangle(0,0,30,30));
                g.FillEllipse(Drawing.Brushes.White,16,16,16,16);
                g.FillEllipse(dot,18,18,12,12);
                var handle = bitmap.GetHicon();
                try { return (Drawing.Icon)Drawing.Icon.FromHandle(handle).Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        private void UpdateTray()
        {
            if (tray == null || !tray.Visible || closing) { outage.Reset(); return; }
            bool connected = currentState == AuthenticationState.Connected;
            bool waiting = reconnection != null && reconnection.IsActive &&
                (reconnection.IsWaiting || !authentication.IsAvailable || !connected);
            bool loss = waiting || (connected && network != null && (network.LinkUp == false || network.Internet == false));
            string label = denied ? "认证被拒绝" : waiting ? "等待重连" :
                connected ? "已认证 · " + ClientTools.NetworkLabel(network) : DiagnosticLog.Stage(currentState);
            if (label != trayState) {
                string previous = trayState; trayState = label;
                tray.Text = "MentoHUST4JNU · " + label;
                Drawing.Color color = denied || currentState == AuthenticationState.Failed && !waiting ?
                    Drawing.Color.Crimson : loss ? Drawing.Color.Orange : connected && network != null &&
                    network.Internet == true ? Drawing.Color.MediumSeaGreen : Drawing.Color.SteelBlue;
                var old = statusIcon;
                statusIcon = Badge(trayIcon, color); tray.Icon = statusIcon;
                if (old != null) old.Dispose();
                if (denied && committed.NotifyChanges && previous != null)
                    tray.ShowBalloonTip(4000, "已暂停自动重试", "请打开报错反馈查看原因。", Forms.ToolTipIcon.Warning);
            }
            if (!committed.NotifyChanges || denied || activeRequest == null) { outage.Reset(); return; }
            var notice = outage.Observe(trayClock.Elapsed, loss, !loss && connected && network != null && network.Internet == true);
            if (notice == TrayNotice.Recovered)
                tray.ShowBalloonTip(3000, "网络已恢复", "校园网已认证，互联网可用。", Forms.ToolTipIcon.Info);
            else if (notice == TrayNotice.Offline)
                tray.ShowBalloonTip(4000, "网络连接中断", label, Forms.ToolTipIcon.Warning);
        }
    }
}
