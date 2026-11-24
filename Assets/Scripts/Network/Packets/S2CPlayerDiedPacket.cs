using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerDiedPacket : INetMessage {
        public MessageType Type => MessageType.PlayerDied;

        public string PlayerName { get; set; }
        public string DamagedSource { get; set; }
        public int RemainingLiveCount { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
            DamagedSource = reader.GetString();
            RemainingLiveCount = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
            writer.Put(DamagedSource);
            writer.Put(RemainingLiveCount);
        }
    }
}
