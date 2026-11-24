using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    /// <summary>
    /// Gói tin gửi từ server đến tất cả client để đồng bộ trạng thái
    /// </summary>
    public class S2CSnapshotPacket : INetMessage {
        public MessageType Type => MessageType.Snapshot;

        public uint Tick { get; set; }
        public PlayerSnapshot[] PlayerSnaps { get; set; }

        public void Deserialize(NetDataReader reader) {
            Tick = reader.GetUInt();
            PlayerSnaps = reader.GetArray<PlayerSnapshot>();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Tick);
            writer.PutArray(PlayerSnaps);
        }
    }
}
