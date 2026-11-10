using GunGunAZ.GameCore.Data;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using GunGunAZ.Shared;
using GunGunAZ.Shared.Player;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore {
    public class GameClient {
        private NetEndpoint _endpoint;

        public PlayerData[] Players { get; private set; }
        public string SelectedMapId { get; private set; }
        public bool IsHost { get; private set; }
        public string HostPlayerName { get; private set; }
        public PlayerData ClientPlayer { get; private set; }
        public List<ItemData> PlayerItems { get; private set; } = new List<ItemData>(6);

        public event Action Connected;
        public event Action<string> Disconnected;

        public event Action JoinAccepted;
        public event Action<int, PlayerData> PlayerJoined;
        public event Action<string> MapChanged;

        public void Connect(string host, int port, PlayerData player) {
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
            _endpoint.Subscribe<S2CMapChangedPacket>(HandleMapChanged);

            transport.StartClient();
            transport.Connect(host, port);
        }

        public bool IsRunning() => _endpoint != null && _endpoint.Transport.IsRunning;

        public void Update() {
            _endpoint?.Poll();
        }

        private void HandleJoinAccepted(int peerId, S2CJoinAcceptedPacket packet, PlayerData player) {
            Players = packet.Players;
            for (int i = 0; i< 4; i++) {
                Debug.Log($"Player {i}: {Players[i] != null}");
            }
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

        private void HandleMapChanged(int peeId, S2CMapChangedPacket packet) {
            SelectedMapId = packet.NewMapId;

            MapChanged?.Invoke(SelectedMapId);
        }

        public void RequestChangeMap(int delta) {
            if (IsHost) {
                _endpoint.SendToAll(new C2SChangeMapPacket() { Delta = delta });
            }
        }

        public void RequestChangeItems(List<ItemData> items) {
            PlayerItems.Clear();
            PlayerItems.AddRange(items);
        }
    }
}
