using System;
using System.Collections.Generic;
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
    /// Modal editor for a single role slot, laid out like the client's champ select: splash art with
    /// the champion, its rune page and a skin strip (one tab for the main pick, one for the backup),
    /// above the spells and bans both share. Picks are saved as soon as they are made.
    /// </summary>
    internal sealed class RoleEditorWindow : Window
    {
        private const double TileSize = 78;

        private readonly int role;
        private bool backup;

        private readonly Image splash = new Image { Stretch = Stretch.UniformToFill };
        private readonly StackPanel tabs = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(24, 6, 0, 0) };
        private readonly StackPanel details = new StackPanel
        {
            Width = 300,
            Margin = new Thickness(24, 0, 0, 14),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        private readonly TextBlock skinName = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock skinCaption = new TextBlock { Margin = new Thickness(24, 0, 24, 6) };
        private readonly StackPanel skinTiles = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly ScrollViewer skinScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false
        };
        private readonly Grid shared = new Grid();

        private List<itemList> skins = new List<itemList>();

        // Bumped to drop results that arrive after the champion, tab or skin has changed.
        private int skinRequest;
        private int splashRequest;

        private string[] Champ => (backup ? Settings.roleBackupChamp : Settings.roleChamp)[role];
        private string[] Skin => (backup ? Settings.roleBackupSkin : Settings.roleSkin)[role];

        private RoleEditorWindow(int role, string title)
        {
            this.role = role;

            Title = title;
            Width = 960;
            Height = 640;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Ui.Brush("BgDeep");
            FontFamily = Ui.Font("FontBody");

            skinName.Style = Ui.StyleOf("BodyText");
            skinName.FontSize = 15;
            skinCaption.Style = Ui.StyleOf("BodyText");
            skinCaption.Foreground = Ui.Brush("Gold1");

            var stage = new Grid { ClipToBounds = true, Background = Ui.Brush("BgDeep") };
            stage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            stage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            stage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            stage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            stage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Artwork, darkened on the left and at the bottom so the text on it stays readable.
            Color deep = ((SolidColorBrush)Ui.Brush("BgDeep")).Color;
            AddBehind(stage, splash);
            AddBehind(stage, Shade(deep, new Point(0, 0), new Point(1, 0), 0.92, 0.6));
            AddBehind(stage, Shade(deep, new Point(0, 1), new Point(0, 0), 0.97, 0.55));

            AddRow(stage, BuildHeader(title), 0);
            AddRow(stage, tabs, 1);
            AddRow(stage, details, 2);
            AddRow(stage, skinCaption, 3);
            AddRow(stage, BuildSkinStrip(), 4);

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            AddRow(root, stage, 0);
            AddRow(root, new Border
            {
                Background = Ui.Brush("BgDeep"),
                BorderBrush = Ui.Brush("Line"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(24, 12, 24, 16),
                Child = shared
            }, 1);

            Content = new Border
            {
                BorderBrush = Ui.Brush("GoldBorder"),
                BorderThickness = new Thickness(1),
                Child = root
            };

            Closed += (s, e) =>
            {
                skinRequest++;
                splashRequest++;
                splash.Source = null;
                skinTiles.Children.Clear();
                Task.Run(App.ReleaseMemory);
            };

            BuildChampion();
            BuildShared();
        }

        public static void Show(int role, string title)
        {
            var window = new RoleEditorWindow(role, title)
            {
                Owner = Application.Current.MainWindow
            };
            window.ShowDialog();
        }

        // ------------------------------------------------------------------
        // Frame
        // ------------------------------------------------------------------
        private static void AddRow(Grid grid, UIElement element, int row)
        {
            Grid.SetRow(element, row);
            grid.Children.Add(element);
        }

        private static void AddBehind(Grid stage, UIElement element)
        {
            Grid.SetRowSpan(element, stage.RowDefinitions.Count);
            element.IsHitTestVisible = false;
            stage.Children.Add(element);
        }

        private static Border Shade(Color color, Point from, Point to, double strength, double reach)
        {
            var dark = Color.FromArgb((byte)(strength * 255), color.R, color.G, color.B);
            var clear = Color.FromArgb(0, color.R, color.G, color.B);
            var brush = new LinearGradientBrush { StartPoint = from, EndPoint = to };
            brush.GradientStops.Add(new GradientStop(dark, 0));
            brush.GradientStops.Add(new GradientStop(clear, reach));
            return new Border { Background = brush };
        }

        private UIElement BuildHeader(string title)
        {
            var header = new Grid { Background = Brushes.Transparent };
            header.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    DragMove();
                }
            };
            header.Children.Add(new TextBlock
            {
                Text = title,
                Style = Ui.StyleOf("HeaderText"),
                FontSize = 17,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(24, 0, 0, 0)
            });

            var close = new Button
            {
                Content = "\uE8BB",
                Style = Ui.StyleOf("ChromeCloseButton"),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            close.Click += (s, e) => Close();
            header.Children.Add(close);
            return header;
        }

        // ------------------------------------------------------------------
        // Champion, rune page and skin of the selected tab
        // ------------------------------------------------------------------
        private void BuildChampion()
        {
            tabs.Children.Clear();
            tabs.Children.Add(Tab(Strings.Get("role_champion"), false));
            tabs.Children.Add(Tab(Strings.Get("role_backup_champion"), true));

            bool hasChampion = Champ[1] != "0";
            details.Children.Clear();
            if (hasChampion)
            {
                details.Children.Add(new TextBlock
                {
                    Text = Champ[0],
                    Style = Ui.StyleOf("HeaderText"),
                    FontSize = 38,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                details.Children.Add(skinName);
            }

            var change = new Button
            {
                Content = Strings.Get(hasChampion ? "change_champion" : "choose_champion"),
                Style = Ui.StyleOf(hasChampion ? "GoldButton" : "PrimaryButton"),
                Margin = new Thickness(0, 0, 8, 0)
            };
            change.Click += (s, e) =>
            {
                var item = Ui.PickChampion(Strings.Get(backup ? "role_backup_champion" : "role_champion"));
                if (item != null)
                {
                    Settings.saveRoleChamp(role, backup, item.Name, item.Id);
                    BuildChampion();
                }
            };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 16) };
            actions.Children.Add(change);
            details.Children.Add(actions);

            if (hasChampion)
            {
                var remove = new Button { Content = Strings.Get("remove"), Style = Ui.StyleOf("DangerButton") };
                remove.Click += (s, e) =>
                {
                    Settings.saveRoleChamp(role, backup, "Unselected", "0");
                    BuildChampion();
                };
                actions.Children.Add(remove);

                // Without a champion its rune page is never used.
                details.Children.Add(Field(Strings.Get("rune_page").Trim(), RuneButton()));
            }

            Motion.SlideIn(details, -20, 0);
            LoadSkins();
        }

        private Button Tab(string label, bool isBackup)
        {
            var tab = new Button
            {
                Content = label,
                Style = Ui.StyleOf("SegmentButton"),
                Tag = backup == isBackup ? "active" : null
            };
            tab.Click += (s, e) =>
            {
                if (backup != isBackup)
                {
                    backup = isBackup;
                    BuildChampion();
                }
            };
            return tab;
        }

        private Button RuneButton()
        {
            string[] slot = (backup ? Settings.roleBackupChampRunes : Settings.roleChampRunes)[role];

            // Older versions saved unnamed pages as "Unselected"; show their rune tree instead.
            string name = slot[1] == "0" ? null : slot[0];
            if (name == "Unselected")
            {
                name = RuneSpec.TryParse(slot[1], out var spec)
                    ? Data.runeStyleById(spec.PrimaryStyleId)?.name ?? Strings.Get("rune_page_default_name")
                    : Strings.Get("rune_page_default_name");
            }

            return Ui.PickerBtn(name, RuneSpec.PrimaryStyleIcon(slot[1]), () =>
            {
                var result = RuneMakerWindow.Show(slot[0], slot[1]);
                if (result != null)
                {
                    Settings.saveRoleRune(role, backup, result.Name, result.Spec.Encode());
                    BuildChampion();
                }
            }, () =>
            {
                Settings.saveRoleRune(role, backup, "Unselected", "0");
                BuildChampion();
            });
        }

        // ------------------------------------------------------------------
        // Skins
        // ------------------------------------------------------------------
        private UIElement BuildSkinStrip()
        {
            skinScroll.Content = skinTiles;
            skinScroll.PreviewMouseWheel += (s, e) =>
            {
                skinScroll.ScrollToHorizontalOffset(skinScroll.HorizontalOffset - e.Delta);
                e.Handled = true;
            };

            var left = Arrow("\uE76B", "skins_previous", -1);
            var right = Arrow("\uE76C", "skins_next", 1);
            skinScroll.ScrollChanged += (s, e) =>
            {
                left.Visibility = right.Visibility = skinScroll.ScrollableWidth > 0 ? Visibility.Visible : Visibility.Hidden;
                left.IsEnabled = skinScroll.HorizontalOffset > 0;
                right.IsEnabled = skinScroll.HorizontalOffset < skinScroll.ScrollableWidth;
            };

            var strip = new DockPanel { Height = TileSize, Margin = new Thickness(0, 0, 0, 16) };
            DockPanel.SetDock(left, Dock.Left);
            DockPanel.SetDock(right, Dock.Right);
            strip.Children.Add(left);
            strip.Children.Add(right);
            strip.Children.Add(skinScroll);
            return strip;
        }

        private Button Arrow(string glyph, string label, int direction)
        {
            var arrow = new Button
            {
                Content = new TextBlock { Text = glyph, FontFamily = Ui.Font("FontIcons"), FontSize = 14 },
                Style = Ui.StyleOf("SegmentButton"),
                Width = 24,
                Padding = new Thickness(0),
                Visibility = Visibility.Hidden
            };
            AutomationProperties.SetName(arrow, Strings.Get(label));
            arrow.Click += (s, e) =>
                skinScroll.ScrollToHorizontalOffset(skinScroll.HorizontalOffset + direction * skinScroll.ViewportWidth * 0.8);
            return arrow;
        }

        private async void LoadSkins()
        {
            int request = ++skinRequest;
            string championId = Champ[1];
            string selected = Skin[1];

            skins = new List<itemList>();
            skinTiles.Children.Clear();
            skinCaption.Text = string.Empty;
            ShowSkin();
            if (championId == "0")
            {
                return;
            }

            bool ownershipKnown = false;
            var loaded = await Task.Run(() =>
            {
                var owned = Data.loadOwnedSkinIds();
                ownershipKnown = owned != null;
                // Keep showing a saved skin that this account does not own.
                if (owned != null && int.TryParse(selected, out int id))
                {
                    owned.Add(id);
                }
                return Data.loadSkins(championId, owned);
            });
            if (request != skinRequest)
            {
                return;
            }

            skins = loaded;
            skinCaption.Text = Strings.Get("role_skin") + " - " + Strings.Get(ownershipKnown ? "skins_owned" : "skins_all");

            var images = new Dictionary<string, Image>();
            skinTiles.Children.Add(SkinTile("Unselected", "0", null));
            foreach (var skin in skins)
            {
                images[skin.id] = new Image { Stretch = Stretch.UniformToFill };
                skinTiles.Children.Add(SkinTile(skin.name, skin.id, images[skin.id]));
            }
            ShowSkin();
            skinTiles.Children.OfType<Button>().FirstOrDefault(t => (string)t.CommandParameter == Skin[1])?.BringIntoView();
            Motion.SlideIn(skinTiles, 0, 16);

            // Loaded outside the icon cache so the artwork is released together with this window.
            await Task.Run(() => Parallel.ForEach(loaded, new ParallelOptions { MaxDegreeOfParallelism = 6 }, skin =>
            {
                if (request != skinRequest)
                {
                    return;
                }
                var tile = Icons.Load(skin.portrait);
                Dispatcher.BeginInvoke(new Action(() => images[skin.id].Source = tile));
            }));
        }

        private Button SkinTile(string name, string id, Image image)
        {
            string label = id == "0" ? Strings.Get("skin_none") : name;
            var content = new Grid();
            content.Children.Add(image ?? (UIElement)new TextBlock
            {
                Text = Strings.Get("not_set"),
                Style = Ui.StyleOf("MutedText"),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            // Selection frame, toggled by ShowSkin.
            content.Children.Add(new Border { BorderBrush = Ui.Brush("Gold1"), BorderThickness = new Thickness(3) });

            var tile = new Button
            {
                Content = content,
                CommandParameter = id,
                Style = Ui.StyleOf("RoleCard"),
                Width = TileSize,
                Height = TileSize,
                Margin = new Thickness(0, 0, 8, 0),
                ToolTip = label,
                Tag = Sounds.SilentTag
            };
            AutomationProperties.SetName(tile, label);
            tile.Click += (s, e) =>
            {
                Settings.saveRoleSkin(role, backup, name, id);
                Sounds.Tile();
                ShowSkin();
            };
            return tile;
        }

        /// <summary>Updates the name, the highlighted tile and the splash art to the saved skin.</summary>
        private void ShowSkin()
        {
            bool hasSkin = Skin[1] != "0";
            skinName.Text = hasSkin ? Skin[0] : Strings.Get("skin_none");
            skinName.Foreground = Ui.Brush(hasSkin ? "Gold3" : "Grey");

            foreach (Button tile in skinTiles.Children)
            {
                bool selected = (string)tile.CommandParameter == Skin[1];
                var content = (Grid)tile.Content;
                content.Children[0].Opacity = selected ? 1 : 0.7;
                content.Children[1].Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
            }

            var shown = skins.FirstOrDefault(s => s.id == Skin[1]) ?? skins.FirstOrDefault();
            ShowSplash(shown?.splash);
        }

        private async void ShowSplash(string path)
        {
            int request = ++splashRequest;
            if (path == null)
            {
                splash.Source = null;
                return;
            }

            var art = await Task.Run(() => Icons.Load(path));
            if (request != splashRequest)
            {
                return;
            }

            splash.Source = art;
            Motion.Fade(splash, 0.2, 1, 350);
            Motion.Zoom(splash, 1.05, 1, 600);
        }

        // ------------------------------------------------------------------
        // Spells and bans
        // ------------------------------------------------------------------
        private void BuildShared()
        {
            shared.Children.Clear();
            shared.ColumnDefinitions.Clear();

            var spells = new StackPanel { Orientation = Orientation.Horizontal };
            spells.Children.Add(SpellButton(0));
            spells.Children.Add(SpellButton(1));

            var done = new Button
            {
                Content = Strings.Get("done_button"),
                Style = Ui.StyleOf("PrimaryButton"),
                MinWidth = 120,
                IsCancel = true, // closes the dialog, also with Esc
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom
            };

            AddColumn(Field(Strings.Get("role_spells"), spells), GridLength.Auto);
            AddColumn(Field(Strings.Get("role_ban"), BanButton(false)), new GridLength(220));
            AddColumn(Field(Strings.Get("role_backup_ban"), BanButton(true)), new GridLength(220));
            AddColumn(done, new GridLength(1, GridUnitType.Star));
        }

        private void AddColumn(UIElement element, GridLength width)
        {
            Grid.SetColumn(element, shared.ColumnDefinitions.Count);
            shared.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
            shared.Children.Add(element);
        }

        private static UIElement Field(string label, FrameworkElement control)
        {
            AutomationProperties.SetName(control, label);
            var stack = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
            stack.Children.Add(new TextBlock
            {
                Text = label,
                Style = Ui.StyleOf("BodyText"),
                Foreground = Ui.Brush("Gold1"),
                Margin = new Thickness(0, 0, 0, 6)
            });
            stack.Children.Add(control);
            return stack;
        }

        private Button BanButton(bool backupBan)
        {
            string[] slot = (backupBan ? Settings.roleBackupBan : Settings.roleBan)[role];

            return Ui.PickerBtn(slot[1] == "0" ? null : slot[0], Data.championById(slot[1])?.portrait, () =>
            {
                var item = Ui.PickChampion(Strings.Get(backupBan ? "role_backup_ban" : "role_ban"), ban: true);
                if (item != null)
                {
                    Settings.saveRoleBan(role, backupBan, item.Name, item.Id);
                    BuildShared();
                }
            }, () =>
            {
                Settings.saveRoleBan(role, backupBan, "Unselected", "0");
                BuildShared();
            });
        }

        private Button SpellButton(int slotIndex)
        {
            string[] slot = (slotIndex == 0 ? Settings.roleSpell1 : Settings.roleSpell2)[role];
            string label = Strings.Get(slotIndex == 0 ? "select_summoner_spell_1" : "select_summoner_spell_2");

            var button = Ui.PickerBtn(slot[1] == "0" ? null : slot[0], Data.spellById(slot[1])?.iconPath, () =>
            {
                var item = Ui.PickSpell(label);
                if (item != null)
                {
                    Settings.saveRoleSpell(role, slotIndex, item.Name, item.Id);
                    BuildShared();
                }
            }, () =>
            {
                Settings.saveRoleSpell(role, slotIndex, "Unselected", "0");
                BuildShared();
            }, iconOnly: true);
            AutomationProperties.SetName(button, label);
            button.Margin = new Thickness(0, 0, 8, 0);
            return button;
        }
    }
}
