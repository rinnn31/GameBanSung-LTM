namespace GunGunAZ.Network {
    public enum MessageType : byte {
        // C2S message type
        JoinRoom,
        KickPlayer,
        ChangeMap,
        StartGame,
        UpdateItems,
        SceneReady,
        MoveInput,
        Aim,
        Fire,
        UseItem,
        // S2c message type
        JoinAccepted,
        JoinRejected,
        PlayerJoined,
        PlayerLeft,
        MapChanged,
        GameStarting,
        GameCountdownAborted,
        TurnStarted,
        GameStarted,
        PlayerMovementUpdate,
        PlayerFired,
        ItemUsed,
    }
}
