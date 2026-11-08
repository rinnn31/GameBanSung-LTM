using LiteNetLib;
using LiteNetLib.Utils;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.Network {
    public class NetEndpoint {
        public event Action<int> PeerConnected;
        public event Action<int, string> PeerDisconnected;

        public LiteNetTransport Transport { get; private set; }

        private readonly NetDataWriter _writer = new NetDataWriter();
        private readonly Dictionary<MessageType, Action<int, NetDataReader>> _handlers
            = new Dictionary<MessageType, Action<int, NetDataReader>>();

        public NetEndpoint(LiteNetTransport transport) {
            Transport = transport;
            Transport.PeerConnected += OnPeerConnected;
            Transport.PeerDisconnected += OnPeerDisconnected;
            Transport.DataReceived += OnDataReceived;
        }

        public void Subscribe<T>(Action<int, T> handler) where T : INetMessage, new() {
            MessageType type = new T().Type;

            Action<int, NetDataReader> wrapper = (peerId, reader) => {
                T msg = new T();
                msg.Deserialize(reader);
                handler(peerId, msg);
            };

            if (_handlers.TryGetValue(type, out var existing))
                _handlers[type] = existing + wrapper;
            else
                _handlers[type] = wrapper;
        }

        public void ClearSubscriptions() {
            _handlers.Clear();
        }

        public void Send(int peerId, INetMessage message, DeliveryMethod deliveryMethod = DeliveryMethod.ReliableOrdered) {
            if (Transport == null) return;
            Write(message);
            Transport.Send(peerId, _writer, deliveryMethod);
        }

        public void SendToAll(INetMessage message, DeliveryMethod deliveryMethod = DeliveryMethod.ReliableOrdered) {
            if (Transport == null) return;
            Write(message);
            Transport.SendToAll(_writer, deliveryMethod);
        }

        public void Disconnect(int peerId, string reason = null) {
            Transport?.Disconnect(peerId, reason);
        }

        public void Poll() {
            Transport?.PollEvents();
        }

        public void Close() {
            if (Transport == null) return;

            Transport.PeerConnected -= OnPeerConnected;
            Transport.PeerDisconnected -= OnPeerDisconnected;
            Transport.DataReceived -= OnDataReceived;
            Transport.Stop();
            Transport = null;
            _handlers.Clear();
        }

        private void Write(INetMessage message) {
            _writer.Reset();
            _writer.Put((byte)message.Type);
            message.Serialize(_writer);
        }

        private void OnPeerConnected(int peerId) {
            PeerConnected?.Invoke(peerId);
        }

        private void OnPeerDisconnected(int peerId, string reason) {
            PeerDisconnected?.Invoke(peerId, reason);
        }

        private void OnDataReceived(int peerId, NetDataReader reader) {
            if (reader.AvailableBytes < 1) return;

            MessageType type = (MessageType)reader.GetByte();
            if (_handlers.TryGetValue(type, out var handler)) {
                try {
                    handler(peerId, reader);
                }
                catch (Exception e) {
                    Debug.LogError($"Lỗi xử lý message {type}: {e}");
                }
            }
        }
    }
}