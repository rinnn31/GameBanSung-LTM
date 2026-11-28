namespace GunGunAZ.Network {
    public enum MessageType : byte {
        // C2S message type
        JoinRoom,
        KickPlayer,
        ChangeMap,
        StartGame,
        UpdateItems,
        SceneReady,
        Input,
        ReturnToLobby,
        AddBot,

        // S2S message type
        JoinAccepted,
        JoinRejected,
        PlayerJoined,
        PlayerLeft,
        MapChanged,
        GameStarting,
        GameCountdownAborted,
        GameStarted,
        Snapshot,
        PlayerRespawned,
        PlayerDied,
        PlayerFired,
        PlayerHit,
        PlayerLoadout,
        CrateSpawned,
        CrateCollected,
        MineSpawned,
        MineExploded,
        GameEnded,
        PlayerLobbyStatus
    }
}
