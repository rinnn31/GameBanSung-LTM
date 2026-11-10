namespace GunGunAZ.Network {
    public enum MessageType : byte {
        // C2S message type
        JoinRoom,
        KickPlayer,
        ChangeMap,
        // S2c message type
        JoinAccepted,
        JoinRejected,
        PlayerJoined,
        PlayerLeft,
        MapChanged
    }
}
