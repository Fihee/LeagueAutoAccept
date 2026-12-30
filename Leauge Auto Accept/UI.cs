using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leauge_Auto_Accept
{
    /// <summary>Shared helpers for building the League-styled screens in code.</summary>
    internal static class Ui
    {
        public static object Res(string key) => Application.Current.TryFindResource(key);
        public static Brush Brush(string key) => (Brush)Res(key);
        public static FontFamily Font(string key) => (FontFamily)Res(key);
        public static Style StyleOf(string key) => (Style)Res(key);

        // ------------------------------------------------------------------
        // Text
        // ------------------------------------------------------------------
        /// <summary>Page heading with an optional subtitle.</summary>
        public static UIElement PageHeader(string title, string subtitle = null)
        {
            var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 20) };
            stack.Children.Add(new TextBlock
            {
                Text = title,
                Style = StyleOf("HeaderText"),
                FontSize = 28,
                Foreground = Brush("Gold3")
            });
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    Style = StyleOf("MutedText"),
                    FontSize = 13,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 6, 0, 0)
                });
            }
            return stack;
        }

        public static TextBlock Muted(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontFamily = Font("FontBody"),
                FontSize = 12,
                Foreground = Brush("Grey"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 12)
            };
        }

        public static TextBlock Value(string text)
        {
            return new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(text) ? "—" : text,
                FontFamily = Font("FontBody"),
                FontSize = 13,
                Foreground = Brush("Gold3"),
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
        }

        // ------------------------------------------------------------------
        // Layout
        // ------------------------------------------------------------------
        public static Border Card(string title, params UIElement[] rows)
        {
            var panel = new StackPanel();
            if (!string.IsNullOrEmpty(title))
            {
                panel.Children.Add(new TextBlock
                {
                    Text = title,
                    FontFamily = Font("FontHeader"),
                    FontSize = 18,
                    Foreground = Brush("Gold1"),
                    Margin = new Thickness(0, 0, 0, 10)
                });
            }

            foreach (var row in rows)
            {
                if (row != null)
                {
                    panel.Children.Add(row);
                }
            }

            return new Border
            {
                Style = StyleOf("HexCard"),
                Margin = new Thickness(0, 0, 0, 18),
                Child = panel
            };
        }

        /// <summary>Darkens artwork from one side so the text on it stays readable.</summary>
        public static Border Shade(Point from, Point to, double strength, double reach)
        {
            Color color = ((SolidColorBrush)Brush("BgDeep")).Color;
            var dark = Color.FromArgb((byte)(strength * 255), color.R, color.G, color.B);
            var clear = Color.FromArgb(0, color.R, color.G, color.B);
            var brush = new LinearGradientBrush { StartPoint = from, EndPoint = to };
            brush.GradientStops.Add(new GradientStop(dark, 0));
            brush.GradientStops.Add(new GradientStop(clear, reach));
            return new Border { Background = brush, IsHitTestVisible = false };
        }

        /// <summary>
        /// Loading-screen art as League shows it: the whole picture, centred, fading out at its foot.
        /// Filling the space instead would cut the champion off at the sides.
        /// </summary>
        public static Grid LoadingArt(Image image)
        {
            image.Stretch = Stretch.Uniform;
            var art = new Grid { VerticalAlignment = VerticalAlignment.Top };
            art.Children.Add(image);
            var fade = Shade(new Point(0, 1), new Point(0, 0), 1, 0.35);
            fade.Margin = new Thickness(0, 0, 0, -1);
            art.Children.Add(fade);
            return art;
        }

        public static Grid Row(string label, UIElement control) => Row(label, control, 290);

        public static Grid Row(string label, UIElement control, double labelWidth)
        {
            var grid = new Grid { Margin = new Thickness(0, 6, 0, 6) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(labelWidth) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var text = new TextBlock
            {
                Text = label,
                FontFamily = Font("FontBody"),
                FontSize = 13,
                Foreground = Brush("Gold3"),
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 14, 0)
            };
            Grid.SetColumn(text, 0);
            grid.Children.Add(text);

            control.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            control.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            Grid.SetColumn(control, 1);
            grid.Children.Add(control);

            return grid;
        }

        public static Grid ToggleRow(string title, string description, ToggleButton toggle)
        {
            var grid = new Grid { Margin = new Thickness(0, 9, 0, 9) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontFamily = Font("FontBody"),
                FontSize = 14,
                Foreground = Brush("Gold3")
            });
            if (!string.IsNullOrWhiteSpace(description))
            {
                stack.Children.Add(new TextBlock
                {
                    Text = description,
                    FontFamily = Font("FontBody"),
                    FontSize = 12.5,
                    Foreground = Brush("Grey"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 3, 0, 0)
                });
            }
            Grid.SetColumn(stack, 0);
            grid.Children.Add(stack);

            System.Windows.Automation.AutomationProperties.SetName(toggle, title);
            toggle.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(toggle, 1);
            grid.Children.Add(toggle);

            return grid;
        }

        // ------------------------------------------------------------------
        // Controls
        // ------------------------------------------------------------------
        public static ToggleButton Switch(bool value)
        {
            var toggle = new ToggleButton { Style = StyleOf("SwitchToggle"), IsChecked = value };
            toggle.Click += (s, e) =>
            {
                if (toggle.Template.FindName("thumb", toggle) is UIElement thumb)
                {
                    Motion.Slide(thumb, toggle.IsChecked == true ? -24 : 24, 0);
                }
            };
            return toggle;
        }

        /// <summary>The sound volume: heard and applied while it moves, saved when it is let go.</summary>
        public static UIElement VolumeSlider()
        {
            var percent = new TextBlock { Style = StyleOf("BodyText"), Width = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var slider = new Slider { Style = StyleOf("DarkSlider"), Maximum = 100, SmallChange = 5, LargeChange = 10, Value = Settings.soundVolume };
            System.Windows.Automation.AutomationProperties.SetName(slider, Strings.Get("volume"));

            void Show() => percent.Text = Settings.soundVolume + "%";
            void Commit()
            {
                if (Settings.saveSettings)
                {
                    Settings.settingsSave();
                }
                Sounds.Click();
            }

            Show();
            slider.ValueChanged += (s, e) =>
            {
                Settings.soundVolume = (int)Math.Round(slider.Value);
                Sounds.ApplyVolume();
                Show();
                if (!slider.IsMouseCaptureWithin)
                {
                    Commit();
                }
            };
            slider.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((s, e) => Commit()));

            var row = new StackPanel { Orientation = Orientation.Horizontal };
            slider.Width = 290;
            row.Children.Add(slider);
            row.Children.Add(percent);
            return row;
        }

        /// <summary>
        /// A button showing the current choice; clicking it opens a picker. While something is chosen
        /// it carries a small remove button, except as an icon only: that has no room for one.
        /// </summary>
        public static Button PickerBtn(string name, string assetPath, Action onClick, Action onClear = null, bool iconOnly = false)
        {
            var button = new Button { Style = StyleOf("PickerButton") };
            if (iconOnly)
            {
                // The icon fills the button up to its frame.
                button.Padding = new Thickness(0);
            }

            var stack = new DockPanel();

            // Framed thumbnail with a text placeholder that shows until the icon loads.
            double size = iconOnly ? 60 : 44;
            var thumb = new Grid { Width = size, Height = size, Margin = new Thickness(0, 0, iconOnly ? 0 : 12, 0) };
            thumb.Children.Add(new Border
            {
                Background = Brush("BgPanel"),
                BorderBrush = Brush("Line"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(2)
            });
            thumb.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(name) ? "+" : name.Substring(0, 1).ToUpperInvariant(),
                FontFamily = Font("FontHeader"),
                FontSize = 20,
                Foreground = Brush("Gold1"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            var image = new Image { Stretch = Stretch.UniformToFill };
            thumb.Children.Add(image);
            stack.Children.Add(thumb);

            if (!string.IsNullOrWhiteSpace(name) && onClear != null)
            {
                var clear = ClearButton(name, onClear);
                DockPanel.SetDock(clear, Dock.Right);
                stack.Children.Add(clear);
            }

            string text = string.IsNullOrWhiteSpace(name) ? Strings.Get("not_set") : name;
            if (iconOnly)
            {
                button.ToolTip = text;
            }
            else
            {
                stack.Children.Add(new TextBlock
                {
                    Text = text,
                    FontFamily = Font("FontBody"),
                    FontSize = 14,
                    Foreground = Brush(string.IsNullOrWhiteSpace(name) ? "Grey" : "Gold3"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }

            LoadIconAsync(image, assetPath);

            button.Content = stack;
            if (onClick != null)
            {
                button.Click += (s, e) => onClick();
            }
            return button;
        }

        public static Button ClearButton(string name, Action onClear)
        {
            string label = Strings.Get("remove") + ": " + name;
            var clear = new Button
            {
                Content = "\uE711",
                Style = StyleOf("ChromeButton"),
                Width = 28,
                Height = 28,
                ToolTip = label
            };
            System.Windows.Automation.AutomationProperties.SetName(clear, label);
            clear.Click += (s, e) =>
            {
                // It sits inside the picker button, which must not open as well.
                e.Handled = true;
                onClear();
            };
            return clear;
        }

        /// <summary>
        /// Loads an icon off the UI thread (cached in <see cref="Icons"/>) and applies it when ready;
        /// the fallback is only used when the icon cannot be loaded.
        /// </summary>
        public static void LoadIconAsync(Image image, string assetPath, string fallbackPath = null)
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
                var icon = Icons.Get(assetPath) ?? Icons.Get(fallbackPath);
                if (icon != null)
                {
                    image.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        image.Source = icon;
                        Motion.Fade(image, 0, 1, 250);
                    }));
                }
            });
        }

        public static TextBox DarkInput(string text)
        {
            return new TextBox { Style = StyleOf("DarkTextBox"), Text = text ?? "" };
        }

        /// <summary>A time input with separate minutes and seconds boxes (stored in milliseconds).</summary>
        public static UIElement TimeInput(int item)
        {
            bool updating = false;
            var minutes = NumberBox(72, 5);
            var seconds = NumberBox(52, 2);
            System.Windows.Automation.AutomationProperties.SetName(minutes, Strings.Get("unit_minutes"));
            System.Windows.Automation.AutomationProperties.SetName(seconds, Strings.Get("unit_seconds"));

            void Apply()
            {
                if (updating)
                {
                    return;
                }

                int.TryParse(minutes.Text, out int m);
                int.TryParse(seconds.Text, out int s);
                Settings.setDelay(item, (int)Math.Min((m * 60L + s) * 1000, 999999999));
            }

            void ShowValue()
            {
                updating = true;
                int totalSeconds = Settings.getDelay(item) / 1000;
                minutes.Text = (totalSeconds / 60).ToString();
                seconds.Text = (totalSeconds % 60).ToString();
                updating = false;
            }

            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            void Add(TextBox box, string unit)
            {
                box.TextChanged += (s, e) => Apply();
                // Tidy up once the user leaves the box: 90 sec becomes 1 min 30 sec, empty becomes 0.
                box.LostKeyboardFocus += (s, e) => ShowValue();
                panel.Children.Add(box);
                panel.Children.Add(new TextBlock
                {
                    Text = unit,
                    Style = StyleOf("MutedText"),
                    FontSize = 13,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(8, 0, 18, 0)
                });
            }

            ShowValue();
            Add(minutes, Strings.Get("unit_minutes_short"));
            Add(seconds, Strings.Get("unit_seconds_short"));
            return panel;
        }

        private static TextBox NumberBox(double width, int maxLength)
        {
            var box = new TextBox
            {
                Style = StyleOf("DarkTextBox"),
                Width = width,
                MaxLength = maxLength,
                TextAlignment = TextAlignment.Right
            };
            box.PreviewTextInput += (s, e) =>
            {
                e.Handled = !e.Text.All(char.IsDigit);
            };
            return box;
        }

        // ------------------------------------------------------------------
        // Pickers
        // ------------------------------------------------------------------
        public static PickerItem PickChampion(string title, bool ban = false)
        {
            if (!Data.champsSorted.Any())
            {
                Data.loadChampionsList();
            }
            var picked = Pick(title, Data.champsSorted.Select(c => new PickerItem
            {
                Name = c.name,
                Id = c.id,
                AssetPath = c.portrait,
                Lanes = ChampionLanes.Get(c.id)
            }), showLaneFilter: true);

            if (picked != null)
            {
                if (ban)
                {
                    Sounds.Ban(picked.Id);
                }
                else
                {
                    Sounds.Pick(picked.Id);
                }
            }
            return picked;
        }

        /// <summary>
        /// Lets the user choose one of the given spells. When <paramref name="canRemove"/> is set the
        /// result can also be an item with id "0": no spell.
        /// </summary>
        public static PickerItem PickSpell(string title, Func<spellList, bool> available, bool canRemove)
        {
            if (!Data.spellsSorted.Any())
            {
                Data.loadSpellsList();
            }
            var picked = Pick(title, Data.spellsSorted.Where(available).Select(s => new PickerItem
            {
                Name = s.name,
                Id = s.id,
                AssetPath = s.iconPath
            }), showLaneFilter: false, canRemove);

            if (picked != null && picked.Id != "0")
            {
                Sounds.Spell(picked.Id);
            }
            return picked;
        }

        private static PickerItem Pick(string title, IEnumerable<PickerItem> items, bool showLaneFilter, bool canRemove = false)
        {
            var window = new PickerWindow(title, items.ToList(), showLaneFilter, canRemove)
            {
                Owner = Application.Current.MainWindow
            };
            return window.ShowDialog() == true ? window.Result : null;
        }
    }
}
