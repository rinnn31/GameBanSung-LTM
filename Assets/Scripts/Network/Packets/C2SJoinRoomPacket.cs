using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin yêu cầu tham gia phòng khi client kết nối được chủ phòng
    /// </summary>
    public class C2SJoinRoomPacket : INetMessage {
        public MessageType Type => MessageType.JoinRoom;

        public PlayerInfo Player { get; set; }

        public void Deserialize(NetDataReader reader) {
            Player = new PlayerInfo();
            Player.Deserialize(reader);
        }

        public void Serialize(NetDataWriter writer) {
            if (Player != null) Player.Serialize(writer);
        }
    }
}
