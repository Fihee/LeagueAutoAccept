using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// A layer over the main window that dims everything except the control being explained.
    /// Runs once on the first start, where it also reports the image download, and from "How to".
    /// </summary>
    internal sealed class Tour : Grid
    {
        /// <summary>The steps of the full tour; texts are "tour_&lt;step&gt;_title" and "_text".</summary>
        public static readonly string[] AllSteps = { "accept", "roles", "arena", "chat", "save", "howto" };

        // Its own file: saving settings is optional and off by default.
        private static readonly string SeenPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Leauge Auto Accept Intro Seen.txt");

        public static bool Seen => File.Exists(SeenPath);

        private readonly string[] steps;
        private readonly Func<string, FrameworkElement> open;
        private readonly Action closed;
        private readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };

        private readonly System.Windows.Shapes.Path dim = new System.Windows.Shapes.Path { Fill = new SolidColorBrush(Color.FromArgb(0xB8, 0, 0, 0)) };
        private readonly Border ring = new Border
        {
            BorderBrush = Ui.Brush("Gold1"),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(4),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false
        };
        private readonly Border callout;
        private readonly TextBlock title = new TextBlock { Style = Ui.StyleOf("HeaderText"), FontSize = 22, TextWrapping = TextWrapping.Wrap };
        private readonly TextBlock text = new TextBlock
        {
            Style = Ui.StyleOf("BodyText"),
            FontSize = 14,
            LineHeight = 20,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0)
        };
        private readonly StackPanel download = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
        private readonly TextBlock downloadText = Ui.Muted("");
        private readonly ProgressBar downloadBar = new ProgressBar
        {
            Height = 4,
            BorderThickness = new Thickness(0),
            Background = Ui.Brush("BgPanel"),
            Foreground = Ui.Brush("Gold1")
        };
        private readonly TextBlock position = Ui.Muted("");
        private readonly Button skip;
        private readonly Button back;
        private readonly Button next;

        private int index;
        private string step;
        private Rect placed;

        /// <param name="open">Opens the page of a step and returns the control to highlight.</param>
        /// <param name="closed">Removes this layer again.</param>
        public Tour(string[] steps, Func<string, FrameworkElement> open, Action closed)
        {
            this.steps = steps;
            this.open = open;
            this.closed = closed;

            skip = new Button { Content = Strings.Get("tour_skip"), Style = Ui.StyleOf("GoldButton") };
            skip.Click += (s, e) => Finish();
            back = new Button { Content = Strings.Get("tour_back"), Style = Ui.StyleOf("GoldButton"), Margin = new Thickness(0, 0, 8, 0) };
            back.Click += (s, e) => Show(index - 1);
            next = new Button { Style = Ui.StyleOf("PrimaryButton"), MinWidth = 84 };
            next.Click += (s, e) =>
            {
                if (index == this.steps.Length - 1)
                {
                    Finish();
                }
                else
                {
                    Show(index + 1);
                }
            };

            var forward = new StackPanel { Orientation = Orientation.Horizontal };
            forward.Children.Add(back);
            forward.Children.Add(next);
            DockPanel.SetDock(forward, Dock.Right);
            DockPanel.SetDock(skip, Dock.Left);
            position.Margin = new Thickness(0);
            position.HorizontalAlignment = HorizontalAlignment.Center;
            position.VerticalAlignment = VerticalAlignment.Center;
            var buttons = new DockPanel { Margin = new Thickness(0, 16, 0, 0) };
            buttons.Children.Add(forward);
            buttons.Children.Add(skip);
            buttons.Children.Add(position);

            AutomationProperties.SetName(downloadBar, Strings.Get("download_label"));
            downloadText.Margin = new Thickness(0, 0, 0, 6);
            download.Children.Add(downloadText);
            download.Children.Add(downloadBar);
            if (ImageDownload.Finished && !ImageDownload.Failed)
            {
                download.Visibility = Visibility.Collapsed;
            }

            var body = new StackPanel();
            body.Children.Add(title);
            body.Children.Add(text);
            body.Children.Add(download);
            body.Children.Add(buttons);
            callout = new Border
            {
                Width = 420,
                Padding = new Thickness(20, 16, 20, 18),
                Background = Ui.Brush("BgSurface"),
                BorderBrush = Ui.Brush("GoldBorder"),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Child = body
            };

            // Transparent, not empty: the highlighted control is explained here, not clicked.
            Background = Brushes.Transparent;
            Children.Add(dim);
            Children.Add(ring);
            Children.Add(callout);

            KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
            KeyboardNavigation.SetDirectionalNavigation(this, KeyboardNavigationMode.Cycle);
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    e.Handled = true;
                    Finish();
                }
            };

            // Follows the control while pages slide in, reload their data or the window is resized.
            timer.Tick += (s, e) => { ShowDownload(); Place(); };
            Loaded += (s, e) => { Show(0); timer.Start(); };
            Unloaded += (s, e) => timer.Stop();
        }

        private void Finish()
        {
            timer.Stop();
            closed();
            try
            {
                File.WriteAllText(SeenPath, "");
            }
            catch (Exception)
            {
                // Not worth an error: the tour simply shows again next time.
            }
        }

        private void Show(int newIndex)
        {
            index = newIndex;
            step = steps[index];
            bool last = index == steps.Length - 1;

            title.Text = Strings.Get("tour_" + step + "_title");
            text.Text = Strings.Get("tour_" + step + "_text");
            position.Text = steps.Length == 1 ? "" : string.Format(Strings.Get("tour_position"), index + 1, steps.Length);
            next.Content = Strings.Get(last ? "tour_finish" : "tour_next");
            back.Visibility = index == 0 ? Visibility.Collapsed : Visibility.Visible;
            // Hidden, not collapsed: the counter keeps its place.
            skip.Visibility = last ? Visibility.Hidden : Visibility.Visible;

            open(step).BringIntoView();
            placed = Rect.Empty;
            ShowDownload();
            Place();
            Motion.SlideIn(callout, 0, 12);
            next.Focus();
        }

        /// <summary>Puts the opening and the callout where the control is now.</summary>
        private void Place()
        {
            // Asked for again each time: pages rebuild their controls when data arrives.
            var target = open(step);
            UpdateLayout();
            if (!target.IsVisible || !IsAncestorOf(target) && PresentationSource.FromVisual(target) == null)
            {
                return;
            }

            var window = new Rect(0, 0, ActualWidth, ActualHeight);
            var spot = new Rect(target.TranslatePoint(new Point(), this), target.RenderSize);
            spot.Inflate(8, 8);
            spot.Intersect(new Rect(4, 4, Math.Max(0, ActualWidth - 8), Math.Max(0, ActualHeight - 8)));
            callout.Measure(new Size(callout.Width, double.PositiveInfinity));
            double height = callout.DesiredSize.Height;
            // The callout's margin counts towards its desired size.
            height -= callout.Margin.Top;
            var now = new Rect(spot.X, spot.Y + height, spot.IsEmpty ? 0 : spot.Width + ActualWidth, spot.IsEmpty ? 0 : spot.Height + ActualHeight);
            if (spot.IsEmpty || now == placed)
            {
                return;
            }
            placed = now;

            dim.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(window), new RectangleGeometry(spot, 4, 4));
            ring.Margin = new Thickness(spot.X, spot.Y, 0, 0);
            ring.Width = spot.Width;
            ring.Height = spot.Height;

            const double gap = 14;
            double top = spot.Bottom + gap;
            if (top + height > ActualHeight - gap)
            {
                top = Math.Max(gap, spot.Top - gap - height);
            }
            double left = spot.Left + (spot.Width - callout.Width) / 2;
            left = Math.Max(gap, Math.Min(left, ActualWidth - callout.Width - gap));
            callout.Margin = new Thickness(left, top, 0, 0);
        }

        private void ShowDownload()
        {
            int total = ImageDownload.Total;
            downloadBar.Maximum = Math.Max(1, total);
            downloadBar.Value = ImageDownload.Finished && !ImageDownload.Failed ? downloadBar.Maximum : ImageDownload.Done;
            downloadText.Text =
                ImageDownload.Failed ? Strings.Get("download_failed")
                : ImageDownload.Finished ? Strings.Get("download_done")
                : total == 0 ? Strings.Get("download_preparing")
                : string.Format(Strings.Get("download_progress"), ImageDownload.Done, total);
        }
    }
}
