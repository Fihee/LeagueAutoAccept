using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// League-styled replacement for the exit confirmation MessageBox: a small borderless window
    /// with the hextech header, the prompt and Yes/No buttons, matching the rest of the client UI.
    /// </summary>
    internal sealed class ExitConfirmWindow : Window
    {
        private ExitConfirmWindow()
        {
            Title = "League Auto Accept";
            Width = 420;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Ui.Brush("BgDeep");
            FontFamily = Ui.Font("FontBody");

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new Border { Background = Ui.Brush("BgSurface") };
            header.MouseLeftButtonDown += Header_MouseLeftButtonDown;

            var headerGrid = new Grid();
            headerGrid.Children.Add(new TextBlock
            {
                Text = "League Auto Accept",
                Style = Ui.StyleOf("HeaderText"),
                FontSize = 17,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16, 0, 0, 0)
            });

            var close = new Button
            {
                Content = "\uE8BB",
                Style = Ui.StyleOf("ChromeCloseButton"),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            close.Click += (s, e) => DialogResult = false;
            headerGrid.Children.Add(close);
            header.Child = headerGrid;

            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var body = new StackPanel { Margin = new Thickness(20, 18, 20, 18) };
            body.Children.Add(new TextBlock
            {
                Text = Strings.Get("confirm_exit"),
                Style = Ui.StyleOf("BodyText"),
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap
            });

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 22, 0, 0)
            };

            var no = new Button
            {
                Content = Strings.Get("no"),
                Style = Ui.StyleOf("GoldButton"),
                MinWidth = 96
            };
            no.Click += (s, e) => DialogResult = false;

            var yes = new Button
            {
                Content = Strings.Get("yes"),
                Style = Ui.StyleOf("PrimaryButton"),
                MinWidth = 96,
                Margin = new Thickness(10, 0, 0, 0),
                Tag = Sounds.SilentTag
            };
            yes.Click += (s, e) => DialogResult = true;

            buttons.Children.Add(no);
            buttons.Children.Add(yes);
            body.Children.Add(buttons);

            Grid.SetRow(body, 1);
            root.Children.Add(body);

            Content = new Border
            {
                BorderBrush = Ui.Brush("GoldBorder"),
                BorderThickness = new Thickness(1),
                Background = Ui.Brush("BgDeep"),
                Child = root
            };
        }

        /// <summary>Shows the dialog and returns true when the user confirms exiting.</summary>
        public static bool Confirm()
        {
            var window = new ExitConfirmWindow
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }
}
