using GunGi.Network.Packets;
using GunGunAZ.GameCore.Data;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using GunGunAZ.Shared;
using GunGunAZ.GameCore.Data;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore {
    public class GameClient {
        private NetEndpoint _endpoint;

        public PlayerInfo[] Players { get; private set; }
        public string SelectedMapId { get; private set; }
        public bool IsHost { get; private set; }
        public string HostPlayerName { get; private set; }
        public PlayerInfo ClientPlayer { get; private set; }
        public List<ItemData> PlayerItems { get; private set; } = new List<ItemData>(6);

        public event Action Connected;
        public event Action<string> Disconnected;

        public event Action JoinAccepted;
        public event Action<int, PlayerInfo> PlayerJoined;
        public event Action<int> PlayerLeft;
        public event Action<string> MapChanged;
        public event Action<int> GameStarting;
        public event Action GameStarted;
        public event Action GameCountdownAborted;

        public void Connect(string host, int port, PlayerInfo player) {
            if (IsRunning()) {
                Debug.LogError("Client đã kết nối đến 1 server rồi, không thể kết nối thêm");
                return;
            }

            LiteNetTransport transport = new LiteNetTransport(Constants.ConnectionKey, Constants.MaxConnection);
            _endpoint = new NetEndpoint(transport);

            _endpoint.PeerConnected += (id) => {
                Connected?.Invoke();
                _endpoint.Send(id, new C2SJoinRoomPacket() { Player = player });
            };
            _endpoint.PeerDisconnected += (id, reason) => { Disconnected?.Invoke(reason); };

            _endpoint.Subscribe<S2CJoinAcceptedPacket>((id, packet) => HandleJoinAccepted(id, packet, player));
            _endpoint.Subscribe<S2CPlayerJoinedPacket>(HandlePlayerJoined);
            _endpoint.Subscribe<S2CPlayerLeftPacket>(HandlePlayerLeft);

            _endpoint.Subscribe<S2CMapChangedPacket>(HandleMapChanged);
            _endpoint.Subscribe<S2CGameStartingPacket>((id, packet) => GameStarting?.Invoke(packet.SecondsToStart));
            _endpoint.Subscribe<S2CGameCountdownAbortedPacket>((id, packet) => GameCountdownAborted?.Invoke());
            _endpoint.Subscribe<S2CGameStartedPacket>((id, packet) => GameStarted?.Invoke());

            transport.StartClient();
            transport.Connect(host, port);
        }

        public void Close() {
            _endpoint.Close();
            _endpoint = null;

            Players = null;
            SelectedMapId = null;
            IsHost = false;
            HostPlayerName = null;
            ClientPlayer = null;
            PlayerItems.Clear();
        }

        public int Port => _endpoint.Transport.GetLocalPort();

        public bool IsRunning() => _endpoint != null && _endpoint.Transport.IsRunning;

        public void Update() {
            _endpoint?.Poll();
        }

        #region Server To Client
        private void HandleJoinAccepted(int peerId, S2CJoinAcceptedPacket packet, PlayerInfo player) {
            Players = packet.Players;
            SelectedMapId = packet.SelectedMapId;

            ClientPlayer = player;
            HostPlayerName = packet.HostPlayerName;
            IsHost = packet.IsHost;

            JoinAccepted?.Invoke();
        }

        private void HandlePlayerJoined(int peerId, S2CPlayerJoinedPacket packet) {
            Players[packet.PlayerSlotIdx] = packet.Player;

            PlayerJoined?.Invoke(packet.PlayerSlotIdx, packet.Player);
        }

        private void HandlePlayerLeft(int peerId, S2CPlayerLeftPacket packet) {
            for (int i = 0; i < Players.Length; i++) {
                if (Players[i].PlayerName.ToLower() == packet.PlayerName.ToLower()) {
                    Players[i] = null;
                    PlayerLeft?.Invoke(i);
                }
            }
        }

        private void HandleMapChanged(int peerId, S2CMapChangedPacket packet) {
            SelectedMapId = packet.NewMapId;

            MapChanged?.Invoke(SelectedMapId);
        }

        #endregion

        #region Client To Server
        public void RequestChangeMap(int delta) {
            if (IsHost) {
                _endpoint.SendToAll(new C2SChangeMapPacket() { Delta = delta });
            }
        }

        public void RequestChangeItems(List<ItemData> items) {
            PlayerItems.Clear();
            PlayerItems.AddRange(items);
        }

        public void RequestStartGame() {
            if (IsHost) {
                _endpoint.SendToAll(new C2SStartGamePacket());
            }
        }

        public void RequestUpdateItems(List<string> items) {
            _endpoint.SendToAll(new C2SUpdateItemPacket() { Items = items.ToArray() });
        }

        #endregion
    }
}
