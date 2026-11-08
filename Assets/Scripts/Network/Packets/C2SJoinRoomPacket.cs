using GunGunAZ.Shared.Player;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class C2SJoinRoomPacket : INetMessage {
        public MessageType Type => MessageType.JoinRoom;

        public PlayerData Player { get; set; }

        public void Deserialize(NetDataReader reader) {
            Player = PlayerData.Deserialize(reader);
        }

        public void Serialize(NetDataWriter writer) {
            if (Player != null) Player.Serialize(writer);
        }
    }
}
