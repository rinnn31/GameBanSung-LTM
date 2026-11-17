using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    /// <summary>
    /// Gói tin thông báo đến lượt chơi tiếp theo
    /// </summary>
    public class S2CTurnStartPacket : INetMessage {
        public MessageType Type => MessageType.TurnStarted;

        public byte PlayerIdx { get; set; }

        public int TurnTimeMs { get; set; }

        public float MoveBudget { get; set; }

        public float WindForce { get; set; }

        public byte[] ItemCooldowns { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerIdx = reader.GetByte();
            TurnTimeMs = reader.GetInt();
            MoveBudget = reader.GetFloat();
            WindForce = reader.GetFloat();
            ItemCooldowns = reader.GetBytesWithLength();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerIdx);
            writer.Put(TurnTimeMs);
            writer.Put(MoveBudget);
            writer.Put(WindForce);
            writer.PutArray(ItemCooldowns, ItemCooldowns.Length);
        }
    }
}
