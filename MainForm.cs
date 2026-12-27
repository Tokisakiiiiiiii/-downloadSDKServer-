using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("DownloadSDKServer 检测器")]
[assembly: AssemblyDescription("检测 DownloadSDKServer 进程，并允许手动结束它")]
[assembly: AssemblyProduct("DownloadSDKServer 检测器")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace DownloadSdkChecker
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private const string TargetProcessName = "DownloadSDKServer";
        private const int PollIntervalMs = 1000;

        private static readonly Color FormBg = Color.FromArgb(243, 246, 251);
        private static readonly Color Ink = Color.FromArgb(15, 23, 42);
        private static readonly Color Muted = Color.FromArgb(100, 116, 139);
        private static readonly Color Line = Color.FromArgb(203, 213, 225);

        private readonly RoundedPanel _card;
        private readonly Label _statusLabel;
        private readonly Label _detailLabel;
        private readonly Label _captionLabel;
        private readonly Label _timeLabel;
        private readonly Label _feedbackLabel;
        private readonly StatusDot _dot;
        private readonly RoundedButton _killButton;
        private readonly RoundedButton _refreshButton;
        private readonly Timer _timer;
        private readonly ToolTip _tip;

        private int _lastCount = -1;
        private DateTime _feedbackExpires = DateTime.MinValue;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Text = "DownloadSDKServer 检测器";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            ClientSize = new Size(600, 472);
            BackColor = FormBg;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var title = new Label
            {
                Text = "DownloadSDKServer 检测器",
                Location = new Point(32, 20),
                Size = new Size(536, 42),
                Font = new Font("Microsoft YaHei UI", 19F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = Ink,
                BackColor = FormBg,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            var subtitle = new Label
            {
                Text = "持续检测迅雷下载内核是否正在运行",
                Location = new Point(34, 63),
                Size = new Size(534, 26),
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = Muted,
                BackColor = FormBg,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            _card = new RoundedPanel
            {
                Location = new Point(32, 102),
                Size = new Size(536, 168),
                CornerRadius = 18,
                BorderWidth = 1
            };

            _captionLabel = new Label
            {
                Text = "当前状态",
                Location = new Point(24, 15),
                Size = new Size(140, 21),
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            _timeLabel = new Label
            {
                Text = "最后检测 --:--:--",
                Location = new Point(280, 15),
                Size = new Size(232, 21),
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                TextAlign = ContentAlignment.MiddleRight,
                UseMnemonic = false
            };

            _dot = new StatusDot
            {
                Location = new Point(24, 53),
                Size = new Size(24, 24)
            };

            _statusLabel = new Label
            {
                Text = "正在检测…",
                Location = new Point(58, 42),
                Size = new Size(450, 46),
                Font = new Font("Microsoft YaHei UI", 24F, FontStyle.Bold, GraphicsUnit.Point),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            _detailLabel = new Label
            {
                Text = "正在读取进程列表…",
                Location = new Point(24, 113),
                Size = new Size(488, 28),
                Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                AutoEllipsis = true
            };

            _card.Controls.Add(_captionLabel);
            _card.Controls.Add(_timeLabel);
            _card.Controls.Add(_dot);
            _card.Controls.Add(_statusLabel);
            _card.Controls.Add(_detailLabel);

            _feedbackLabel = new Label
            {
                Text = "",
                Location = new Point(34, 280),
                Size = new Size(534, 24),
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = Muted,
                BackColor = FormBg,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false,
                AutoEllipsis = true
            };

            _killButton = new RoundedButton
            {
                Text = "结束 DownloadSDKServer 进程",
                Location = new Point(32, 314),
                Size = new Size(350, 50),
                CornerRadius = 12,
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold, GraphicsUnit.Point),
                BackColor = Color.FromArgb(217, 45, 32),
                ForeColor = Color.White,
                HoverColor = Color.FromArgb(185, 28, 28),
                PressedColor = Color.FromArgb(153, 27, 27),
                DisabledBackColor = Color.FromArgb(226, 232, 240),
                DisabledForeColor = Color.FromArgb(148, 163, 184),
                BorderColor = Color.FromArgb(217, 45, 32),
                BorderWidth = 1,
                Enabled = false
            };
            _killButton.Click += KillButton_Click;

            _refreshButton = new RoundedButton
            {
                Text = "立即刷新",
                Location = new Point(398, 314),
                Size = new Size(170, 50),
                CornerRadius = 12,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(51, 65, 85),
                HoverColor = Color.FromArgb(241, 245, 249),
                PressedColor = Color.FromArgb(226, 232, 240),
                DisabledBackColor = Color.FromArgb(241, 245, 249),
                DisabledForeColor = Color.FromArgb(148, 163, 184),
                BorderColor = Line,
                BorderWidth = 1
            };
            _refreshButton.Click += delegate
            {
                RefreshStatus();
                ShowFeedback("已刷新状态。", Muted, 2);
            };

            var hints = new Label
            {
                Text = "• 每 1 秒自动检测一次，进程出现或退出时状态会自动更新。\r\n• 点击“结束”会结束所有 DownloadSDKServer 进程。\r\n  如果迅雷仍在运行，它可能会再次启动该进程。",
                Location = new Point(34, 378),
                Size = new Size(534, 70),
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = Muted,
                BackColor = FormBg,
                TextAlign = ContentAlignment.TopLeft,
                UseMnemonic = false
            };

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(_card);
            Controls.Add(_feedbackLabel);
            Controls.Add(_killButton);
            Controls.Add(_refreshButton);
            Controls.Add(hints);

            _tip = new ToolTip();
            _tip.SetToolTip(_killButton, "立即结束所有 DownloadSDKServer.exe 进程");
            _tip.SetToolTip(_refreshButton, "立即重新检测进程状态");

            _timer = new Timer();
            _timer.Interval = PollIntervalMs;
            _timer.Tick += delegate
            {
                RefreshStatus();
                ExpireFeedbackIfNeeded();
            };

            ApplyTheme(false);
            RefreshStatus();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _timer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _timer.Stop();
            _timer.Dispose();
            base.OnFormClosed(e);
        }

        private void ApplyTheme(bool running)
        {
            Color cardBg;
            Color border;
            Color accent;
            Color status;
            Color detail;
            Color subtle;

            if (running)
            {
                cardBg = Color.FromArgb(255, 246, 244);
                border = Color.FromArgb(248, 190, 183);
                accent = Color.FromArgb(217, 45, 32);
                status = Color.FromArgb(180, 35, 24);
                detail = Color.FromArgb(127, 29, 29);
                subtle = Color.FromArgb(166, 96, 86);
            }
            else
            {
                cardBg = Color.FromArgb(243, 250, 245);
                border = Color.FromArgb(187, 229, 202);
                accent = Color.FromArgb(22, 163, 74);
                status = Color.FromArgb(22, 101, 52);
                detail = Color.FromArgb(55, 105, 70);
                subtle = Color.FromArgb(91, 130, 104);
            }

            _card.BackColor = cardBg;
            _card.BorderColor = border;
            _card.Invalidate();

            _statusLabel.ForeColor = status;
            _detailLabel.ForeColor = detail;
            _captionLabel.ForeColor = subtle;
            _timeLabel.ForeColor = subtle;

            _captionLabel.BackColor = cardBg;
            _timeLabel.BackColor = cardBg;
            _statusLabel.BackColor = cardBg;
            _detailLabel.BackColor = cardBg;

            _dot.BackColor = cardBg;
            _dot.DotColor = accent;
        }

        private void RefreshStatus()
        {
            int count = 0;
            string pidText = "";

            try
            {
                Process[] processes = Process.GetProcessesByName(TargetProcessName);
                count = processes.Length;
                if (count > 0)
                {
                    var pids = new List<int>();
                    foreach (Process p in processes)
                    {
                        try { pids.Add(p.Id); } catch { }
                        p.Dispose();
                    }
                    pids.Sort();
                    pidText = string.Join("、", pids.ConvertAll(delegate(int id) { return id.ToString(); }).ToArray());
                }
            }
            catch (Exception ex)
            {
                _lastCount = -1;
                _statusLabel.Text = "检测失败";
                _detailLabel.Text = "无法读取进程列表：" + ex.Message;
                _dot.DotColor = Color.FromArgb(217, 119, 6);
                _killButton.Enabled = false;
                _lastCount = -1;
                _timeLabel.Text = "最后检测 " + DateTime.Now.ToString("HH:mm:ss");
                return;
            }

            bool running = count > 0;

            if (running != (_lastCount > 0) || _lastCount < 0)
            {
                ApplyTheme(running);
            }

            if (running)
            {
                _statusLabel.Text = "正在运行";
                _detailLabel.Text = count == 1
                    ? "发现 1 个进程正在运行 · PID " + pidText
                    : string.Format("发现 {0} 个进程正在运行 · PID {1}", count, pidText);
            }
            else
            {
                _statusLabel.Text = "未在运行";
                _detailLabel.Text = "没有发现 DownloadSDKServer 进程";
            }

            _lastCount = count;
            _killButton.Enabled = running;
            _timeLabel.Text = "最后检测 " + DateTime.Now.ToString("HH:mm:ss");
        }

        private void KillButton_Click(object sender, EventArgs e)
        {
            Process[] processes;
            try
            {
                processes = Process.GetProcessesByName(TargetProcessName);
            }
            catch (Exception ex)
            {
                ShowFailure("无法读取进程列表：" + ex.Message);
                RefreshStatus();
                return;
            }

            if (processes.Length == 0)
            {
                RefreshStatus();
                ShowFeedback("DownloadSDKServer 已不在运行。", Muted, 3);
                return;
            }

            int ended = 0;
            var failures = new List<string>();

            foreach (Process p in processes)
            {
                int pid = 0;
                try
                {
                    pid = p.Id;
                    p.Kill();
                    if (p.WaitForExit(4000))
                    {
                        ended++;
                    }
                    else
                    {
                        failures.Add("PID " + pid + " 未能在 4 秒内退出");
                    }
                }
                catch (InvalidOperationException)
                {
                    // The process exited by itself between detection and termination.
                    ended++;
                }
                catch (Win32Exception ex)
                {
                    failures.Add("PID " + pid + "：" + ex.Message);
                }
                catch (Exception ex)
                {
                    failures.Add("PID " + pid + "：" + ex.Message);
                }
                finally
                {
                    p.Dispose();
                }
            }

            RefreshStatus();

            if (_lastCount == 0)
            {
                string msg = ended > 0
                    ? string.Format("已结束 {0} 个 DownloadSDKServer 进程。", ended)
                    : "DownloadSDKServer 已不在运行。";
                ShowFeedback(msg, Color.FromArgb(21, 128, 61), 6);
            }
            else
            {
                string details = failures.Count > 0 ? string.Join("\r\n", failures.ToArray()) : "进程仍然存在。";
                ShowFailure("结束进程失败：\r\n\r\n" + details + "\r\n\r\n请确认已允许管理员权限；如果迅雷正在运行，它可能会重新启动该进程。");
                ShowFeedback("未能结束 DownloadSDKServer，请查看错误提示。", Color.FromArgb(185, 28, 28), 10);
            }
        }

        private void ShowFailure(string message)
        {
            MessageBox.Show(this, message, "DownloadSDKServer 检测器", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void ShowFeedback(string message, Color color, int seconds)
        {
            _feedbackLabel.Text = message;
            _feedbackLabel.ForeColor = color;
            _feedbackExpires = DateTime.UtcNow.AddSeconds(seconds);
        }

        private void ExpireFeedbackIfNeeded()
        {
            if (_feedbackExpires != DateTime.MinValue && DateTime.UtcNow > _feedbackExpires)
            {
                _feedbackLabel.Text = "";
                _feedbackExpires = DateTime.MinValue;
            }
        }
    }

    internal static class UiGeometry
    {
        public static GraphicsPath RoundRect(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int diameter = radius * 2;
            if (diameter > bounds.Width) diameter = bounds.Width;
            if (diameter > bounds.Height) diameter = bounds.Height;

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal sealed class RoundedPanel : Panel
    {
        public RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public int CornerRadius { get; set; }

        public Color BorderColor { get; set; }

        public int BorderWidth { get; set; }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // The rounded background is painted in OnPaint.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : BackColor);
            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = UiGeometry.RoundRect(bounds, CornerRadius))
            using (var brush = new SolidBrush(BackColor))
            {
                e.Graphics.FillPath(brush, path);
                if (BorderWidth > 0)
                {
                    using (var pen = new Pen(BorderColor, BorderWidth))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }
        }
    }

    internal sealed class RoundedButton : Button
    {
        private bool _hover;
        private bool _pressed;

        public RoundedButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
        }

        public int CornerRadius { get; set; }

        public Color HoverColor { get; set; }

        public Color PressedColor { get; set; }

        public Color DisabledBackColor { get; set; }

        public Color DisabledForeColor { get; set; }

        public Color BorderColor { get; set; }

        public int BorderWidth { get; set; }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Painted in OnPaint to keep the corners rounded and smooth.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Parent != null ? Parent.BackColor : BackColor);

            Color fill = !Enabled ? DisabledBackColor : (_pressed ? PressedColor : (_hover ? HoverColor : BackColor));
            Color text = Enabled ? ForeColor : DisabledForeColor;

            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = UiGeometry.RoundRect(bounds, CornerRadius))
            using (var brush = new SolidBrush(fill))
            {
                e.Graphics.FillPath(brush, path);

                if (BorderWidth > 0 && Enabled)
                {
                    using (var pen = new Pen(BorderColor, BorderWidth))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                }
            }

            if (Focused && ShowFocusCues)
            {
                var focusBounds = new Rectangle(4, 4, Width - 9, Height - 9);
                using (GraphicsPath focusPath = UiGeometry.RoundRect(focusBounds, Math.Max(2, CornerRadius - 3)))
                using (var pen = new Pen(Color.FromArgb(150, text), 1F))
                {
                    pen.DashStyle = DashStyle.Dot;
                    e.Graphics.DrawPath(pen, focusPath);
                }
            }

            TextRenderer.DrawText(
                e.Graphics,
                Text,
                Font,
                ClientRectangle,
                text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left) _pressed = true;
            Invalidate();
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            _hover = false;
            _pressed = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }
    }

    internal sealed class StatusDot : Control
    {
        private Color _dotColor = Color.FromArgb(22, 163, 74);

        public StatusDot()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, false);
        }

        public Color DotColor
        {
            get { return _dotColor; }
            set { _dotColor = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int size = Math.Min(Width, Height);
            Rectangle haloRect = new Rectangle((Width - size) / 2, (Height - size) / 2, size - 1, size - 1);

            using (var halo = new SolidBrush(Color.FromArgb(45, _dotColor)))
            {
                e.Graphics.FillEllipse(halo, haloRect);
            }

            int inset = Math.Max(4, size / 5);
            var coreRect = new Rectangle(haloRect.X + inset, haloRect.Y + inset,
                                         haloRect.Width - inset * 2, haloRect.Height - inset * 2);
            using (var core = new SolidBrush(_dotColor))
            {
                e.Graphics.FillEllipse(core, coreRect);
            }
        }
    }
}
