using LiteNetLib.Utils;

namespace GunGunAZ.GameCore.Data {
    public class InputState : INetSerializable {
        private const int LEFT_BIT = 0;
        private const int RIGHT_BIT = 1;
        private const int JUMP_BIT = 2;
        private const int DOWN_BIT = 3;
        private const int FIRE_BIT = 4;
        private const int MINE_KEY = 5;

        public bool LeftKeyPressed { get; set; } = false;
        public bool RightKeyPressed { get; set; } = false;
        public bool JumpKeyPressed { get; set; } = false;
        public bool DownKeyPressed { get; set; } = false;
        public bool FireKeyPressed { get; set; } = false;
        public bool MineKeyPressed { get; set; } = false;

        public void Serialize(NetDataWriter writer) {
            byte mask = 0;

            SetBit(ref mask, LEFT_BIT, LeftKeyPressed);
            SetBit(ref mask, RIGHT_BIT, RightKeyPressed);
            SetBit(ref mask, JUMP_BIT, JumpKeyPressed);
            SetBit(ref mask, DOWN_BIT, DownKeyPressed);
            SetBit(ref mask, FIRE_BIT, FireKeyPressed);
            SetBit(ref mask, MINE_KEY, MineKeyPressed);
            writer.Put(mask);
        }

        public void Deserialize(NetDataReader reader) {
            byte mask = reader.GetByte();

            LeftKeyPressed = GetBit(mask, LEFT_BIT);
            RightKeyPressed = GetBit(mask, RIGHT_BIT);
            JumpKeyPressed = GetBit(mask, JUMP_BIT);
            DownKeyPressed = GetBit(mask, DOWN_BIT);
            FireKeyPressed = GetBit(mask, FIRE_BIT);
            MineKeyPressed = GetBit(mask, MINE_KEY);
        }

        private static void SetBit(ref byte mask, int bit, bool value) {
            if (value)
                mask |= (byte)(1 << bit);
        }

        private static bool GetBit(byte mask, int bit) {
            return (mask & (1 << bit)) != 0;
        }
    }
}