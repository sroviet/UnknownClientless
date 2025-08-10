namespace Clientless_login
{
    using SilkroadSecurityApi;
    using System;
    using System.Collections.Generic;
    using System.Net.Sockets;
    using System.Threading;
    using System.Threading.Tasks;

    public class Gateway
    {
        public static List<Gateway> GW_List = new List<Gateway>();
        List<Packet> gw_packets = new List<Packet>();
        TransferBuffer gw_recv_buffer = new TransferBuffer(0x1000, 0, 0);
        Security gw_security = new Security();
        Socket gw_socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        Globals.delClientDisconnect global_delClientDisconnect;
        string UniqueName;
        uint locale = uint.Parse(Globals.MainWindow.SLocale);
        Thread loop;
        uint version = uint.Parse(Globals.MainWindow.SVersion);
        bool IsADisconnect = true;
        //uint version = 316;

        public async void Gateway_thread()
        {
            while (true)
            {
                SocketError success;
                byte[] bytes;
                try
                {
                    gw_recv_buffer.Size = gw_socket.Receive(gw_recv_buffer.Buffer, 0, gw_recv_buffer.Buffer.Length, SocketFlags.None, out success);
                }
                catch
                {
                    this.DisconnectModuleSocket();
                    return;
                }
                if (success != SocketError.Success)
                {
                    if (success != SocketError.WouldBlock)
                    {
                        this.DisconnectModuleSocket();
                        return;
                    }
                }
                else if (gw_recv_buffer.Size > 0)
                {
                    try
                    {
                        gw_security.Recv(gw_recv_buffer);
                    }
                    catch
                    {
                        this.DisconnectModuleSocket();
                        return;
                    }
                }
                else
                {
                    this.DisconnectModuleSocket();
                    return;
                }
                List<Packet> collection = gw_security.TransferIncoming();
                if (collection != null)
                {
                    gw_packets.AddRange(collection);
                }
                if (gw_packets.Count > 0)
                {
                    for (int b = 0; b < gw_packets.Count; b++)
                    {
                        Packet packet = gw_packets[b];
                        bytes = packet.GetBytes();

                        switch (packet.Opcode)
                        {
                            case 0x2001:
                                {
                                    if (packet.ReadAscii() == "GatewayServer")
                                    {
                                        Globals.UpdateUsers(this.UniqueName, Globals.ServerEnum.Gateway);
                                        Packet packet2 = new Packet(0x6100, true, false);
                                        packet2.WriteUInt8(locale);
                                        packet2.WriteAscii("SR_Client");
                                        packet2.WriteUInt32(version);
                                        gw_security.Send(packet2);
                                    }
                                    break;
                                }
                            case 0xA100:
                                {
                                    switch (packet.ReadUInt8())
                                    {
                                        case 1:
                                            Packet packet2 = new Packet(0x6101, true);
                                            gw_security.Send(packet2);
                                            break;

                                        case 2:
                                            this.Meldung("The version is incorrect or server's gateway service is down.", ConsoleColor.DarkYellow);
                                            break;
                                    }
                                    break;
                                }
                            case 0xA323:
                                {
                                    byte successflag = packet.ReadUInt8();
                                    /*if (successflag == 1)
                                    {
                                        Globals.StatusEnum status = Globals.GetUserStatus(this.UniqueName);
                                        if (status != Globals.StatusEnum.Warping && status != Globals.StatusEnum.Charging)
                                        {
                                            this.Meldung("Image code entry has succeeded.", ConsoleColor.Green);
                                        }
                                    }
                                    else*/
                                    if (successflag == 2)
                                    {
                                        int maxattempts = packet.ReadInt32();
                                        int totalattempts = packet.ReadInt32();
                                        this.Meldung("Image code entry has failed " + totalattempts + " out of " + maxattempts + " time.", ConsoleColor.DarkYellow);
                                    }
                                    break;
                                }
                            case 0xA102:
                                {
                                    byte num2 = packet.ReadUInt8();
                                    if (num2 == 1)
                                    {
                                        uint num3 = packet.ReadUInt32();
                                        string IP = packet.ReadAscii();
                                        ushort num4 = packet.ReadUInt16();
                                        this.IsADisconnect = false;
                                        new Agent().Start(IP, num4.ToString(), num3, (string)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.Username), (string)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.Password), this.UniqueName, Globals.OnModuleDisconnect);
                                    }
                                    else if (num2 == 2)
                                    {
                                        switch (packet.ReadUInt8())
                                        {
                                            case 1:
                                                {
                                                    byte num6 = packet.ReadUInt8();
                                                    byte num7 = packet.ReadUInt8();
                                                    byte num8 = packet.ReadUInt8();
                                                    byte num9 = packet.ReadUInt8();
                                                    byte num10 = packet.ReadUInt8();
                                                    this.Meldung(string.Concat(new object[] { "Wrong password (", num10, "/", num6, ")." }), ConsoleColor.DarkYellow);
                                                    break;
                                                }
                                            case 2:
                                                {
                                                    if (packet.ReadUInt8() == 1)
                                                    {
                                                        this.Meldung("Blocked cause: " + packet.ReadAscii(), ConsoleColor.DarkYellow);
                                                    }
                                                    break;
                                                }
                                            case 3:
                                                {
                                                    this.Meldung("The account is already logged in!", ConsoleColor.DarkYellow);
                                                    break;
                                                }
                                        }
                                    }
                                    break;
                                }

                            case 0xA101:
                                {
                                    if (packet.ReadUInt8() == 1)
                                    {
                                        byte num12 = packet.ReadUInt8();
                                        string str3 = packet.ReadAscii();
                                        byte num13 = packet.ReadUInt8();
                                        byte num14 = packet.ReadUInt8();
                                        ushort num15 = packet.ReadUInt16();
                                        string str4 = packet.ReadAscii();
                                        ushort num16 = packet.ReadUInt16();
                                        ushort num17 = packet.ReadUInt16();
                                        byte num18 = packet.ReadUInt8();
                                        /*Globals.StatusEnum status = Globals.GetUserStatus(this.UniqueName);
                                        if (status != Globals.StatusEnum.Warping && status != Globals.StatusEnum.Charging)
                                        {
                                            this.Meldung(string.Concat(new object[] { "Connected to [" + str4 + "],", " current online players(", num16, "/", num17, ")." }), ConsoleColor.DarkGreen);
                                        }*/
                                    }
                                    break;
                                }
                        }
                    }
                    gw_packets.Clear();
                }
                List<KeyValuePair<TransferBuffer, Packet>> list2 = gw_security.TransferOutgoing();
                if (list2 != null)
                {
                    for (int h = 0; h < list2.Count; h++)
                    {
                        KeyValuePair<TransferBuffer, Packet> pair = list2[h];
                        TransferBuffer key = pair.Key;
                        Packet packet = pair.Value;
                        success = SocketError.Success;
                        while (key.Offset != key.Size)
                        {
                            int num19 = gw_socket.Send(key.Buffer, key.Offset, key.Size - key.Offset, SocketFlags.None, out success);
                            if ((success != SocketError.Success) && (success != SocketError.WouldBlock))
                            {
                                break;
                            }
                            key.Offset += num19;
                            await System.Threading.Tasks.Task.Delay(1);
                        }
                        if (success != SocketError.Success)
                        {
                            break;
                        }
                    }
                    if (success != SocketError.Success)
                    {
                        return;
                    }
                }
                await Task.Delay(1);
            }
        }

        public void DisconnectModuleSocket()
        {
            try
            {
                if (this.loop != null)
                {
                    this.loop.Abort();
                    this.gw_security = new Security();
                    this.gw_recv_buffer = new TransferBuffer(0x1000, 0, 0);
                    this.gw_packets = new List<Packet>();

                    this.global_delClientDisconnect.Invoke(ref this.gw_socket, Globals.ServerEnum.Gateway);
                    this.gw_socket.Close();
                    this.gw_socket = null;

                    GW_List.RemoveAll(gw => gw.UniqueName == this.UniqueName);
                    Globals.MainWindow.AutoRelogin(this.UniqueName, 10000);
                }
            }
            catch { }
        }

        public void Meldung(string msg, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.WriteLine("[" + this.UniqueName + " Gateway] " + msg);
            Console.ResetColor();
        }

        void SendToServer(Packet packet)
        {
            try
            {
                gw_security.Send(packet);
            }
            catch
            {
                this.DisconnectModuleSocket();
                return;
            }
        }

        public static void SendToG(string _UniqueName, Packet packet)
        {
            foreach (Gateway current in GW_List)
            {
                if (_UniqueName == current.UniqueName)
                {
                    try
                    {
                        current.gw_security.Send(packet);
                    }
                    catch
                    {
                        current.DisconnectModuleSocket();
                        return;
                    }
                }
            }
        }

        public static void SendToAll(Packet packet)
        {
            foreach (Gateway current in GW_List)
            {
                try
                {
                    current.gw_security.Send(packet);
                }
                catch
                {
                    current.DisconnectModuleSocket();
                    return;
                }
            }
        }

        public static object GetObjectByUQName(string _UniqueName, Globals.GatewayObjects myobject)
        {
            object _object = null;
            foreach (Gateway current in GW_List)
            {
                if (_UniqueName == current.UniqueName)
                {
                    switch (myobject)
                    {
                        case Globals.GatewayObjects.gw_packets:
                            {
                                _object = current.gw_packets;
                                break;
                            }
                        case Globals.GatewayObjects.gw_recv_buffer:
                            {
                                _object = current.gw_recv_buffer;
                                break;
                            }
                        case Globals.GatewayObjects.gw_security:
                            {
                                _object = current.gw_security;
                                break;
                            }
                        case Globals.GatewayObjects.gw_socket:
                            {
                                _object = current.gw_socket;
                                break;
                            }
                        case Globals.GatewayObjects.locale:
                            {
                                _object = current.locale;
                                break;
                            }
                        case Globals.GatewayObjects.UniqueName:
                            {
                                _object = current.UniqueName;
                                break;
                            }
                        case Globals.GatewayObjects.version:
                            {
                                _object = current.version;
                                break;
                            }
                    }
                }
            }
            return _object;
        }

        public static void UpdateObjectByUQName(string _UniqueName, Globals.GatewayObjects myobject, object tobeupdated)
        {
            try
            {
                foreach (Gateway current in GW_List)
                {
                    if (_UniqueName == current.UniqueName)
                    {
                        switch (myobject)
                        {
                            case Globals.GatewayObjects.gw_packets:
                                {
                                    current.gw_packets = (List<Packet>)tobeupdated;
                                    break;
                                }
                            case Globals.GatewayObjects.gw_recv_buffer:
                                {
                                    current.gw_recv_buffer = (TransferBuffer)tobeupdated;
                                    break;
                                }
                            case Globals.GatewayObjects.gw_security:
                                {
                                    current.gw_security = (Security)tobeupdated;
                                    break;
                                }
                            case Globals.GatewayObjects.gw_socket:
                                {
                                    current.gw_socket = (Socket)tobeupdated;
                                    break;
                                }
                            case Globals.GatewayObjects.locale:
                                {
                                    current.locale = (uint)tobeupdated;
                                    break;
                                }
                            case Globals.GatewayObjects.UniqueName:
                                {
                                    current.UniqueName = (string)tobeupdated;
                                    break;
                                }
                            case Globals.GatewayObjects.version:
                                {
                                    current.version = (uint)tobeupdated;
                                    break;
                                }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Globals.MainWindow.Meldung("Error while trying to update object.\n" + ex.ToString(), ConsoleColor.DarkYellow, "Gateway Objects");
            }
        }

        public static bool ContainsUser(string UniqueName)
        {
            bool res = false;
            var user = GW_List.FindIndex(gw => gw.UniqueName == UniqueName);
            if (user > -1)
            {
                res = true;
            }
            return res;
        }

        public static void RemoveUser(string UniqueName)
        {
            GW_List.RemoveAll(gw => gw.UniqueName == UniqueName);
        }

        public static void DisconnectUser(string UniqueName)
        {
            var user = GW_List.FindIndex(gw => gw.UniqueName == UniqueName);
            if (user > -1)
            {
                var deuser = GW_List.Find(gw => gw.UniqueName == UniqueName);
                if (deuser.UniqueName == UniqueName)
                {
                    deuser.DisconnectModuleSocket();
                }
            }
        }

        public void Start(string IP, string Port, string _UniqueName, Globals.delClientDisconnect delClientDisconnect)
        {
            if (this.loop != null)
            {
                this.loop.Abort();
                this.gw_security = new Security();
                this.gw_recv_buffer = new TransferBuffer(0x1000, 0, 0);
                this.gw_packets = new List<Packet>();
            }
            this.UniqueName = _UniqueName;
            this.gw_socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            this.global_delClientDisconnect = delClientDisconnect;
            this.loop = new Thread(new ThreadStart(this.Gateway_thread));
            try
            {
                this.gw_socket.Connect(IP, int.Parse(Port));
                Globals.UpdateUsers(this.UniqueName, Globals.ServerEnum.Gateway);
                GW_List.Add(this);
            }
            catch
            {
                Meldung("Couldn't connect.", ConsoleColor.DarkYellow);
                this.DisconnectModuleSocket();
                return;
            }
            this.loop.Start();
            this.gw_socket.Blocking = false;
            this.gw_socket.NoDelay = true;
        }
    }
}

