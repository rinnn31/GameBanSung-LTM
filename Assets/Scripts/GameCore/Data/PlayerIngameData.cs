using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public sealed class PlayerIngameData {
        public int PlayerSlotIdx;
        public Vector2 Position, Velocity;
        public int Facing = 1;
        public float AimAngle;
        public int Hp;
        public bool IsAlive;
        public bool IsGrounded; // Updated by PlayerSim each fixed step.
        public float MoveBudgetLeft;
        public int MoveDirection;
        public bool HasFired;
        public bool ItemUsedThisTurn;
        public short[] ItemIds;
        public byte[] ItemCooldownLeft;
        public bool NeedsReliableSync;
        public bool SyncIsSnap;
    }
}
