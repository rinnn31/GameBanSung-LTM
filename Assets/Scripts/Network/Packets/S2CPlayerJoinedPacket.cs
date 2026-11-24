using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerJoinedPacket : INetMessage {
        public MessageType Type => MessageType.PlayerJoined;

        public PlayerInfo Player {  get; set; }

        public byte PlayerSlotIdx { get; set; }

        public void Deserialize(NetDataReader reader) {
            Player = new PlayerInfo();
            Player.Deserialize(reader);
            PlayerSlotIdx = reader.GetByte();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Player);
            writer.Put(PlayerSlotIdx);
        }
    }
}
