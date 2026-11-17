using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerLostPacket : INetMessage {
        public MessageType Type => MessageType.PlayerLost;
        public byte PlayerSlotIdx;
        public LostReason Reason;
        public void Serialize(NetDataWriter w) { w.Put(PlayerSlotIdx); w.Put((byte)Reason); }
        public void Deserialize(NetDataReader r) { PlayerSlotIdx = r.GetByte(); Reason = (LostReason)r.GetByte(); }
    }
}

