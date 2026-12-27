using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Leauge_Auto_Accept
{
    /// <summary>Result of the rune maker: the page name and the chosen rune page.</summary>
    public sealed class RuneMakerResult
    {
        public string Name { get; set; }
        public RuneSpec Spec { get; set; }
    }

    /// <summary>
    /// A modal rune page editor modelled on the in-client rune creation screen: pick a primary tree
    /// (keystone + three rows), a secondary tree (two runes) and three stat shards. No animations.
    /// </summary>
    public partial class RuneMakerWindow : Window
    {
        private const int KeystoneIndex = 0;

        private readonly int[] primaryPicks = new int[4];   // [0] keystone, [1..3] rows
        private readonly int[] secondaryPicks = new int[3]; // 3 rows, pick 2
        private readonly int[] statPicks = new int[3];

        private int primaryStyleId;
        private int subStyleId;
        private string pageName;

        public RuneMakerResult Result { get; private set; }

        /// <summary>Opens the rune maker, prefilled from an existing encoded page when possible.</summary>
        public static RuneMakerResult Show(string currentName, string currentSpec)
        {
            if (!Data.runeStyles.Any())
            {
                Data.loadRuneStyles();
            }

            if (!Data.runeStyles.Any())
            {
                MessageBox.Show(Strings.Get("failed_load_runes"), Strings.Get("rune_page").Trim(),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return null;
            }

            var window = new RuneMakerWindow(currentName, currentSpec)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true ? window.Result : null;
        }

        public RuneMakerWindow(string currentName, string currentSpec)
        {
            InitializeComponent();

            titleText.Text = Strings.Get("rune_page").Trim();
            nameLabel.Text = Strings.Get("page_name");
            hintText.Text = Strings.Get("rune_maker_hint");

            if (!string.IsNullOrWhiteSpace(currentName) && currentName != "Unselected")
            {
                nameBox.Text = currentName;
            }

            if (RuneSpec.TryParse(currentSpec, out var spec) && Data.runeStyleById(spec.PrimaryStyleId) != null)
            {
                LoadPerkIds(spec.PrimaryStyleId, spec.SubStyleId, spec.PerkIds);
            }
            else
            {
                FillDefaults();
            }

            Render();
        }

        private void FillDefaults()
        {
            var style = Data.runeStyles.FirstOrDefault();
            if (style == null)
            {
                return;
            }

            int sub = style.defaultSubStyle;
            if (sub == 0 || Data.runeStyleById(sub) == null)
            {
                sub = Data.runeStyles.FirstOrDefault(s => s.id != style.id)?.id ?? 0;
            }

            if (style.defaultPerks.Count >= RuneSpec.PerkCount)
            {
                LoadPerkIds(style.id, sub, style.defaultPerks);
            }
            else
            {
                primaryStyleId = style.id;
                subStyleId = sub;
            }
        }

        private void LoadPerkIds(int primary, int sub, IList<int> perks)
        {
            primaryStyleId = primary;
            subStyleId = sub;
            Array.Clear(primaryPicks, 0, primaryPicks.Length);
            Array.Clear(secondaryPicks, 0, secondaryPicks.Length);
            Array.Clear(statPicks, 0, statPicks.Length);

            if (perks == null || perks.Count < RuneSpec.PerkCount)
            {
                return;
            }

            primaryPicks[0] = perks[0];
            primaryPicks[1] = perks[1];
            primaryPicks[2] = perks[2];
            primaryPicks[3] = perks[3];

            var subStyle = Data.runeStyleById(subStyleId);
            for (int i = 4; i <= 5; i++)
            {
                int row = FindRowOfPerk(subStyle, perks[i]);
                if (row >= 0)
                {
                    secondaryPicks[row] = perks[i];
                }
            }

            for (int i = 6; i <= 8; i++)
            {
                statPicks[i - 6] = perks[i];
            }
        }

        private static int FindRowOfPerk(runeStyle style, int perkId)
        {
            if (style == null)
            {
                return -1;
            }

            var rows = style.slots.Where(s => !s.isKeyStone && !s.isStatMod).ToList();
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].perks.Contains(perkId))
                {
                    return i;
                }
            }
            return -1;
        }

        // ------------------------------------------------------------------
        // Rendering
        // ------------------------------------------------------------------
        private void Render()
        {
            content.Children.Clear();
            content.Children.Add(BuildTreeSection());
            content.Children.Add(BuildStatSection());
        }

        private UIElement BuildTreeSection()
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var primary = BuildStyleColumn(true);
            var secondary = BuildStyleColumn(false);
            primary.Margin = new Thickness(0, 0, 9, 0);
            secondary.Margin = new Thickness(9, 0, 0, 0);
            Grid.SetColumn(primary, 0);
            Grid.SetColumn(secondary, 1);
            grid.Children.Add(primary);
            grid.Children.Add(secondary);
            return grid;
        }

        private Border BuildStyleColumn(bool isPrimary)
        {
            var selectedId = isPrimary ? primaryStyleId : subStyleId;
            var stack = new StackPanel();

            // Tree chooser (all trees for the primary, allowed sub trees for the secondary).
            var chooser = new WrapPanel();
            IEnumerable<runeStyle> candidates = isPrimary ? Data.runeStyles : GetSecondaryCandidates();
            foreach (var candidate in candidates)
            {
                chooser.Children.Add(TreeButton(candidate, candidate.id == selectedId, isPrimary));
            }
            stack.Children.Add(chooser);

            var style = Data.runeStyleById(selectedId);
            stack.Children.Add(new TextBlock
            {
                Text = style?.name ?? Strings.Get(isPrimary ? "primary_style" : "secondary_style"),
                FontFamily = Ui.Font("FontHeader"),
                FontSize = 15,
                Foreground = Ui.Brush("Gold1"),
                Margin = new Thickness(0, 6, 0, 4)
            });

            if (style == null)
            {
                return new Border { Style = Ui.StyleOf("HexCard"), Child = stack };
            }

            var rows = style.slots.Where(s => !s.isStatMod && (isPrimary || !s.isKeyStone)).ToList();
            for (int i = 0; i < rows.Count; i++)
            {
                int rowIndex = i;
                var row = new WrapPanel { Margin = new Thickness(0, 5, 0, 5) };
                foreach (var perkId in rows[i].perks)
                {
                    int id = perkId;
                    bool selected = isPrimary ? primaryPicks[rowIndex] == id : secondaryPicks[rowIndex] == id;
                    row.Children.Add(RuneTile(id, selected, () => SelectRune(isPrimary, rowIndex, id)));
                }
                stack.Children.Add(row);
            }

            return new Border { Style = Ui.StyleOf("HexCard"), Child = stack };
        }

        private Border BuildStatSection()
        {
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = Strings.Get("stat_shards"),
                FontFamily = Ui.Font("FontHeader"),
                FontSize = 15,
                Foreground = Ui.Brush("Gold1"),
                Margin = new Thickness(0, 0, 0, 4)
            });

            var style = Data.runeStyleById(primaryStyleId);
            var statSlots = style?.slots.Where(s => s.isStatMod).ToList() ?? new List<runeSlot>();

            for (int i = 0; i < statSlots.Count; i++)
            {
                int rowIndex = i;
                var row = new WrapPanel { Margin = new Thickness(0, 5, 0, 5) };
                foreach (var perkId in statSlots[i].perks)
                {
                    int id = perkId;
                    row.Children.Add(RuneTile(id, statPicks[rowIndex] == id, () =>
                    {
                        statPicks[rowIndex] = statPicks[rowIndex] == id ? 0 : id;
                        Sounds.Rune();
                        Render();
                    }));
                }
                stack.Children.Add(row);
            }

            var border = new Border { Style = Ui.StyleOf("HexCard"), Child = stack };
            border.Margin = new Thickness(0, 18, 0, 0);
            return border;
        }

        private UIElement TreeButton(runeStyle style, bool selected, bool isPrimary)
        {
            var grid = new Grid { Width = 46, Height = 46 };
            grid.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(style.name) ? "?" : style.name.Substring(0, 1).ToUpperInvariant(),
                FontFamily = Ui.Font("FontHeader"),
                FontSize = 18,
                Foreground = Ui.Brush("Line"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            var image = new Image { Stretch = Stretch.Uniform };
            grid.Children.Add(image);
            LoadIcon(image, style.iconPath);

            var border = new Border
            {
                Child = grid,
                Margin = new Thickness(0, 0, 8, 8),
                Background = Ui.Brush("BgPanel"),
                BorderBrush = Ui.Brush(selected ? "Gold1" : "Line"),
                BorderThickness = new Thickness(selected ? 2 : 1),
                CornerRadius = new CornerRadius(2),
                Cursor = Cursors.Hand,
                ToolTip = style.name
            };
            border.MouseLeftButtonUp += (s, e) => SelectStyle(style.id, isPrimary);
            return border;
        }

        private UIElement RuneTile(int perkId, bool selected, Action onClick)
        {
            var grid = new Grid { Width = 46, Height = 46 };
            grid.Children.Add(new TextBlock
            {
                Text = (Data.runeNameById(perkId) ?? "?").Substring(0, 1).ToUpperInvariant(),
                FontFamily = Ui.Font("FontHeader"),
                FontSize = 18,
                Foreground = Ui.Brush("Line"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
            var image = new Image { Stretch = Stretch.UniformToFill, Opacity = selected ? 1 : 0.45 };
            grid.Children.Add(image);
            LoadIcon(image, Data.runeIconById(perkId));

            var border = new Border
            {
                Child = grid,
                Margin = new Thickness(0, 0, 8, 0),
                Background = Ui.Brush("BgPanel"),
                BorderBrush = Ui.Brush(selected ? "Gold1" : "Line"),
                BorderThickness = new Thickness(selected ? 2 : 1),
                CornerRadius = new CornerRadius(2),
                Cursor = Cursors.Hand,
                ToolTip = Data.runeNameById(perkId)
            };
            border.MouseLeftButtonUp += (s, e) => onClick();
            return border;
        }

        private static void LoadIcon(Image image, string assetPath)
        {
            if (string.IsNullOrWhiteSpace(assetPath))
            {
                return;
            }

            var cached = Icons.GetCached(assetPath);
            if (cached != null)
            {
                image.Source = cached;
                return;
            }

            Task.Run(() =>
            {
                var icon = Icons.Get(assetPath);
                if (icon != null)
                {
                    image.Dispatcher.BeginInvoke(new Action(() => image.Source = icon));
                }
            });
        }

        // ------------------------------------------------------------------
        // Selection
        // ------------------------------------------------------------------
        private IEnumerable<runeStyle> GetSecondaryCandidates()
        {
            var primary = Data.runeStyleById(primaryStyleId);
            if (primary == null)
            {
                return Data.runeStyles;
            }

            var candidates = primary.allowedSubStyles
                .Select(Data.runeStyleById)
                .Where(s => s != null)
                .ToList();

            return candidates.Any() ? candidates : Data.runeStyles.Where(s => s.id != primaryStyleId);
        }

        private void SelectStyle(int styleId, bool isPrimary)
        {
            if (isPrimary)
            {
                if (primaryStyleId == styleId)
                {
                    return;
                }

                primaryStyleId = styleId;
                Array.Clear(primaryPicks, 0, primaryPicks.Length);

                var primary = Data.runeStyleById(primaryStyleId);
                if (subStyleId == primaryStyleId || (primary != null && !primary.allowedSubStyles.Contains(subStyleId)))
                {
                    subStyleId = primary?.defaultSubStyle ?? 0;
                    Array.Clear(secondaryPicks, 0, secondaryPicks.Length);
                }
            }
            else
            {
                if (subStyleId == styleId)
                {
                    return;
                }

                subStyleId = styleId;
                Array.Clear(secondaryPicks, 0, secondaryPicks.Length);
            }

            Sounds.Rune();
            Render();
        }

        private void SelectRune(bool isPrimary, int rowIndex, int perkId)
        {
            if (isPrimary)
            {
                primaryPicks[rowIndex] = primaryPicks[rowIndex] == perkId ? 0 : perkId;
            }
            else if (secondaryPicks[rowIndex] == perkId)
            {
                secondaryPicks[rowIndex] = 0;
            }
            else if (secondaryPicks.Count(x => x > 0) < 2)
            {
                secondaryPicks[rowIndex] = perkId;
            }
            else
            {
                // Already two secondary runes chosen - deselect one first.
                return;
            }

            if (isPrimary && rowIndex == KeystoneIndex && primaryPicks[KeystoneIndex] == perkId)
            {
                Sounds.Keystone(perkId);
            }
            else
            {
                Sounds.Rune();
            }

            Render();
        }

        // ------------------------------------------------------------------
        // Window events
        // ------------------------------------------------------------------
        private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            pageName = nameBox.Text;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            Array.Clear(primaryPicks, 0, primaryPicks.Length);
            Array.Clear(secondaryPicks, 0, secondaryPicks.Length);
            Array.Clear(statPicks, 0, statPicks.Length);
            FillDefaults();
            Render();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string error = Validate();
            if (error != null)
            {
                MessageBox.Show(error, Strings.Get("rune_page").Trim(), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var ids = new List<int> { primaryPicks[0], primaryPicks[1], primaryPicks[2], primaryPicks[3] };
            ids.AddRange(secondaryPicks.Where(x => x > 0));
            ids.AddRange(statPicks);

            Result = new RuneMakerResult
            {
                Name = string.IsNullOrWhiteSpace(pageName) ? Data.runeStyleById(primaryStyleId)?.name ?? Strings.Get("rune_page_default_name") : pageName.Trim(),
                Spec = new RuneSpec
                {
                    PrimaryStyleId = primaryStyleId,
                    SubStyleId = subStyleId,
                    PerkIds = ids.ToArray()
                }
            };
            DialogResult = true;
        }

        private string Validate()
        {
            if (Data.runeStyleById(primaryStyleId) == null)
            {
                return Strings.Get("rune_err_primary");
            }
            if (Data.runeStyleById(subStyleId) == null)
            {
                return Strings.Get("rune_err_secondary");
            }
            if (primaryPicks[KeystoneIndex] == 0)
            {
                return Strings.Get("rune_err_keystone");
            }
            if (primaryPicks[1] == 0 || primaryPicks[2] == 0 || primaryPicks[3] == 0)
            {
                return Strings.Get("rune_err_primary_rows");
            }
            if (secondaryPicks.Count(x => x > 0) < 2)
            {
                return Strings.Get("rune_err_secondary_rows");
            }
            if (statPicks.Any(x => x == 0))
            {
                return Strings.Get("rune_err_stats");
            }
            return null;
        }
    }
}
