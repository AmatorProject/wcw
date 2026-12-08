using Newtonsoft.Json.Linq;
using System;
using System.Net;
using System.Reflection;
using System.Windows;

namespace WindowsCostumizeWizard
{
    public class UpdateChecker
    {
        private const string UpdateUrl = "https://raw.githubusercontent.com/AmatorProject/wcw/main/wcw_update.json";

        public void CheckUpdates()
        {
            string json;

            try
            {
                using (WebClient client = new WebClient())
                {
                    json = client.DownloadString(UpdateUrl);
                }
            }

            catch
            {
                return;
            }

            JObject obj;

            try
            {
                obj = JObject.Parse(json);
            }
            catch
            {
                return;
            }

            string versionStr = obj["version"]?.ToString();

            if (string.IsNullOrWhiteSpace(versionStr))
                return;

            Version current = Assembly.GetExecutingAssembly().GetName().Version;

            if (!Version.TryParse(versionStr, out Version latest))
                return;

            if (latest > current)
            {
                var win = new UpdateInfo
                {
                    Owner = Application.Current.MainWindow,
                    ShowInTaskbar = true
                };

                Application.Current.MainWindow.Closed += (s, e) =>
                {
                    win.Close();
                };

                win.Show();
            }
        }
    }
}