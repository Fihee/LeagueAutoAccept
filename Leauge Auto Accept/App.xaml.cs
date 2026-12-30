using System;
using System.Threading;
using System.Windows;

namespace Leauge_Auto_Accept
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            Strings.LoadLanguages();
            Settings.loadSettings();
            Settings.ensureJungleSmite();
            Strings.CurrentLanguage = Settings.currentLanguage;
            Updater.initialize();

            // Keep the Run entry pointing at the current executable if the user enabled it.
            if (Settings.startWithWindows)
            {
                Settings.ApplyWindowsStartup();
            }

            // Launched by the Windows startup entry: wait quietly in the taskbar until the
            // League client opens (the "auto-open with League" setting brings the window up).
            bool startMinimized = false;
            foreach (string arg in e.Args)
            {
                if (string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase))
                {
                    startMinimized = true;
                }
            }

            Sounds.Initialize();
            Motion.Initialize();

            var window = new MainWindow();
            MainWindow = window;
            window.StateChanged += (s, args) =>
            {
                if (window.WindowState == WindowState.Minimized)
                {
                    System.Threading.Tasks.Task.Run(TrimWorkingSet);
                }
            };
            window.Show();
            if (startMinimized)
            {
                window.WindowState = WindowState.Minimized;
            }

            // Background workers (LCU connection watcher + auto accept loop)
            new Thread(LCU.CheckIfLeagueClientIsOpenTask) { IsBackground = true, Name = "LCU-Watcher" }.Start();
            new Thread(MainLogic.acceptQueue) { IsBackground = true, Name = "AutoAccept" }.Start();

            // Preload champion/spell/rune data so the pickers and rune maker are populated
            // (and show icons) even when the League client is not running - Data falls back
            // to CommunityDragon.
            new Thread(() =>
            {
                Thread.Sleep(1000);
                Data.loadChampionsList();
                Data.loadSpellsList();
                Data.loadRuneStyles();

                // Refresh the visible screens so champion/spell icons appear once loaded.
                window.Dispatcher.Invoke(window.RefreshAllViews);

                Sounds.Preload();
                ImageDownload.Run();
                Data.preloadRuneIcons();

                // Hand back the memory the initial load touched but no longer needs.
                TrimWorkingSet();
            })
            { IsBackground = true, Name = "Data-Preload" }.Start();

            if (!Tour.Seen && !startMinimized)
            {
                // After the main window has drawn, so the tour opens on top of it.
                Dispatcher.BeginInvoke(() => window.StartTour(Tour.AllSteps), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            }
        }

        [System.Runtime.InteropServices.DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        /// <summary>Frees artwork and data that are no longer in use, including large leftovers.</summary>
        internal static void ReleaseMemory()
        {
            // The first pass lets closed bitmaps finalize; the second one frees and compacts.
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        }

        /// <summary>
        /// Compacts the managed heap and returns idle pages to the OS so the process does not
        /// sit on a large working set while it is only waiting for the League client.
        /// </summary>
        private static void TrimWorkingSet()
        {
            try
            {
                ReleaseMemory();

                using var process = System.Diagnostics.Process.GetCurrentProcess();
                EmptyWorkingSet(process.Handle);
            }
            catch
            {
                // Best effort: failing to trim the working set is harmless.
            }
        }
    }
}
