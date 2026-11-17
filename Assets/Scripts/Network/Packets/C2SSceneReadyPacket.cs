using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin gửi khi phía client đã setup xong scene, server cần chờ gói tin này từ tất cả player thì mới bắt đầu lượt chơi
    /// </summary>
    public class C2SSceneReadyPacket : INetMessage {
        public MessageType Type => MessageType.SceneReady;

        public void Deserialize(NetDataReader reader) {
        }

        public void Serialize(NetDataWriter writer) {
        }
    }
}
