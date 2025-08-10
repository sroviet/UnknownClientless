namespace Clientless_login
{
    using SilkroadSecurityApi;
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Net.Sockets;
    using System.Threading;
    using System.Data.SqlClient;
    using System.Threading.Tasks;

    public class Agent
    {
        public enum EventsEnum
        {
            BattleArena,
            CaptureDFlag
        }

        public static List<Agent> AG_List = new List<Agent>();
        public static List<Tuple<string, string>> GlobalMessagesWhileCharging = new List<Tuple<string, string>>();
        List<Packet> ag_packets = new List<Packet>();
        TransferBuffer ag_recv_buffer = new TransferBuffer(0x1000, 0, 0);
        Security ag_security = new Security();
        Socket ag_socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        Globals.delClientDisconnect global_delClientDisconnect;
        string UniqueName;
        uint locale = uint.Parse(Globals.MainWindow.SLocale), loginID, version = uint.Parse(Globals.MainWindow.SVersion);
        Thread loop;
        string password, username;
        Timer AutoWalkTimer = null;
        int AutoWalkTimerFlag, AutoWalkedTimes = 0;
        #region Character Data
        List<byte> ReceivedCharacterData = new List<byte>();
        string CharName, JobName;
        float PosX, PosY, PosZ, WalkSpeed, RunSpeed, HwanSpeed;
        byte Scale, CurLevel, MaxLevel, RemainHwanCount, AutoInverstExp, DailyPK, HwanLevel, FreePVP, InventorySize, InventoryItemsCount, AvatarsInventorySize, AvatarsInventoryItemsCount, ActiveQuestCount, LifeState, MotionState, Status, BuffCount, JobType, JobLevel, PVPState, TransportFlag, InCombat, PVPFlag, GMFlag, ActivationFlag, HotkeysCount, AutoPotionDelay, BlockedWhisperCount;
        ushort RemainStatPoint, TotalPK, RegionID, PosAngle, AutoHPConfig, AutoMPConfig, AutoUniversalConfig;
        uint UniqueID, RefObjID, SExpOffset, RemainSkillPoint, GatheredExpPoint, HP, MP, PKPenaltyPoint, CompletedQuestsCount, CollectionBookStartedThemeCount, JobExp, JobContribution, JobReward, JID;
        uint[] CompletedQuests;
        ulong ExpOffset, RemainGold, GuideFlag;
        Position CurrentPosition, OriginalPosition;
        List<Tuple<byte, uint>> Inventory = new List<Tuple<byte, uint>>(), AvatarsInventory = new List<Tuple<byte, uint>>();
        List<Tuple<uint, byte>> Masteries = new List<Tuple<uint, byte>>(), Skills = new List<Tuple<uint, byte>>();
        List<Tuple<uint, uint>> CollectionBook = new List<Tuple<uint, uint>>();
        List<string> BlockedWhispers = new List<string>();
        #endregion

        bool AtCharacterSelectionScreen = false, Connected = false, Welcoming = false, DisconnectedBefore = false;

        public async void Agent_thread()
        {
            while (true)
            {
                SocketError success;
                Packet current;
                byte[] bytes;
                try
                {
                    ag_recv_buffer.Size = ag_socket.Receive(ag_recv_buffer.Buffer, 0, ag_recv_buffer.Buffer.Length, SocketFlags.None, out success);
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
                else if (ag_recv_buffer.Size > 0)
                {
                    try
                    {
                        ag_security.Recv(ag_recv_buffer);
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
                List<Packet> collection = ag_security.TransferIncoming();
                if (collection != null)
                {
                    ag_packets.AddRange(collection);
                }
                if (ag_packets.Count > 0)
                {
                    using (List<Packet>.Enumerator enumerator = ag_packets.GetEnumerator())
                    {
                        while (enumerator.MoveNext())
                        {
                            current = enumerator.Current;
                            bytes = current.GetBytes();

                            switch (current.Opcode)
                            {
                                // Save incoming chat
                                case 0x3026:
                                    {
                                        string charname; string chat;
                                        switch (current.ReadUInt8())
                                        {
                                            case 2: // private chat
                                                charname = current.ReadAscii();
                                                chat = current.ReadAscii();
                                                //chat = chat.Replace("'", "''");
                                                break;

                                            case 6: // global chat
                                                charname = current.ReadAscii();
                                                chat = current.ReadAscii();
                                                //chat = chat.Replace("'", "''");
                                                break;
                                        }
                                        break;
                                    }

                                case 0x34B5:
                                    {
                                        Packet confirm = new Packet(0x34B6);
                                        this.Send(confirm);
                                        break;
                                    }

                                // Unique spawn and unique kill
                                case 0x300C:
                                    {
                                        string CharName; uint UniqueID; uint type = current.ReadUInt8();
                                        switch (type)
                                        {
                                            case 5:
                                                current.ReadUInt8Array(1); UniqueID = current.ReadUInt32();
                                                // unique spawned
                                                break;
                                            case 6:
                                                current.ReadUInt8Array(1); UniqueID = current.ReadUInt32(); CharName = current.ReadAscii();
                                                // unique killed
                                                break;
                                        }
                                        break;
                                    }

                                case 0x2113:
                                    {
                                        if (current.ReadUInt8() == 1 && Globals.MainWindow.Xtrap)
                                        {
                                            this.Meldung("Xtrap packet was sent!", ConsoleColor.DarkGreen);
                                            Packet packet = new Packet(0);
                                            packet.WriteUInt8((byte)1);
                                            packet.WriteUInt8((byte)1);
                                            Send(packet);
                                        }
                                        break;
                                    }

                                case 0x34A5:
                                    {
                                        this.ReceivedCharacterData.Clear();
                                        break;
                                    }

                                case 0x3013:
                                    {
                                        try
                                        {
                                            this.ReceivedCharacterData.AddRange(current.GetBytes());
                                        }
                                        catch { }
                                        break;
                                    }

                                case 0x34A6:
                                    {
                                        Packet chardata = new Packet(0x3013);
                                        try
                                        {
                                            chardata.WriteUInt8Array(this.ReceivedCharacterData.ToArray());
                                            chardata.Lock();
                                        }
                                        catch { }
                                        this.ParseCharacterData(chardata);

                                        if (!this.Welcoming)
                                        {
                                            this.Meldung("[" + this.CharName + "] spawned successfully!", ConsoleColor.Green);
                                            this.Welcoming = true;
                                            this.Connected = true;

                                            /*int AutoWalk = (int)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoWalkDelay);
                                            if (AutoWalk > 0)
                                            {
                                                this.AutoWalkTimer = new Timer(new TimerCallback(this.AutoWalkTimer_Tick), null, 0, Convert.ToInt32(AutoWalk * 1000));
                                            }*/

                                            bool CheckAutoCreate = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoCreatePartyMatching);
                                            if (CheckAutoCreate)
                                            {
                                                this.AutoCreatePartyMatching(2000);
                                            }

                                            bool CheckAutoCreate2 = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoCreateStall);
                                            if (CheckAutoCreate2)
                                            {
                                                this.AutoCreateStall(2100);
                                            }
                                        }

                                        Globals.UpdateUserStatus(this.UniqueName, Globals.StatusEnum.Online);
                                        break;
                                    }

                                case 0xB007:
                                    {
                                        SelectionScreen.Handle(this.UniqueName, current);
                                        break;
                                    }

                                case 0x3080:
                                    {
                                        byte action = current.ReadUInt8();
                                        UInt32 SenderUniqueID = current.ReadUInt32();

                                        switch (action)
                                        {
                                            case 2:
                                                {
                                                    byte partypropertiesflag = current.ReadUInt8();
                                                    bool CheckAutoAccept = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoAcceptParty);
                                                    if (CheckAutoAccept)
                                                    {
                                                        this.ConfirmGameInvitation();
                                                    }
                                                    break;
                                                }
                                            case 5:
                                                {
                                                    bool CheckAutoAccept = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoAcceptGuild);
                                                    if (CheckAutoAccept)
                                                    {
                                                        this.ConfirmGameInvitation();
                                                    }
                                                    break;
                                                }
                                            case 6:
                                                {
                                                    bool CheckAutoAccept = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoAcceptUnion);
                                                    if (CheckAutoAccept)
                                                    {
                                                        this.ConfirmGameInvitation();
                                                    }
                                                    break;
                                                }
                                            case 9:
                                                {
                                                    byte flag = current.ReadUInt8();
                                                    string SenderCharName = current.ReadAscii();
                                                    bool CheckAutoAccept = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoAcceptAcademy);
                                                    if (CheckAutoAccept)
                                                    {
                                                        this.ConfirmGameInvitation();
                                                    }
                                                    break;
                                                }
                                        }
                                        break;
                                    }

                                case 0xB06B:
                                    {
                                        if (current.ReadUInt8() == 1)
                                        {
                                            bool CheckAutoCreate = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoCreatePartyMatching);
                                            if (CheckAutoCreate)
                                            {
                                                this.AutoCreatePartyMatching(1000);
                                            }
                                        }
                                        break;
                                    }

                                case 0x34D2:
                                    {
                                        byte action = current.ReadUInt8();
                                        bool AutoRegister = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.RegisterAtBA);
                                        string _BAType = (string)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.BAType);
                                        if (action == 2 && AutoRegister && _BAType != string.Empty)
                                        {
                                            if (_BAType == "Score")
                                            {
                                                this.RegisterAtEvent(EventsEnum.BattleArena, 1);
                                            }
                                            else
                                            {
                                                this.RegisterAtEvent(EventsEnum.BattleArena, 2);
                                            }
                                        }
                                        break;
                                    }

                                case 0x34B1:
                                    {
                                        byte action = current.ReadUInt8();
                                        bool AutoRegister = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.RegisterAtCTF);
                                        if (action == 2 && AutoRegister)
                                        {
                                            this.RegisterAtEvent(EventsEnum.CaptureDFlag);
                                        }
                                        break;
                                    }

                                case 0xB0B1:
                                    {
                                        byte result = current.ReadUInt8();
                                        if (result == 2)
                                        {
                                            bool CheckAutoCreate2 = (bool)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoCreateStall);
                                            if (CheckAutoCreate2)
                                            {
                                                this.AutoCreateStall(2000);
                                            }
                                        }
                                        break;
                                    }


                                case 0x2001:
                                    {
                                        if (current.ReadAscii() == "GatewayServer")
                                        {
                                            Packet packet4 = new Packet(0x6100, true, false);
                                            packet4.WriteUInt8(locale);
                                            packet4.WriteAscii("SR_Client");
                                            packet4.WriteUInt32(version);
                                            ag_security.Send(packet4);
                                        }
                                        else
                                        {
                                            Packet packet5 = new Packet(0x6103);
                                            packet5.WriteUInt32(loginID);
                                            packet5.WriteAscii(username);
                                            packet5.WriteAscii(password);
                                            packet5.WriteUInt8((byte)0x16);
                                            packet5.WriteUInt32((uint)0);
                                            packet5.WriteUInt16((ushort)0);
                                            ag_security.Send(packet5);
                                            Gateway.DisconnectUser(this.UniqueName);
                                        }
                                        break;
                                    }
                                case 0xa103:
                                    {
                                        if (current.ReadUInt8() == 1)
                                        {
                                            Packet packet4 = new Packet(0x7007);
                                            packet4.WriteUInt8((byte)2);
                                            ag_security.Send(packet4);
                                        }
                                        break;
                                    }
                                case 0xB001:
                                    {
                                        AtCharacterSelectionScreen = true;
                                        break;
                                    }
                                case 0x3020:
                                    {
                                        Packet packet5 = new Packet(0x3012);
                                        this.Send(packet5);
                                        Packet conpacket = new Packet(0x750E);
                                        this.Send(conpacket);
                                        break;
                                    }
                            }
                        }
                        ag_packets.Clear();
                    }
                }

                List<KeyValuePair<TransferBuffer, Packet>> list2 = ag_security.TransferOutgoing();
                if (list2 != null)
                {
                    for (int h = 0; h < list2.Count; h++)
                    {
                        KeyValuePair<TransferBuffer, Packet> pair = list2[h];
                        TransferBuffer key = pair.Key;
                        current = pair.Value;
                        success = SocketError.Success;
                        while (key.Offset != key.Size)
                        {
                            int num6 = ag_socket.Send(key.Buffer, key.Offset, key.Size - key.Offset, SocketFlags.None, out success);
                            if ((success != SocketError.Success) && (success != SocketError.WouldBlock))
                            {
                                break;
                            }
                            key.Offset += num6;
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

        public void ParseCharacterData(Packet packet)
        {
            try
            {
                uint ServerTime = packet.ReadUInt32();
                this.RefObjID = packet.ReadUInt32();
                this.Scale = packet.ReadUInt8();
                this.CurLevel = packet.ReadUInt8();
                this.MaxLevel = packet.ReadUInt8();
                this.ExpOffset = packet.ReadUInt64();
                this.SExpOffset = packet.ReadUInt32();
                this.RemainGold = packet.ReadUInt64();
                this.RemainSkillPoint = packet.ReadUInt32();
                this.RemainStatPoint = packet.ReadUInt16();
                this.RemainHwanCount = packet.ReadUInt8();
                this.GatheredExpPoint = packet.ReadUInt32();
                this.HP = packet.ReadUInt32();
                this.MP = packet.ReadUInt32();
                this.AutoInverstExp = packet.ReadUInt8();
                this.DailyPK = packet.ReadUInt8();
                this.TotalPK = packet.ReadUInt16();
                this.PKPenaltyPoint = packet.ReadUInt32();
                this.HwanLevel = packet.ReadUInt8();
                this.FreePVP = packet.ReadUInt8();
                this.InventorySize = packet.ReadUInt8();
                this.InventoryItemsCount = packet.ReadUInt8();

                // Inventory
                this.Inventory.Clear();
                for (int i = 0; i < this.InventoryItemsCount; i++)
                {
                    byte ItemSlot = packet.ReadUInt8();

                    uint ItemRentType = packet.ReadUInt32();
                    if (ItemRentType == 1)
                    {
                        ushort ItemRentInfoCanDelete = packet.ReadUInt16();
                        uint ItemRentInfoPeriodBeginTime = packet.ReadUInt32();
                        uint ItemRentInfoPeriodEndTime = packet.ReadUInt32();
                    }
                    else if (ItemRentType == 2)
                    {
                        ushort ItemRentInfoCanDelete = packet.ReadUInt16();
                        ushort ItemRentInfoCanRecharge = packet.ReadUInt16();
                        uint ItemRentInfoMeterRateTime = packet.ReadUInt32();
                    }
                    else if (ItemRentType == 3)
                    {
                        ushort ItemRentInfoCanDelete = packet.ReadUInt16();
                        ushort ItemRentInfoCanRecharge = packet.ReadUInt16();
                        uint ItemRentInfoPeriodBeginTime = packet.ReadUInt32();
                        uint ItemRentInfoPeriodEndTime = packet.ReadUInt32();
                        uint ItemRentInfoPackingTime = packet.ReadUInt32();
                    }

                    uint ItemRefItemID = packet.ReadUInt32();
                    this.Inventory.Add(Tuple.Create<byte, uint>(ItemSlot, ItemRefItemID));
                    byte ItemTypeID1 = 90, ItemTypeID2 = 90, ItemTypeID3 = 90, ItemTypeID4 = 90;
                    if (Globals.MainWindow.ItemsData.FindIndex(item => item.Item1 == ItemRefItemID) > -1)
                    {
                        var ItemRow = Globals.MainWindow.ItemsData.Find(item => item.Item1 == ItemRefItemID);
                        ItemTypeID1 = ItemRow.Item3;
                        ItemTypeID2 = ItemRow.Item4;
                        ItemTypeID3 = ItemRow.Item5;
                        ItemTypeID4 = ItemRow.Item6;
                    }
                    else
                    {
                        Meldung("Error while trying to parse character data. Couldn't find an item with the ID (" + ItemRefItemID + ").", ConsoleColor.DarkYellow);
                    }

                    if (ItemTypeID1 == 3)
                    {
                        switch (ItemTypeID2)
                        {
                            //ITEM_        
                            case 1:
                                {
                                    //ITEM_CH
                                    //ITEM_EU
                                    //AVATAR_1
                                    byte ItemOptLevel = packet.ReadUInt8();
                                    ulong ItemVariance = packet.ReadUInt64();
                                    uint ItemData = packet.ReadUInt32();       //Durability
                                    byte ItemMagParamNum = packet.ReadUInt8();
                                    for (int paramIndex = 0; paramIndex < ItemMagParamNum; paramIndex++)
                                    {
                                        uint MagParamType = packet.ReadUInt32();
                                        uint MagParamValue = packet.ReadUInt32();
                                    }

                                    byte BindingOptionType = packet.ReadUInt8();   //1 = Socket
                                    byte BindingOptionCount = packet.ReadUInt8();
                                    for (int BindingOptionIndex = 0; BindingOptionIndex < BindingOptionCount; BindingOptionIndex++)
                                    {
                                        byte BindingOptionSlot = packet.ReadUInt8();
                                        uint BindingOptionID = packet.ReadUInt32();
                                        uint BindingOptionNParam1 = packet.ReadUInt32();
                                    }

                                    byte BindingOptionType0 = packet.ReadUInt8();   //2 = Advanced elixir
                                    byte BindingOptionCount0 = packet.ReadUInt8();
                                    for (int BindingOptionIndex = 0; BindingOptionIndex < BindingOptionCount0; BindingOptionIndex++)
                                    {
                                        byte BindingOptionSlot = packet.ReadUInt8();
                                        uint BindingOptionID = packet.ReadUInt32();
                                        uint BindingOptionOptValue = packet.ReadUInt32();
                                    }
                                    break;
                                }
                            case 2:
                                {
                                    if (ItemTypeID3 == 1)
                                    {
                                        //ITEM_COS_P
                                        byte State = packet.ReadUInt8();
                                        if (State != 1)
                                        {
                                            uint RefObjID = packet.ReadUInt32();
                                            string Name = packet.ReadAscii();
                                            if (ItemTypeID4 == 2)
                                            {
                                                //ITEM_COS_P (Ability)
                                                uint SecondsToRentEndTime = packet.ReadUInt32();
                                            }
                                            byte unkByte0 = packet.ReadUInt8();
                                        }
                                    }
                                    else if (ItemTypeID3 == 2)
                                    {
                                        //ITEM_ETC_TRANS_MONSTER
                                        uint RefObjID = packet.ReadUInt32();
                                    }
                                    else if (ItemTypeID3 == 3)
                                    {
                                        //MAGIC_CUBE
                                        uint Quantity = packet.ReadUInt32();       //Do not confuse with StackCount, this indicates the amount of elixirs in the cube
                                    }
                                    break;
                                }
                            case 3:
                                {
                                    //ITEM_ETC
                                    ushort ItemStackCount = packet.ReadUInt16();

                                    if (ItemTypeID3 == 11)
                                    {
                                        if (ItemTypeID4 == 1 || ItemTypeID4 == 2)
                                        {
                                            //MAGICSTONE, ATTRSTONE
                                            byte AttributeAssimilationProbability = packet.ReadUInt8();
                                        }
                                    }
                                    else if (ItemTypeID3 == 14 && ItemTypeID4 == 2)
                                    {
                                        //ITEM_MALL_GACHA_CARD_WIN
                                        //ITEM_MALL_GACHA_CARD_LOSE
                                        byte ItemMagParamCount = packet.ReadUInt8();
                                        for (int paramIndex = 0; paramIndex < ItemMagParamCount; paramIndex++)
                                        {
                                            uint MagParamType = packet.ReadUInt32();
                                            uint MagParamValue = packet.ReadUInt32();
                                        }
                                    }
                                    break;
                                }
                        }
                    }
                }

                //AvatarInventory
                this.AvatarsInventorySize = packet.ReadUInt8();
                this.AvatarsInventoryItemsCount = packet.ReadUInt8();

                this.AvatarsInventory.Clear();
                for (int i = 0; i < this.AvatarsInventoryItemsCount; i++)
                {
                    byte ItemSlot = packet.ReadUInt8();

                    uint ItemRentType = packet.ReadUInt32();
                    if (ItemRentType == 1)
                    {
                        ushort ItemRentInfoCanDelete = packet.ReadUInt16();
                        uint ItemRentInfoPeriodBeginTime = packet.ReadUInt32();
                        uint ItemRentInfoPeriodEndTime = packet.ReadUInt32();
                    }
                    else if (ItemRentType == 2)
                    {
                        ushort ItemRentInfoCanDelete = packet.ReadUInt16();
                        ushort ItemRentInfoCanRecharge = packet.ReadUInt16();
                        uint ItemRentInfoMeterRateTime = packet.ReadUInt32();
                    }
                    else if (ItemRentType == 3)
                    {
                        ushort ItemRentInfoCanDelete = packet.ReadUInt16();
                        ushort ItemRentInfoCanRecharge = packet.ReadUInt16();
                        uint ItemRentInfoPeriodBeginTime = packet.ReadUInt32();
                        uint ItemRentInfoPeriodEndTime = packet.ReadUInt32();
                        uint ItemRentInfoPackingTime = packet.ReadUInt32();
                    }

                    uint ItemRefItemID = packet.ReadUInt32();
                    this.AvatarsInventory.Add(Tuple.Create<byte, uint>(ItemSlot, ItemRefItemID));
                    byte ItemTypeID1 = 90, ItemTypeID2 = 90, ItemTypeID3 = 90, ItemTypeID4 = 90;
                    if (Globals.MainWindow.ItemsData.FindIndex(item => item.Item1 == ItemRefItemID) > -1)
                    {
                        var ItemRow = Globals.MainWindow.ItemsData.Find(item => item.Item1 == ItemRefItemID);
                        ItemTypeID1 = ItemRow.Item3;
                        ItemTypeID2 = ItemRow.Item4;
                        ItemTypeID3 = ItemRow.Item5;
                        ItemTypeID4 = ItemRow.Item6;
                    }
                    else
                    {
                        Meldung("Error while trying to parse character data. Couldn't find an avatar with the ID (" + ItemRefItemID + ").", ConsoleColor.DarkYellow);
                    }
                    if (ItemTypeID1 == 3)
                    {
                        //ITEM_        
                        if (ItemTypeID2 == 1) //TODO: Narrow filters for AvatarInventory
                        {
                            //ITEM_CH
                            //ITEM_EU
                            //AVATAR_
                            byte ItemOptLevel = packet.ReadUInt8();
                            ulong ItemVariance = packet.ReadUInt64();
                            uint ItemData = packet.ReadUInt32();       //Durability
                            byte ItemMagParamNum = packet.ReadUInt8();
                            for (int paramIndex = 0; paramIndex < ItemMagParamNum; paramIndex++)
                            {
                                uint MagParamType = packet.ReadUInt32();
                                uint MagParamValue = packet.ReadUInt32();
                            }

                            byte BindingOptionType = packet.ReadUInt8();   //1 = Socket
                            byte BindingOptionCount = packet.ReadUInt8();
                            for (int BindingOptionIndex = 0; BindingOptionIndex < BindingOptionCount; BindingOptionIndex++)
                            {
                                byte BindingOptionSlot = packet.ReadUInt8();
                                uint BindingOptionID = packet.ReadUInt32();
                                uint BindingOptionNParam1 = packet.ReadUInt32();
                            }

                            byte BindingOptionType0 = packet.ReadUInt8();   //2 = Advanced elixir
                            byte BindingOptionCount0 = packet.ReadUInt8();
                            for (int BindingOptionIndex = 0; BindingOptionIndex < BindingOptionCount0; BindingOptionIndex++)
                            {
                                byte BindingOptionSlot = packet.ReadUInt8();
                                uint BindingOptionID = packet.ReadUInt32();
                                uint BindingOptionOptValue = packet.ReadUInt32();
                            }
                        }
                    }
                }

                byte unkByte1 = packet.ReadUInt8();    //not a counter

                //Masteries
                byte nextMastery = packet.ReadUInt8();
                this.Masteries.Clear();

                while (nextMastery == 1)
                {
                    uint MasteryID = packet.ReadUInt32();
                    byte MasteryLevel = packet.ReadUInt8();
                    this.Masteries.Add(Tuple.Create<uint, byte>(MasteryID, MasteryLevel));
                    nextMastery = packet.ReadUInt8();
                }

                byte unkByte2 = packet.ReadUInt8();    //not a counter

                //Skills
                byte nextSkill = packet.ReadUInt8();
                this.Skills.Clear();

                while (nextSkill == 1)
                {
                    uint SkillID = packet.ReadUInt32();
                    byte SkillEnabled = packet.ReadUInt8();
                    this.Skills.Add(Tuple.Create<uint, byte>(SkillID, SkillEnabled));
                    nextSkill = packet.ReadUInt8();
                }

                //Quests
                this.CompletedQuestsCount = packet.ReadUInt16();
                this.CompletedQuests = packet.ReadUInt32Array((int)this.CompletedQuestsCount);

                this.ActiveQuestCount = packet.ReadUInt8();
                for (int activeQuestIndex = 0; activeQuestIndex < ActiveQuestCount; activeQuestIndex++)
                {
                    uint QuestRefQuestID = packet.ReadUInt32();
                    byte QuestAchivementCount = packet.ReadUInt8();
                    byte QuestRequiresAutoShareParty = packet.ReadUInt8();
                    byte QuestType = packet.ReadUInt8();
                    if (QuestType == 28)
                    {
                        uint remainingTime = packet.ReadUInt32();
                    }
                    byte QuestStatus = packet.ReadUInt8();

                    if (QuestType != 8)
                    {
                        byte QuestObjectiveCount = packet.ReadUInt8();
                        for (int objectiveIndex = 0; objectiveIndex < QuestObjectiveCount; objectiveIndex++)
                        {
                            byte objectiveID = packet.ReadUInt8();
                            byte objectiveStatus = packet.ReadUInt8();        //0 = Done, 1  = On
                            string objectiveName = packet.ReadAscii();
                            byte objectiveTaskCount = packet.ReadUInt8();
                            for (int taskIndex = 0; taskIndex < objectiveTaskCount; taskIndex++)
                            {
                                uint TaskValue = packet.ReadUInt32();
                            }
                        }
                    }

                    if (QuestType == 88)
                    {
                        byte RefObjCount = packet.ReadUInt8();
                        for (int refObjIndex = 0; refObjIndex < RefObjCount; refObjIndex++)
                        {
                            uint RefObjID = packet.ReadUInt32();    //NPCs
                        }
                    }
                }

                byte unkByte3 = packet.ReadUInt8();        //Structure changes!!!

                //CollectionBook
                this.CollectionBookStartedThemeCount = packet.ReadUInt32();
                this.CollectionBook.Clear();

                for (int i = 0; i < CollectionBookStartedThemeCount; i++)
                {
                    uint ThemeIndex = packet.ReadUInt32();
                    uint ThemeStartedDateTime = packet.ReadUInt32();  //SROTimeStamp
                    uint ThemePages = packet.ReadUInt32();
                    this.CollectionBook.Add(Tuple.Create<uint, uint>(ThemeIndex, ThemePages));
                }

                this.UniqueID = packet.ReadUInt32();

                //Position
                this.RegionID = packet.ReadUInt16();
                this.PosX = packet.ReadSingle();
                this.PosY = packet.ReadSingle();
                this.PosZ = packet.ReadSingle();
                this.CurrentPosition = new Position(this.RegionID, this.PosX, this.PosY, this.PosZ);
                this.OriginalPosition = new Position(this.RegionID, this.PosX, this.PosY, this.PosZ);
                this.PosAngle = packet.ReadUInt16();

                //Movement
                byte MovementHasDestination = packet.ReadUInt8();
                byte MovementType = packet.ReadUInt8();
                if (MovementHasDestination == 1)
                {
                    ushort MovementDestinationRegion = packet.ReadUInt16();
                    if (this.RegionID < short.MaxValue)
                    {
                        //World
                        ushort MovementDestinationOffsetX = packet.ReadUInt16();
                        ushort MovementDestinationOffsetY = packet.ReadUInt16();
                        ushort MovementDestinationOffsetZ = packet.ReadUInt16();
                    }
                    else
                    {
                        //Dungeon
                        uint MovementDestinationOffsetX = packet.ReadUInt32();
                        uint MovementDestinationOffsetY = packet.ReadUInt32();
                        uint MovementDestinationOffsetZ = packet.ReadUInt32();
                    }
                }
                else
                {
                    byte MovementSource = packet.ReadUInt8();     //0 = Spinning, 1 = Sky-/Key-walking
                    ushort MovementAngle = packet.ReadUInt16();      //Represents the new angle, character is looking at
                }

                //State
                this.LifeState = packet.ReadUInt8();         //1 = Alive, 2 = Dead
                byte StateunkByte0 = packet.ReadUInt8();
                this.MotionState = packet.ReadUInt8();       //0 = None, 2 = Walking, 3 = Running, 4 = Sitting
                this.Status = packet.ReadUInt8();            //0 = None, 1 = Hwan, 2 = Untouchable, 3 = GameMasterInvincible, 5 = GameMasterInvisible, 5 = ?, 6 = Stealth, 7 = Invisible
                this.WalkSpeed = packet.ReadSingle();
                this.RunSpeed = packet.ReadSingle();
                this.HwanSpeed = packet.ReadSingle();
                this.BuffCount = packet.ReadUInt8();
                for (int i = 0; i < this.BuffCount; i++)
                {
                    uint BuffRefSkillID = packet.ReadUInt32();
                    uint BuffDuration = packet.ReadUInt32();
                    if (Globals.MainWindow.SkillsData.FindIndex(skill => skill.Item1 == BuffRefSkillID) > -1)
                    {
                        var SkillRow = Globals.MainWindow.SkillsData.Find(skill => skill.Item1 == BuffRefSkillID);
                        if (SkillRow.Item2.Contains("1701213281"))
                        {
                            //1701213281 -> atfe -> "auto transfer effect" like Recovery Division
                            byte IsCreator = packet.ReadUInt8();
                        }
                    }
                    else
                    {
                        Meldung("Error while trying to parse character data. Couldn't find a skill with the ID (" + BuffRefSkillID + ").", ConsoleColor.DarkYellow);
                        return;
                    }
                }
                this.CharName = packet.ReadAscii();
                this.JobName = packet.ReadAscii();
                this.JobType = packet.ReadUInt8();
                this.JobLevel = packet.ReadUInt8();
                this.JobExp = packet.ReadUInt32();
                this.JobContribution = packet.ReadUInt32();
                this.JobReward = packet.ReadUInt32();
                this.PVPState = packet.ReadUInt8();                //0 = White, 1 = Purple, 2 = Red
                this.TransportFlag = packet.ReadUInt8();
                this.InCombat = packet.ReadUInt8();
                if (TransportFlag == 1)
                {
                    uint TransportUniqueID = packet.ReadUInt32();
                }

                this.PVPFlag = packet.ReadUInt8();                 //0 = Red Side, 1 = Blue Side, 0xFF = None
                this.GuideFlag = packet.ReadUInt64();
                this.JID = packet.ReadUInt32();
                this.GMFlag = packet.ReadUInt8();

                this.ActivationFlag = packet.ReadUInt8();          //ConfigType:0 --> (0 = Not activated, 7 = activated)
                this.HotkeysCount = packet.ReadUInt8();           //ConfigType:1
                for (int i = 0; i < HotkeysCount; i++)
                {
                    byte HotkeySlotSeq = packet.ReadUInt8();
                    byte HotkeySlotContentType = packet.ReadUInt8();
                    uint HotkeySlotData = packet.ReadUInt32();
                }
                this.AutoHPConfig = packet.ReadUInt16();            //ConfigType:11
                this.AutoMPConfig = packet.ReadUInt16();            //ConfigType:12
                this.AutoUniversalConfig = packet.ReadUInt16();     //ConfigType:13
                this.AutoPotionDelay = packet.ReadUInt8();         //ConfigType:14

                this.BlockedWhisperCount = packet.ReadUInt8();
                this.BlockedWhispers.Clear();
                for (int i = 0; i < BlockedWhisperCount; i++)
                {
                    string Target = packet.ReadAscii();
                    this.BlockedWhispers.Add(Target);
                }

                uint unkUShort0 = packet.ReadUInt32();      //Structure changes!!!
                byte unkByte4 = packet.ReadUInt8();        //Structure changes!!!

                //EOP
            }
            catch
            {
                //Meldung("Error while trying to parse character data.\n[Error Information] " + ex.ToString(), ConsoleColor.DarkYellow);
                Meldung("Error while trying to parse character data.", ConsoleColor.DarkYellow);
            }
        }

        public async void MoveCharacter(Position target, int delay = 0)
        {
            if (delay > 0)
            {
                await Task.Delay(delay);
            }
            Packet movement = new Packet(0x7021);
            movement.WriteUInt8(1); // movement flag
            movement.WriteUInt32(target.RegionID);
            movement.WriteSingle(target.PosX);
            movement.WriteSingle(target.PosY);
            movement.WriteSingle(target.PosZ);
            this.Send(movement);
        }

        public async void AutoCreatePartyMatching(int delay)
        {
            if (delay > 0)
            {
                await Task.Delay(delay);
            }
            string PartyTitle = (string)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoCreatePartyMatchingPartyTitle);
            int PartyMinLevel = (int)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoCreatePartyMatchingPartyMinLevel);
            int PartyMaxLevel = (int)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoCreatePartyMatchingPartyMaxLevel);
            Packet createparty = new Packet(0x7069);
            createparty.WriteUInt32(0); // static
            createparty.WriteUInt32(0); // static
            createparty.WriteUInt8(7); // party property flag (0 = exp free/item free/master only can invite | 1 = exp share/item free/master only can invite | 2 = exp free/item share/master only can invite | 3 = exp share/item share/master only can invite | 4 = exp free/item free/any member can invite | 5 = exp share/item free/any member can invite | 6 = exp free/item share/any member can invite | 7 = exp share/item share/any member can invite)
            createparty.WriteUInt8(0); // party purpose flag (0 = Hunting | 1 = Quest | 2 = Trade | 3 = Thief Union)
            createparty.WriteUInt8(PartyMinLevel); // party minimum level
            createparty.WriteUInt8(PartyMaxLevel); // party maximum level
            createparty.WriteAscii(PartyTitle); // party title
            this.Send(createparty);
        }

        public async void AutoCreateStall(int delay)
        {
            if (delay > 0)
            {
                await Task.Delay(delay);
            }

            Packet createstall = new Packet(0x70B1);
            createstall.WriteAscii("[" + this.CharName + "]'s stall.");
            this.Send(createstall);
        }

        public void ConfirmGameInvitation()
        {
            Packet accept = new Packet(0x3080);
            accept.WriteUInt8(1); // action (1 = accept, 2 = refuse)
            accept.WriteUInt8(1); // static
            this.Send(accept);
        }

        public void RegisterAtEvent(EventsEnum deevent, int BAType = 2)
        {
            if (deevent == EventsEnum.BattleArena)
            {
                Packet register = new Packet(0x74D3);
                register.WriteUInt8((byte)1); // registeration flag (1 = register | 2 = cancel registration)
                register.WriteUInt8((byte)0); // arena type (random, guild, party, job, ..etc)
                register.WriteUInt8((byte)BAType); // arena subtype (1 = Score | 2 = Flag)
                this.Send(register);
            }
            else if (deevent == EventsEnum.CaptureDFlag)
            {
                Packet register = new Packet(0x74B2);
                this.Send(register);
            }
        }

        public void AutoWalkTimer_Tick(object e)
        {
            bool DoWork = false;
            if (this.AutoWalkTimerFlag == 0)
            {
                DoWork = false;
                this.AutoWalkTimerFlag = 1;
            }
            else if (this.AutoWalkTimerFlag == 1)
            {
                DoWork = true;
            }
            if (DoWork)
            {
                try
                {
                    int AddingLength = (int)Globals.GetUserObjectByUQName(this.UniqueName, Globals.UsersInformationObjects.AutoWalkLength);
                    if (AddingLength > 0)
                    {
                        Position newpos = null;
                        this.OriginalPosition.Equalize(out newpos);
                        newpos.PosX = newpos.PosX + AddingLength;
                        if (this.AutoWalkedTimes == 0)
                        {
                            this.MoveCharacter(newpos, 0);
                        }
                        else if (this.AutoWalkedTimes > 0)
                        {
                            this.MoveCharacter(this.OriginalPosition, 0);
                            this.MoveCharacter(newpos, 5000);
                        }
                        this.AutoWalkedTimes++;
                    }
                }
                catch { }
            }
        }

        public void DisconnectModuleSocket()
        {
            try
            {
                if (this.loop != null)
                {
                    this.loop.Abort();
                    this.ag_security = new Security();
                    this.ag_recv_buffer = new TransferBuffer(0x1000, 0, 0);
                    this.ag_packets = new List<Packet>();

                    this.global_delClientDisconnect.Invoke(ref this.ag_socket, Globals.ServerEnum.Agent);
                    this.ag_socket.Close();
                    this.ag_socket = null;

                    AG_List.RemoveAll(ag => ag.UniqueName == this.UniqueName);
                    Globals.StatusEnum status = Globals.GetUserStatus(this.UniqueName);

                    this.Meldung("Client has disconnected.", ConsoleColor.Red);
                    this.DisconnectedBefore = true;
                    this.Connected = false;
                    Globals.MainWindow.AutoRelogin(this.UniqueName, 10000);

                    try
                    {
                        this.AutoWalkTimer.Dispose();
                    }
                    catch { }
                }
            }
            catch { }
        }

        public void Meldung(string msg, ConsoleColor color)
        {
            Console.ForegroundColor = color;
            Console.WriteLine("[" + this.UniqueName + " Agent] " + msg);
            Console.ResetColor();
        }

        public void Send(Packet packet)
        {
            try
            {
                ag_security.Send(packet);
            }
            catch 
            {
                this.DisconnectModuleSocket();
                return;
            }
        }

        public static void SendToA(string _UniqueName, Packet packet)
        {
            foreach (Agent current in AG_List)
            {
                if (_UniqueName == current.UniqueName)
                {
                    try
                    {
                        current.ag_security.Send(packet);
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
            foreach (Agent current in AG_List)
            {
                try
                {
                    current.ag_security.Send(packet);
                }
                catch
                {
                    current.DisconnectModuleSocket();
                    return;
                }
            }
        }
        
        public static object GetObjectByUQName(string _UniqueName, Globals.AgentObjects myobject)
        {
            object _object = null;
            foreach (Agent current in AG_List)
            {
                if (_UniqueName == current.UniqueName)
                {
                    switch (myobject)
                    {
                        case Globals.AgentObjects.ag_packets:
                            {
                                _object = current.ag_packets;
                                break;
                            }
                        case Globals.AgentObjects.ag_recv_buffer:
                            {
                                _object = current.ag_recv_buffer;
                                break;
                            }
                        case Globals.AgentObjects.ag_security:
                            {
                                _object = current.ag_security;
                                break;
                            }
                        case Globals.AgentObjects.ag_socket:
                            {
                                _object = current.ag_socket;
                                break;
                            }
                        case Globals.AgentObjects.AtCharacterSelectionScreen:
                            {
                                _object = current.AtCharacterSelectionScreen;
                                break;
                            }
                        case Globals.AgentObjects.charname:
                            {
                                _object = current.CharName;
                                break;
                            }
                        case Globals.AgentObjects.Connected:
                            {
                                _object = current.Connected;
                                break;
                            }
                        case Globals.AgentObjects.DisconnectedBefore:
                            {
                                _object = current.DisconnectedBefore;
                                break;
                            }
                        case Globals.AgentObjects.locale:
                            {
                                _object = current.locale;
                                break;
                            }
                        case Globals.AgentObjects.loginID:
                            {
                                _object = current.loginID;
                                break;
                            }
                        case Globals.AgentObjects.password:
                            {
                                _object = current.password;
                                break;
                            }
                        case Globals.AgentObjects.UniqueName:
                            {
                                _object = current.UniqueName;
                                break;
                            }
                        case Globals.AgentObjects.username:
                            {
                                _object = current.username;
                                break;
                            }
                        case Globals.AgentObjects.version:
                            {
                                _object = current.version;
                                break;
                            }
                        case Globals.AgentObjects.Welcoming:
                            {
                                _object = current.Welcoming;
                                break;
                            }
                    }
                }
            }
            return _object;
        }

        public static void UpdateObjectByUQName(string _UniqueName, Globals.AgentObjects myobject, object tobeupdated)
        {
            try
            {
                foreach (Agent current in AG_List)
                {
                    if (_UniqueName == current.UniqueName)
                    {
                        switch (myobject)
                        {
                            case Globals.AgentObjects.ag_packets:
                                {
                                    current.ag_packets = (List<Packet>)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.ag_recv_buffer:
                                {
                                    current.ag_recv_buffer = (TransferBuffer)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.ag_security:
                                {
                                    current.ag_security = (Security)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.ag_socket:
                                {
                                    current.ag_socket = (Socket)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.AtCharacterSelectionScreen:
                                {
                                    current.AtCharacterSelectionScreen = (bool)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.charname:
                                {
                                    current.CharName = (string)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.Connected:
                                {
                                    current.Connected = (bool)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.DisconnectedBefore:
                                {
                                    current.DisconnectedBefore = (bool)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.locale:
                                {
                                    current.locale = (uint)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.loginID:
                                {
                                    current.loginID = (uint)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.password:
                                {
                                    current.password = (string)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.UniqueName:
                                {
                                    current.UniqueName = (string)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.username:
                                {
                                    current.username = (string)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.version:
                                {
                                    current.version = (uint)tobeupdated;
                                    break;
                                }
                            case Globals.AgentObjects.Welcoming:
                                {
                                    current.Welcoming = (bool)tobeupdated;
                                    break;
                                }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Globals.MainWindow.Meldung("Error while trying to update object.\n" + ex.ToString(), ConsoleColor.DarkYellow, "Agent Objects");
            }
        }

        public static bool ContainsUser(string UniqueName)
        {
            bool res = false;
            var user = AG_List.FindIndex(ag => ag.UniqueName == UniqueName);
            if (user > -1)
            {
                res = true;
            }
            return res;
        }

        public static void RemoveUser(string UniqueName)
        {
            AG_List.RemoveAll(ag => ag.UniqueName == UniqueName);
        }

        public static void DisconnectUser(string UniqueName)
        {
            var user = AG_List.FindIndex(ag => ag.UniqueName == UniqueName);
            if (user > -1)
            {
                var deuser = AG_List.Find(ag => ag.UniqueName == UniqueName);
                if (deuser.UniqueName == UniqueName)
                {
                    deuser.DisconnectModuleSocket();
                }
            }
        }

        public void Start(string IP, string Port, uint _loginID, string _username, string _password, string _UniqueName, Globals.delClientDisconnect delClientDisconnect)
        {
            if (this.loop != null)
            {
                this.loop.Abort();
                this.ag_security = new Security();
                this.ag_recv_buffer = new TransferBuffer(0x1000, 0, 0);
                this.ag_packets = new List<Packet>();
            }
            this.UniqueName = _UniqueName;
            this.loginID = _loginID;
            this.username = _username;
            this.password = _password;
            this.ag_socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            this.global_delClientDisconnect = delClientDisconnect;
            this.loop = new Thread(new ThreadStart(this.Agent_thread));
            try
            {
                this.ag_socket.Connect(IP, int.Parse(Port));
                Globals.UpdateUsers(this.UniqueName, Globals.ServerEnum.Agent);
                AG_List.Add(this);
            }
            catch
            {
                Meldung("Couldn't connect.", ConsoleColor.DarkYellow);
                this.DisconnectModuleSocket();
                return;
            }
            this.loop.Start();
            this.ag_socket.Blocking = false;
            this.ag_socket.NoDelay = true;
        }
    }
}

