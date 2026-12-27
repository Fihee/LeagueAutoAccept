using System.Windows.Controls;

namespace Leauge_Auto_Accept
{
    internal class ArenaView : ViewBase, IRefreshableView
    {
        public ArenaView()
        {
            RefreshUi();
        }

        public void RefreshUi()
        {
            Root.Children.Clear();

            Root.Children.Add(Ui.PageHeader(Strings.Get("nav_arena")));

            var braveryToggle = Ui.Switch(Settings.bravery);
            braveryToggle.Click += (s, e) =>
            {
                Settings.toggleBraverySetting();
                RefreshUi();
            };
            var braveryDesc = Strings.Get("desc_enable_bravery_1") + " " + Strings.Get("desc_enable_bravery_2");

            var banCrowdToggle = Ui.Switch(Settings.banCrowdFavourite);
            banCrowdToggle.Click += (s, e) =>
            {
                Settings.toggleBanCrowdFavouriteSetting();
                RefreshUi();
            };
            var banCrowdDesc = Strings.Get("desc_ban_crowd_favourite_1") + " " + Strings.Get("desc_ban_crowd_favourite_2");

            Root.Children.Add(Ui.Card(null,
                Ui.ToggleRow(Strings.Get("enable_bravery"), braveryDesc, braveryToggle),
                Ui.ToggleRow(Strings.Get("ban_crowd_favourite"), banCrowdDesc, banCrowdToggle)));

            Root.Children.Add(Ui.Card("Crowd favourites",
                FavouriteRow(Strings.Get("crowd_favourite_1st"), Strings.Get("desc_crowd_favourite_1st"), Settings.crowdFavouraiteChamp1, 5),
                FavouriteRow(Strings.Get("crowd_favourite_2nd"), Strings.Get("desc_crowd_favourite_2nd"), Settings.crowdFavouraiteChamp2, 6),
                FavouriteRow(Strings.Get("crowd_favourite_3rd"), Strings.Get("desc_crowd_favourite_3rd"), Settings.crowdFavouraiteChamp3, 7),
                FavouriteRow(Strings.Get("crowd_favourite_4th"), Strings.Get("desc_crowd_favourite_4th"), Settings.crowdFavouraiteChamp4, 8),
                FavouriteRow(Strings.Get("crowd_favourite_5th"), Strings.Get("desc_crowd_favourite_5th"), Settings.crowdFavouraiteChamp5, 9)));
        }

        private Grid FavouriteRow(string label, string description, string[] current, int picker)
        {
            string assetPath = Data.championById(current[1])?.portrait;
            string name = current[1] == "0" ? null : current[0];

            var button = Ui.PickerBtn(name, assetPath, () =>
            {
                var item = Ui.PickChampion(label);
                if (item != null)
                {
                    Settings.saveSelectedChamp(item.Name, item.Id, picker);
                    RefreshUi();
                }
            }, () =>
            {
                Settings.saveSelectedChamp("Unselected", "0", picker);
                RefreshUi();
            });
            button.ToolTip = description;
            return Ui.Row(label, button);
        }
    }
}
