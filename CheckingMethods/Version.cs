namespace Version
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using System.Net;
    using Clientless_login;
    using System.Runtime.InteropServices;
    using System.IO;
    using UnknownClientless;

    public class Version
    {
        public static void CheckVersion()
        {
            try
            {
                WebClient internet = new WebClient();
                //string ip = internet.DownloadString("https://api.ipify.org");
                string data = internet.DownloadString("https://www.elitepvpers.com/forum/sro-pserver-guides-releases/4562487-release-unknown-clientless-unlimited-users-one-program-2.html");
                data = System.Text.RegularExpressions.Regex.Replace(data, @"\n|\r|\t", "");
                Globals.MainWindow.Meldung("Checking version...", ConsoleColor.DarkGreen);
                System.Threading.Thread.Sleep(5000);
                string ToolVerC = "<div class=\"align-center\"><b>Current version is: " + Globals.MainWindow.AppCurrVersion + "</b></div>";

                if (!data.Contains(ToolVerC))
                {
                    Globals.MainWindow.AddExitLog("[Runtime] The version of " + Globals.MainWindow.AppName + " is old, please download the highest version.");
                    Globals.MainWindow.Meldung("The version of " + Globals.MainWindow.AppName + " is old, please download the latest version.", ConsoleColor.Cyan);
                    Globals.MainWindow.Meldung("The program will close after 10 seconds.", ConsoleColor.Red);
                    System.Threading.Thread.Sleep(10000);
                    Environment.Exit(0);
                }
                else
                {
                    Globals.MainWindow.Meldung(Globals.MainWindow.AppCurrVersion + " is the current version of " + Globals.MainWindow.AppName + ".", ConsoleColor.Green);
                }

            }
            catch
            {
                Globals.MainWindow.AddExitLog("[Runtime] Error while trying to check version, maybe because of the internet connection/host.");
                Globals.MainWindow.Meldung("Error while trying to check version, maybe because your internet connection/host.", ConsoleColor.Red);
                Globals.MainWindow.Meldung("The program will close in 10 seconds.", ConsoleColor.Red);
                System.Threading.Thread.Sleep(10000);
                Environment.Exit(0);
            }
        }
    }
}
