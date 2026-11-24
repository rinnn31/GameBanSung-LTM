using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CGameStartedPacket : INetMessage {
        public MessageType Type => MessageType.GameStarted;

        public PlayerInfo[] Players { get; set; }
        public MatchStarterInfo StarterInfo { get; set; }
        public string MapId { get; set; }

        public void Deserialize(NetDataReader reader) {
            Players = reader.GetArray<PlayerInfo>();
            StarterInfo = new MatchStarterInfo();
            StarterInfo.Deserialize(reader);
            MapId = reader.GetString();
        }

        public void Serialize(NetDataWriter writer) {
            writer.PutArray(Players);
            writer.Put(StarterInfo);
            writer.Put(MapId);
        }
    }
}
