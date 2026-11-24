using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin khi nguời dùng thay đổi trạng thái điều khiển
    /// </summary>
    public class C2SInputPacket : INetMessage {
        public MessageType Type => MessageType.Input;

        public InputState State { get; set; }

        public void Deserialize(NetDataReader reader) {
            State = new InputState();
            State.Deserialize(reader);
        }

        public void Serialize(NetDataWriter writer) {
            State.Serialize(writer);
        }
    }
}
