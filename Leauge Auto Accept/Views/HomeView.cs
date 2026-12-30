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
                IsChecked = on,
                Tag = Sounds.SilentTag
            };
            AutomationProperties.SetName(toggle, Strings.Get("enable_auto_accept"));
            // The replacement of a clicked button appears under the mouse: that is not a new hover.
            bool alreadyHovered = justToggled;
            toggle.MouseEnter += (s, e) =>
            {
                if (!alreadyHovered)
                {
                    Sounds.AcceptHover();
                }
                alreadyHovered = false;
            };
            toggle.Click += (s, e) =>
            {
                Sounds.AcceptClick();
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
        /// One role card: the champion's loading-screen art, or the role's position logo while no
        /// champion is set, above six fixed places: both spells and the rune tree, then both bans and
        /// the backup champion. Empty places stay visible so every card lines up.
        /// </summary>
        private UIElement RoleCell(int role)
        {
            string label = RoleLabel(role);
            string[] champ = Settings.roleChamp[role];
            string[] backup = Settings.roleBackupChamp[role];
            string runeId = Settings.roleChampRunes[role][1];
            bool hasChamp = champ[1] != "0";

            var art = new Grid();
            Grid splash = null;
            if (hasChamp)
            {
                var image = new Image();
                splash = Ui.LoadingArt(image);
                art.Background = Ui.Brush("BgDeep");
                Ui.LoadIconAsync(image, Cdn.LoadingArtUrl(champ[1], Settings.roleSkin[role][1]), Data.championById(champ[1])?.portrait);
                art.Children.Add(splash);
                art.Children.Add(new Rectangle { Fill = Ui.Brush("ArtFade") });
            }
            else
            {
                var logo = new Image { Width = 60, Height = 60, Opacity = 0.45, Margin = new Thickness(0, 0, 0, 40) };
                Ui.LoadIconAsync(logo, Data.roleIcon(role));
                art.Children.Add(logo);
            }

            var details = new UniformGrid
            {
                Columns = 3,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 8, 0, -6)
            };
            foreach (var (spell, key) in new[] { (Settings.roleSpell1[role], "D"), (Settings.roleSpell2[role], "F") })
            {
                details.Children.Add(Thumb(spell, Data.spellById(spell[1])?.iconPath, Strings.Get("role_spells") + " " + key));
            }
            // Without a champion its rune page is never used.
            details.Children.Add(Thumb(new[] { Settings.roleChampRunes[role][0], hasChamp ? runeId : "0" },
                RuneSpec.PrimaryStyleIcon(runeId), Strings.Get("rune_page").Trim()));
            foreach (var (ban, name) in new[] { (Settings.roleBan[role], "role_ban"), (Settings.roleBackupBan[role], "role_backup_ban") })
            {
                details.Children.Add(Thumb(ban, Data.championById(ban[1])?.portrait, Strings.Get(name), ban: true));
            }
            details.Children.Add(Thumb(backup, Data.championById(backup[1])?.portrait, Strings.Get("role_backup_champion")));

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

        /// <summary>A small framed icon for a saved choice, or an empty frame while there is none.</summary>
        private static Border Thumb(string[] slot, string assetPath, string label, bool ban = false)
        {
            bool isSet = slot[1] != "0";
            string borderBrush = ban && isSet ? "Danger" : "Line";
            var image = new Image { Stretch = Stretch.Uniform };
            Ui.LoadIconAsync(image, isSet ? assetPath : null);
            var content = new Grid();
            content.Children.Add(image);
            if (ban && isSet)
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
                Opacity = isSet ? 1 : 0.55,
                ToolTip = label + ": " + (isSet ? slot[0] : Strings.Get("not_set")),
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
