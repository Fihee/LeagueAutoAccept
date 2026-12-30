using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// The messages sent in champ select: a timeline of what happens when, ready-made phrases to
    /// click, and next to it a preview over the art of the player's own champion.
    /// </summary>
    internal class ChatView : ViewBase, IRefreshableView
    {
        private readonly StackPanel preview = new StackPanel { Margin = new Thickness(16, 14, 16, 4) };
        private readonly Image art = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center };

        // Kept outside the page's controls: a refresh must not lose a half-written message.
        private string draft = "";
        private TextBox newMessage;
        private string artKey;
        private int artRequest;

        public ChatView()
        {
            var page = (UIElement)Content;
            Content = null;

            var layout = new Grid();
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
            layout.Children.Add(page);
            var side = BuildPreview();
            Grid.SetColumn(side, 1);
            layout.Children.Add(side);
            Content = layout;

            // The artwork is only held while the page is open.
            Loaded += (s, e) => LoadArt();
            Unloaded += (s, e) =>
            {
                artRequest++;
                artKey = null;
                art.Source = null;
            };
            RefreshUi();
        }

        public void RefreshUi()
        {
            Root.Children.Clear();
            Root.Children.Add(new TextBlock
            {
                Text = "Chat",
                Style = Ui.StyleOf("HeaderText"),
                FontSize = 28,
                Foreground = Ui.Brush("Gold3"),
                Margin = new Thickness(0, 0, 0, 14)
            });

            Root.Children.Add(Step("", new TextBlock
            {
                Text = Strings.Get("chat_start"),
                Style = Ui.StyleOf("SectionTitle"),
                FontSize = 17,
                Margin = new Thickness(0)
            }, first: true));

            var wait = new StackPanel { Orientation = Orientation.Horizontal };
            wait.Children.Add(new TextBlock
            {
                Text = Strings.Get("chat_wait"),
                Style = Ui.StyleOf("MutedText"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            });
            wait.Children.Add(Ui.TimeInput(7));
            Root.Children.Add(Step("", wait));

            for (int i = 0; i < Settings.chatMessages.Count; i++)
            {
                Root.Children.Add(Step((i + 1).ToString(), MessageRow(i)));
            }
            Root.Children.Add(Step("+", NewMessageRow(), last: true));
            Root.Children.Add(BuildPhrases());

            ShowPreview();
            if (IsLoaded)
            {
                LoadArt();
            }
        }

        // ------------------------------------------------------------------
        // Timeline
        // ------------------------------------------------------------------
        /// <summary>One row of the timeline: a marker on the line, and what happens there.</summary>
        private static Grid Step(string mark, UIElement content, bool first = false, bool last = false)
        {
            var row = new Grid { MinHeight = 48 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.RowDefinitions.Add(new RowDefinition());
            row.RowDefinitions.Add(new RowDefinition());

            for (int half = first ? 1 : 0; half < (last ? 1 : 2); half++)
            {
                var line = new Border { Width = 2, Background = Ui.Brush("GoldBorder"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(15, 0, 0, 0) };
                Grid.SetRow(line, half);
                row.Children.Add(line);
            }

            var marker = new Grid { Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            marker.Children.Add(new Border
            {
                Width = 22,
                Height = 22,
                Background = Ui.Brush("BgDeep"),
                BorderBrush = Ui.Brush(last ? "GoldBorder" : "Gold1"),
                BorderThickness = new Thickness(2),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(45)
            });
            marker.Children.Add(new TextBlock
            {
                Text = mark,
                Style = Ui.StyleOf("BodyText"),
                FontSize = 12,
                Foreground = Ui.Brush("Gold1"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRowSpan(marker, 2);
            row.Children.Add(marker);

            content.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
            Grid.SetColumn(content, 1);
            Grid.SetRowSpan(content, 2);
            row.Children.Add(content);
            return row;
        }

        private UIElement MessageRow(int index)
        {
            var box = Ui.DarkInput(Settings.chatMessages[index]);
            AutomationProperties.SetName(box, Strings.Get("chat_message") + " " + (index + 1));
            box.TextChanged += (s, e) =>
            {
                Settings.updateChatMessage(index, box.Text);
                ShowPreview();
            };
            // A message that was emptied would be sent as a blank line.
            box.LostKeyboardFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(box.Text) && index < Settings.chatMessages.Count && Settings.chatMessages[index] == box.Text)
                {
                    Settings.deleteChatMessage(index);
                    Dispatcher.BeginInvoke(new Action(RefreshUi));
                }
            };

            var row = new DockPanel();
            var remove = Ui.ClearButton(box.Text, () =>
            {
                Settings.deleteChatMessage(index);
                RefreshUi();
            });
            remove.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);
            row.Children.Add(box);
            return row;
        }

        private UIElement NewMessageRow()
        {
            newMessage = Ui.DarkInput(draft);
            AutomationProperties.SetName(newMessage, Strings.Get("chat_write"));
            var hint = new TextBlock
            {
                Text = Strings.Get("chat_write"),
                Style = Ui.StyleOf("MutedText"),
                FontSize = 13,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(12, 0, 8, 0),
                Visibility = draft == "" ? Visibility.Visible : Visibility.Collapsed
            };
            newMessage.TextChanged += (s, e) =>
            {
                draft = ((TextBox)s).Text;
                hint.Visibility = draft == "" ? Visibility.Visible : Visibility.Collapsed;
            };
            newMessage.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    AddDraft();
                }
            };

            var add = new Button { Content = Strings.Get("chat_add"), Style = Ui.StyleOf("PrimaryButton"), Margin = new Thickness(8, 0, 0, 0) };
            add.Click += (s, e) => AddDraft();

            var input = new Grid();
            input.Children.Add(newMessage);
            input.Children.Add(hint);
            var row = new DockPanel();
            DockPanel.SetDock(add, Dock.Right);
            row.Children.Add(add);
            row.Children.Add(input);
            return row;
        }

        private void AddDraft()
        {
            if (!string.IsNullOrWhiteSpace(draft))
            {
                string text = draft.Trim();
                draft = "";
                Add(text);
            }
            newMessage.Focus();
        }

        private void Add(string text)
        {
            Settings.updateChatMessage(Settings.chatMessages.Count, text);
            RefreshUi();
        }

        /// <summary>Ready-made messages, without the ones already in the list.</summary>
        private UIElement BuildPhrases()
        {
            var panel = new StackPanel { Margin = new Thickness(48, 10, 0, 0) };
            var phrases = Strings.Get("chat_phrases").Split('\n').Except(Settings.chatMessages).ToList();
            if (phrases.Count > 0)
            {
                panel.Children.Add(new TextBlock
                {
                    Text = Strings.Get("chat_click_to_add"),
                    Style = Ui.StyleOf("BodyText"),
                    Foreground = Ui.Brush("Gold1"),
                    Margin = new Thickness(0, 0, 0, 9)
                });
            }

            var list = new WrapPanel();
            foreach (string phrase in phrases)
            {
                var button = new Button { Content = phrase, Style = Ui.StyleOf("PhraseButton"), Margin = new Thickness(0, 0, 6, 8) };
                button.Click += (s, e) => Add(phrase);
                list.Children.Add(button);
            }
            panel.Children.Add(list);
            return panel;
        }

        // ------------------------------------------------------------------
        // Preview
        // ------------------------------------------------------------------
        private UIElement BuildPreview()
        {
            var side = new Grid { ClipToBounds = true };
            side.Children.Add(art);
            side.Children.Add(Ui.Shade(new Point(0, 0), new Point(1, 0), 1, 0.4));
            side.Children.Add(Ui.Shade(new Point(0, 1), new Point(0, 0), 1, 0.9));

            var box = new DockPanel();
            var title = new Border
            {
                BorderBrush = Ui.Brush("Line"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(16, 11, 16, 11),
                Child = new TextBlock { Text = Strings.Get("chat_preview"), Style = Ui.StyleOf("BodyText"), Foreground = Ui.Brush("Gold1") }
            };
            DockPanel.SetDock(title, Dock.Top);
            box.Children.Add(title);
            box.Children.Add(new ScrollViewer { Content = preview, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });

            side.Children.Add(new Border
            {
                Height = 270,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(20, 0, 32, 32),
                Background = Ui.Brush("BgPanelAlt"),
                BorderBrush = Ui.Brush("Line"),
                BorderThickness = new Thickness(1),
                Child = box
            });
            return side;
        }

        private void ShowPreview()
        {
            preview.Children.Clear();
            foreach (string message in Settings.chatMessages.Where(m => !string.IsNullOrWhiteSpace(m)))
            {
                var line = new TextBlock { Style = Ui.StyleOf("BodyText"), FontSize = 15, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
                line.Inlines.Add(new System.Windows.Documents.Run(Strings.Get("chat_you") + " ") { Foreground = Ui.Brush("Gold1") });
                line.Inlines.Add(message);
                preview.Children.Add(line);
            }
            if (preview.Children.Count == 0)
            {
                preview.Children.Add(Ui.Muted(Strings.Get("chat_preview_empty")));
            }
        }

        /// <summary>
        /// Shows the first champion set on Home in its chosen skin, else the account's best champion,
        /// else nothing.
        /// </summary>
        private async void LoadArt()
        {
            int role = Array.FindIndex(Settings.roleChamp, c => c[1] != "0");
            string championId = role < 0 ? null : Settings.roleChamp[role][1];
            string skinId = role < 0 ? "0" : Settings.roleSkin[role][1];
            string key = championId + "/" + skinId + (championId == null && LCU.isLeagueOpen);
            if (key == artKey)
            {
                return;
            }
            artKey = key;

            int request = ++artRequest;
            var image = await Task.Run(() =>
            {
                string id = championId ?? Data.loadTopChampions()?.Select(t => t.id).FirstOrDefault();
                if (!int.TryParse(id, out int number))
                {
                    return null;
                }
                int skin = skinId == "0" ? number * 1000 : int.Parse(skinId);
                string path = Data.loadSkins(id, new System.Collections.Generic.HashSet<int> { skin }).FirstOrDefault()?.splash;
                return path == null ? null : Icons.Load(path);
            });
            if (request != artRequest)
            {
                return;
            }

            art.Source = image;
            if (image == null)
            {
                // League may still be signing in; the next refresh tries again.
                artKey = null;
            }
            else
            {
                Motion.Fade(art, 0, 1, 350);
            }
        }
    }
}
