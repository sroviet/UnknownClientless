using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SqlClient;
using Clientless_login;
using SilkroadSecurityApi;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.IO;
using System.Data;

namespace UnknownClientless
{
    public class Handler
    {
        public string AppName = "Unknown Clientless",
        AppDescription = "Unlimited Users, One Program!",
        AppCurrVersion = "1.0.3"; // Program current version
        public bool IsPremium = false;

        public Timer Ping = null, PremiumRecheck, AutoReconnect;
        public string ip, gateport, SLocale, SVersion, GlobalCode = "ITEM_MALL_GLOBAL_CHATTING";
        public bool Xtrap, AutoCreate, SQLConnectionIsFine = false, GetVersion = false, AutoReconnectingTimerFlag = false;
        public int DelayBetweenEveryConnection = 3;

        public Dictionary<int, string> EventsList = new Dictionary<int, string>(); // ID,Title
        public List<Tuple<uint, string, byte, byte, byte, byte>> ItemsData = new List<Tuple<uint, string, byte, byte, byte, byte>>();
        public List<Tuple<uint, List<string>>> SkillsData = new List<Tuple<uint, List<string>>>();
        public void Meldung(string msg, ConsoleColor color, string MeldungTitle = "Handler")
        {
            Console.ForegroundColor = color;
            Console.WriteLine("[" + MeldungTitle + "] " + msg);
            Console.ResetColor();
        }

        public void QueryExecute(string query, SqlConnection mycon)
        {
            try
            { new SqlCommand(query, mycon).ExecuteNonQuery(); }
            catch { Meldung("Error detected while executing query.", ConsoleColor.DarkYellow); }
        }

        public void UpdateTitle()
        {
            Console.Title = AppName + " | " + AppDescription + " | " + AppCurrVersion;
        }

