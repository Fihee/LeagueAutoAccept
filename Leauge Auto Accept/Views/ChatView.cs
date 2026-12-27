using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Leauge_Auto_Accept
{
    internal class ChatView : ViewBase, IRefreshableView
    {
        private bool rebuilding;

        public ChatView()
        {
            RefreshUi();
        }

        public void RefreshUi()
        {
            rebuilding = true;
            Root.Children.Clear();

            Root.Children.Add(Ui.PageHeader("Chat", Strings.Get("instant_chat_messages")));

            Root.Children.Add(Ui.Card(null,
                Ui.Row(Strings.Get("chat_messages_delay"), Ui.TimeInput(7))));

            var rows = new List<UIElement>();
            for (int i = 0; i < Settings.chatMessages.Count; i++)
            {
                int index = i;
                var box = Ui.DarkInput(Settings.chatMessages[i]);
                box.TextChanged += (s, e) =>
                {
                    if (rebuilding) return;
                    Settings.updateChatMessage(index, box.Text);
                };

                var delete = new Button
                {
                    Content = Strings.Get("delete_button"),
                    Style = Ui.StyleOf("DangerButton"),
                    Margin = new Thickness(8, 0, 0, 0)
                };
                delete.Click += (s, e) =>
                {
                    Settings.deleteChatMessage(index);
                    RefreshUi();
                };

                var grid = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                Grid.SetColumn(box, 0);
                grid.Children.Add(box);
                Grid.SetColumn(delete, 1);
                grid.Children.Add(delete);
                rows.Add(grid);
            }

            var add = new Button
            {
                Content = Strings.Get("add_message"),
                Style = Ui.StyleOf("GoldButton"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 8, 0, 0)
            };
            add.Click += (s, e) =>
            {
                Settings.updateChatMessage(Settings.chatMessages.Count, "");
                RefreshUi();
            };
            rows.Add(add);

            Root.Children.Add(Ui.Card("Messages", rows.ToArray()));

            rebuilding = false;
        }
    }
}
