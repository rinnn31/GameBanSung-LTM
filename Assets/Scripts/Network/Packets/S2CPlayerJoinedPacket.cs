using GunGunAZ.Shared.Player;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerJoinedPacket : INetMessage {
        public MessageType Type => MessageType.PlayerJoined;

        public PlayerData Player {  get; set; }

        public int PlayerSlotIdx { get; set; }

        public void Deserialize(NetDataReader reader) {
            Player = PlayerData.Deserialize(reader);
            PlayerSlotIdx = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            Player.Serialize(writer);
            writer.Put(PlayerSlotIdx);
        }
    }
}
