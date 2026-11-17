#if UNITY_INCLUDE_TESTS
using GunGunAZ.GameCore.Match;
using GunGunAZ.Shared;
using GunGunAZ.Tests.EditMode.Harness;
using NUnit.Framework;
using UnityEngine;
namespace GunGunAZ.Tests.EditMode {
    public class TurnManagerTests : SimulationFixture {
        [Test] public void RotationSkipsDeadAndResetsMovementAndCooldowns() {
            Match.Players[1].IsAlive=false; Match.Players[2]=Player(2,Vector2.zero); Match.Players[3]=Player(3,Vector2.zero);
            var manager=new TurnManager(Match,new System.Random(123));
            foreach(int slot in new[]{0,2,3,0,2,3}) {
                Match.Players[slot].HasFired=true; Match.Players[slot].MoveBudgetLeft=0; Match.Players[slot].MoveDirection=1; Match.Players[slot].ItemCooldownLeft[0]=2;
                var p=manager.NextTurn(); Assert.That(p.PlayerSlotIdx,Is.EqualTo(slot)); Assert.That(p.HasFired,Is.False); Assert.That(p.MoveBudgetLeft,Is.EqualTo(GameConfig.MoveBudget)); Assert.That(p.MoveDirection,Is.Zero); Assert.That(p.ItemCooldownLeft[0],Is.EqualTo(1)); Assert.That(Mathf.Abs(Match.Wind),Is.LessThanOrEqualTo(GameConfig.WindRange));
            }
        }
        [Test] public void TimeoutIsExactly1500TicksAndHandlesTickWrap() {
            Match.Tick=uint.MaxValue-500; var manager=new TurnManager(Match,new System.Random(123)); manager.NextTurn();
            Match.Tick=unchecked(Match.Tick+1499); Assert.That(manager.IsTimeUp,Is.False); Match.Tick++; Assert.That(manager.IsTimeUp,Is.True);
        }
    }
}
#endif
