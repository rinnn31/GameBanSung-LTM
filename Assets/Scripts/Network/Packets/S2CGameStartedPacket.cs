using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.Network.Packets {
    public class S2CGameStartedPacket : INetMessage {
        public MessageType Type => MessageType.GameStarted;

        public Vector2[] PlayerStartPos { get; set; }

        public void Deserialize(NetDataReader reader) {
            //PlayerStartPos = new Vector2[reader.GetInt()];
            //for (int i = 0; i < PlayerStartPos.Length; i++) {
            //    PlayerStartPos[i].x = reader.GetInt();
            //    PlayerStartPos[i].y = reader.GetInt();
            //}
        }

        public void Serialize(NetDataWriter writer) {
            //writer.Put(PlayerStartPos.Length);
            //for (int i = 0; i < PlayerStartPos.Length; i++) {
            //    writer.Put(PlayerStartPos[i].x);
            //    writer.Put(PlayerStartPos[i].y);
            //}
        }
    }
}
