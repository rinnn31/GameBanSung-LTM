using GunGunAZ.Shared;
using LiteNetLib;
using LiteNetLib.Utils;
using System;
using System.Text;

namespace GunGunAZ.Network {
    public class LiteNetTransport {
        public event Action<int> PeerConnected;
        public event Action<int, string> PeerDisconnected;
        public event Action<int, NetDataReader, DeliveryMethod> DataReceived;

        private readonly EventBasedNetListener _listener;
        private readonly NetManager _manager;
        private readonly string _connectionKey;
        private readonly int _maxPeers;

        public bool IsRunning => _manager.IsRunning;

        public LiteNetTransport(string connectionKey, int maxPeers) {
            _connectionKey = connectionKey;
            _maxPeers = maxPeers;

            _listener = new EventBasedNetListener();
            _manager = new NetManager(_listener) {
                DisconnectTimeout = Constants.DisconnectTimeout
            };

            _listener.ConnectionRequestEvent += OnConnectionRequest;
            _listener.PeerConnectedEvent += peer => PeerConnected?.Invoke(peer.Id);
            _listener.PeerDisconnectedEvent += (peer, info) => {
                string reason = !info.AdditionalData.IsNull && info.AdditionalData.AvailableBytes >=2 ? info.AdditionalData.GetString() : "";
                if (string.IsNullOrEmpty(reason)) reason = info.Reason.ToString();

                PeerDisconnected?.Invoke(peer.Id, reason);
            };
            _listener.NetworkReceiveEvent += OnReceive;
        }

        public bool StartServer(int port) {
            return _manager.Start(port);
        }

        public bool StartClient() {
            return _manager.Start();
        }

        public void Connect(string ip, int port) {
            _manager.Connect(ip, port, _connectionKey);
        }

        public void Send(int peerId, NetDataWriter writer, DeliveryMethod deliveryMethod) {
            LiteNetPeer peer = _manager.GetPeerById(peerId);
            if (peer != null)
                peer.Send(writer, deliveryMethod);
        }

        public void SendToAll(NetDataWriter writer, DeliveryMethod deliveryMethod) {
            _manager.SendToAll(writer, deliveryMethod);
        }

        public void Disconnect(int peerId, string reason = null) {
            LiteNetPeer peer = _manager.GetPeerById(peerId);
            if (peer != null) {
                if (!string.IsNullOrEmpty(reason)) {
                    NetDataWriter writer = new NetDataWriter();
                    writer.Put(reason);

                    peer.Disconnect(writer);
                }
                else peer.Disconnect();
            }

        }

        public void PollEvents() {
            _manager.PollEvents();
        }

        public void Stop() {
            _manager.Stop();
        }

        public int GetLocalPort() {
            return _manager.LocalPort;
        }


        private void OnConnectionRequest(ConnectionRequest request) {
            // Chỉ nhận kết nối đúng key và còn chỗ.
            if (_manager.ConnectedPeersCount < _maxPeers)
                request.AcceptIfKey(_connectionKey);
            else
                request.Reject();
        }

        private void OnReceive(NetPeer peer, NetPacketReader reader,
                               byte channel, DeliveryMethod method) {
            try {
                DataReceived?.Invoke(peer.Id, reader, method);
            } finally {
                reader.Recycle(); // bắt buộc, trả reader về pool
            }
        }
    }
}
