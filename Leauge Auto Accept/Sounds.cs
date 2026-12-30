using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Leauge_Auto_Accept
{
    /// <summary>
    /// The League client's own UI sounds and champion voice lines, streamed from CommunityDragon.
    /// WPF cannot play Ogg, so each sound is decoded to WAV once and kept in the temp folder.
    /// Sounds are decoration: any failure is logged and stays silent.
    /// </summary>
    internal static class Sounds
    {
        private static readonly NLog.ILogger Log = NLog.LogManager.GetCurrentClassLogger();

        private const string Plugins = "https://raw.communitydragon.org/latest/plugins/";
        private const string ChampSelect = Plugins + "rcp-fe-lol-champ-select/global/default/sounds/";
        private const string Perks = Plugins + "rcp-fe-lol-collections/global/default/perks/audio/";

        private const string ClickUrl = ChampSelect + "sfx-uikit-generic-click-small.ogg";
        private const string TileUrl = ChampSelect + "sfx-uikit-grid-click.ogg";
        private const string LockInUrl = ChampSelect + "sfx-cs-lockin-button-click.ogg";
        private const string BanUrl = ChampSelect + "sfx-cs-draft-ban-button-click.ogg";
        private const string RuneUrl = Perks + "sfx-perks-grid-select-default.ogg";
        private const string ChromaUrl = ChampSelect + "sfx-cs-button-chromas-click.ogg";
        private const string FindMatch = Plugins + "rcp-fe-lol-parties/global/default/sfx-lobby-button-find-match-";
        private const string FindMatchHoverUrl = FindMatch + "hover.ogg";
        private const string FindMatchClickUrl = FindMatch + "click.ogg";
        // What the client plays for Yes in its own exit dialog.
        private const string ExitUrl = Plugins + "rcp-fe-lol-uikit/global/default/sfx-uikit-button-gold-click.ogg";

        /// <summary>Tag for buttons whose action plays its own sound instead of the click.</summary>
        public const string SilentTag = "silent";

        // Used on the UI thread only.
        private static readonly Dictionary<string, MediaPlayer> Effects = new Dictionary<string, MediaPlayer>();
        private static MediaPlayer voice;
        private static string wantedVoice;

        /// <summary>Gives every button, tab and switch in the app the client's click.</summary>
        public static void Initialize()
        {
            EventManager.RegisterClassHandler(typeof(ButtonBase), ButtonBase.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                // Repeat buttons are the scrollbar's page areas.
                if (s is ButtonBase button && button is not RepeatButton && !SilentTag.Equals(button.Tag))
                {
                    PlayEffect(ClickUrl);
                }
            }));
        }

        /// <summary>Fetches the common sounds up front so the first click is not late.</summary>
        public static void Preload()
        {
            foreach (string url in new[] { ClickUrl, TileUrl, LockInUrl, BanUrl, RuneUrl, ChromaUrl, FindMatchHoverUrl, FindMatchClickUrl, ExitUrl })
            {
                Fetch(url);
            }
        }

        /// <summary>Applies the volume from the settings to the sounds that are already loaded.</summary>
        public static void ApplyVolume()
        {
            foreach (var player in Effects.Values)
            {
                player.Volume = Volume;
            }
            if (voice != null)
            {
                voice.Volume = Volume;
            }
        }

        private static double Volume => Settings.soundVolume / 100.0;

        public static void Click() => PlayEffect(ClickUrl);

        public static void Tile() => PlayEffect(TileUrl);

        public static void Chroma() => PlayEffect(ChromaUrl);

        /// <summary>The auto accept button sounds like the client's Find Match button.</summary>
        public static void AcceptHover() => PlayEffect(FindMatchHoverUrl);

        public static void AcceptClick() => PlayEffect(FindMatchClickUrl);

        public static void Rune() => PlayEffect(RuneUrl);

        public static void Keystone(int perkId) => PlayEffect(Perks + "sfx-perks-lockin-keystone-" + perkId + ".ogg", RuneUrl);

        public static void Spell(string spellId) => PlayEffect(ChampSelect + "sfx-spellchoose-" + spellId + ".ogg", TileUrl);

        public static void Pick(string championId)
        {
            PlayEffect(LockInUrl);
            PlayVoice(Cdn.Base + "v1/champion-choose-vo/" + championId + ".ogg");
        }

        public static void Ban(string championId)
        {
            PlayEffect(BanUrl);
            PlayVoice(Cdn.Base + "v1/champion-ban-vo/" + championId + ".ogg");
        }

        /// <summary>Plays the exit sound; completes when it has finished, so the app can quit without cutting it off.</summary>
        public static async Task Exit()
        {
            if (Settings.soundVolume == 0)
            {
                return;
            }

            string file = await Task.Run(() => Fetch(ExitUrl));
            if (file == null)
            {
                return;
            }

            var done = new TaskCompletionSource();
            var player = Effects[ExitUrl] = Open(file);
            player.MediaEnded += (s, e) => done.TrySetResult();
            player.MediaFailed += (s, e) => done.TrySetResult();
            player.Play();
            await done.Task;
        }

        private static async void PlayEffect(string url, string fallbackUrl = null)
        {
            if (!Effects.TryGetValue(url, out var player))
            {
                string file = await Task.Run(() => Fetch(url) ?? Fetch(fallbackUrl));
                if (file == null)
                {
                    return;
                }

                // A second click may have created the player while this one was loading.
                if (!Effects.TryGetValue(url, out player))
                {
                    Effects[url] = player = Open(file);
                }
            }

            player.Position = TimeSpan.Zero;
            player.Play();
        }

        /// <summary>Only the latest voice line plays; a new one cuts off the previous.</summary>
        private static async void PlayVoice(string url)
        {
            wantedVoice = url;
            string file = await Task.Run(() => Fetch(url));
            if (file == null || wantedVoice != url)
            {
                return;
            }

            voice?.Close();
            voice = Open(file);
            voice.Play();
        }

        private static MediaPlayer Open(string file)
        {
            var player = new MediaPlayer { Volume = Volume };
            player.MediaFailed += (s, e) => Log.Debug(e.ErrorException, "Failed to play {0}", file);
            player.Open(new Uri(file));
            return player;
        }

        /// <summary>Returns the cached WAV for a sound, downloading it on first use, or null on failure.</summary>
        private static string Fetch(string url)
        {
            if (url == null)
            {
                return null;
            }

            try
            {
                string folder = Path.Combine(Path.GetTempPath(), "LeagueAutoAccept", "sounds");
                string file = Path.Combine(folder, url.Substring(Plugins.Length).Replace('/', '-') + ".wav");
                if (File.Exists(file))
                {
                    return file;
                }

                byte[] ogg = Cdn.GetBytes(url);
                if (ogg == null)
                {
                    return null;
                }

                // Write aside and move into place so a half-written file is never played.
                Directory.CreateDirectory(folder);
                string partial = Path.Combine(folder, Guid.NewGuid() + ".tmp");
                try
                {
                    File.WriteAllBytes(partial, ToWav(ogg));
                    File.Move(partial, file, overwrite: true);
                }
                finally
                {
                    File.Delete(partial);
                }
                return file;
            }
            catch (Exception ex)
            {
                Log.Debug(ex, "Failed to load sound {0}", url);
                return null;
            }
        }

        /// <summary>Decodes Ogg Vorbis into a 16-bit PCM WAV file.</summary>
        private static byte[] ToWav(byte[] ogg)
        {
            using var reader = new NVorbis.VorbisReader(new MemoryStream(ogg));
            using var pcm = new MemoryStream();
            using var samples = new BinaryWriter(pcm);

            var buffer = new float[reader.Channels * 4096];
            int count;
            while ((count = reader.ReadSamples(buffer, 0, buffer.Length)) > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    samples.Write((short)(Math.Clamp(buffer[i], -1f, 1f) * short.MaxValue));
                }
            }

            int blockAlign = reader.Channels * 2;
            using var wav = new MemoryStream();
            using var writer = new BinaryWriter(wav);
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + (int)pcm.Length);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)reader.Channels);
            writer.Write(reader.SampleRate);
            writer.Write(reader.SampleRate * blockAlign);
            writer.Write((short)blockAlign);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write((int)pcm.Length);
            pcm.WriteTo(wav);
            return wav.ToArray();
        }
    }
}
