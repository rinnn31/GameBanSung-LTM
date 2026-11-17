using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class S2CMatchEndPacket : INetMessage {
        public MessageType Type => MessageType.MatchEnd;
        public sbyte WinnerSlotIdx = -1;
        public void Serialize(NetDataWriter w) { w.Put(WinnerSlotIdx); }
        public void Deserialize(NetDataReader r) { WinnerSlotIdx = r.GetSByte(); }
    }
}

