using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerLobbyStatusPacket : INetMessage {
        public MessageType Type => MessageType.PlayerLobbyStatus;

        public string PlayerName { get; set; }

        public bool IsInLobby { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
            IsInLobby = reader.GetBool();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
            writer.Put(IsInLobby);
        }
    }
}
