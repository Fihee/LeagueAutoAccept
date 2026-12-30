using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        private readonly TextBlock skinCaption = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        private readonly StackPanel chromas = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        private readonly StackPanel skinTiles = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly ScrollViewer skinScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false
        };
        private readonly Grid shared = new Grid();

        // Shown instead of splash art, runes and skins while no champion is chosen.
        private const int SuggestionCount = 5;
        private readonly UniformGrid suggestions = new UniformGrid { Rows = 1 };
        private readonly TextBlock suggestionCaption = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        private readonly List<UIElement> championOnly = new List<UIElement>();

        private List<itemList> skins = new List<itemList>();

        // What the logged-in account can use; null while League is closed or has not answered.
        private HashSet<int> owned;
        private string chromaSkin;
        private string splashPath;

        // Bumped to drop results that arrive after the champion, tab or skin has changed.
        private int skinRequest;
        private int splashRequest;

        private string[] Champ => (backup ? Settings.roleBackupChamp : Settings.roleChamp)[role];
        private string[] Skin => (backup ? Settings.roleBackupSkin : Settings.roleSkin)[role];
        private string Chroma => (backup ? Settings.roleBackupChroma : Settings.roleChroma)[role];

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
            suggestionCaption.Style = Ui.StyleOf("MutedText");
            suggestionCaption.FontSize = 13;

            var stage = new Grid { ClipToBounds = true, Background = Ui.Brush("BgDeep") };
            stage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            stage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            stage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            stage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            stage.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Artwork, darkened on the left and at the bottom so the text on it stays readable.
            var artwork = new Grid { IsHitTestVisible = false };
            artwork.Children.Add(splash);
            artwork.Children.Add(Ui.Shade(new Point(0, 0), new Point(1, 0), 0.92, 0.6));
            artwork.Children.Add(Ui.Shade(new Point(0, 1), new Point(0, 0), 0.97, 0.55));
            AddBehind(stage, artwork);
            // Below the title, so it does not cover the faces.
            Grid.SetRowSpan(suggestions, 4);
            AddRow(stage, suggestions, 1);

            AddRow(stage, BuildHeader(title), 0);
            AddRow(stage, tabs, 1);
            AddRow(stage, details, 2);
            var captionRow = new Grid { Height = 32, Margin = new Thickness(24, 0, 24, 4) };
            captionRow.Children.Add(skinCaption);
            captionRow.Children.Add(chromas);
            AddRow(stage, captionRow, 3);
            var strip = BuildSkinStrip();
            AddRow(stage, strip, 4);
            championOnly.AddRange(new[] { artwork, captionRow, strip });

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
                suggestions.Children.Clear();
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
            stage.Children.Add(element);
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
            details.Width = hasChampion ? 300 : double.NaN;
            details.HorizontalAlignment = hasChampion ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
            details.Margin = new Thickness(24, 0, 24, 14);
            foreach (var element in championOnly)
            {
                element.Visibility = hasChampion ? Visibility.Visible : Visibility.Collapsed;
            }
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
                Content = Strings.Get(hasChampion ? "change_champion" : "see_all_champions"),
                Style = Ui.StyleOf("GoldButton"),
                Margin = new Thickness(0, 0, hasChampion ? 8 : 0, 0)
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
            if (!hasChampion)
            {
                var bar = new DockPanel();
                DockPanel.SetDock(change, Dock.Right);
                bar.Children.Add(change);
                (suggestionCaption.Parent as DockPanel)?.Children.Remove(suggestionCaption);
                bar.Children.Add(suggestionCaption);
                details.Children.Add(bar);
            }
            else
            {
                var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 16) };
                actions.Children.Add(change);
                details.Children.Add(actions);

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
            string chroma = Chroma;
            bool connected = LCU.isLeagueOpen;

            owned = null;
            skins = new List<itemList>();
            skinTiles.Children.Clear();
            skinCaption.Text = string.Empty;
            ShowSkin();
            if (championId == "0")
            {
                LoadSuggestions(request, connected);
                return;
            }
            suggestions.Children.Clear();
            if (connected)
            {
                skinCaption.Text = Strings.Get("role_skin") + " - " + Strings.Get("skins_loading");
            }

            HashSet<int> usable = null;
            var loaded = await Task.Run(() =>
            {
                usable = Data.loadOwnedSkinIds(championId);
                if (!connected)
                {
                    return Data.loadSkins(championId, usable);
                }

                // Never offer every skin while League is open: until it answers, only the default one
                // (and a saved choice, which is kept even when this account does not own it).
                var listed = new HashSet<int>(usable ?? new HashSet<int>()) { int.Parse(championId) * 1000 };
                foreach (string saved in new[] { selected, chroma })
                {
                    if (int.TryParse(saved, out int id))
                    {
                        listed.Add(id);
                    }
                }
                return Data.loadSkins(championId, listed);
            });
            if (request != skinRequest)
            {
                return;
            }

            owned = usable;
            skins = loaded;
            skinCaption.Text = Strings.Get("role_skin") + " - "
                + Strings.Get(owned != null ? "skins_owned" : connected ? "skins_loading" : "skins_all");
            if (owned == null)
            {
                ReloadWhenAnswered(request, connected, () => Data.loadOwnedSkinIds(championId) != null);
            }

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

        /// <summary>League was closed or still signing in: show what belongs to the account as soon as it answers.</summary>
        private async void ReloadWhenAnswered(int request, bool wasConnected, Func<bool> answered)
        {
            while (true)
            {
                await Task.Delay(2000);
                if (request != skinRequest)
                {
                    return;
                }
                if (LCU.isLeagueOpen != wasConnected
                    || (wasConnected && await Task.Run(answered)))
                {
                    if (request == skinRequest)
                    {
                        LoadSkins();
                    }
                    return;
                }
            }
        }

        /// <summary>Fills the empty window with the player's best champions for this role; one click chooses one.</summary>
        private async void LoadSuggestions(int request, bool connected)
        {
            var top = await Task.Run(Data.loadTopChampions);
            if (request != skinRequest)
            {
                return;
            }
            if (top == null)
            {
                ReloadWhenAnswered(request, connected, () => Data.loadTopChampions() != null);
            }

            string other = (backup ? Settings.roleChamp : Settings.roleBackupChamp)[role][1];
            var picks = ChampionLanes.Suggest(role, top, other, SuggestionCount);
            suggestionCaption.Text = Strings.Get(top == null ? (connected ? "suggest_loading" : "suggest_closed")
                : picks.Any(p => p.points > 0) ? "suggest_yours" : "suggest_common");

            suggestions.Children.Clear();
            var images = new List<Image>();
            foreach (var (champion, points) in picks)
            {
                images.Add(new Image());
                suggestions.Children.Add(SuggestionPanel(champion, points, images[^1]));
            }
            Motion.Fade(suggestions, 0, 1, 250);

            // Loaded outside the icon cache so the artwork is released together with this window.
            await Task.Run(() => Parallel.For(0, picks.Count, i =>
            {
                var art = Icons.Load(Cdn.LoadingArtUrl(picks[i].champion.id));
                Dispatcher.BeginInvoke(new Action(() => images[i].Source = art));
            }));
        }

        /// <summary>One slanted panel of artwork that lights up while it is pointed at or focused.</summary>
        private Button SuggestionPanel(itemList champion, int points, Image image)
        {
            const double slant = 28;
            const double dimmed = 0.45;

            var art = Ui.LoadingArt(image);
            art.Opacity = dimmed;

            var name = new TextBlock { Text = champion.name, Style = Ui.StyleOf("SectionTitle"), FontSize = 18, TextAlignment = TextAlignment.Center };
            var label = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(slant, 0, slant, 66) };
            label.Children.Add(name);
            string score = points > 0 ? points.ToString("N0") + " " + Strings.Get("suggest_points") : "";
            label.Children.Add(new TextBlock
            {
                Text = score,
                Style = Ui.StyleOf("BodyText"),
                Foreground = Ui.Brush("Gold1"),
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 3, 0, 0)
            });

            var content = new Grid { Background = Ui.Brush("BgDeep") };
            content.Children.Add(art);
            content.Children.Add(Ui.Shade(new Point(0, 0), new Point(0, 1), 0.85, 0.3));
            content.Children.Add(label);

            var panel = new Button
            {
                Content = content,
                Style = Ui.StyleOf("ArtButton"),
                // Neighbours overlap by the slant, less a thin gap.
                Margin = new Thickness(-slant / 2 + 1, 0, -slant / 2 + 1, 0),
                Tag = Sounds.SilentTag
            };
            AutomationProperties.SetName(panel, (champion.name + " " + score).Trim());
            panel.SizeChanged += (s, e) =>
            {
                double w = panel.ActualWidth, h = panel.ActualHeight;
                var shape = new PathFigure { StartPoint = new Point(slant, 0), IsClosed = true };
                shape.Segments.Add(new PolyLineSegment(new[] { new Point(w, 0), new Point(w - slant, h), new Point(0, h) }, false));
                panel.Clip = new PathGeometry(new[] { shape });
            };

            void Light()
            {
                bool lit = panel.IsMouseOver || panel.IsKeyboardFocused;
                double from = art.Opacity;
                art.Opacity = lit ? 1 : dimmed;
                Motion.Fade(art, from, lit ? 1 : dimmed, 200);
                name.Foreground = Ui.Brush(lit ? "Gold3" : "Grey");
            }
            name.Foreground = Ui.Brush("Grey");
            panel.MouseEnter += (s, e) => Light();
            panel.MouseLeave += (s, e) => Light();
            panel.GotKeyboardFocus += (s, e) => Light();
            panel.LostKeyboardFocus += (s, e) => Light();
            panel.Click += (s, e) =>
            {
                Settings.saveRoleChamp(role, backup, champion.name, champion.id);
                Sounds.Pick(champion.id);
                BuildChampion();
            };
            return panel;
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

                // Have the Home card's artwork on disk before this window closes.
                string art = Cdn.LoadingArtUrl(Champ[1], id);
                Task.Run(() => Cdn.GetBytes(art));
            };
            return tile;
        }

        /// <summary>Lists the chromas of the chosen skin and marks the saved one.</summary>
        private void ShowChromas(itemList skin)
        {
            if (chromaSkin != skin?.id)
            {
                chromaSkin = skin?.id;
                chromas.Children.Clear();
                if (skin?.chromas.Count > 0)
                {
                    chromas.Children.Add(new TextBlock
                    {
                        Text = Strings.Get("role_chroma"),
                        Style = Ui.StyleOf("BodyText"),
                        Foreground = Ui.Brush("Gold1"),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 8, 0)
                    });
                    chromas.Children.Add(Swatch(Strings.Get("chroma_none"), "0", null));
                    foreach (var chroma in skin.chromas)
                    {
                        chromas.Children.Add(Swatch(chroma.name, chroma.id, chroma));
                    }
                }
            }

            foreach (var swatch in chromas.Children.OfType<Button>())
            {
                swatch.BorderBrush = Ui.Brush((string)swatch.CommandParameter == Chroma ? "Gold1" : "Line");
            }
        }

        private Button Swatch(string label, string id, itemList chroma)
        {
            var swatch = new Button
            {
                Style = Ui.StyleOf("SwatchButton"),
                CommandParameter = id,
                Margin = new Thickness(4, 0, 0, 0),
                ToolTip = label,
                Tag = Sounds.SilentTag
            };
            AutomationProperties.SetName(swatch, label);
            if (chroma == null)
            {
                swatch.Background = Ui.Brush("BgPanel");
                swatch.Content = new TextBlock { Text = "\uE711", FontFamily = Ui.Font("FontIcons"), FontSize = 9, Foreground = Ui.Brush("Grey") };
            }
            else
            {
                // Two halves, like in the client.
                var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
                brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(chroma.colors[0]), 0.5));
                brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(chroma.colors[^1]), 0.5));
                swatch.Background = brush;

                // The preview picture is only fetched when it is looked at.
                var preview = new Image { Width = 180, Height = 180 };
                var tip = new StackPanel();
                tip.Children.Add(preview);
                tip.Children.Add(new TextBlock { Text = label, HorizontalAlignment = HorizontalAlignment.Center });
                swatch.ToolTip = tip;
                swatch.ToolTipOpening += async (s, e) => preview.Source ??= await Task.Run(() => Icons.Load(chroma.portrait));
            }
            swatch.Click += (s, e) =>
            {
                Settings.saveRoleChroma(role, backup, id);
                Sounds.Chroma();
                ShowSkin();
            };
            return swatch;
        }

        /// <summary>Updates the name, the highlighted tile, the chromas and the splash art to the saved skin.</summary>
        private void ShowSkin()
        {
            bool hasSkin = Skin[1] != "0";
            var saved = skins.FirstOrDefault(s => s.id == Skin[1]);
            string name = saved?.chromas.FirstOrDefault(c => c.id == Chroma)?.name ?? Skin[0];
            bool notOwned = owned != null && int.TryParse(Skin[1], out int id) && !owned.Contains(id);
            skinName.Text = !hasSkin ? Strings.Get("skin_none")
                : notOwned ? name + " - " + Strings.Get("skin_not_owned") : name;
            ShowChromas(saved);
            skinName.Foreground = Ui.Brush(hasSkin ? "Gold3" : "Grey");

            foreach (Button tile in skinTiles.Children)
            {
                bool selected = (string)tile.CommandParameter == Skin[1];
                var content = (Grid)tile.Content;
                content.Children[0].Opacity = selected ? 1 : 0.7;
                content.Children[1].Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
            }

            ShowSplash((saved ?? skins.FirstOrDefault())?.splash);
        }

        private async void ShowSplash(string path)
        {
            if (path == splashPath)
            {
                return;
            }
            splashPath = path;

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
            var swap = new Button
            {
                Content = new TextBlock { Text = "\uE8AB", FontFamily = Ui.Font("FontIcons"), FontSize = 14 },
                Style = Ui.StyleOf("SegmentButton"),
                Width = 28,
                Height = 28,
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = Strings.Get("swap_spells")
            };
            AutomationProperties.SetName(swap, Strings.Get("swap_spells"));
            swap.Click += (s, e) =>
            {
                Settings.swapRoleSpells(role);
                BuildShared();
            };
            spells.Children.Add(swap);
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
            string other = (slotIndex == 0 ? Settings.roleSpell2 : Settings.roleSpell1)[role][1];
            string label = Strings.Get(slotIndex == 0 ? "select_summoner_spell_1" : "select_summoner_spell_2");
            bool fixedSmite = role == Settings.RoleJungle && slot[1] == Settings.SmiteId;

            var button = Ui.PickerBtn(slot[1] == "0" ? null : slot[0], Data.spellById(slot[1])?.iconPath, fixedSmite ? null : () =>
            {
                // The five roles are only played on Summoner's Rift; ARAM's Mark and Clarity are for Fill.
                var item = Ui.PickSpell(label,
                    spell => spell.id != other && (role == Settings.RoleFill || spell.gameModes.Contains("CLASSIC")),
                    canRemove: slot[1] != "0");
                if (item != null)
                {
                    Settings.saveRoleSpell(role, slotIndex, item.Name, item.Id);
                    BuildShared();
                }
            }, iconOnly: true);
            if (fixedSmite)
            {
                button.Tag = Sounds.SilentTag;
                button.Cursor = Cursors.Arrow;
                button.Focusable = false;
                button.ToolTip = Strings.Get("smite_fixed");
            }
            AutomationProperties.SetName(button, label);
            button.Margin = new Thickness(0, 0, 8, 0);
            return button;
        }
    }
}