        public void Welcome()
        {
            Console.Clear();
            UpdateTitle();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Welcome to " + AppName + ". Have fun, nigga.\n");
            Console.ResetColor();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("We wish you a great time.");
            Console.ResetColor();

            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine("\nYou are running version: " + AppCurrVersion + ".");
            Console.ResetColor();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\nThanks for using " + AppName + ". If you have any questions do not hesitate to contact me on discord (HB#9628).");
            Console.ResetColor();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("\nYou can enter the command: [/help] to show you the all commands you can use!");
            Console.ResetColor();
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine("-------------------------------------------------------------------------------");
            Console.ResetColor();
        }

        public void LoadConfiguration()
        {
            Meldung("Loading configuration...", ConsoleColor.Cyan);

            try
            {
                iniFile ini = new iniFile(".\\Configuration\\Config.ini");

                ip = ini.IniReadValue("Client Connection", "ServerIP");
                gateport = ini.IniReadValue("Client Connection", "ServerPort");
                SVersion = ini.IniReadValue("Client Connection", "ClientVersion");
                SLocale = ini.IniReadValue("Client Connection", "ServerLocale");
                Xtrap = bool.Parse(ini.IniReadValue("Client Connection", "Xtrap"));
                AutoCreate = bool.Parse(ini.IniReadValue("Client Connection", "AutoCreate"));
                DelayBetweenEveryConnection = int.Parse(ini.IniReadValue("Client Connection", "DelayBetweenEveryConnection"));
                GetVersion = true;

                Globals.UsersInformation.Clear();
                foreach (var Event in EventsList)
                {
                    string AccUsername = string.Empty, AccPassword = string.Empty, CaptchaText = string.Empty, CharacterName = string.Empty, AutoCreatePartyMatchingTitle = string.Empty, BAType = string.Empty;
                    int AutoCreatePartyMatchingMinLevel = 0, AutoCreatePartyMatchingMaxLevel = 0, AutoWalkDelay = 0, AutoWalkLength;
                    bool AutoCreatePartyMatching = false, AutoAcceptParty = false, AutoAcceptAcademy = false, AutoAcceptGuild = false, AutoAcceptUnion = false, RegisterAtBA = false, RegisterAtCTF = false, AutoCreateStall = false;
                    try
                    {
                        AccUsername = ini.IniReadValue(Event.Value, "AccUsername");
                        AccPassword = ini.IniReadValue(Event.Value, "AccPassword");
                        CaptchaText = ini.IniReadValue(Event.Value, "Captcha");
                        CharacterName = ini.IniReadValue(Event.Value, "CharacterName");
                        AutoCreatePartyMatching = bool.Parse(ini.IniReadValue(Event.Value, "AutoCreatePartyMatching"));
                        AutoCreatePartyMatchingTitle = ini.IniReadValue(Event.Value, "AutoCreatePartyMatchingPartyTitle");
                        AutoCreatePartyMatchingMinLevel = int.Parse(ini.IniReadValue(Event.Value, "AutoCreatePartyMatchingPartyMinLevel"));
                        AutoCreatePartyMatchingMaxLevel = int.Parse(ini.IniReadValue(Event.Value, "AutoCreatePartyMatchingPartyMaxLevel"));
                        AutoAcceptParty = bool.Parse(ini.IniReadValue(Event.Value, "AutoAcceptParty"));
                        AutoAcceptAcademy = bool.Parse(ini.IniReadValue(Event.Value, "AutoAcceptAcademy"));
                        AutoWalkDelay = int.Parse(ini.IniReadValue(Event.Value, "AutoWalkDelay"));
                        AutoWalkLength = int.Parse(ini.IniReadValue(Event.Value, "AutoWalkLength"));
                        AutoAcceptGuild = bool.Parse(ini.IniReadValue(Event.Value, "AutoAcceptGuild"));
                        AutoAcceptUnion = bool.Parse(ini.IniReadValue(Event.Value, "AutoAcceptUnion"));
                        RegisterAtBA = bool.Parse(ini.IniReadValue(Event.Value, "RegisterAtBA"));
                        BAType = ini.IniReadValue(Event.Value, "BAType");
                        RegisterAtCTF = bool.Parse(ini.IniReadValue(Event.Value, "RegisterAtCTF"));
                        AutoCreateStall = bool.Parse(ini.IniReadValue(Event.Value, "AutoCreateStall"));

                        Globals.UsersInformation.Add(Tuple.Create<string, Tuple<string, string, string, string, bool>, Tuple<bool, string, int, int, bool, bool>, Tuple<int, int, bool, bool, bool, string, bool>, Tuple<bool>>(Event.Value, Tuple.Create<string, string, string, string, bool>(AccUsername, AccPassword, CaptchaText, CharacterName, false), Tuple.Create<bool, string, int, int, bool, bool>(AutoCreatePartyMatching, AutoCreatePartyMatchingTitle, AutoCreatePartyMatchingMinLevel, AutoCreatePartyMatchingMaxLevel, AutoAcceptParty, AutoAcceptAcademy), Tuple.Create<int, int, bool, bool, bool, string, bool>(AutoWalkDelay, AutoWalkLength, AutoAcceptGuild, AutoAcceptUnion, RegisterAtBA, BAType, RegisterAtCTF), Tuple.Create<bool>(AutoCreateStall)));
                    }
                    catch (Exception ex)
                    {
                        Meldung("Loading configuration failed! " + ex.Message, ConsoleColor.DarkYellow);
                    }
                    if (AccUsername == string.Empty)
                    {
                        Meldung("Loading configuration failed! Couldn't find the section (" + Event.Value + ") at Config.ini", ConsoleColor.DarkYellow);
                    }
                }
            }
            catch (Exception ex)
            {
                Meldung("Error while trying to load.\n" + ex.ToString(), ConsoleColor.Red, "Configuration");
            }

            Thread.Sleep(5000);
        }

        public void LoadTextConfiguration()
        {
            bool EventsListErrored = true, ItemsDataErrored = true, SkillsDataErrored = true;
            try
            {
                #region Event List Loading
                EventsList.Clear();
                int Type = 0;
                foreach (string line in File.ReadAllLines(".\\Configuration\\Data.txt"))
                {
                    if (line != string.Empty && line != null && line.Length > 1 && line.Substring(0, 2) != "//")
                    {
                        Type++;
                        string Title = line;

                        if (EventsList.ContainsKey(Type) || EventsList.ContainsValue(Title))
                        {
                            Meldung("Already defined event with type (" + Type + ").", ConsoleColor.DarkYellow);
                        }
                        else
                        {
                            string DefineIt = "Nope";
                            if (Type > 0)
                            {
                                DefineIt = Title;
                                EventsList.Add(Type, Title);
                            }
                            else
                            {
                                Meldung("Unrecognised event with type (" + Type + ").", ConsoleColor.DarkYellow);
                            }
                        }
                    }
                }
                EventsListErrored = false;
                #endregion
                #region Items Data Loading
                ItemsData.Clear();

                foreach (string line in File.ReadAllLines(".\\Configuration\\ItemsData.txt"))
                {
                    if (line != string.Empty && line != null && line.Length > 1 && line.Substring(0, 2) != "//")
                    {
                        string[] Splitter = line.Split('	');
                        string ItemID = Splitter[0];
                        string ItemCode = Splitter[1];
                        string ItemTypeID1 = Splitter[2];
                        string ItemTypeID2 = Splitter[3];
                        string ItemTypeID3 = Splitter[4];
                        string ItemTypeID4 = Splitter[5];
                        ItemsData.Add(Tuple.Create<uint, string, byte, byte, byte, byte>(uint.Parse(ItemID), ItemCode, byte.Parse(ItemTypeID1), byte.Parse(ItemTypeID2), byte.Parse(ItemTypeID3), byte.Parse(ItemTypeID4)));
                    }
                }
                ItemsDataErrored = false;
                #endregion
                #region Skills Data Loading
                SkillsData.Clear();

                foreach (string line in File.ReadAllLines(".\\Configuration\\SkillsData.txt"))
                {
                    if (line != string.Empty && line != null && line.Length > 1 && line.Substring(0, 2) != "//")
                    {
                        string[] Splitter = line.Split('	');
                        string SkillID = Splitter[0];
                        string SkillCode = Splitter[1];
                        List<string> Params = new List<string>();
                        Params.Add(Splitter[2]);
                        Params.Add(Splitter[3]);
                        Params.Add(Splitter[4]);
                        Params.Add(Splitter[5]);
                        Params.Add(Splitter[6]);
                        Params.Add(Splitter[7]);
                        Params.Add(Splitter[8]);
                        Params.Add(Splitter[9]);
                        Params.Add(Splitter[10]);
                        Params.Add(Splitter[11]);
                        Params.Add(Splitter[12]);
                        Params.Add(Splitter[13]);
                        Params.Add(Splitter[14]);
                        Params.Add(Splitter[15]);
                        Params.Add(Splitter[16]);
                        Params.Add(Splitter[17]);
                        Params.Add(Splitter[18]);
                        Params.Add(Splitter[19]);
                        Params.Add(Splitter[20]);
                        Params.Add(Splitter[21]);
                        Params.Add(Splitter[22]);
                        Params.Add(Splitter[23]);
                        Params.Add(Splitter[24]);
                        Params.Add(Splitter[25]);
                        Params.Add(Splitter[26]);
                        Params.Add(Splitter[27]);
                        Params.Add(Splitter[28]);
                        Params.Add(Splitter[29]);
                        Params.Add(Splitter[30]);
                        Params.Add(Splitter[31]);
                        Params.Add(Splitter[32]);
                        Params.Add(Splitter[33]);
                        Params.Add(Splitter[34]);
                        Params.Add(Splitter[35]);
                        Params.Add(Splitter[36]);
                        Params.Add(Splitter[37]);
                        Params.Add(Splitter[38]);
                        Params.Add(Splitter[39]);
                        Params.Add(Splitter[40]);
                        Params.Add(Splitter[41]);
                        Params.Add(Splitter[42]);
                        Params.Add(Splitter[43]);
                        Params.Add(Splitter[44]);
                        Params.Add(Splitter[45]);
                        Params.Add(Splitter[46]);
                        Params.Add(Splitter[47]);
                        Params.Add(Splitter[48]);
                        Params.Add(Splitter[49]);
                        Params.Add(Splitter[50]);
                        Params.Add(Splitter[51]);
                        SkillsData.Add(Tuple.Create<uint, List<string>>(uint.Parse(SkillID), Params));
                    }
                }
                SkillsDataErrored = false;
                #endregion
            }
            catch (Exception ex)
            {
                if (EventsListErrored)
                {
                    Meldung("Error while trying to load.\n" + ex.ToString(), ConsoleColor.Red, "Bots List (Data)");
                }
                else if (ItemsDataErrored)
                {
                    Meldung("Error while trying to load.\n" + ex.ToString(), ConsoleColor.Red, "Items Data");
                }
                else if (SkillsDataErrored)
                {
                    Meldung("Error while trying to load.\n" + ex.ToString(), ConsoleColor.Red, "Skills Data");
                }
                else
                {
                    Meldung("Error while trying to load.\n" + ex.ToString(), ConsoleColor.Red, "TextConfiguration");
                }
            }
        }

        public void AddExitLog(string reason)
        {
            // Exit log
            string path = Environment.CurrentDirectory + "\\logs";
            string logname = "exitlog.txt";

            if (Directory.Exists(path))
            {
                System.IO.StreamWriter closinglog = new System.IO.StreamWriter(path + "\\" + logname, true);
                closinglog.WriteLine("[" + DateTime.Now.ToString("hh:mm:ss tt") + "] Reason: " + reason + "\n");
                closinglog.Close();
            }
            else
            {
                Directory.CreateDirectory(path);
                System.IO.StreamWriter closinglog = new System.IO.StreamWriter(path + "\\" + logname, true);
                closinglog.WriteLine("[" + DateTime.Now.ToString("hh:mm:ss tt") + "] Reason: " + reason + "\n");
                closinglog.Close();
            }
        }

        public void ConsoleCommands()
        {
            string command = Console.ReadLine().ToLower();

            if (command == "/help")
            {
                Console.Clear();
                Console.WriteLine("Active commands");
                Console.WriteLine("-----------------------------------------------------");
                Console.WriteLine("/help - Prints all the existing commands.");
                Console.WriteLine("/clear - Clears the console log.");
                Console.WriteLine("/reload - Reloads the configuration.");
                Console.WriteLine("/disconnect - Disconnects the user with the specified unique name.");
            }

            else if (command == "/clear")
            {
                Console.Clear();
            }

            else if (command == "/reload")
            {
                Console.Clear();
                UpdateTitle();
                //License.License.LicenseIP();
                Version.Version.CheckVersion();
                LoadTextConfiguration();
                LoadConfiguration();
                Welcome();
                Meldung("Settings reloaded successfully.", ConsoleColor.Green);
            }

            else if (command.Contains("/disconnect"))
            {
                if (command.Contains(" "))
                {
                    string uniquename = command.Substring(command.IndexOf(' ') + 1);
                    Meldung("Disconnecting " + uniquename + " request sent.", ConsoleColor.DarkCyan);
                    Gateway.DisconnectUser(uniquename);
                    Agent.DisconnectUser(uniquename);
                }
            }

            /*else if (command == "/reconnect")
            {
                AutoLogin(0);
            }*/
        }

        public void /*Task*/ ConsoleCommandsAction()
        {
            while (true)
            {
                try
                {
                    //Task.Run(() => ConsoleCommands());
                    ConsoleCommands();
                }
                catch { }
            }
        }

        public void Handle()
        {
            UpdateTitle();
            //PremiumRecheck = new Timer(new TimerCallback(PremiumLicense_Tick), null, 0, 3600000);
            AutoReconnectingTimerFlag = false;
            AutoReconnect = new Timer(new TimerCallback(AutoReconnecting_Tick), null, 0, 60000);
            //License.License.LicenseIP();
            Version.Version.CheckVersion();
            LoadTextConfiguration();
            LoadConfiguration();
            Welcome();
            AutoLoginForAll(Convert.ToInt32(DelayBetweenEveryConnection * 1000));
            ConsoleCommandsAction();
            Console.Read();
        }

        public void Ping_Tick(object e)
        {
            foreach (var useri in Globals.UsersInformation)
            {
                if (Gateway.ContainsUser(useri.Item1) || Agent.ContainsUser(useri.Item1))
                {
                    foreach (var user in Globals.Users)
                    {
                        if (user.Item1 == useri.Item1)
                        {
                            Packet packet = new Packet(0x2002);
                            if (user.Item2 == Globals.ServerEnum.Gateway)
                            {
                                Gateway.SendToG(user.Item1, packet);
                            }
                            else if (user.Item2 == Globals.ServerEnum.Agent)
                            {
                                Agent.SendToA(user.Item1, packet);
                            }
                        }
                    }
                }
            }
        }

        public void AutoReconnecting_Tick(object e)
        {
            try
            {
                if (AutoReconnectingTimerFlag)
                {
                    AutoReconnectForAll(1000);
                }
            }
            catch { }
        }
        
        public void send_notice(string message, string targetuqname)
        {
            try
            {
                Packet notice = new Packet(0x7025);
                notice.WriteUInt8((byte)7);
                notice.WriteUInt8((byte)0);
                notice.WriteAscii(message);
                Agent.SendToA(targetuqname,notice);
                //this.Meldung("Notice sent successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Sending notice chat failed.", ConsoleColor.DarkYellow); }
        }
        
        public void send_msg(string target, string message, string targetuqname)
        {
            try
            {
                Packet msg = new Packet(0x7309);
                msg.WriteAscii(target);
                msg.WriteAscii(message);
                Agent.SendToA(targetuqname,msg);
                //this.Meldung("Message to [" + target + "] sent successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Sending message failed.", ConsoleColor.DarkYellow); }
        }
        
        public void send_pm(string target, string message, string targetuqname)
        {
            try
            {
                Packet pm = new Packet(0x7025);
                pm.WriteUInt8(0x02);
                pm.WriteUInt8(0x00);
                pm.WriteAscii(target);
                pm.WriteAscii(message);
                Agent.SendToA(targetuqname,pm);
                //this.Meldung("public chat to [" + target + "] sent successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Sending public chat failed.", ConsoleColor.DarkYellow); }
        }
        
        public void send_all(string message, string targetuqname)
        {
            try
            {
                Packet send_all = new Packet(0x7025);
                send_all.WriteUInt8(0x03);
                send_all.WriteUInt8(0x00);
                send_all.WriteAscii(message);
                Agent.SendToA(targetuqname,send_all);
                //this.Meldung("Chat to all sent successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Sending all chat failed.", ConsoleColor.DarkYellow); }
        }
        
        public void send_global(string message, string targetuqname)  
        {
            try
            {
                string TargetCharname = (string)Agent.GetObjectByUQName(targetuqname, Globals.AgentObjects.charname);
                string Slot = string.Empty;
                bool SendIt = true;
                if (SendIt)
                {
                    Packet global = new Packet(0x704C, true);
                    global.WriteUInt8(Slot);
                    global.WriteUInt8(0xED);
                    global.WriteUInt8(0x29);
                    global.WriteAscii(message);
                    Agent.SendToA(targetuqname, global);
                    //this.Meldung("Global sent successfully.", ConsoleColor.DarkYellow);
                }
            }
            catch (Exception ex)
            {
                this.Meldung("Sending global chat failed.\n[Handler] " + ex.Message, ConsoleColor.DarkYellow);
            }
        }
        
        public void invisible(string targetuqname)
        {
            try
            {
                Packet invisible = new Packet(0x7010);
                invisible.WriteUInt8(0x0e);
                invisible.WriteUInt8(0x00);
                Agent.SendToA(targetuqname,invisible);
                //this.Meldung("Invisible command succeeded.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Invisible function failed.", ConsoleColor.DarkYellow); }
        }
        
        public void OpenCape(int CapeIndex, string targetuqname)
        {
            try
            {
                Packet cape = new Packet(0x7516, true);
                cape.WriteUInt8(CapeIndex);
                Agent.SendToA(targetuqname, cape);
                //this.Meldung("The PvP cape is used successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("PvP cape function failed.", ConsoleColor.DarkYellow); }
        }
        
        public int CapIndex(string Color)
        {
            int Result = 0;
            switch (Color)
            {
                case "Red": Result = 1; break;
                case "Black": Result = 2; break;
                case "Blue": Result = 3; break;
                case "White": Result = 4; break;
                case "Yellow": Result = 5; break;
            }
            return Result;
        }
        
        public void CreateStall(string StallName, string StallGreating, string targetuqname)
        {
            try
            {
                // first stall packet typing stall name
                Packet Stall1 = new Packet(0x70B1, true);
                Stall1.WriteAscii(StallName); //stall name
                Agent.SendToA(targetuqname, Stall1);
                // second stall packet typing stall welcome msg
                Packet Stall2 = new Packet(0x70BA, true);
                Stall2.WriteUInt8(0x06); //static
                Stall2.WriteAscii(StallGreating); //welcome msg
                Agent.SendToA(targetuqname, Stall2);
                //this.Meldung("The stall is created successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Creating a stall function failed.", ConsoleColor.DarkYellow); }
        }
        
        public void AddItemToStall(string StallSlots, string InvSlot, string ItemCount, string GoldCount, string targetuqname)
        {
            try
            {
                Packet AddItem = new Packet(0x70BA);
                AddItem.WriteUInt8(0x02); //static
                AddItem.WriteUInt8(StallSlots); //stall slot
                AddItem.WriteUInt8(InvSlot); //Inv slot
                AddItem.WriteUInt16(ItemCount); //item count
                AddItem.WriteUInt64(GoldCount); //Gold
                AddItem.WriteUInt32(0x32); //static
                AddItem.WriteUInt16(0); //static
                Agent.SendToA(targetuqname, AddItem);
                //this.Meldung("The item is successfully added to stall.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Adding item to the stall function failed.", ConsoleColor.DarkYellow); }
        }
        
        public void OpenStall(string targetuqname)
        {
            try
            {
                Packet stall_open = new Packet(0x70BA);
                stall_open.WriteUInt8(0x05);
                stall_open.WriteUInt8(1);
                stall_open.WriteUInt16(0);
                Agent.SendToA(targetuqname, stall_open);
                //this.Meldung("The stall is opened successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Opening the stall function failed.", ConsoleColor.DarkYellow); }
        }
        
        public void CloseStall(string targetuqname)
        {
            try
            {
                Packet stall_close = new Packet(0x70B2);
                Agent.SendToA(targetuqname, stall_close);
                //this.Meldung("The stall is closed successfully.", ConsoleColor.DarkYellow);
            }
            catch { this.Meldung("Closing the stall function failed.", ConsoleColor.DarkYellow); }
        }

        public async void AutoLogin(string targetuqname, int delay, bool reconnecting)
        {
            try
            {
                if (Globals.ContainsUserInfo(targetuqname))
                {
                    if (!Agent.ContainsUser(targetuqname))
                    {
                        if (delay > 0)
                        {
                            await Task.Delay(delay);
                        }

                        Globals.StatusEnum status = Globals.GetUserStatus(targetuqname);

                        if (!reconnecting)
                        {
                            Meldung("Connecting to the server has just started.", ConsoleColor.Cyan, targetuqname);
                        }
                        else
                        {
                            Meldung("Reconnecting to the server has just started.", ConsoleColor.Cyan, targetuqname);
                        }

                        string username = (string)Globals.GetUserObjectByUQName(targetuqname, Globals.UsersInformationObjects.Username);
                        string password = (string)Globals.GetUserObjectByUQName(targetuqname, Globals.UsersInformationObjects.Password);
                        string captchtext = (string)Globals.GetUserObjectByUQName(targetuqname, Globals.UsersInformationObjects.Captcha);
                        string charname = (string)Globals.GetUserObjectByUQName(targetuqname, Globals.UsersInformationObjects.CharacterName);

                        new Gateway().Start(ip, gateport, targetuqname, Globals.OnModuleDisconnect);
                        await Task.Delay(2000);
                        Packet packet = new Packet(0x6102);
                        packet.WriteUInt8((byte)0x16);
                        packet.WriteAscii(username);
                        packet.WriteAscii(password);
                        packet.WriteUInt16((ushort)0x40);
                        Gateway.SendToG(targetuqname, packet);
                        await Task.Delay(2000);
                        Captcha.SendCaptcha(targetuqname, captchtext);
                        await Task.Delay(4000);
                        Packet mypacket = new Packet(0x7001);
                        mypacket.WriteAscii(charname);
                        Agent.UpdateObjectByUQName(targetuqname, Globals.AgentObjects.charname, charname);
                        Agent.SendToA(targetuqname, mypacket);
                    }
                    else
                    {
                        Meldung("The account is already connected.", ConsoleColor.DarkCyan);
                    }
                }
                else
                {
                    Meldung("Unrecognised unique name.", ConsoleColor.DarkCyan);
                }
            }
            catch (Exception ex)
            {
                Meldung("Error while trying to do login method. " + ex.ToString(), ConsoleColor.DarkYellow, targetuqname);
            }
        }

        public async void AutoLoginForAll(int delay)
        {
            if (Globals.UsersInformation.Count > 0)
            {
                Ping = new Timer(new TimerCallback(Ping_Tick), null, 0, 5000);
            }

            foreach (var user in Globals.UsersInformation)
            {
                if (delay > 0)
                {
                    await Task.Delay(delay);
                }
                AutoLogin(user.Item1,0,false);
            }

            await Task.Delay(5000);
            AutoReconnectingTimerFlag = true;
        }

        public async void AutoRelogin(string targetuqname, int delay)
        {
            if (delay > 0)
            {
                await Task.Delay(delay);
            }
            if (!Gateway.ContainsUser(targetuqname) && !Agent.ContainsUser(targetuqname))
            {
                AutoLogin(targetuqname,0,true);
            }
        }

        public void AutoReconnectForAll(int delay)
        {
            if (Globals.UsersInformation.Count > 0 && Ping == null)
            {
                Ping = new Timer(new TimerCallback(Ping_Tick), null, 0, 5000);
            }

            foreach (var user in Globals.UsersInformation)
            {
                AutoRelogin(user.Item1, delay);
            }
        }
    }
}