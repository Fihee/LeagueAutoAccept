using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Leauge_Auto_Accept
{
    internal class HomeView : ViewBase, IRefreshableView
    {
        private readonly Decorator hero = new Decorator { Margin = new Thickness(0, 0, 0, 30) };
        private UniformGrid cards;

        public HomeView()
        {
            Root.MaxWidth = 1280;
            SizeChanged += (s, e) => FitCards();
            RefreshUi();
        }

        public override FrameworkElement TourTarget(string step) => step == "accept" ? hero : cards;

        public void RefreshUi()
        {
            Root.Children.Clear();
            hero.Child = BuildAutoAccept();
            Root.Children.Add(hero);

            Root.Children.Add(new TextBlock
            {
                Text = Strings.Get("roles_title"),
                Style = Ui.StyleOf("SectionTitle"),
                FontSize = 20
            });
            var hint = Ui.Muted(Strings.Get("desc_roles_ranked"));
            hint.Margin = new Thickness(0, 4, 0, 16);
            Root.Children.Add(hint);

            // The cards carry a 6px gutter on each side; pull the row out so its edges line up.
            cards = new UniformGrid { Columns = Settings.RoleCount, Margin = new Thickness(-6, 0, -6, 0) };
            for (int role = 0; role < Settings.RoleCount; role++)
            {
                cards.Children.Add(RoleCell(role));
            }
            Root.Children.Add(cards);
            FitCards();
        }

        /// <summary>Lets the cards use the free height, within what the artwork can fill nicely.</summary>
        private void FitCards()
        {
            double free = ActualHeight - 280;
            double tallest = System.Math.Min(ActualWidth, Root.MaxWidth) / Settings.RoleCount * 2.2;
            double height = System.Math.Max(300, System.Math.Min(free, tallest));
            foreach (StackPanel cell in cards.Children)
            {
                ((Button)cell.Children[1]).Height = height;
            }
        }

        private UIElement BuildAutoAccept(bool justToggled = false)
        {
            bool on = MainLogic.isAutoAcceptOn;

            var toggle = new ToggleButton
            {
                Style = Ui.StyleOf("AutoAcceptToggle"),
                IsChecked = on
            };
            AutomationProperties.SetName(toggle, Strings.Get("enable_auto_accept"));
            toggle.Click += (s, e) =>
            {
                Settings.toggleAutoAcceptSetting();
                hero.Child = BuildAutoAccept(justToggled: true);
            };

            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock
            {
                Text = Strings.Get(on ? "auto_accept_on" : "auto_accept_off"),
                Style = Ui.StyleOf("HeaderText"),
                FontSize = 34,
                Foreground = Ui.Brush("Gold3")
            });
            text.Children.Add(new TextBlock
            {
                Text = Strings.Get(!on ? "auto_accept_off_hint"
                    : LCU.isLeagueOpen ? "auto_accept_on_hint" : "auto_accept_waiting_hint"),
                Style = Ui.StyleOf("BodyText"),
                FontSize = 14,
                Foreground = Ui.Brush("Grey"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            });

            var button = new Grid { Margin = new Thickness(0, 0, 26, 0) };
            if (justToggled)
            {
                // A single ripple leaves the button when it is switched on.
                if (on && SystemParameters.ClientAreaAnimation)
                {
                    var ripple = new Ellipse { Stroke = Ui.Brush("Success"), StrokeThickness = 3, IsHitTestVisible = false };
                    button.Children.Add(ripple);
                    Motion.Zoom(ripple, 1, 1.4, 700);
                    Motion.Fade(ripple, 0.8, 0, 700);
                }
                Motion.Zoom(toggle, 0.92, 1, 300);
                Motion.SlideIn(text, -12, 0);
                // The clicked button was replaced; keep keyboard focus on its successor.
                toggle.Loaded += (s, e) => toggle.Focus();
            }
            button.Children.Add(toggle);

            var row = new DockPanel();
            row.Children.Add(button);
            row.Children.Add(text);
            return row;
        }

        /// <summary>
        /// One role card: the champion's loading-screen art with its rune tree, backup champion
        /// and ban underneath, or the role's position logo while no champion is set.
        /// </summary>
        private UIElement RoleCell(int role)
        {
            string label = RoleLabel(role);
            string[] champ = Settings.roleChamp[role];
            string[] backup = Settings.roleBackupChamp[role];
            string[] ban = Settings.roleBan[role];
            string runeId = Settings.roleChampRunes[role][1];
            bool hasChamp = champ[1] != "0";

            var art = new Grid();
            Image splash = null;
            if (hasChamp)
            {
                // The square icon stays underneath in case the large artwork cannot be downloaded.
                art.Children.Add(Art(Data.championById(champ[1])?.portrait));
                splash = Art(Cdn.LoadingArtUrl(champ[1], Settings.roleSkin[role][1]));
                art.Children.Add(splash);
                art.Children.Add(new Rectangle { Fill = Ui.Brush("ArtFade") });
            }
            else
            {
                var logo = new Image { Width = 60, Height = 60, Opacity = 0.45, Margin = new Thickness(0, 0, 0, 40) };
                Ui.LoadIconAsync(logo, Data.roleIcon(role));
                art.Children.Add(logo);
            }

            var details = new WrapPanel { ItemHeight = 34, Margin = new Thickness(0, 8, 0, -6) };
            if (hasChamp && runeId != "0")
            {
                details.Children.Add(Thumb(RuneSpec.PrimaryStyleIcon(runeId), Strings.Get("rune_page").Trim(), "Line"));
            }
            foreach (string[] spell in new[] { Settings.roleSpell1[role], Settings.roleSpell2[role] })
            {
                if (spell[1] != "0")
                {
                    details.Children.Add(Thumb(Data.spellById(spell[1])?.iconPath, spell[0], "Line"));
                }
            }
            if (backup[1] != "0")
            {
                details.Children.Add(Thumb(Data.championById(backup[1])?.portrait,
                    Strings.Get("role_backup_champion") + ": " + backup[0], "Line"));
            }
            if (ban[1] != "0")
            {
                details.Children.Add(Thumb(Data.championById(ban[1])?.portrait,
                    Strings.Get("role_ban") + ": " + ban[0], "Danger", crossedOut: true));
            }

            var caption = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(12) };
            caption.Children.Add(new TextBlock
            {
                Text = hasChamp ? champ[0] : Strings.Get("choose_champion"),
                Style = Ui.StyleOf("SectionTitle"),
                FontSize = hasChamp ? 18 : 15,
                Foreground = Ui.Brush(hasChamp ? "Gold3" : "Gold1"),
                TextWrapping = TextWrapping.Wrap
            });
            caption.Children.Add(details);
            art.Children.Add(caption);

            var button = new Button { Style = Ui.StyleOf("RoleCard"), Content = art, Height = 300 };
            AutomationProperties.SetName(button, label + ", " + (hasChamp ? champ[0] : Strings.Get("choose_champion")));
            if (splash != null)
            {
                button.MouseEnter += (s, e) => Motion.Zoom(splash, null, 1.05, 300);
                button.MouseLeave += (s, e) => Motion.Zoom(splash, null, 1, 300);
            }
            button.Click += (s, e) =>
            {
                RoleEditorWindow.Show(role, label);
                RefreshUi();
            };

            var stack = new StackPanel { Margin = new Thickness(6, 0, 6, 0) };
            stack.Children.Add(new TextBlock
            {
                Text = label,
                Style = Ui.StyleOf("BodyText"),
                Foreground = Ui.Brush("Gold1"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                ToolTip = label,
                Margin = new Thickness(0, 0, 0, 7)
            });
            stack.Children.Add(button);
            return stack;
        }

        private static Image Art(string assetPath)
        {
            var image = new Image { Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Top };
            Ui.LoadIconAsync(image, assetPath);
            return image;
        }

        /// <summary>A small framed icon naming itself in a tooltip.</summary>
        private static Border Thumb(string assetPath, string tooltip, string borderBrush, bool crossedOut = false)
        {
            var image = new Image { Stretch = Stretch.Uniform };
            Ui.LoadIconAsync(image, assetPath);
            var content = new Grid();
            content.Children.Add(image);
            if (crossedOut)
            {
                content.Children.Add(new Line { X1 = 0, Y1 = 26, X2 = 26, Y2 = 0, Stroke = Ui.Brush(borderBrush), StrokeThickness = 2 });
            }
            return new Border
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(0, 0, 6, 6),
                Background = Ui.Brush("BgDeep"),
                BorderBrush = Ui.Brush(borderBrush),
                BorderThickness = new Thickness(1),
                ToolTip = tooltip,
                Child = content
            };
        }

        private static string RoleLabel(int role)
        {
            switch (role)
            {
                case Settings.RoleTop: return Strings.Get("lane_top");
                case Settings.RoleJungle: return Strings.Get("lane_jungle");
                case Settings.RoleMid: return Strings.Get("lane_mid");
                case Settings.RoleAdc: return Strings.Get("lane_adc");
                case Settings.RoleSupport: return Strings.Get("lane_support");
                default: return Strings.Get("role_fill");
            }
        }
    }
}
