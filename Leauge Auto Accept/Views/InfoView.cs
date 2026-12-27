using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace Leauge_Auto_Accept
{
    internal class InfoView : ViewBase, IRefreshableView
    {
        private const string SourceUrl = "https://github.com/sweetriverfish/LeagueAutoAccept";

        private string updateMessage = Strings.Get("checking_for_update");
        private bool updateAvailable;
        private TextBlock updateText;

        public InfoView()
        {
            RefreshUi();
        }

        public void SetUpdateMessage(string message, bool available)
        {
            updateMessage = message;
            updateAvailable = available;
            if (updateText != null)
            {
                updateText.Text = message;
                updateText.Foreground = available ? Ui.Brush("Gold2") : Ui.Brush("Grey");
            }
        }

        public void RefreshUi()
        {
            Root.Children.Clear();

            Root.Children.Add(Ui.PageHeader(Strings.Get("nav_info")));

            Root.Children.Add(Ui.Card("League Auto Accept",
                Ui.Row(Strings.Get("version_label"), Ui.Value("v" + Updater.appVersion)),
                Ui.Row(Strings.Get("made_by"), Ui.Value("Artem"))));

            var source = new TextBlock { FontFamily = Ui.Font("FontBody"), FontSize = 13 };
            var link = new Hyperlink(new Run(SourceUrl))
            {
                Foreground = Ui.Brush("Blue1"),
                NavigateUri = new System.Uri(SourceUrl)
            };
            link.RequestNavigate += OpenLink;
            source.Inlines.Add(link);
            Root.Children.Add(Ui.Card(Strings.Get("source_code"), source));

            updateText = new TextBlock
            {
                Text = updateMessage,
                FontFamily = Ui.Font("FontBody"),
                FontSize = 13,
                Foreground = updateAvailable ? Ui.Brush("Gold2") : Ui.Brush("Grey"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };

            var check = new Button
            {
                Content = Strings.Get("check_for_update"),
                Style = Ui.StyleOf("GoldButton"),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            check.Click += (s, e) =>
            {
                SetUpdateMessage(Strings.Get("checking_for_update"), false);
                Updater.checkForUpdates();
            };

            Root.Children.Add(Ui.Card(Strings.Get("version_label"), updateText, check));
        }

        private static void OpenLink(object sender, RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }
}
