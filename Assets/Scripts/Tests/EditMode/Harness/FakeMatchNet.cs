using GunGunAZ.Network;
using LiteNetLib;
using System.Collections.Generic;

namespace GunGunAZ.Tests.EditMode.Harness {
    public sealed class FakeMatchNet : GunGunAZ.GameCore.Match.IMatchNet {
        public readonly List<(INetMessage Message, DeliveryMethod Method)> Sent = new List<(INetMessage, DeliveryMethod)>();
        public void SendToAll(INetMessage message, DeliveryMethod method) => Sent.Add((message, method));
    }
}
