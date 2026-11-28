using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Windows.Forms;

namespace Brightness
{
    public partial class BrightnessForm : Form
    {
        private const int WmSettingChange = 0x001A;
        private const uint DwmwaUseImmersiveDarkMode = 20;
        private const uint DwmwaUseImmersiveDarkModeBefore20H1 = 19;

        [DllImport("dwmapi.dll", EntryPoint = "DwmSetWindowAttribute")]
        private static extern int DwmSetWindowAttribute(
            IntPtr window, uint attribute, ref int value, uint valueSize);

        private BrightnessController brightnessController;
        private ContextMenuStrip trayContextMenu;
        private NotifyIcon trayIcon;
        private Timer brightnessUpdateTimer;
        private ScreenInfoCard selectedScreenCard;
        private readonly Dictionary<string, double> originalBrightnessByScreen =
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        private bool brightnessUpdatePending;
        private bool exitRequested;
        private bool darkMode;
        private bool isUpdatingSlider;

        private static readonly Color[] ScreenAccentColors =
        {
            Color.FromArgb(0, 156, 217),
            Color.FromArgb(0, 166, 120),
            Color.FromArgb(228, 145, 0),
            Color.FromArgb(184, 91, 190),
            Color.FromArgb(218, 77, 77)
        };

        public BrightnessForm()
        {
            InitializeComponent();
            int fixedWidth = Width;
            MinimumSize = new Size(fixedWidth, MinimumSize.Height);
            MaximumSize = new Size(fixedWidth, Math.Max(Height, SystemInformation.VirtualScreen.Height));
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            brightnessUpdateTimer = new Timer(components);
            brightnessUpdateTimer.Interval = 100;
            brightnessUpdateTimer.Tick += brightnessUpdateTimer_Tick;
            ApplyWindowsTheme();
            InitializeTrayIcon();
            RefreshScreenList(Screen.PrimaryScreen == null ? null : Screen.PrimaryScreen.DeviceName);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBarTheme();
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg == WmSettingChange)
                ApplyWindowsTheme();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exitRequested && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }

            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
                Hide();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            brightnessUpdateTimer.Stop();
            if (brightnessController != null)
            {
                brightnessController.Dispose();
                brightnessController = null;
            }

