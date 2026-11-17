#if UNITY_INCLUDE_TESTS
using GunGunAZ.GameCore.Match;
using GunGunAZ.Shared;
using GunGunAZ.Tests.EditMode.Harness;
using NUnit.Framework;
using UnityEngine;
namespace GunGunAZ.Tests.EditMode {
    public class DamageSystemTests : SimulationFixture {
        [Test] public void FalloffIncludesShooterButExcludesDeadAndOutside() {
            Match.Players[0].Position=Vector2.zero; Match.Players[1].Position=new Vector2(1.25f,0);
            Match.Players[2]=Player(2,new Vector2(3,0)); Match.Players[3]=Player(3,Vector2.zero); Match.Players[3].IsAlive=false;
            var hits=DamageSystem.Compute(Vector2.zero,2.5f,50,Match.Players);
            Assert.That(hits.Count,Is.EqualTo(2)); Assert.That(hits[0].Damage,Is.EqualTo(50)); Assert.That(hits[1].Damage,Is.EqualTo(25)); Assert.That(hits[1].Knockback.x,Is.EqualTo(4));
            Match.Players[0].Hp=10; DamageSystem.Apply(hits,Match.Players); Assert.That(Match.Players[0].Hp,Is.Zero); Assert.That(Match.Players[0].NeedsReliableSync,Is.True); Assert.That(Match.Players[1].Velocity.x,Is.EqualTo(4));
        }
    }
}
#endif
