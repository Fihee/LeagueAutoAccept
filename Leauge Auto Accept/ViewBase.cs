using System.Windows;
using System.Windows.Controls;

namespace Leauge_Auto_Accept
{
    /// <summary>Base for the main content screens. Provides a scrollable vertical host.</summary>
    internal abstract class ViewBase : UserControl
    {
        protected readonly StackPanel Root = new StackPanel { MaxWidth = 820, Margin = new Thickness(32, 26, 32, 26) };

        /// <summary>The control a tour step highlights on this page, or null for the page itself.</summary>
        public virtual FrameworkElement TourTarget(string step) => null;

        protected ViewBase()
        {
            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = Root
            };
            // Balance the scrollbar on the left so pages with and without one line up.
            scroll.ScrollChanged += (s, e) =>
            {
                double bar = scroll.ComputedVerticalScrollBarVisibility == Visibility.Visible ? scroll.ActualWidth - scroll.ViewportWidth : 0;
                Root.Margin = new Thickness(32 + bar, 26, 32, 26);
            };
            Content = scroll;
            Background = Ui.Brush("BgDeep");
        }
    }
}
