using System;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading;
using RestSharp;

namespace Leauge_Auto_Accept
{
    internal class Updater
    {
        public static string appVersion;

        /// <summary>Raised on a background thread when the update check finishes. Args: message, updateAvailable.</summary>
        public static event Action<string, bool> UpdateCheckCompleted;

        public static void initialize()
        {
            Version appVersionTmp = Assembly.GetExecutingAssembly().GetName().Version;
            appVersion = appVersionTmp.Major + "." + appVersionTmp.Minor;

            if (!Debugger.IsAttached)
            {
                if (!Settings.disableUpdateCheck)
                {
                    var thread = new Thread(versionCheck) { IsBackground = true };
                    thread.Start();
                }
            }
        }

        /// <summary>Runs an update check on a background thread (used by the Info screen button).</summary>
        public static void checkForUpdates()
        {
            var thread = new Thread(versionCheck) { IsBackground = true };
            thread.Start();
        }

        private static void versionCheck()
        {
            string message;
            bool updateAvailable = false;

            var releaseResp = webRequest("https://api.github.com/repos/sweetriverfish/LeagueAutoAccept/releases/latest");
            if (releaseResp == null || releaseResp.IsSuccessStatusCode == false)
            {
                // Network error
                message = Strings.Get("failed_check_update") + " " + Strings.Get("disable_check_in_settings");
            }
            else
            {
                try
                {
                    var latestRelease = JsonNode.Parse(releaseResp.Content);
                    var latestTag = (string)latestRelease["tag_name"];

                    // Older releases count as up to date: this build can be ahead of the latest one.
                    if (Version.Parse(latestTag.TrimStart('v')) <= Version.Parse(appVersion))
                    {
                        message = Strings.Get("no_update_found");
                    }
                    else
                    {
                        updateAvailable = true;
                        message = string.Format(Strings.Get("current_latest_version_format"), appVersion, latestTag)
                                  + " " + Strings.Get("update_found") + " "
                                  + "github.com/sweetriverfish/LeagueAutoAccept/releases/latest";
                    }
                }
                catch
                {
                    // Default case, in case github changes the json format or something idk
                    message = Strings.Get("failed_check_update") + " " + Strings.Get("disable_check_in_settings");
                }
            }

            UpdateCheckCompleted?.Invoke(message, updateAvailable);
        }

        public static RestResponse webRequest(string url)
        {
            RestResponse resp = null;

            try
            {
                using (var client = new RestClient(configureDefaultHeaders: headers =>
                {
                    headers.Add("User-Agent", "League_Auto_Accept/" + appVersion);
                }))
                {

                    var request = new RestRequest(url)
                    {
                        Timeout = TimeSpan.FromMilliseconds(5000)
                    };

                    // Get the response
                    resp = client.ExecuteGet(request);
                    resp.ThrowIfError();
                    return resp;
                }
            }
            catch
            {
                return resp;
            }
        }
    }
}
