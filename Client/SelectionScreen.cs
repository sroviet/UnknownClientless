using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SilkroadSecurityApi;

namespace Clientless_login
{
    public class SelectionScreen
    {
        public static void Handle(string targetuqname, Packet packet)
        {
            byte action = packet.ReadUInt8();
            byte resultflag = packet.ReadUInt8();
            if (action == 2)
            {
                if (resultflag == 1)
                {
                    List<string> CharactersFound = new List<string>();
                    byte num2 = packet.ReadUInt8();
                    for (int i = 0; i < num2; i++)
                    {
                        uint num8;
                        byte num9;
                        uint num4 = packet.ReadUInt32();
                        string item = packet.ReadAscii();
                        packet.ReadUInt8();
                        packet.ReadUInt8();
                        packet.ReadUInt64();
                        packet.ReadUInt16();
                        packet.ReadUInt16();
                        packet.ReadUInt16();
                        packet.ReadUInt32();
                        packet.ReadUInt32();
                        if (packet.ReadUInt8() == 1)
                        {
                            packet.ReadUInt32();
                        }
                        packet.ReadUInt16();
                        packet.ReadUInt8();
                        byte num6 = packet.ReadUInt8();
                        int num7 = 0;
                        while (num7 < num6)
                        {
                            num8 = packet.ReadUInt32();
                            num9 = packet.ReadUInt8();
                            num7++;
                        }
                        byte num10 = packet.ReadUInt8();
                        for (num7 = 0; num7 < num10; num7++)
                        {
                            num8 = packet.ReadUInt32();
                            num9 = packet.ReadUInt8();
                        }
                        CharactersFound.Add(item);
                    }
                    string plannedcharacter = (string)Globals.GetUserObjectByUQName(targetuqname, Globals.UsersInformationObjects.CharacterName);
                    if (!CharactersFound.Contains(plannedcharacter))
                    {
                        if (Globals.MainWindow.AutoCreate)
                        {
                            Globals.MainWindow.Meldung("Character not found, creating a new character...", ConsoleColor.Cyan, targetuqname);
                            Packet checkname = new Packet(0x7007);
                            checkname.WriteUInt8(0x04); // flag
                            checkname.WriteAscii(plannedcharacter);
                            Agent.SendToA(targetuqname, checkname);
                        }
                    }
                }
            }
            else if (action == 1)
            {
                if (resultflag == 1)
                {
                    Globals.MainWindow.Meldung("Chararacter created successfully.", ConsoleColor.Green, targetuqname);
                    //Globals.MainWindow.char_list.Items.Clear();
                    Packet packet2 = new Packet(0x7007);
                    packet2.WriteUInt8((byte)2);
                    Agent.SendToA(targetuqname, packet2);
                }
                else if (resultflag == 2)
                {
                    Globals.MainWindow.Meldung("Character creation failed.", ConsoleColor.DarkYellow, targetuqname);
                }
            }
            else if (action == 4)
            {
                if (resultflag == 2)
                {
                    Globals.MainWindow.Meldung("Character name is invalid.", ConsoleColor.DarkYellow, targetuqname);
                }
                else if (resultflag == 1)
                {
                    string plannedcharacter = (string)Globals.GetUserObjectByUQName(targetuqname, Globals.UsersInformationObjects.CharacterName);
                    if (Globals.MainWindow.AutoCreate)
                    {
                        Packet createcharacter = new Packet(0x7007);
                        createcharacter.WriteUInt8(0x01); // flag
                        createcharacter.WriteAscii(plannedcharacter); // character name
                        createcharacter.WriteInt32(0x77F); // character ObjID (0x77F = CHAR_CH_MAN_WARRIOR)
                        createcharacter.WriteUInt8(0x22); // maybe related to height and weight (body)
                        createcharacter.WriteInt32(0xE3B); // Suit/Chest ObjID (0xE3B = ITEM_CH_M_CLOTHES_01_BA_A_DEF)
                        createcharacter.WriteInt32(0xE3C); // Trousers/Legs ObjID (0xE3B = ITEM_CH_M_CLOTHES_01_LA_A_DEF)
                        createcharacter.WriteInt32(0xE3D); // Shoes/Boots ObjID (0xE3B = ITEM_CH_M_CLOTHES_01_FA_A_DEF)
                        createcharacter.WriteInt32(0xE33); // Weapon ObjID (0xE3B = ITEM_CH_TBLADE_01_A_DEF)
                        Agent.SendToA(targetuqname, createcharacter);
                    }
                }
            }
        }
    }
}
