using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Leauge_Auto_Accept
{
    /// <summary>Shown once, on the first start: a short tour that also reports the image download.</summary>
    internal sealed class IntroWindow : Window
    {
        // Segoe MDL2 glyph and the text keys "intro_<name>_title" / "intro_<name>_text".
        private static readonly (string Glyph, string Name)[] Pages =
        {
            ("\uE73E", "accept"),
            ("\uE716", "roles"),
            ("\uE8BD", "arena_chat"),
            ("\uE713", "settings")
        };

        private readonly ContentControl pageHost = new ContentControl { Focusable = false };
        private readonly TextBlock position = Ui.Muted("");
        private readonly TextBlock downloadText = Ui.Muted("");
        private readonly ProgressBar downloadBar;
        private readonly Button skip;
        private readonly Button back;
        private readonly Button next;
        private int page;

        private IntroWindow()
        {
            Title = "League Auto Accept";
            Width = 600;
            Height = 480;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Ui.Brush("BgDeep");
            FontFamily = Ui.Font("FontBody");

            skip = new Button { Content = Strings.Get("intro_skip"), Style = Ui.StyleOf("GoldButton"), MinWidth = 100, IsCancel = true };
            back = new Button { Content = Strings.Get("intro_back"), Style = Ui.StyleOf("GoldButton"), MinWidth = 90, Margin = new Thickness(0, 0, 8, 0) };
            back.Click += (s, e) => ShowPage(page - 1);
            next = new Button { Style = Ui.StyleOf("PrimaryButton"), MinWidth = 120, IsDefault = true };
            next.Click += (s, e) =>
            {
                if (page == Pages.Length - 1)
                {
                    Close();
                }
                else
                {
                    ShowPage(page + 1);
                }
            };

            var forward = new StackPanel { Orientation = Orientation.Horizontal };
            forward.Children.Add(back);
            forward.Children.Add(next);
            DockPanel.SetDock(forward, Dock.Right);
            position.Margin = new Thickness(0);
            position.HorizontalAlignment = HorizontalAlignment.Center;
            position.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(skip, Dock.Left);
            var buttons = new DockPanel { Margin = new Thickness(20, 14, 20, 20) };
            buttons.Children.Add(forward);
            buttons.Children.Add(skip);
            buttons.Children.Add(position);

            downloadBar = new ProgressBar
            {
                Height = 4,
                BorderThickness = new Thickness(0),
                Background = Ui.Brush("BgPanel"),
                Foreground = Ui.Brush("Gold1"),
                Margin = new Thickness(0, 8, 0, 0)
            };
            System.Windows.Automation.AutomationProperties.SetName(downloadBar, Strings.Get("intro_download_label"));
            var download = new StackPanel { Margin = new Thickness(20, 14, 20, 0) };
            download.Children.Add(downloadText);
            download.Children.Add(downloadBar);

            var footer = new StackPanel();
            footer.Children.Add(download);
            footer.Children.Add(buttons);
            var footerLine = new Border
            {
                Background = Ui.Brush("BgSurface"),
                BorderBrush = Ui.Brush("Line"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Child = footer
            };
            DockPanel.SetDock(footerLine, Dock.Bottom);

            var root = new DockPanel();
            root.Children.Add(footerLine);
            root.Children.Add(pageHost);
            Content = new Border
            {
                BorderBrush = Ui.Brush("GoldBorder"),
                BorderThickness = new Thickness(1),
                Background = Ui.Brush("BgDeep"),
                Child = root
            };
            MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    DragMove();
                }
            };

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            timer.Tick += (s, e) => ShowDownload();
            Loaded += (s, e) => timer.Start();
            Closed += (s, e) => timer.Stop();

            ShowPage(0);
            ShowDownload();
        }

        // Its own file: saving settings is optional and off by default.
        private static readonly string SeenPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Leauge Auto Accept Intro Seen.txt");

        public static bool Seen => File.Exists(SeenPath);

        /// <summary>Shows the tour and remembers that it was seen, however it is closed.</summary>
        public static void ShowOnce()
        {
            new IntroWindow { Owner = Application.Current.MainWindow }.ShowDialog();
            try
            {
                File.WriteAllText(SeenPath, "");
            }
            catch (Exception)
            {
                // Not worth an error: the tour simply shows again next time.
            }
        }

        private void ShowPage(int index)
        {
            bool forward = index >= page;
            page = index;
            var (glyph, name) = Pages[index];

            var ring = new Grid { Width = 92, Height = 92, Margin = new Thickness(0, 0, 0, 24) };
            ring.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = Ui.Brush("Success"), StrokeThickness = 3, Fill = Ui.Brush("BgPanel") });
            ring.Children.Add(new TextBlock
            {
                Text = glyph,
                FontFamily = Ui.Font("FontIcons"),
                FontSize = 34,
                Foreground = Ui.Brush("Success"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(48, 0, 48, 0) };
            content.Children.Add(ring);
            content.Children.Add(new TextBlock
            {
                Text = Strings.Get("intro_" + name + "_title"),
                Style = Ui.StyleOf("HeaderText"),
                FontSize = 28,
                Foreground = Ui.Brush("Gold3"),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            });
            content.Children.Add(new TextBlock
            {
                Text = Strings.Get("intro_" + name + "_text"),
                Style = Ui.StyleOf("BodyText"),
                FontSize = 14,
                LineHeight = 21,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 0)
            });
            pageHost.Content = content;
            Motion.SlideIn(content, forward ? 24 : -24, 0);

            bool last = index == Pages.Length - 1;
            position.Text = string.Format(Strings.Get("intro_position"), index + 1, Pages.Length);
            next.Content = Strings.Get(last ? "intro_start" : "intro_next");
            // Hidden, not collapsed: the other buttons stay where they are.
            back.Visibility = index == 0 ? Visibility.Hidden : Visibility.Visible;
            skip.Visibility = last ? Visibility.Hidden : Visibility.Visible;
        }

        private void ShowDownload()
        {
            int total = ImageDownload.Total;
            downloadBar.Maximum = Math.Max(1, total);
            downloadBar.Value = ImageDownload.Finished && !ImageDownload.Failed ? downloadBar.Maximum : ImageDownload.Done;
            downloadText.Text =
                ImageDownload.Failed ? Strings.Get("intro_download_failed")
                : ImageDownload.Finished ? Strings.Get("intro_download_done")
                : total == 0 ? Strings.Get("intro_download_preparing")
                : string.Format(Strings.Get("intro_download_progress"), ImageDownload.Done, total);
        }
    }
}
