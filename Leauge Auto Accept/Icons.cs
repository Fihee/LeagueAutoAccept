using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// Loads and caches image assets (champion square portraits, summoner spell icons,
    /// rune style icons) straight from the running League client's local asset server.
    /// Thread-safe; returned bitmaps are frozen so they can be created off the UI thread.
    /// </summary>
    internal static class Icons
    {
        private static readonly NLog.ILogger Log = NLog.LogManager.GetCurrentClassLogger();
        private static readonly Dictionary<string, BitmapImage> Cache = new Dictionary<string, BitmapImage>();
        private static readonly object CacheLock = new object();

        /// <summary>
        /// Returns a cached bitmap for the given LCU asset path, fetching it on first use.
        /// Returns null when the client is unavailable or the asset cannot be loaded.
        /// </summary>
        public static BitmapImage Get(string lcuAssetPath)
        {
            if (string.IsNullOrWhiteSpace(lcuAssetPath))
            {
                return null;
            }

            lock (CacheLock)
            {
                if (Cache.TryGetValue(lcuAssetPath, out var cached))
                {
                    return cached;
                }
            }

            var image = Load(lcuAssetPath);

            // Only cache successful loads so a transient failure can be retried later.
            if (image != null)
            {
                lock (CacheLock)
                {
                    Cache[lcuAssetPath] = image;
                }
            }

            return image;
        }

        /// <summary>Returns a cached bitmap only if it has already been loaded.</summary>
        public static BitmapImage GetCached(string lcuAssetPath)
        {
            if (string.IsNullOrWhiteSpace(lcuAssetPath))
            {
                return null;
            }

            lock (CacheLock)
            {
                return Cache.TryGetValue(lcuAssetPath, out var cached) ? cached : null;
            }
        }

        /// <summary>Loads an asset without keeping it in the cache (large or rarely needed artwork).</summary>
        public static BitmapImage Load(string lcuAssetPath)
        {
            try
            {
                // Prefer the copy on disk, then the local LCU asset server, and fall back to the
                // public CommunityDragon mirror so icons also work with the client closed.
                //
                // The client's local asset server does NOT serve rune/perk artwork: it answers
                // those paths with 404 after roughly a second and handles them one at a time, so
                // routing rune icons through it makes the rune maker take minutes to populate.
                // Fetch rune art straight from CommunityDragon; champion squares and summoner
                // spell icons ARE served locally and load instantly.
                byte[] bytes = null;

                // Some artworks (e.g. role/position icons) only live on CommunityDragon and are
                // addressed by absolute URL, so fetch those directly instead of via the LCU server.
                if (lcuAssetPath.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    bytes = Cdn.GetBytes(lcuAssetPath);
                }
                else if ((bytes = Cdn.GetLocal(Cdn.AssetUrl(lcuAssetPath))) == null)
                {
                    bool servedLocally = !lcuAssetPath.Contains("/perk-images/", StringComparison.OrdinalIgnoreCase);
                    if (servedLocally && LCU.isLeagueOpen)
                    {
                        bytes = LCU.clientRequestBytes("GET", lcuAssetPath.TrimStart('/'));
                    }

                    if (bytes == null || bytes.Length == 0)
                    {
                        bytes = Cdn.GetBytes(Cdn.AssetUrl(lcuAssetPath));
                    }
                }

                if (bytes == null || bytes.Length == 0)
                {
                    return null;
                }

                // Note: do NOT set CreateOptions = IgnoreImageCache here. With StreamSource
                // (no UriSource) WPF's BitmapImage.FinalizeCreation() then calls
                // ImagingCache.RemoveFromCache(null, ...) which throws ArgumentNullException.
                using var stream = new MemoryStream(bytes);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                if (lcuAssetPath.Contains("splash_tile", StringComparison.OrdinalIgnoreCase))
                {
                    // Skin tiles are 380px but shown at 88px; keep the cache small.
                    bitmap.DecodePixelWidth = 176;
                }
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Failed to load icon asset {0}", lcuAssetPath);
                return null;
            }
        }
    }
}