            trayIcon.Visible = false;
            trayIcon.Dispose();
            trayContextMenu.Dispose();
            base.OnFormClosed(e);
        }

        private void screenCard_Selected(object sender, EventArgs e)
        {
            brightnessUpdateTimer.Stop();
            brightnessUpdatePending = false;
            if (brightnessController != null)
            {
                brightnessController.Dispose();
                brightnessController = null;
            }

            ScreenInfoCard card = (ScreenInfoCard)sender;
            selectedScreenCard = card;
            foreach (Control control in screenListPanel.Controls)
                ((ScreenInfoCard)control).IsSelected = control == card;

            try
            {
                brightnessController = new BrightnessController(card.Screen);
                double brightness = brightnessController.GetBrightnessPercent();
                double originalBrightness;
                originalBrightnessByScreen.TryGetValue(card.Screen.DeviceName, out originalBrightness);
                isUpdatingSlider = true;
                colorSlider.Value = (int)Math.Round(brightness * 10);
                isUpdatingSlider = false;
                card.SetBrightness(
                    brightness,
                    originalBrightnessByScreen.ContainsKey(card.Screen.DeviceName)
                        ? (double?)originalBrightness
                        : null);
                UpdatePercentLabel();
                colorSlider.Enabled = true;
                statusLabel.Text = string.Empty;
            }
            catch (InvalidOperationException exception)
            {
                if (brightnessController != null)
                {
                    brightnessController.Dispose();
                    brightnessController = null;
                }
                SetUnavailable(exception.Message);
            }
        }

        private void InitializeTrayIcon()
        {
            trayContextMenu = new ContextMenuStrip(components);
            trayContextMenu.Opening += trayContextMenu_Opening;

            trayIcon = new NotifyIcon(components);
            trayIcon.Text = "Brightness";
            trayIcon.Icon = Icon;
            trayIcon.ContextMenuStrip = trayContextMenu;
            trayIcon.Visible = true;
            trayIcon.MouseClick += trayIcon_MouseClick;
        }

        private void ApplyWindowsTheme()
        {
            darkMode = IsWindowsDarkModeEnabled() && !SystemInformation.HighContrast;
            Color backColor = darkMode ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
            Color foreColor = darkMode ? Color.FromArgb(243, 243, 243) : SystemColors.ControlText;

            if (SystemInformation.HighContrast)
            {
                backColor = SystemColors.Control;
                foreColor = SystemColors.ControlText;
            }

            BackColor = backColor;
            ForeColor = foreColor;
            screenListPanel.BackColor = backColor;
            percentLabel.ForeColor = foreColor;
            statusLabel.ForeColor = foreColor;
            foreach (Control control in screenListPanel.Controls)
                ((ScreenInfoCard)control).SetTheme(darkMode);

            ApplyTitleBarTheme();
            Invalidate(true);
        }

        private static bool IsWindowsDarkModeEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object value = key == null ? null : key.GetValue("AppsUseLightTheme");
                return value is int && (int)value == 0;
            }
        }

        private void ApplyTitleBarTheme()
        {
            if (!IsHandleCreated || SystemInformation.HighContrast)
                return;

            int useDarkMode = IsWindowsDarkModeEnabled() ? 1 : 0;
            int result = DwmSetWindowAttribute(
                Handle, DwmwaUseImmersiveDarkMode, ref useDarkMode, sizeof(int));
            if (result != 0)
            {
                DwmSetWindowAttribute(
                    Handle, DwmwaUseImmersiveDarkModeBefore20H1, ref useDarkMode, sizeof(int));
            }
        }

        private void trayIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                ShowWindow();
        }

        private void trayContextMenu_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            trayContextMenu.Items.Clear();
            Screen[] screens = Screen.AllScreens;
            if (screens.Length == 0)
            {
                trayContextMenu.Items.Add("No screens found").Enabled = false;
            }
            else
            {
                foreach (Screen screen in screens)
                {
                    Screen selectedScreen = screen;
                    ToolStripMenuItem screenItem = new ToolStripMenuItem(selectedScreen.DeviceName);
                    screenItem.Click += delegate
                    {
                        RefreshScreenList(selectedScreen.DeviceName);
                        ShowWindow();
                    };
                    trayContextMenu.Items.Add(screenItem);
                }
            }

            trayContextMenu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate
            {
                exitRequested = true;
                Close();
            };
            trayContextMenu.Items.Add(exitItem);
        }

        private void RefreshScreenList(string selectedDeviceName)
        {
            Screen[] screens = Screen.AllScreens;
            selectedScreenCard = null;
            while (screenListPanel.Controls.Count > 0)
            {
                Control oldCard = screenListPanel.Controls[0];
                screenListPanel.Controls.RemoveAt(0);
                oldCard.Dispose();
            }

            ScreenInfoCard cardToSelect = null;
            for (int i = 0; i < screens.Length; i++)
            {
                Screen screen = screens[i];
                string screenName = string.Format("Display {0}", i + 1);
                if (screen.Primary)
                    screenName += " (Primary)";
                var card = new ScreenInfoCard(
                    screen,
                    screenName,
                    ScreenAccentColors[i % ScreenAccentColors.Length]);
                card.SetTheme(darkMode);
                card.Selected += screenCard_Selected;
                card.Width = GetScreenCardWidth();
                card.Margin = new Padding(0, 0, 0, 8);

                try
                {
                    using (var controller = new BrightnessController(screen))
                    {
                        double currentBrightness = controller.GetBrightnessPercent();
                        double originalBrightness;
                        if (!originalBrightnessByScreen.TryGetValue(
                            screen.DeviceName, out originalBrightness))
                        {
                            originalBrightness = currentBrightness;
                            originalBrightnessByScreen.Add(screen.DeviceName, originalBrightness);
                        }

                        card.SetBrightness(currentBrightness, originalBrightness);
                    }
                }
                catch (InvalidOperationException)
                {
                    card.SetBrightness(null, null);
                }

                screenListPanel.Controls.Add(card);
                if (screen.DeviceName == selectedDeviceName)
                    cardToSelect = card;
            }

            if (cardToSelect == null && screenListPanel.Controls.Count > 0)
                cardToSelect = (ScreenInfoCard)screenListPanel.Controls[0];

            if (cardToSelect != null)
                screenCard_Selected(cardToSelect, EventArgs.Empty);
            else
                SetUnavailable("No screens were found.");
        }

        private void screenListPanel_Resize(object sender, EventArgs e)
        {
            int cardWidth = GetScreenCardWidth();
            foreach (Control control in screenListPanel.Controls)
                control.Width = cardWidth;
        }

        private int GetScreenCardWidth()
        {
            return Math.Max(220, screenListPanel.ClientSize.Width -
                screenListPanel.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
        }

        private void ShowWindow()
        {
            if (!Visible)
                Show();
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void colorSlider_ValueChanged(object sender, EventArgs e)
        {
            if (isUpdatingSlider)
                return;

            UpdatePercentLabel();
            ScheduleBrightnessUpdate();
        }

        private void SetSelectedScreenBrightness()
        {
            if (brightnessController == null)
                return;

            try
            {
                brightnessController.SetBrightnessPercent(colorSlider.Value / 10.0);
                if (selectedScreenCard != null)
                {
                    double originalBrightness;
                    if (originalBrightnessByScreen.TryGetValue(
                        selectedScreenCard.Screen.DeviceName, out originalBrightness))
                    {
                        selectedScreenCard.SetBrightness(
                            colorSlider.Value / 10.0, originalBrightness);
                    }
                }
                statusLabel.Text = string.Empty;
            }
            catch (InvalidOperationException exception)
            {
                statusLabel.Text = exception.Message;
            }
        }

        private void ScheduleBrightnessUpdate()
        {
            if (brightnessController == null)
                return;

            brightnessUpdatePending = true;
            if (!brightnessUpdateTimer.Enabled)
                brightnessUpdateTimer.Start();
        }

        private void brightnessUpdateTimer_Tick(object sender, EventArgs e)
        {
            brightnessUpdateTimer.Stop();
            if (!brightnessUpdatePending)
                return;

            brightnessUpdatePending = false;
            SetSelectedScreenBrightness();
        }

        private void SetUnavailable(string message)
        {
            brightnessUpdateTimer.Stop();
            brightnessUpdatePending = false;
            colorSlider.Enabled = false;
            percentLabel.Text = "--%";
            statusLabel.Text = message;
        }

        private void UpdatePercentLabel()
        {
            percentLabel.Text = (colorSlider.Value / 10.0).ToString("0.0") + "%";
        }

    }
}