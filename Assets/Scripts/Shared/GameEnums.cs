namespace GunGunAZ.Shared {
    public enum LostReason : byte { HpZero, FellOff, Quit, Disconnected }
    public enum ProjectileOutcome : byte { Explode, Touch, Fizzle }
    public enum ProjectileKind : byte { Normal, Teleport, Swap, BombMarker, Bomb }
    public enum ItemType : byte { Heal, Teleport, Swap, BombRain }
    public struct HitInfo { public byte PlayerSlotIdx; public byte Damage; }
}
