using GunGunAZ.GameCore.Data;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using GunGunAZ.Shared;
using GunGunAZ.Shared.Player;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GunGunAZ.GameCore {
    public  class GameServer {
        private enum GamePhase : byte { Lobby, MainGame }

        private NetEndpoint _endpoint;

        private GamePhase _phase = GamePhase.Lobby;
        private PlayerData[] _players = new PlayerData[Constants.MaxConnection];
        private Dictionary<int, PlayerData> _connectionMappings = new Dictionary<int, PlayerData>();
        private int _hostId;

        private int _selectedMapIndex;

        public bool Start() {
            if (IsRunning()) {
                Debug.LogError("Server đang chạy, không thể chạy thêm 1 server mới");
                return false;
            }

            LiteNetTransport transport = new LiteNetTransport(Constants.ConnectionKey, Constants.MaxConnection);
            _endpoint = new NetEndpoint(transport);

            _endpoint.Subscribe<C2SJoinRoomPacket>(HandleJoinRoomPacket);
            _endpoint.Subscribe<C2SChangeMapPacket>(HandleChangeMap);

            _phase = GamePhase.Lobby;
            _connectionMappings.Clear();
            _selectedMapIndex = 0;

            return transport.StartServer(0);
        }

        public void Stop() {
            _endpoint.Close();
            _endpoint = null;
        }

        public bool IsRunning() => _endpoint != null && _endpoint.Transport.IsRunning;

        public int GetServerPort() {
            if (_endpoint != null) {
                return _endpoint.Transport.GetLocalPort();
            } else return -1;
        }

        public void Update() {
            _endpoint?.Poll();
        }

        private void HandleJoinRoomPacket(int id, C2SJoinRoomPacket packet) {
            PlayerData player = packet.Player;

            if (_phase != GamePhase.Lobby) {
                _endpoint.Disconnect(id, "Phòng đang chơi rồi");
                return;
            }
            if (_players.Any(p => p != null && p.IsSamePlayer(player))) {
                _endpoint.Disconnect(id, "Tên đã có người trong phòng sử dụng");
                return;
            }
            if (_players.All(p => p != null)) {
                _endpoint.Disconnect(id, "Phòng đầy người");
                return;
            }

            bool isHost = false;
            int slotId = 0;
            for (int i = 0; i< _players.Length; i++) {
                if (_players[i] == null) {
                    if (i == 0) {
                        isHost = true;
                    }
                    _players[i] = player;
                    slotId = i;
                    break;
                }
            }
            _connectionMappings[id] = player;

            _endpoint.Send(id, new S2CJoinAcceptedPacket() { 
                Players = _players, 
                SelectedMapId = GameManager.Instance.MapDatas.List[_selectedMapIndex].Id, 
                HostPlayerName = _connectionMappings[_hostId].PlayerName,
                IsHost = isHost

            });
            foreach (var i in _connectionMappings.Keys) {
                if (_connectionMappings[i] != player) {
                    _endpoint.Send(i, new S2CPlayerJoinedPacket() { Player = player, PlayerSlotIdx = slotId });
                }
            }
        }

        private void HandleChangeMap(int id, C2SChangeMapPacket packet) {   Debug.Log("Is host: " +  (id == _hostId));
            if (id != _hostId || !_connectionMappings.ContainsKey(id) || _phase != GamePhase.Lobby) return;

            List<MapData> maps = GameManager.Instance.MapDatas.List;
            _selectedMapIndex = (_selectedMapIndex + packet.Delta + maps.Count) % maps.Count;

            _endpoint.SendToAll(new S2CMapChangedPacket() { NewMapId = maps[_selectedMapIndex].Id });
        }
    }
}
