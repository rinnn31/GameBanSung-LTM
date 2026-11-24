using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CJoinAcceptedPacket : INetMessage {
        public MessageType Type => MessageType.JoinAccepted;

        public PlayerInfo[] Players { get; set; }

        public string SelectedMapId { get; set; }

        public string HostPlayerName { get; set; }

        public bool IsHost { get; set; }

        public void Deserialize(NetDataReader reader) {
            Players = new PlayerInfo[GameConfig.MaxPlayer];
            for (int i = 0; i < Players.Length; i++) {
                if (reader.GetBool()) {
                    Players[i] = new PlayerInfo();
                    Players[i].Deserialize(reader);
                } else {
                    Players[i] = null;
                }
            }

            SelectedMapId = reader.GetString();
            HostPlayerName = reader.GetString();
            IsHost = reader.GetBool();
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
        }
    }
}
