using System;
using System.IO;
using System.Net.Http;
using System.Text;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// Access to CommunityDragon's public mirror of the League client's asset tree.
    /// Used as a fallback so icons and champion/spell data are still available when the
    /// League client (and therefore the local LCU asset server) is not running.
    /// </summary>
    internal static class Cdn
    {
        private static readonly NLog.ILogger Log = NLog.LogManager.GetCurrentClassLogger();

        /// <summary>Root of the rcp-be-lol-game-data plugin mirror on CommunityDragon.</summary>
        public const string Base = "https://raw.communitydragon.org/latest/plugins/rcp-be-lol-game-data/global/default/";

        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        /// <summary>
        /// Maps an LCU asset path (e.g. <c>/lol-game-data/assets/v1/champion-icons/1.png</c>) to its
        /// CommunityDragon URL. Per the CDragon docs, <c>/lol-game-data/assets/&lt;path&gt;</c> maps to
        /// <c>.../global/default/&lt;lowercased-path&gt;</c>.
        /// </summary>
        public static string AssetUrl(string lcuAssetPath)
        {
            if (string.IsNullOrWhiteSpace(lcuAssetPath))
            {
                return null;
            }

            const string prefix = "/lol-game-data/assets/";
            string path = lcuAssetPath;
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                path = path.Substring(prefix.Length);
            }
            else
            {
                path = path.TrimStart('/');
            }

            path = path.ToLowerInvariant();
            if (path.EndsWith(".dds", StringComparison.Ordinal))
            {
                path = path.Substring(0, path.Length - 4) + ".png";
            }

            return Base + path;
        }

        /// <summary>Loading-screen artwork (308x560) for a champion, in the given skin ("0" = default).</summary>
        public static string LoadingArtUrl(string championId, string skinId = "0")
        {
            string url = "https://cdn.communitydragon.org/latest/champion/" + championId + "/portrait";
            return int.TryParse(skinId, out int id) && id > 0 ? url + "/skin/" + (id % 1000) : url;
        }

        /// <summary>
        /// Local copies of downloaded assets, next to the exe and laid out like their URLs.
        /// Delete the folder to fetch fresh artwork.
        /// </summary>
        private static readonly string LocalRoot = Path.Combine(AppContext.BaseDirectory, "Assets");

        private static string LocalPath(string url)
        {
            // Uri resolves any ".." so the result always stays inside the folder.
            var uri = new Uri(url);
            // ".../portrait" is itself a file, so skins cannot live in a folder of that name.
            string path = uri.AbsolutePath.TrimStart('/').Replace("/portrait/skin/", "/portrait-skin/");
            return Path.Combine(LocalRoot, uri.Host, path);
        }

        /// <summary>Whether a local copy of the resource exists.</summary>
        public static bool HasLocal(string url) => File.Exists(LocalPath(url));

        /// <summary>Returns the local copy of a resource, or null when there is none.</summary>
        public static byte[] GetLocal(string url)
        {
            try
            {
                string path = LocalPath(url);
                return File.Exists(path) ? File.ReadAllBytes(path) : null;
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Failed to read local copy of {0}", url);
                return null;
            }
        }

        private static void SaveLocal(string url, byte[] bytes)
        {
            try
            {
                // Write aside and move into place so a half-written file is never read.
                string path = LocalPath(url);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string partial = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(partial, bytes);
                    File.Move(partial, path, overwrite: true);
                }
                finally
                {
                    File.Delete(partial);
                }
            }
            catch (Exception ex)
            {
                // e.g. a read-only install folder: the app then just keeps downloading.
                Log.Debug(ex, "Failed to save local copy of {0}", url);
            }
        }

        /// <summary>Returns a resource from the local copies, downloading and keeping it if missing; null on failure.</summary>
        public static byte[] GetBytes(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            try
            {
                byte[] bytes = GetLocal(url);
                if (bytes == null)
                {
                    bytes = Http.GetByteArrayAsync(url).GetAwaiter().GetResult();
                    SaveLocal(url, bytes);
                }
                return bytes;
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Failed to download {0}", url);
                return null;
            }
        }

        /// <summary>
        /// Downloads a data file and returns its text, or null on failure. Goes online first so new
        /// champions show up; the local copy is only used when that fails.
        /// </summary>
        public static string GetText(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            try
            {
                byte[] bytes = Http.GetByteArrayAsync(Base + relativePath).GetAwaiter().GetResult();
                SaveLocal(Base + relativePath, bytes);
                return Encoding.UTF8.GetString(bytes);
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Failed to download {0}", relativePath);
                byte[] local = GetLocal(Base + relativePath);
                return local == null ? null : Encoding.UTF8.GetString(local);
            }
        }
    }
}
