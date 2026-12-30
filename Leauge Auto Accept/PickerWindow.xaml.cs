using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Leauge_Auto_Accept
{
    public partial class PickerWindow : Window
    {
        private readonly List<PickerItem> allItems;
        private readonly CancellationTokenSource cts = new CancellationTokenSource();
        private readonly List<(Button Button, string Lane)> laneButtons = new();
        private string selectedLane;

        /// <summary>The chosen item, or null when the dialog was cancelled.</summary>
        public PickerItem Result { get; private set; }

        public PickerWindow(string title, IEnumerable<PickerItem> items, bool showLaneFilter = true, bool canRemove = false)
        {
            InitializeComponent();

            titleText.Text = title;
            searchLabel.Text = Strings.Get("search_label");

            removeButton.Content = Strings.Get("remove");
            removeButton.Visibility = canRemove ? Visibility.Visible : Visibility.Collapsed;

            allItems = items?.ToList() ?? new List<PickerItem>();
            BuildLaneFilter(showLaneFilter);
            ApplyFilter();

            Loaded += (s, e) =>
            {
                searchBox.Focus();
                StartIconLoading();
            };
            Closed += (s, e) => cts.Cancel();
        }

        /// <summary>
        /// Warm the icon cache for every tile in parallel (a handful at a time) instead of one
        /// asset after another, then apply them in a single dispatcher pass. Sequential loading
        /// was the main reason the grid took a long time to fill in.
        /// </summary>
        private void StartIconLoading()
        {
            var token = cts.Token;
            Task.Run(() =>
            {
                var pending = allItems
                    .Where(i => i.Icon == null && !string.IsNullOrWhiteSpace(i.AssetPath))
                    .ToList();

                if (pending.Count == 0)
                {
                    return;
                }

                try
                {
                    Parallel.ForEach(pending,
                        new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = token },
                        item => Icons.Get(item.AssetPath));
                }
                catch (OperationCanceledException)
                {
                }

                if (token.IsCancellationRequested)
                {
                    return;
                }

                Dispatcher.Invoke(() =>
                {
                    foreach (var item in pending)
                    {
                        var image = Icons.GetCached(item.AssetPath);
                        if (image != null && item.Icon == null)
                        {
                            item.Icon = image;
                        }
                    }
                });
            }, token);
        }

        private void BuildLaneFilter(bool show)
        {
            if (!show)
            {
                lanePanel.Visibility = Visibility.Collapsed;
                return;
            }

            AddLaneButton(Strings.Get("lane_all"), null);
            AddLaneButton(Strings.Get("lane_top"), "top");
            AddLaneButton(Strings.Get("lane_jungle"), "jungle");
            AddLaneButton(Strings.Get("lane_mid"), "mid");
            AddLaneButton(Strings.Get("lane_adc"), "adc");
            AddLaneButton(Strings.Get("lane_support"), "support");
            UpdateLaneVisuals();
        }

        private void AddLaneButton(string label, string lane)
        {
            var button = new Button
            {
                Content = label,
                Style = (Style)FindResource("SegmentButton"),
                Margin = new Thickness(0, 0, 6, 0),
                Padding = new Thickness(14, 5, 14, 5),
                MinWidth = 62
            };
            button.Click += (s, e) =>
            {
                selectedLane = lane;
                UpdateLaneVisuals();
                ApplyFilter();
            };
            lanePanel.Children.Add(button);
            laneButtons.Add((button, lane));
        }

        private void UpdateLaneVisuals()
        {
            foreach (var (button, lane) in laneButtons)
            {
                button.Tag = lane == selectedLane ? "active" : null;
            }
        }

        private void ApplyFilter()
        {
            string query = searchBox?.Text?.Trim() ?? string.Empty;

            IEnumerable<PickerItem> items = allItems.Where(i => i.MatchesLane(selectedLane));
            if (query.Length > 0)
            {
                items = items.Where(i => i.Name != null && i.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            var filtered = items.ToList();
            itemList.ItemsSource = filtered;

            bool isEmpty = filtered.Count == 0;
            emptyText.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
            emptyText.Text = allItems.Count == 0
                ? Strings.Get("league_client_not_found")
                : Strings.Get("no_matches");
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void ItemList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Filtering clears the selection; only a new choice makes a sound.
            if (e.AddedItems.Count > 0)
            {
                Sounds.Tile();
            }
        }

        private void ItemList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            Accept();
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            Accept();
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            Result = new PickerItem { Name = "Unselected", Id = "0" };
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void Accept()
        {
            if (itemList.SelectedItem is PickerItem item)
            {
                Result = item;
                DialogResult = true;
            }
        }
    }
}
