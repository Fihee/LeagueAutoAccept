using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Leauge_Auto_Accept
{
    internal class SettingsView : ViewBase, IRefreshableView
    {
        private UIElement saveRow;
        private UIElement startupCard;
        private UIElement delaysCard;

        public override FrameworkElement TourTarget(string step) => (FrameworkElement)(step switch
        {
            "save" => saveRow,
            "background" => startupCard,
            _ => delaysCard
        });

        public SettingsView()
        {
            RefreshUi();
        }

        public void RefreshUi()
        {
            Root.Children.Clear();

            Root.Children.Add(Ui.PageHeader(Strings.Get("nav_settings")));

            // ---- General toggles ----
            var toggles = new List<UIElement>
            {
                Toggle(Strings.Get("save_settings_config"), Join("desc_save_settings_1", "desc_save_settings_2"), Settings.saveSettings, 0),
                Toggle(Strings.Get("preload_data"), Join("desc_preload_data_1", "desc_preload_data_2"), Settings.preloadData, 1),
                Toggle(Strings.Get("instalock_pick"), Strings.Get("desc_instalock_pick_1"), Settings.instaLock, 2),
                Toggle(Strings.Get("instalock_ban"), Strings.Get("desc_instalock_ban_1"), Settings.instaBan, 3),
                Toggle(Strings.Get("disable_update_check"), Strings.Get("desc_disable_update_check"), Settings.disableUpdateCheck, 4),
                Toggle(Strings.Get("auto_trade_pick_order"), Strings.Get("desc_auto_trade_pick_order"), Settings.autoPickOrderTrade, 5),
                Toggle(Strings.Get("instant_hover_pick"), Join("desc_instant_hover_1", "desc_instant_hover_2"), Settings.instantHover, 6),
                Toggle(Strings.Get("auto_restart_queue"), Join("desc_auto_restart_queue_1", "desc_auto_restart_queue_2"), Settings.autoRestartQueue, 7),
                Toggle(Strings.Get("cancel_queue_after_dodge"), Strings.Get("desc_cancel_queue_dodge"), Settings.cancelQueueAfterDodge, 8)
            };
            saveRow = toggles[0];
            Root.Children.Add(Ui.Card(null, toggles.ToArray()));

            // ---- Sound and effects ----
            Root.Children.Add(Ui.Card(Strings.Get("sound_and_effects"),
                Ui.Row(Strings.Get("volume"), Ui.VolumeSlider()),
                Toggle(Strings.Get("compatibility_mode"), Strings.Get("desc_compatibility_mode"), Settings.compatibilityMode, 14)));

            // ---- Startup & tray ----
            var startup = new List<UIElement>
            {
                Toggle(Strings.Get("start_with_windows"), Strings.Get("desc_start_with_windows"), Settings.startWithWindows, 13),
                Toggle(Strings.Get("auto_open_with_league"), Strings.Get("desc_auto_open_with_league"), Settings.autoOpenWithLeague, 11),
                Toggle(Strings.Get("auto_close_with_league"), Strings.Get("desc_auto_close_with_league"), Settings.autoCloseWithLeague, 12)
            };
            startupCard = Ui.Card(Strings.Get("startup_and_tray"), startup.ToArray());
            Root.Children.Add(startupCard);

            // ---- Delays ----
            var delays = new List<UIElement>
            {
                Ui.Row(Strings.Get("pick_hover_delay"), Ui.TimeInput(0)),
                Ui.Row(Strings.Get("pick_lock_delay_start"), Ui.TimeInput(1)),
                Ui.Row(Strings.Get("pick_lock_delay_end"), Ui.TimeInput(2)),
                Ui.Row(Strings.Get("ban_hover_delay"), Ui.TimeInput(3)),
                Ui.Row(Strings.Get("ban_lock_delay_start"), Ui.TimeInput(4)),
                Ui.Row(Strings.Get("ban_lock_delay_end"), Ui.TimeInput(5)),
                Ui.Row(Strings.Get("max_queue_time"), Ui.TimeInput(6)),
                Ui.Row(Strings.Get("chat_messages_delay"), Ui.TimeInput(7))
            };
            delaysCard = Ui.Card(Strings.Get("delay_settings"), delays.ToArray());
            Root.Children.Add(delaysCard);

            // ---- Language ----
            var languages = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            for (int i = 0; i < Strings.AvailableLanguages.Count; i++)
            {
                int index = i;
                var language = Strings.AvailableLanguages[i];
                bool active = language.Code == Settings.currentLanguage;

                var button = new Button
                {
                    Content = language.Name,
                    Style = Ui.StyleOf("SegmentButton"),
                    Tag = active ? "active" : null,
                    Margin = new Thickness(0, 0, 8, 8)
                };
                button.Click += (s, e) =>
                {
                    Settings.languageModify(index);
                    RefreshUi();
                };
                languages.Children.Add(button);
            }
            Root.Children.Add(Ui.Card(Strings.Get("language"), Ui.Muted(Strings.Get("desc_language")), languages));
        }

        private UIElement Toggle(string label, string description, bool value, int item)
        {
            var toggle = Ui.Switch(value);
            toggle.Click += (s, e) =>
            {
                Settings.settingsModify(item);

                // Only these three change other switches; rebuilding for the rest would drop keyboard focus.
                if (item == 0 || item == 1 || item == 4)
                {
                    RefreshUi();
                }
            };
            return Ui.ToggleRow(label, description, toggle);
        }

        private static string Join(string keyA, string keyB)
        {
            return Strings.Get(keyA) + " " + Strings.Get(keyB);
        }
    }
}
