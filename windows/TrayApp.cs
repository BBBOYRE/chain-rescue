using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace ChainRescue
{
    internal sealed class TrayApp : IDisposable
    {
        private const int ClipboardUpdate = 0x031D;
        private const int Hotkey = 0x0312;
        private const int ShortcutId = 1;
        private const uint ControlAltNoRepeat = 0x4003;
        private readonly Batch batch = new Batch();
        private readonly HwndSource source;
        private readonly Forms.NotifyIcon tray;
        private readonly DispatcherTimer expiry = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly DispatcherTimer dismiss = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        private readonly bool registered;
        private uint written;
        private Window toast;
        private Window review;
        private bool merging;

        [STAThread]
        public static void Main()
        {
            bool first;
            using (var mutex = new Mutex(true, @"Local\ChainRescue.Tray", out first))
            {
                if (!first)
                {
                    MessageBox.Show("接龙急救站已在托盘运行。复制接龙后按 Ctrl + Alt + J，或双击托盘图标。", "接龙急救站");
                    return;
                }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                try
                {
                    using (var session = new TrayApp()) app.Run();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("启动失败，请检查 Windows 环境。\n" + ex.Message, "接龙急救站");
                }
            }
        }

        public TrayApp()
        {
            source = new HwndSource(new HwndSourceParameters("ChainRescue") {
                ParentWindow = new IntPtr(-3), WindowStyle = 0, Width = 0, Height = 0
            });
            source.AddHook(OnMessage);
            if (!AddClipboardFormatListener(source.Handle))
                throw new InvalidOperationException("无法接收系统剪贴板通知。");
            registered = RegisterHotKey(source.Handle, ShortcutId, ControlAltNoRepeat, 'J');
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("合并接龙" + (registered ? "    Ctrl + Alt + J" : ""), null, (s, e) => Merge(false));
            menu.Items.Add("试用示例", null, (s, e) => Merge(true));
            menu.Items.Add("清空暂存", null, (s, e) => {
                if (review != null) review.Close();
                batch.Clear();
                ShowStatus("已清空暂存", "可以开始复制下一组接龙。");
            });
            menu.Items.Add("使用说明", null, (s, e) => ShowHelp());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => Application.Current.Shutdown());
            tray = new Forms.NotifyIcon {
                Icon = Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath),
                Text = "接龙急救站 · " + Trigger, ContextMenuStrip = menu, Visible = true
            };
            tray.DoubleClick += (s, e) => Merge(false);
            expiry.Tick += (s, e) => {
                if (batch.Expire(DateTime.UtcNow))
                {
                    if (review != null) review.Close();
                    ShowStatus("暂存已过期", "请重新复制要合并的接龙。");
                }
            };
            expiry.Start();
            dismiss.Tick += (s, e) => HideStatus();
            ShowStatus("接龙急救站已启动", "在微信里逐份复制接龙，" + Trigger + " 合并。");
            if (!registered) MessageBox.Show("Ctrl + Alt + J 已被占用。双击托盘中的紫色链环图标也可以合并。", "接龙急救站");
        }

        private string Trigger { get { return registered ? "按 Ctrl + Alt + J" : "双击托盘图标"; } }

        private IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message == Hotkey && wParam.ToInt32() == ShortcutId)
            {
                source.Dispatcher.BeginInvoke(new Action(() => Merge(false)));
                handled = true;
            }
            else if (message == ClipboardUpdate && !merging)
            {
                uint sequence = GetClipboardSequenceNumber();
                if (sequence != written && FromWeChat())
                    source.Dispatcher.BeginInvoke(new Action(() => Receive(sequence)));
            }
            return IntPtr.Zero;
        }

        private static bool FromWeChat()
        {
            IntPtr owner = GetClipboardOwner();
            if (owner == IntPtr.Zero) owner = GetForegroundWindow();
            uint pid;
            GetWindowThreadProcessId(owner, out pid);
            try
            {
                using (var process = Process.GetProcessById((int)pid))
                {
                    switch (process.ProcessName.ToLowerInvariant())
                    {
                        case "wechat": case "weixin": case "wechatappex": case "weixinappex":
                            return true;
                        default: return false;
                    }
                }
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }

        private async void Receive(uint sequence)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (merging || sequence == written || sequence != GetClipboardSequenceNumber()) return;
                try
                {
                    string text = Forms.Clipboard.GetText();
                    if (sequence != GetClipboardSequenceNumber()) return;
                    if (batch.Add(text, DateTime.UtcNow))
                        ShowStatus("已暂存 " + batch.Count + " 份接龙", batch.Count == 1 ?
                            "请继续复制下一份。两分钟后自动清空。" : Trigger + " 合并，或继续复制。");
                    return;
                }
                catch (ExternalException) { /* WeChat may still own a clipboard lock. */ }
                catch (InvalidOperationException ex)
                {
                    ShowStatus("暂存失败", ex.Message);
                    return;
                }
                await Task.Delay(75);
            }
            ShowStatus("剪贴板忙", "请再复制一次刚才的接龙。");
        }

        private void Merge(bool demo)
        {
            if (merging)
            {
                if (review != null) review.Activate();
                return;
            }
            batch.Expire(DateTime.UtcNow);
            if (!demo && batch.Count < 2)
            {
                ShowStatus("已暂存 " + batch.Count + " 份接龙", "请在电脑微信中复制至少两份不同的接龙。");
                return;
            }
            merging = true;
            HideStatus();
            try
            {
                string[] lists = demo ? new[] {
                    "#接龙\n周六羽毛球报名\n1. 林夏 +1\n2. 阿卓 +2\n3. 小鱼 +1\n4. 王小满 +1",
                    "#接龙\n周六羽毛球报名\n1. 林夏 +1\n2. 阿卓 +2\n3. 小鱼 +2\n4. 小江 +1\n5. 安安 +1"
                } : batch.Snapshot();
                var result = MergeEngine.Run(lists);
                if (result.conflicts.Length > 0)
                {
                    var dialog = new Review(result, lists.Length, demo);
                    review = dialog.Window;
                    if (review.ShowDialog() != true) return;
                    result = MergeEngine.Run(lists, dialog.Choices);
                }
                if (String.IsNullOrEmpty(result.text))
                {
                    ShowStatus("没有可复制的报名", "请检查原文或重新选择。");
                    return;
                }
                Forms.Clipboard.SetText(result.text.Replace("\n", "\r\n"));
                written = GetClipboardSequenceNumber();
                if (!demo) batch.Clear();
                ShowStatus((demo ? "示例已复制" : "接龙已合并") + " · 共 " + result.count + " 条",
                    "已去重 " + result.duplicates + " 条，按 Ctrl + V 粘贴。");
            }
            catch (ExternalException) { ShowStatus("剪贴板忙", "请稍后再试。"); }
            catch (Exception) { ShowStatus("合并失败", "请检查名单格式和 Windows 脚本运行环境。"); }
            finally
            {
                review = null;
                merging = false;
            }
        }

        private void ShowHelp()
        {
            MessageBox.Show("在电脑微信里逐份复制不同版本的接龙，" + Trigger + " 合并。\n\n" +
                "支持单独一行的 #接龙 标记，或至少两行带序号的名单。仅在运行期间暂存符合格式的微信文本，" +
                "从第一份起两分钟内有效。切换群聊时请先清空暂存。\n\n" +
                "有冲突时先选择要保留的版本。合并后按 Ctrl + V 粘贴，核对后自行发送。\n\n" +
                "右键托盘图标可以试用示例、清空暂存或退出。", "接龙急救站");
        }

        private void ShowStatus(string title, string text)
        {
            HideStatus();
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            panel.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.Bold });
            panel.Children.Add(new TextBlock { Text = text, FontSize = 13, Margin = new Thickness(0, 5, 0, 0),
                TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(222, 219, 255)) });
            var work = SystemParameters.WorkArea;
            toast = new Window {
                ShowActivated = false, ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize, Topmost = true, AllowsTransparency = true,
                Background = System.Windows.Media.Brushes.Transparent, Foreground = System.Windows.Media.Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"), Width = 344, Height = 96,
                Left = work.Right - 362, Top = work.Bottom - 113,
                Content = new Border { Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 45, 104)),
                    CornerRadius = new CornerRadius(14), Padding = new Thickness(18, 13, 18, 12), Child = panel }
            };
            toast.Show();
            dismiss.Start();
        }

        private void HideStatus()
        {
            dismiss.Stop();
            if (toast != null) toast.Close();
            toast = null;
        }

        public void Dispose()
        {
            expiry.Stop();
            HideStatus();
            batch.Clear();
            RemoveClipboardFormatListener(source.Handle);
            if (registered) UnregisterHotKey(source.Handle, ShortcutId);
            source.Dispose();
            tray.Visible = false;
            tray.Dispose();
        }

        [DllImport("user32.dll")] private static extern bool AddClipboardFormatListener(IntPtr window);
        [DllImport("user32.dll")] private static extern bool RemoveClipboardFormatListener(IntPtr window);
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] private static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    }
}
