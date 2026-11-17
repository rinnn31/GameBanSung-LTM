namespace GunGunAZ.Network {
    public enum MessageType : byte {
        // C2S message type
        JoinRoom,
        KickPlayer,
        ChangeMap,
        StartGame,
        UpdateItems,
        // S2c message type
        JoinAccepted,
        JoinRejected,
        PlayerJoined,
        PlayerLeft,
        MapChanged,
        GameStarting,
        GameCountdownAborted,
        GameStarted,
        ItemUsed = 20,
        PlayerFire = 22,
        ProjectileSpawn = 23,
        ProjectileExploded = 24,
        ItemEffect = 25,
        SceneReady = 13,
        TurnStart = 14,
        MoveInput = 15,
        PlayerMoveState = 16,
        Aim = 17,
        PlayerAim = 18,
        UseItem = 19,
        Fire = 21,
        PlayerPosition = 26,
        PlayerLost = 27,
        MatchEnd = 28,
        ReturnToLobby = 29,
        RequestReturnToLobby = 30
    }
}
