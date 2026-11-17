#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;
using GunGunAZ.Shared;
using GunGunAZ.Shared.Terrain;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests.EditMode.Harness {
    public abstract class SimulationFixture {
        protected ItemDataList Items;
        protected FakeMatchNet Net;
        protected MatchState Match;
        [SetUp] public void SetUp() {
            Items=ScriptableObject.CreateInstance<ItemDataList>();
            Items.List=new List<ItemData>();
            for(int i=0;i<4;i++) {
                var item=ScriptableObject.CreateInstance<ItemData>();
                item.ItemId=(short)(i+1); item.Type=(ItemType)i; item.CooldownTurns=i==0?3:i==3?5:4;
                Items.List.Add(item);
            }
            Net=new FakeMatchNet();
            Match=new MatchState { Terrain=Flat(2000,1000,100), Players=new PlayerIngameData[4], Items=Items, Net=Net };
            Match.Players[0]=Player(0,new Vector2(4,3));
            Match.Players[1]=Player(1,new Vector2(15,3));
        }
        [TearDown] public void TearDown() {
            foreach(var item in Items.List) Object.DestroyImmediate(item);
            Object.DestroyImmediate(Items);
        }
        protected static PlayerIngameData Player(int slot, Vector2 pos) => new PlayerIngameData { PlayerSlotIdx=slot,Position=pos,Facing=1,Hp=GameConfig.PlayerHp,IsAlive=true,MoveBudgetLeft=GameConfig.MoveBudget,ItemIds=new short[] {1,2,3},ItemCooldownLeft=new byte[3] };
        protected static TerrainMask Flat(int width,int height,int ground) {
            var t=new TerrainMask(width,height);
            for(int x=0;x<width;x++) for(int y=0;y<ground;y++) t.SetSolid(x,y,true);
            return t;
        }
        protected void Run(MatchResolver resolver,int limit=3000) {
            for(int i=0;i<limit&&!resolver.IsIdle;i++) { Match.Tick++; resolver.Step(); }
            Assert.That(resolver.IsIdle,Is.True,"Resolver did not become idle.");
        }
    }
}
#endif
