namespace Clientless_login
{
    using System;
    using UnknownClientless;
    using System.Collections.Generic;
    using System.Net.Sockets;

    public class Position
    {
        private uint _RegionID;
        private float _PosX, _PosY, _PosZ;

        public Position(uint RegionID, float PosX, float PosY, float PosZ)
        {
            this._RegionID = RegionID;
            this._PosX = PosX;
            this._PosY = PosY;
            this._PosZ = PosZ;
        }

        public Position(Position newpos)
        {
            this._RegionID = newpos._RegionID;
            this._PosX = newpos._PosX;
            this._PosY = newpos._PosY;
            this._PosZ = newpos._PosZ;
        }

        public uint RegionID
        {
            get
            {
                return this._RegionID;
            }
            set
            {
                this._RegionID = value;
            }
        }

        public float PosX
        {
            get
            {
                return this._PosX;
            }
            set
            {
                this._PosX = value;
            }
        }

        public float PosY
        {
            get
            {
                return this._PosY;
            }
            set
            {
                this._PosY = value;
            }
        }

        public float PosZ
        {
            get
            {
                return this._PosZ;
            }
            set
            {
                this._PosZ = value;
            }
        }

        public void Equalize(out Position target)
        {
            target = new Position(this._RegionID, this._PosX, this._PosY, this._PosZ);
        }
    }

    public class Globals
    {
        public static Handler MainWindow = new Handler();

        public static List<Tuple<string, ServerEnum>> Users = new List<Tuple<string, ServerEnum>>();
        public static List<Tuple<string, Tuple<string, string, string, string, bool>, Tuple<bool, string, int, int, bool, bool>, Tuple<int, int, bool, bool, bool, string, bool>, Tuple<bool>>> UsersInformation = new List<Tuple<string, Tuple<string, string, string, string, bool>, Tuple<bool, string, int, int, bool, bool>, Tuple<int, int, bool, bool, bool, string, bool>, Tuple<bool>>>(); // (UniqueName,Username,Password,CaptchaText,CharacterName,DisconnectedBefore,AutoCreatePartyMatching,AutoCreatePartyMatchingCheckDelay,AutoCreatePartyMatchingPartyTitle,AutoCreatePartyMatchingPartyMinLevel,AutoCreatePartyMatchingPartyMaxLevel,AutoAcceptParty,AutoAcceptAcademy,AutoWalkDelay,AutoWalkLength,AutoAcceptGuild,AutoAcceptUnion,RegisterAtBA,BAType,RegisterAtCTF,AutoCreateStall)
        public static List<Tuple<string, StatusEnum>> UsersStatus = new List<Tuple<string, StatusEnum>>();

        public delegate void delClientDisconnect(ref Socket ClientSocket, ServerEnum HandlerType);

        public enum ServerEnum
        {
            Gateway,
            Agent
        }
        public enum GatewayObjects
        {
            gw_packets,
            gw_recv_buffer,
            gw_security,
            gw_socket,
            UniqueName,
            locale,
            version
        }
        public enum AgentObjects
        {
            ag_packets,
            ag_recv_buffer,
            ag_security,
            ag_socket,
            UniqueName,
            locale,
            loginID,
            username,
            password,
            version,
            charname,
            AtCharacterSelectionScreen,
            Connected,
            Welcoming,
            DisconnectedBefore
        }
        public enum UsersInformationObjects
        {
            UniqueName,
            Username,
            Password,
            Captcha,
            CharacterName,
            DisconnectedBefore,
            AutoCreatePartyMatching,
            AutoCreatePartyMatchingCheckDelay,
            AutoCreatePartyMatchingPartyTitle,
            AutoCreatePartyMatchingPartyMinLevel,
            AutoCreatePartyMatchingPartyMaxLevel,
            AutoAcceptParty,
            AutoAcceptAcademy,
            AutoWalkDelay,
            AutoWalkLength,
            AutoAcceptGuild,
            AutoAcceptUnion,
            RegisterAtBA,
            BAType,
            RegisterAtCTF,
            AutoCreateStall
        }
        public enum StatusEnum
        {
            Online,
            None
        }

        public static void OnModuleDisconnect(ref Socket ClientSocket, ServerEnum HandlerType)
        {
            try
            {
                if (ClientSocket == null)
                {
                    return;
                }
                GC.Collect();
            }
            catch (Exception ex)
            {
                MainWindow.Meldung("Something went wrong on module disconnect.\nError: " + ex.Message, ConsoleColor.DarkYellow, "Async");
            }
        }

        public static string GetEventUQByID(int ID)
        {
            string value = string.Empty;
            try
            {
                value = MainWindow.EventsList[ID];
            }
            catch
            {
                value = string.Empty;
            }
            return value;
        }

