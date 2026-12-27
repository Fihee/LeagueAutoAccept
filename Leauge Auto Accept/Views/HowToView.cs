using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Leauge_Auto_Accept
{
    /// <summary>Short instructions per feature, each with a button that points at the right control.</summary>
    internal class HowToView : ViewBase, IRefreshableView
    {
        // Texts are "howto_<topic>_title" and "howto_<topic>_steps" (one step per line).
        private static readonly (string Topic, string TourStep)[] Topics =
        {
            ("accept", "accept"),
            ("role", "roles"),
            ("skin", "roles"),
            ("runes", "roles"),
            ("arena", "arena"),
            ("chat", "chat"),
            ("save", "save"),
            ("timing", "timing"),
            ("background", "background")
        };

        private readonly Action<string[]> startTour;

        public HowToView(Action<string[]> startTour)
        {
            this.startTour = startTour;
            RefreshUi();
        }

        public void RefreshUi()
        {
            Root.Children.Clear();
            Root.Children.Add(Ui.PageHeader(Strings.Get("nav_howto"), Strings.Get("howto_subtitle")));

            var tour = new Button
            {
                Content = Strings.Get("howto_start_tour"),
                Style = Ui.StyleOf("PrimaryButton"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 20)
            };
            tour.Click += (s, e) => startTour(Tour.AllSteps);
            Root.Children.Add(tour);

            foreach (var (topic, tourStep) in Topics)
            {
                Root.Children.Add(TopicCard(topic, tourStep));
            }
        }

        private UIElement TopicCard(string topic, string tourStep)
        {
            string title = Strings.Get("howto_" + topic + "_title");
            var steps = new StackPanel { Margin = new Thickness(0, 0, 20, 0) };
            string[] lines = Strings.Get("howto_" + topic + "_steps").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                steps.Children.Add(new TextBlock
                {
                    Text = (i + 1) + ".  " + lines[i],
                    Style = Ui.StyleOf("BodyText"),
                    FontSize = 13.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 3)
                });
            }

            var show = new Button
            {
                Content = Strings.Get("howto_show_me"),
                Style = Ui.StyleOf("GoldButton"),
                VerticalAlignment = VerticalAlignment.Top
            };
            AutomationProperties.SetName(show, Strings.Get("howto_show_me") + ": " + title);
            show.Click += (s, e) => startTour(new[] { tourStep });
            DockPanel.SetDock(show, Dock.Right);

            var row = new DockPanel();
            row.Children.Add(show);
            row.Children.Add(steps);
            return Ui.Card(title, row);
        }
    }
}
