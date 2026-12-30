using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// Short, one-shot animations that answer something the user did or that just changed. Nothing
    /// loops, so an idle window costs nothing, and all of it is off in
    /// compatibility mode or when Windows animations are off.
    /// </summary>
    internal static class Motion
    {
        public static bool Enabled => !Settings.compatibilityMode && SystemParameters.ClientAreaAnimation;

        /// <summary>Fades every window in as it opens.</summary>
        public static void Initialize()
        {
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, e) =>
            {
                if (s is Window { Content: UIElement content })
                {
                    SlideIn(content, 0, 10);
                }
            }));
        }

        private static DoubleAnimation Ease(double? from, double to, int milliseconds) => new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = TimeSpan.FromMilliseconds(milliseconds),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        /// <summary>Fades the element in while it moves from the given offset into place.</summary>
        public static void SlideIn(UIElement element, double x, double y)
        {
            if (Enabled)
            {
                Fade(element, 0, 1, 250);
                Slide(element, x, y);
            }
        }

        /// <summary>Moves the element from the given offset into place.</summary>
        public static void Slide(UIElement element, double x, double y)
        {
            if (!Enabled)
            {
                return;
            }

            var offset = new TranslateTransform();
            element.RenderTransform = offset;
            offset.BeginAnimation(TranslateTransform.XProperty, Ease(x, 0, 250));
            offset.BeginAnimation(TranslateTransform.YProperty, Ease(y, 0, 250));
        }

        public static void Fade(UIElement element, double from, double to, int milliseconds)
        {
            if (Enabled)
            {
                element.BeginAnimation(UIElement.OpacityProperty, Ease(from, to, milliseconds));
            }
        }

        /// <summary>Scales the element around its centre; without a start it continues from the current size.</summary>
        public static void Zoom(UIElement element, double? from, double to, int milliseconds, bool vertical = true)
        {
            if (!Enabled)
            {
                return;
            }

            if (element.RenderTransform is not ScaleTransform { IsFrozen: false } scale)
            {
                element.RenderTransformOrigin = new Point(0.5, 0.5);
                element.RenderTransform = scale = new ScaleTransform();
            }

            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Ease(from, to, milliseconds));
            if (vertical)
            {
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, Ease(from, to, milliseconds));
            }
        }
    }
}
