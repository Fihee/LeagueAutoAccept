using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// Modal editor for a single role slot: the champion it locks in, that champion's rune page,
    /// a backup champion and the backup's rune page. Picks are saved as soon as they are made.
    /// </summary>
    internal sealed class RoleEditorWindow : Window
    {
        private readonly int role;
        private readonly StackPanel body = new StackPanel { Margin = new Thickness(24, 18, 24, 22) };

        private RoleEditorWindow(int role, string title)
        {
            this.role = role;

            Title = title;
            Width = 680;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Ui.Brush("BgDeep");
            FontFamily = Ui.Font("FontBody");

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new Border { Background = Ui.Brush("BgSurface") };
            header.MouseLeftButtonDown += Header_MouseLeftButtonDown;

            var headerGrid = new Grid();
            headerGrid.Children.Add(new TextBlock
            {
                Text = title,
                Style = Ui.StyleOf("HeaderText"),
                FontSize = 17,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16, 0, 0, 0)
            });

            var close = new Button
            {
                Content = "\uE8BB",
                Style = Ui.StyleOf("ChromeCloseButton"),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            close.Click += (s, e) => Close();
            headerGrid.Children.Add(close);
            header.Child = headerGrid;

            Grid.SetRow(header, 0);
            root.Children.Add(header);

            Grid.SetRow(body, 1);
            root.Children.Add(body);

            Content = new Border
            {
                BorderBrush = Ui.Brush("GoldBorder"),
                BorderThickness = new Thickness(1),
                Background = Ui.Brush("BgDeep"),
                Child = root
            };

            Build();
        }

        public static void Show(int role, string title)
        {
            var window = new RoleEditorWindow(role, title)
            {
                Owner = Application.Current.MainWindow
            };
            window.ShowDialog();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Build()
        {
            body.Children.Clear();

            string runeLabel = Strings.Get("rune_page").Trim();

            body.Children.Add(Ui.Muted(Strings.Get("desc_role_editor")));

            var fields = new UniformGrid { Columns = 2, Margin = new Thickness(-8, 0, -8, 0) };
            fields.Children.Add(Field(Strings.Get("role_champion"), ChampButton(false)));
            fields.Children.Add(Field(Strings.Get("role_backup_champion"), ChampButton(true)));
            fields.Children.Add(Field(Strings.Get("role_skin"), SkinButton(false)));
            fields.Children.Add(Field(Strings.Get("role_backup_skin"), SkinButton(true)));
            fields.Children.Add(Field(runeLabel, RuneButton(false)));
            fields.Children.Add(Field(runeLabel, RuneButton(true)));
            fields.Children.Add(Field(Strings.Get("select_summoner_spell_1"), SpellButton(0)));
            fields.Children.Add(Field(Strings.Get("select_summoner_spell_2"), SpellButton(1)));
            fields.Children.Add(Field(Strings.Get("role_ban"), BanButton(false)));
            fields.Children.Add(Field(Strings.Get("role_backup_ban"), BanButton(true)));
            body.Children.Add(fields);

            var done = new Button
            {
                Content = Strings.Get("done_button"),
                Style = Ui.StyleOf("PrimaryButton"),
                MinWidth = 110,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 18, 0, 0)
            };
            done.Click += (s, e) => Close();
            body.Children.Add(done);
        }

        private static UIElement Field(string label, Button button)
        {
            System.Windows.Automation.AutomationProperties.SetName(button, label);
            var stack = new StackPanel { Margin = new Thickness(8, 6, 8, 10) };
            stack.Children.Add(new TextBlock
            {
                Text = label,
                Style = Ui.StyleOf("BodyText"),
                Foreground = Ui.Brush("Gold1"),
                Margin = new Thickness(0, 0, 0, 6)
            });
            stack.Children.Add(button);
            return stack;
        }

        private Button ChampButton(bool backup)
        {
            string[] slot = backup ? Settings.roleBackupChamp[role] : Settings.roleChamp[role];
            string name = slot[1] == "0" ? null : slot[0];

            return Ui.PickerBtn(name, Data.championById(slot[1])?.portrait, () =>
            {
                var item = Ui.PickChampion(backup ? Strings.Get("role_backup_champion") : Strings.Get("role_champion"));
                if (item != null)
                {
                    Settings.saveRoleChamp(role, backup, item.Name, item.Id);
                    Build();
                }
            });
        }

        private Button SkinButton(bool backup)
        {
            string championId = (backup ? Settings.roleBackupChamp : Settings.roleChamp)[role][1];
            string[] slot = (backup ? Settings.roleBackupSkin : Settings.roleSkin)[role];
            bool hasSkin = slot[1] != "0";

            var button = Ui.PickerBtn(hasSkin ? slot[0] : null, hasSkin ? Cdn.LoadingArtUrl(championId, slot[1]) : null, () =>
            {
                var item = Ui.PickSkin(Strings.Get(backup ? "role_backup_skin" : "role_skin"), championId);
                if (item != null)
                {
                    Settings.saveRoleSkin(role, backup, item.Name, item.Id);
                    Build();
                }
            });
            button.IsEnabled = championId != "0";
            return button;
        }

        private Button RuneButton(bool backup)
        {
            string[] slot = backup ? Settings.roleBackupChampRunes[role] : Settings.roleChampRunes[role];
            string name = slot[1] == "0" ? null : slot[0];

            return Ui.PickerBtn(name, RuneSpec.PrimaryStyleIcon(slot[1]), () =>
            {
                var result = RuneMakerWindow.Show(slot[0], slot[1]);
                if (result != null)
                {
                    Settings.saveRoleRune(role, backup, result.Name, result.Spec.Encode());
                    Build();
                }
            });
        }

        private Button BanButton(bool backup)
        {
            string[] slot = backup ? Settings.roleBackupBan[role] : Settings.roleBan[role];
            string name = slot[1] == "0" ? null : slot[0];

            return Ui.PickerBtn(name, Data.championById(slot[1])?.portrait, () =>
            {
                var item = Ui.PickChampion(backup ? Strings.Get("role_backup_ban") : Strings.Get("role_ban"), ban: true);
                if (item != null)
                {
                    Settings.saveRoleBan(role, backup, item.Name, item.Id);
                    Build();
                }
            });
        }

        private Button SpellButton(int slotIndex)
        {
            string[] slot = slotIndex == 0 ? Settings.roleSpell1[role] : Settings.roleSpell2[role];
            string name = slot[1] == "0" ? null : slot[0];
            string label = slotIndex == 0 ? Strings.Get("select_summoner_spell_1") : Strings.Get("select_summoner_spell_2");

            return Ui.PickerBtn(name, Data.spellById(slot[1])?.iconPath, () =>
            {
                var item = Ui.PickSpell(label);
                if (item != null)
                {
                    Settings.saveRoleSpell(role, slotIndex, item.Name, item.Id);
                    Build();
                }
            });
        }
    }
}