        public static void RemoveUsers(string UniqueName)
        {
            Users.RemoveAll(user => user.Item1 == UniqueName);
        }

        public static void UpdateUsers(string UniqueName, ServerEnum newstate)
        {
            int CheckExistence = Users.FindIndex(user => user.Item1 == UniqueName);
            if (CheckExistence == -1)
            {
                Users.Add(Tuple.Create<string, ServerEnum>(UniqueName, newstate));
            }
            else
            {
                Users[CheckExistence] = Tuple.Create<string, ServerEnum>(UniqueName, newstate);
            }
        }

        public static object GetUserObjectByUQName(string UniqueName, UsersInformationObjects myobject)
        {
            object _object = null;
            for (int i = 0; i < UsersInformation.Count; i++)
            {
                var user = UsersInformation[i];
                if (user.Item1 == UniqueName)
                {
                    switch (myobject)
                    {
                        case UsersInformationObjects.Password:
                            {
                                _object = user.Item2.Item2;
                                break;
                            }
                        case UsersInformationObjects.UniqueName:
                            {
                                _object = user.Item1;
                                break;
                            }
                        case UsersInformationObjects.Username:
                            {
                                _object = user.Item2.Item1;
                                break;
                            }
                        case UsersInformationObjects.Captcha:
                            {
                                _object = user.Item2.Item3;
                                break;
                            }
                        case UsersInformationObjects.CharacterName:
                            {
                                _object = user.Item2.Item4;
                                break;
                            }
                        case UsersInformationObjects.DisconnectedBefore:
                            {
                                _object = user.Item2.Item5;
                                break;
                            }
                        case UsersInformationObjects.AutoCreatePartyMatching:
                            {
                                _object = user.Item3.Item1;
                                break;
                            }
                        case UsersInformationObjects.AutoCreatePartyMatchingPartyTitle:
                            {
                                _object = user.Item3.Item2;
                                break;
                            }
                        case UsersInformationObjects.AutoCreatePartyMatchingPartyMinLevel:
                            {
                                _object = user.Item3.Item3;
                                break;
                            }
                        case UsersInformationObjects.AutoCreatePartyMatchingPartyMaxLevel:
                            {
                                _object = user.Item3.Item4;
                                break;
                            }
                        case UsersInformationObjects.AutoAcceptParty:
                            {
                                _object = user.Item3.Item5;
                                break;
                            }
                        case UsersInformationObjects.AutoAcceptAcademy:
                            {
                                _object = user.Item3.Item6;
                                break;
                            }
                        case UsersInformationObjects.AutoWalkDelay:
                            {
                                _object = user.Item4.Item1;
                                break;
                            }
                        case UsersInformationObjects.AutoWalkLength:
                            {
                                _object = user.Item4.Item2;
                                break;
                            }
                        case UsersInformationObjects.AutoAcceptGuild:
                            {
                                _object = user.Item4.Item3;
                                break;
                            }
                        case UsersInformationObjects.AutoAcceptUnion:
                            {
                                _object = user.Item4.Item4;
                                break;
                            }
                        case UsersInformationObjects.RegisterAtBA:
                            {
                                _object = user.Item4.Item5;
                                break;
                            }
                        case UsersInformationObjects.BAType:
                            {
                                _object = user.Item4.Item6;
                                break;
                            }
                        case UsersInformationObjects.RegisterAtCTF:
                            {
                                _object = user.Item4.Item7;
                                break;
                            }
                        case UsersInformationObjects.AutoCreateStall:
                            {
                                _object = user.Item5.Item1;
                                break;
                            }
                    }
                    break;
                }
            }
            return _object;
        }

        public static bool ContainsUserInfo(string UniqueName)
        {
            for (int i = 0; i < UsersInformation.Count; i++)
            {
                var user = UsersInformation[i];
                if (user.Item1 == UniqueName)
                {
                    return true;
                }
            }
            return false;
        }

        public static void UpdateUserStatus(string targetuqname, StatusEnum status)
        {
            int CheckExistence = UsersStatus.FindIndex(user => user.Item1 == targetuqname);
            if (CheckExistence == -1)
            {
                UsersStatus.Add(Tuple.Create<string, StatusEnum>(targetuqname, status));
            }
            else
            {
                UsersStatus[CheckExistence] = Tuple.Create<string, StatusEnum>(targetuqname, status);
            }
        }

        public static StatusEnum GetUserStatus(string targetuqname)
        {
            if (Globals.UsersStatus.FindIndex(user => user.Item1 == targetuqname) > -1)
            {
                return Globals.UsersStatus.Find(user => user.Item1 == targetuqname).Item2;
            }
            return Globals.StatusEnum.None;
        }
    }
}