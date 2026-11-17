using GunGunAZ.GameCore.Data;
using GunGunAZ.Network;
using GunGunAZ.Shared.Terrain;
using LiteNetLib;
using System.Collections.Generic;

namespace GunGunAZ.GameCore.Match {
    public interface IMatchNet { void SendToAll(INetMessage message, DeliveryMethod method); }

    // A orchestrates these calls; B supplies the simulation. Tests inject a fake.
    public interface IMatchSimulation {
        SimResult Step(PlayerIngameData player, TerrainMask terrain);
        bool IsSettled(PlayerIngameData player);
        UnityEngine.Vector2 FitPosition(TerrainMask terrain, UnityEngine.Vector2 desired);
        UnityEngine.Vector2 FindSpawn(TerrainMask terrain, float x);
        void OnTurnStart(PlayerIngameData player);
        bool TryUseInstant(MatchState match, PlayerIngameData player, int slot);
    }

    public sealed class MatchState {
        public TerrainMask Terrain;
        public ItemDataList Items; // Match-owned catalogue, also used by instant items.
        public PlayerIngameData[] Players;
        public int CurrentSlot = -1;
        public float Wind;
        public uint Tick;
        public IMatchNet Net;

        public IEnumerable<PlayerIngameData> Alive() {
            if (Players == null) yield break;
            foreach (PlayerIngameData player in Players)
                if (player != null && player.IsAlive) yield return player;
        }

        public void Send(INetMessage message, DeliveryMethod method = DeliveryMethod.ReliableOrdered) => Net?.SendToAll(message, method);
    }
}
