using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// Fetches the champion, spell, rune and role images that are not on disk yet, so later screens
    /// open at once. The first start gets everything; after that only new champions are missing.
    /// </summary>
    internal static class ImageDownload
    {
        // Enough to mean "offline" or "read-only folder" rather than a few missing images.
        private const int MaxFailures = 8;

        private static int done;
        private static int failures;

        public static int Done => done;
        public static int Total { get; private set; }
        public static bool Finished { get; private set; }
        public static bool Failed { get; private set; }

        /// <summary>Downloads what is missing. Blocks; needs the champion, spell and rune lists loaded.</summary>
        public static void Run()
        {
            var missing = ImageUrls().Where(url => !Cdn.HasLocal(url)).ToList();
            Total = missing.Count;

            Parallel.ForEach(missing, new ParallelOptions { MaxDegreeOfParallelism = 6 }, (url, loop) =>
            {
                if (Cdn.GetBytes(url) != null && Cdn.HasLocal(url))
                {
                    Interlocked.Increment(ref done);
                }
                else if (Interlocked.Increment(ref failures) >= MaxFailures)
                {
                    loop.Stop();
                }
            });

            Failed = failures >= MaxFailures || Data.champsSorted.Count == 0;
            Finished = true;
        }

        private static HashSet<string> ImageUrls()
        {
            var paths = Data.champsSorted.Select(c => c.portrait)
                .Concat(Data.champsSorted.Select(c => Cdn.LoadingArtUrl(c.id)))
                .Concat(Data.spellsSorted.Select(s => s.iconPath))
                .Concat(Data.runeIconPaths())
                .Concat(Enumerable.Range(0, Settings.RoleCount).Select(Data.roleIcon));

            return paths.Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.StartsWith("http") ? p : Cdn.AssetUrl(p))
                .ToHashSet();
        }
    }
}
