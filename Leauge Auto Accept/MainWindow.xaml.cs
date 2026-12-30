using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Leauge_Auto_Accept
{
    public partial class MainWindow : Window
    {
        private readonly Dictionary<string, UserControl> views = new Dictionary<string, UserControl>();
        private readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
        private bool leagueConnected = false;
        private string lastUpdateMessage;
        private bool lastUpdateAvailable;
        private System.Windows.Forms.NotifyIcon trayIcon;
        private bool forceExit;

        public MainWindow()
        {
            InitializeComponent();

            navArena.Content = Strings.Get("nav_arena");
            navSettings.Content = Strings.Get("nav_settings");
            navHowTo.Content = Strings.Get("nav_howto");
            navInfo.Content = Strings.Get("nav_info");

            navButtons["Home"] = navHome;
            navButtons["Arena"] = navArena;
            navButtons["Chat"] = navChat;
            navButtons["Settings"] = navSettings;
            navButtons["HowTo"] = navHowTo;
            navButtons["Info"] = navInfo;

            LCU.LeagueConnected += OnLeagueConnected;
            LCU.LeagueDisconnected += OnLeagueDisconnected;
            LCU.DataPreloaded += OnDataPreloaded;
            Updater.UpdateCheckCompleted += OnUpdateChecked;

            CreateTrayIcon();

            SetStatus(false, Strings.Get("not_connected"));
            summonsCardRefresh();
            Navigate("Home");
        }

        // ------------------------------------------------------------------
        // System tray
        // ------------------------------------------------------------------
        private void CreateTrayIcon()
        {
            try
            {
                var menu = new System.Windows.Forms.ContextMenuStrip();

                var openItem = new System.Windows.Forms.ToolStripMenuItem(Strings.Get("tray_open"));
                openItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(ShowFromTray));
                menu.Items.Add(openItem);

                var exitItem = new System.Windows.Forms.ToolStripMenuItem(Strings.Get("tray_exit"));
                exitItem.Click += (s, e) => Dispatcher.BeginInvoke(new Action(ExitApp));
                menu.Items.Add(exitItem);

                trayIcon = new System.Windows.Forms.NotifyIcon
                {
                    Text = "League Auto Accept",
                    Icon = LoadTrayIcon(),
                    ContextMenuStrip = menu,
                    Visible = true
                };
                trayIcon.DoubleClick += (s, e) => Dispatcher.BeginInvoke(new Action(ShowFromTray));
            }
            catch
            {
                // A tray icon is a convenience; never let it stop the app from starting.
            }
        }

        private static System.Drawing.Icon LoadTrayIcon()
        {
            try
            {
                string exe = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exe))
                {
                    var icon = System.Drawing.Icon.ExtractAssociatedIcon(exe);
                    if (icon != null)
                    {
                        return icon;
                    }
                }
            }
            catch { }

            return System.Drawing.SystemIcons.Application;
        }

        /// <summary>Restores, shows and focuses the window (used by auto-open and the tray menu).</summary>
        public void ShowFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            Activate();
            Topmost = true;
            Topmost = false;
            Focus();
        }

        /// <summary>Closes the app for good (bypassing the confirm prompt) and frees its memory.</summary>
        public void ExitApp()
        {
            forceExit = true;
            Close();
        }

        // ------------------------------------------------------------------
        // Navigation
        // ------------------------------------------------------------------
        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is string key && navButtons.ContainsKey(key))
            {
                Navigate(key);
            }
        }

        private void Navigate(string key)
        {
            if (!views.TryGetValue(key, out var view))
            {
                view = CreateView(key);
                views[key] = view;
            }

            if (screenHost.Content != view)
            {
                screenHost.Content = view;
                Motion.SlideIn(view, 0, 14);
            }
            if (view is InfoView info && lastUpdateMessage != null)
            {
                info.SetUpdateMessage(lastUpdateMessage, lastUpdateAvailable);
            }
            if (view is IRefreshableView refreshable)
            {
                refreshable.RefreshUi();
            }

            foreach (var pair in navButtons)
            {
                bool opened = pair.Key == key && !"active".Equals(pair.Value.Tag);
                pair.Value.Tag = pair.Key == key ? "active" : (object)pair.Key;
                if (opened && pair.Value.Template?.FindName("accent", pair.Value) is UIElement accent)
                {
                    Motion.Zoom(accent, 0, 1, 250, vertical: false);
                }
            }
        }

        /// <summary>Highlights the given controls one after another (see <see cref="Tour"/>).</summary>
        public void StartTour(string[] steps)
        {
            tourHost.Child = new Tour(steps, OpenTourStep, () => tourHost.Child = null);
        }

        private FrameworkElement OpenTourStep(string step)
        {
            string page = step switch
            {
                "arena" => "Arena",
                "chat" => "Chat",
                "howto" => "HowTo",
                "save" or "timing" or "background" => "Settings",
                _ => "Home"
            };
            if (!views.TryGetValue(page, out var view) || screenHost.Content != view)
            {
                Navigate(page);
                view = views[page];
            }
            // Without a control of its own the step is about the page: point at its tab.
            return (view as ViewBase)?.TourTarget(step) ?? navButtons[page];
        }

        private UserControl CreateView(string key)
        {
            switch (key)
            {
                case "Home": return new HomeView();
                case "Arena": return new ArenaView();
                case "Chat": return new ChatView();
                case "Settings": return new SettingsView();
                case "HowTo": return new HowToView(StartTour);
                case "Info": return new InfoView();
                default: return new HomeView();
            }
        }

        // ------------------------------------------------------------------
        // Window chrome
        // ------------------------------------------------------------------
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
            }
            else if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        protected override async void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!forceExit && !ExitConfirmWindow.Confirm())
            {
                e.Cancel = true;
                return;
            }

            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
                trayIcon = null;
            }

            if (!forceExit)
            {
                // Quit only after the exit sound, but never keep the hidden app waiting for a slow download.
                e.Cancel = true;
                Hide();
                await Task.WhenAny(Sounds.Exit(), Task.Delay(4000));
                ExitApp();
                return;
            }

            base.OnClosing(e);
        }

        // ------------------------------------------------------------------
        // LCU / updater events (raised on background threads)
        // ------------------------------------------------------------------
        private void OnLeagueConnected() => Dispatcher.BeginInvoke(new Action(HandleConnected));
        private void OnLeagueDisconnected() => Dispatcher.BeginInvoke(new Action(HandleDisconnected));
        private void OnDataPreloaded(bool ok) => Dispatcher.BeginInvoke(new Action(() => HandleDataPreloaded(ok)));
        private void OnUpdateChecked(string message, bool available) =>
            Dispatcher.BeginInvoke(new Action(() => HandleUpdate(message, available)));

        private void HandleConnected()
        {
            leagueConnected = true;
            SetStatus(true, Strings.Get("connected_to_league"));

            if (Settings.autoOpenWithLeague)
            {
                ShowFromTray();
            }

            Task.Run(() =>
            {
                Data.loadSummonerId();
                Dispatcher.BeginInvoke(new Action(summonsCardRefresh));
            });

            RefreshViews();
        }

        private void HandleDisconnected()
        {
            leagueConnected = false;
            SetStatus(false, Strings.Get("league_client_not_found"));
            summonsCardRefresh();
            RefreshViews();

            // Keep the process alive (and in the tray) so it can re-open with the client.
            if (Settings.autoCloseWithLeague)
            {
                Hide();
            }
        }

        private void HandleDataPreloaded(bool ok)
        {
            if (!ok)
            {
                SetStatus(true, Strings.Get("some_league_data_failed") + " " + Strings.Get("app_keep_running_retry"));
            }
            RefreshViews();
        }

        private void HandleUpdate(string message, bool available)
        {
            lastUpdateMessage = message;
            lastUpdateAvailable = available;
            if (views.TryGetValue("Info", out var view) && view is InfoView info)
            {
                info.SetUpdateMessage(message, available);
            }
        }

        private void RefreshViews()
        {
            foreach (var view in views.Values)
            {
                if (view is IRefreshableView refreshable)
                {
                    refreshable.RefreshUi();
                }
            }
        }

        /// <summary>Rebuilds the summoner card and every cached screen (e.g. after data preload).</summary>
        public void RefreshAllViews()
        {
            summonsCardRefresh();
            RefreshViews();
        }

        private void summonsCardRefresh()
        {
            string name = Data.currentSummonerName;
            bool known = leagueConnected && !string.IsNullOrWhiteSpace(name);
            summonerNameText.Text = known ? name : string.Empty;
            summonerNameText.Visibility = known ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetStatus(bool connected, string text)
        {
            statusText.Text = text;
            var fill = (Brush)FindResource(connected ? "Success" : "Danger");
            if (statusDot.Fill != fill)
            {
                statusDot.Fill = fill;
                Motion.Zoom(statusDot, 2.2, 1, 500);
            }
        }
    }
}
