using GunGunAZ.Shared;
using GunGunAZ.Shared.Player;
using LiteNetLib.Utils;
using System.Collections.Generic;

namespace GunGunAZ.Network.Packets {
    public class S2CJoinAcceptedPacket : INetMessage {
        public MessageType Type => MessageType.JoinAccepted;

        public PlayerData[] Players { get; set; }

        public string SelectedMapId { get; set; }

        public string HostPlayerName { get; set; }

        public bool IsHost { get; set; }
        public byte MySlotIdx { get; set; }

        public void Deserialize(NetDataReader reader) {
            Players = new PlayerData[Constants.MaxConnection];
            for (int i = 0; i < Players.Length; i++) {
                if (reader.GetBool()) {
                    Players[i] = PlayerData.Deserialize(reader);
                } else {
                    Players[i] = null;
                }
            }

            SelectedMapId = reader.GetString();
            HostPlayerName = reader.GetString();
            IsHost = reader.GetBool();
            MySlotIdx = reader.GetByte();
        }

        public void Serialize(NetDataWriter writer) {
            for (int i = 0; i < Players.Length; i++) {
                writer.Put(Players[i] != null);
                if (Players[i] != null) {
                    Players[i].Serialize(writer);
                }
            }

            writer.Put(SelectedMapId);
            writer.Put(HostPlayerName);
            writer.Put(IsHost);
            writer.Put(MySlotIdx);
        }
    }
}
