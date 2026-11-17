# TASKS.md – Phân công hoàn thiện Main Game (1 tuần)

> **File này viết cho cả người và AI (ChatGPT/Claude) đọc.** Đọc theo thứ tự: mục 0 → mục 1 (hợp đồng) → task của mình. Thiết kế tổng thể nằm ở `DOC.md`. **Quy tắc ưu tiên**: packet (trường, kiểu, kênh), luồng trận, item, đồng bộ nổ → `DOC.md` (mục 5–8) là bản chốt. Hợp đồng **code giữa A và B**, quyền sở hữu file và lịch → file này (mục 1) là bản chốt.

## 0. Bối cảnh & quy tắc

**Đã xong (không làm lại)**: MainMenu, Customize (trang phục), Lobby (kể cả chọn item), kết nối LiteNetLib, đếm ngược, `S2CGameStartedPacket`.

**Mục tiêu tuần này**: chơi trọn 1 trận 2–4 người có item: *đi → ngắm → (dùng item) → bắn → nổ phá đất → trừ máu → thua → Game Over → về Lobby*.

**Vai trò** — Client/UI/packet do **L** làm; server chia **hai mảng độc lập** cho A và B:

| Mã | Ai | Mảng | Tóm tắt |
| -- | -- | ---- | ------- |
| **L** | Trưởng nhóm | Client + UI + Packet | Mọi packet, `GameClient`, scene Game, HUD, input, view, Game Over |
| **A** | Server 1 | **Luồng trận (flow & mạng)** | `GameServer`, `MatchState`, `TurnManager`, khởi tạo trận, xử lý input, vòng lặp tick, đồng bộ vị trí/thua, kết thúc trận, rớt mạng, về Lobby |
| **B** | Server 2 | **Mô phỏng (simulation)** | `TerrainMask`, `PlayerSim`, `ProjectileSim`, `DamageSystem`, `ItemSystem`, `MatchResolver` (xử lý phát bắn → đạn → nổ → hiệu ứng item) |

Cách chia: **A lo "chuyện gì xảy ra khi nào và gửi cho ai"; B lo "vật lý và luật item".** Hai bên chỉ giao tiếp qua các chữ ký ở mục 1.4 nên làm song song được. A không cần biết đạn bay thế nào; B không cần biết lượt/mạng hoạt động ra sao.

**Quy tắc code (AI phải tuân thủ)**

1. Namespace `GunGunAZ.*`. Packet đặt tên `C2S<Tên>Packet` / `S2C<Tên>Packet` trong `Scripts/Network/Packets/`, theo đúng mẫu các packet Lobby đang có.
2. Code server (`Scripts/GameCore/Match/*`, `GameServer.cs`) và `Scripts/Shared/*` **không** kế thừa `MonoBehaviour`, không dùng UI/Renderer. Được dùng `Vector2`, `Vector2Int`, `RectInt`, `Debug.Log`.
3. **Server là nguồn sự thật.** Client chỉ gửi ý định (input) và vẽ theo event nhận về. Mọi input phải được server kiểm tra.
4. Người chơi định danh bằng `PlayerSlotIdx` (0..3, trùng chỉ số trong `GameClient.Players` và `MatchState.Players`).
5. Mọi hằng số gameplay nằm trong `Shared/GameConfig.cs` (của hệ thống) hoặc `ItemData` (của item), không hard-code số trong logic.
6. **Không thêm tính năng ngoài danh sách.** Dùng hình khối placeholder, không art, không âm thanh, không VFX phức tạp.
7. Mỗi người làm trên nhánh `feature/<tên>`; **chỉ sửa file của mình** (bảng sở hữu file, mục 1.5). Cần sửa file người khác thì nhắn người đó.
8. Khi đổi hợp đồng (mục 1) phải sửa file này **và** báo cả nhóm.
9. Server chạy mô phỏng cố định `FixedDt = 1/50 s`; **không dùng `Random` không có seed cố định cho thứ ảnh hưởng kết quả địa hình**, không dùng `Time.deltaTime` trong logic mô phỏng.

**Prompt mẫu cho AI** (dán kèm `DOC.md`, `TASKS.md` và các file liên quan):

```
Mình là thành viên <L|A|B> của dự án Unity GunGunAZ. Đọc DOC.md và TASKS.md.
Hãy làm task <ID> trong TASKS.md. Tuân thủ mục 0 (quy tắc) và mục 1 (hợp đồng).
Chỉ sửa các file ghi ở cột Files. Tạo đủ tiêu chí "Xong khi" của task. Nếu thiếu thông tin thì hỏi lại, đừng tự thêm tính năng.
```

---

## 1. Hợp đồng chung

### 1.1 Quy ước dữ liệu

| Mục | Quy ước |
| --- | ------- |
| Tọa độ thế giới | `Vector2`, gốc ở góc dưới-trái của map, 1 đơn vị = `Constants.PixelsPerUnit` pixel của PNG |
| Tọa độ pixel địa hình | `Vector2Int`/`int`, gốc (0,0) ở góc dưới-trái như `Texture2D`. **Chỉ server** đổi world → pixel (`RoundToInt`), client nhận số nguyên |
| `Facing` | `+1` nhìn phải, `-1` nhìn trái. Đổi theo hướng di chuyển gần nhất |
| `Angle` | **Độ**, tương đối so với `Facing`, trong `[-90, 90]` (`+` là hướng lên). Hướng bắn thực tế = `(Facing * cos(a), sin(a))` |
| `Power` | `float` 0..1 |
| `Wind` | `float` trong `[-WindRange, WindRange]`, gia tốc ngang lên đạn (đơn vị/s²), dương = thổi sang phải. Gửi trong `S2CTurnStartPacket`, dùng cho mọi đạn của lượt đó |
| Thời gian | Server mô phỏng bước cố định `GameConfig.FixedDt = 0.02s` (50 Hz); `MatchState.Tick` tăng 1 mỗi bước. `TurnTimeMs` tính bằng ms; client tự đếm ngược từ lúc nhận `S2CTurnStartPacket` (server mới là đồng hồ chuẩn) |
| Id đạn | `ushort`, tăng dần từ 0 mỗi trận, reset khi trận mới |
| Id item | `short` theo `ItemDataList`; `-1` = không có item |
| Hồi chiêu | Tính theo **lượt của chính người dùng** (DOC mục 7.1) |

### 1.2 Packet

Danh sách, trường, kiểu, kênh của **mọi** packet nằm ở `DOC.md` mục 5.2–5.4 (không chép lại ở đây để tránh lệch). Phân công gửi/nhận:

| Bên | Server **nhận** | Server **gửi** |
| --- | --------------- | --------------- |
| **A** | `C2SSceneReadyPacket`, `C2SMoveInputPacket`, `C2SAimPacket`, `C2SUseItemPacket`, `C2SFirePacket`, `C2SReturnToLobbyPacket` (A viết handler; với `C2SUseItem` và `C2SFire` thì A kiểm tra phần lượt/phase rồi gọi sang B) | `S2CTurnStartPacket`, `S2CPlayerMoveStatePacket`, `S2CPlayerAimPacket`, `S2CPlayerPositionPacket`, `S2CPlayerLostPacket`, `S2CMatchEndPacket`, `S2CReturnToLobbyPacket`, `S2CPlayerLeftPacket` và mọi packet Lobby |
| **B** | – (không subscribe packet nào; được A gọi) | `S2CItemUsedPacket`, `S2CPlayerFirePacket`, `S2CProjectileSpawnPacket`, `S2CProjectileExplodedPacket`, `S2CItemEffectPacket` |
| **L** | Tạo mọi class packet; `GameClient` nhận mọi S2C, gửi mọi C2S | – |

### 1.3 Vòng lặp tick của server (A sở hữu, B bám theo)

Đây là hợp đồng quan trọng nhất giữa A và B. Mỗi bước cố định (`FixedDt`) khi phase phòng là `InGame`:

```
1. match.Tick++
2. Theo phase của lượt:
   Acting    : kiểm tra hết giờ (TurnTimeSeconds) → bỏ lượt, sang Settling
   Resolving : resolver.Step()   ← B; nếu resolver.IsIdle → phase = Settling;
               nếu quá ResolveTimeoutSeconds → resolver.AbortAll()
   Settling  : (không làm gì thêm ở bước này)
3. Với mọi người còn sống: PlayerSim.Step(p, match.Terrain)   ← B (ở MỌI phase)
4. SyncPlayers() ← A, theo thứ tự slot tăng dần:
     - p.NeedsReliableSync  → gửi S2CPlayerPositionPacket (Reliable, IsSnap = p.SyncIsSnap), xóa cờ
     - p đang đi/rơi        → gửi S2CPlayerPositionPacket (Unreliable Sequenced) ~PositionSendRate
     - p vừa đứng yên       → gửi 1 gói cuối Reliable
     - p.Hp <= 0 hoặc PlayerSim báo FellOff → p.IsAlive = false, gửi S2CPlayerLostPacket (Reliable)
5. Phase Settling: nếu resolver.IsIdle và mọi người sống IsSettled (hoặc quá SettleTimeoutSeconds)
     → còn ≥ 2 người sống : NextTurn()  → S2CTurnStartPacket
     → còn ≤ 1 người sống : S2CMatchEndPacket, phase phòng = GameOver
```

**Quy tắc để hai bên không đạp chân nhau**

- **B** chỉ *thay đổi dữ liệu* (`Hp`, `Velocity`, `Position`, `Terrain`, cooldown) và *gửi các packet đạn/nổ/item*. **B không gửi** `S2CPlayerPositionPacket`/`S2CPlayerLostPacket`. Khi B đổi `Hp` hoặc đặt lại vị trí, B đặt `p.NeedsReliableSync = true` (và `p.SyncIsSnap = true` nếu là dịch chuyển/hoán đổi). **A** sẽ gửi.
- **A** chỉ *gửi packet trạng thái người chơi* và điều khiển phase. **A không** tính đạn, nổ, sát thương, luật item.
- Thứ tự trong một tick là cố định (bước 2 trước bước 4) nên packet nổ/hiệu ứng của B luôn đến client **trước** `S2CPlayerPositionPacket`/`S2CPlayerLostPacket` tương ứng.

### 1.4 API code giữa A và B

Chữ ký dưới đây là **bản chốt**; ai đổi phải báo người kia và sửa tại đây. Cả hai bên cùng đọc `DOC.md` mục 6–8 để hiểu hành vi.

```csharp
// ===== A viết: Shared/GameConfig.cs  (static class, theo bảng 6.7 của DOC.md) =====
// FixedDt, PlayerHp, TurnTimeSeconds, MaxItemSlots, MoveBudget, MoveSpeed, Gravity, MaxProjectileSpeed,
// MuzzleOffset, AimSpeedDegPerSec, ChargeTimeSeconds, WindRange, ExplosionRadius, MaxDamage, KnockbackForce,
// PlayerHitRadius, ShooterGraceSeconds, ProjectileMaxLifetimeSeconds, SettleTimeoutSeconds,
// ResolveTimeoutSeconds, SceneLoadTimeoutSeconds, PositionSendRate, CountdownSeconds

// ===== A viết: GameCore/Data/PlayerIngameData.cs =====
public sealed class PlayerIngameData {
    public int PlayerSlotIdx;
    public Vector2 Position, Velocity;
    public int Facing;                 // +1 / -1
    public float AimAngle;             // độ
    public int Hp;
    public bool IsAlive;
    public float MoveBudgetLeft;
    public int MoveDirection;          // -1 / 0 / +1
    public bool HasFired;              // A đặt
    public bool ItemUsedThisTurn;      // B đặt
    public short[] ItemIds;            // item đã chốt theo ô (từ Lobby)
    public byte[] ItemCooldownLeft;    // số lượt còn phải chờ từng ô
    public bool NeedsReliableSync;     // ai đổi Hp/Position ngoài PlayerSim thì đặt true; A gửi rồi xóa
    public bool SyncIsSnap;            // true = dịch chuyển/hoán đổi (client không nội suy)
}

// ===== A viết: GameCore/Match/MatchState.cs =====
public interface IMatchNet { void SendToAll(INetMessage m, DeliveryMethod method); }   // GameServer cài đặt; test dùng FakeMatchNet
public sealed class MatchState {
    public TerrainMask Terrain;
    public PlayerIngameData[] Players;     // index = PlayerSlotIdx, phần tử null = slot trống
    public int CurrentSlot;                // người có lượt
    public float Wind;                     // gió của lượt hiện tại
    public uint Tick;
    public IMatchNet Net;
    public IEnumerable<PlayerIngameData> Alive();
    public void Send(INetMessage m, DeliveryMethod method = DeliveryMethod.ReliableOrdered) => Net.SendToAll(m, method);
}

// ===== B viết: Shared/Terrain/TerrainMask.cs  (đã có; giữ chữ ký, bổ sung nếu thiếu) =====
public int Width, Height;
public bool IsSolid(int px, int py);               // ngoài biên = false
public RectInt CarveCircle(int cx, int cy, int r); // CHỈ số nguyên, tất định: xóa pixel (x-cx)²+(y-cy)² <= r²; trả dirty rect
public int SolidCount { get; }                     // cập nhật mỗi lần carve
public Vector2Int WorldToPixel(Vector2 world);     // RoundToInt(world * Constants.PixelsPerUnit)

// ===== B viết: GameCore/Match/PlayerSim.cs =====
public enum SimResult { None, FellOff }
public static class PlayerSim {
    public static SimResult Step(PlayerIngameData p, TerrainMask t);      // 1 bước FixedDt: đi (MoveDirection, MoveBudgetLeft), bám đất, leo dốc nhỏ, rơi dưới Gravity, áp Velocity (knockback)
    public static bool IsSettled(PlayerIngameData p);                     // đứng yên trên đất
    public static Vector2 FitPosition(TerrainMask t, Vector2 desired);    // nếu desired nằm trong đất thì đẩy lên vị trí trống gần nhất; dùng cho Teleport
    public static Vector2 FindSpawn(TerrainMask t, float x);              // mặt đất đặc đầu tiên dò từ trên xuống tại cột x
}

// ===== B viết: GameCore/Match/ItemSystem.cs =====
public static class ItemSystem {
    public static void OnTurnStart(PlayerIngameData p);   // ItemUsedThisTurn = false; mỗi ô ItemCooldownLeft giảm 1 (min 0). A gọi trước khi gửi S2CTurnStartPacket
    // Item tức thời (Hồi máu). Kiểm tra: ô hợp lệ, hết hồi chiêu, chưa dùng item trong lượt, đúng loại, Hp < PlayerHp.
    // Thành công: áp dụng, đặt cooldown, ItemUsedThisTurn = true, NeedsReliableSync = true, gửi S2CItemUsedPacket, trả true.
    // Thất bại: không đổi gì, trả false. (A đã kiểm tra đúng lượt/phase/chưa bắn trước khi gọi.)
    public static bool TryUseInstant(MatchState m, PlayerIngameData p, int itemSlotIdx);
}

// ===== B viết: GameCore/Match/MatchResolver.cs =====
public interface IMatchResolver {
    // A đã kiểm tra đúng lượt/phase/chưa bắn/Power hợp lệ/góc đã kẹp. B kiểm tra item (nếu itemSlotIdx >= 0),
    // tính Origin + Velocity, tạo đạn, gửi S2CItemUsedPacket (nếu có item) rồi S2CPlayerFirePacket.
    // Trả false (không gửi gì, không đổi gì) nếu item không hợp lệ.
    bool TryBeginShot(PlayerIngameData shooter, float angle, float power, int itemSlotIdx);
    void Step();                 // 1 tick: sinh đạn con đến hạn, bay đạn theo ProjectileId tăng dần, xử lý nổ/Touch/Fizzle
    bool IsIdle { get; }         // không còn đạn đang bay và không còn hàng đợi sinh đạn
    void AbortAll();             // safety net: mọi đạn còn lại Fizzle (gửi S2CProjectileExplodedPacket)
}
public sealed class MatchResolver : IMatchResolver {
    public MatchResolver(MatchState match, ItemDataList items);
}

// ===== B viết: GameCore/Match/ProjectileSim.cs  (thuần C#; client cũng dùng hàm tích phân) =====
public static class ProjectileSimMath {
    // Một bước FixedDt: vel.x += wind*dt; vel.y += Gravity*dt; pos += vel*dt. Dùng cho CẢ server và client (hiển thị).
    public static void Integrate(ref Vector2 pos, ref Vector2 vel, float wind);
    public static void MakeShot(Vector2 shooterPos, int facing, float angle, float power, out Vector2 origin, out Vector2 velocity);
}

// ===== A viết: GameCore/Match/DamageSystem.cs =====
public struct ExplosionHit { public int PlayerSlotIdx; public int Damage; public Vector2 Knockback; }
public static class DamageSystem {
    // Tuyến tính theo khoảng cách: tại tâm = maxDamage, tại biên = 0; knockback = KnockbackForce*(1-d/R) theo hướng từ tâm ra. Tính cho MỌI người sống, kể cả người bắn.
    public static List<ExplosionHit> Compute(Vector2 center, float radius, int maxDamage, IReadOnlyList<PlayerIngameData> players);
    public static void Apply(IReadOnlyList<ExplosionHit> hits, IReadOnlyList<PlayerIngameData> players);  // Hp -= Damage (min 0), Velocity += Knockback, NeedsReliableSync = true
}
```

> `DamageSystem` do **A** làm (hàm thuần, độc lập hoàn toàn) để cân tải với B; B chỉ gọi.

### 1.5 Sở hữu file

| File / thư mục | Chủ |
| -------------- | --- |
| `Network/Packets/*`, `Network/MessageType.cs`, `Network/NetEndpoint.cs`, `Shared/GameEnums.cs` | **L** |
| `GameCore/GameClient.cs`, `UI/**`, `Scenes/Game.unity`, `Prefabs/Player.prefab`, `Prefabs/Projectile.prefab`, `Prefabs/ExplosionVFX.prefab`, `Scenes/Lobby.unity`, `Scenes/MainMenu.unity` | **L** |
| `GameCore/GameServer.cs`, `GameCore/Match/MatchState.cs`, `GameCore/Match/TurnManager.cs`, `GameCore/Match/DamageSystem.cs`, `GameCore/Data/PlayerIngameData.cs`, `Shared/GameConfig.cs`, `Tests/EditMode/Harness/*` | **A** |
| `Shared/Terrain/*`, `GameCore/Match/PlayerSim.cs`, `GameCore/Match/ProjectileSim.cs`, `GameCore/Match/ItemSystem.cs`, `GameCore/Match/MatchResolver.cs`, `GameCore/Data/ItemData.cs`, `GameCore/Data/ItemDataList.cs`, asset item trong `Art/` hoặc `Data/` | **B** |
| `Tests/EditMode/*Tests.cs` | Người viết file được test |

`GameServer.cs` chỉ **A** sửa. B không subscribe packet; mọi thứ B làm được A gọi vào. L chỉ sửa `GameServer.cs` ở phần đã thỏa thuận trong task L2 (nếu có) và báo A.

### 1.6 Cách làm độc lập (stub, fake, test)

1. **Khung hợp đồng trong ngày 1** (mốc **C0**): A đẩy `GameConfig`, `PlayerIngameData`, `MatchState`, `IMatchNet`, `FakeMatchNet` (class test ghi lại các packet đã gửi: `List<(INetMessage, DeliveryMethod)> Sent`). B đẩy **stub** đúng chữ ký ở 1.4 cho `PlayerSim`, `ItemSystem`, `MatchResolver`, `ProjectileSimMath`, `TerrainMask` (nếu thiếu). L đẩy `GameEnums` + class packet (chỉ cần compile). Đẩy vào nhánh chung ngay khi compile được, không chờ hoàn chỉnh.
2. **Hành vi stub** (để A chạy thử luồng khi B chưa xong):
   - `PlayerSim.Step` không làm gì, trả `None`; `IsSettled` = true; `FitPosition` trả `desired`; `FindSpawn(t, x)` trả `(x, 0)`.
   - `ItemSystem.OnTurnStart` không làm gì; `TryUseInstant` trả `false`.
   - `MatchResolver`: `TryBeginShot` trả `true` (không gửi gì), `IsIdle` luôn `true`, `Step`/`AbortAll` rỗng.
3. **A không cần B hoàn chỉnh để test**: dùng stub hoặc tự viết `FakeResolver : IMatchResolver` trong test. **B không cần A hoàn chỉnh**: tự dựng `MatchState` thủ công (`Terrain`, `Players` vài `PlayerIngameData`, `FakeMatchNet`), gọi `resolver.Step()` trong vòng lặp, kiểm tra `Sent` và dữ liệu.
4. Mọi test là EditMode, không cần mở scene, không cần mạng thật.
5. Khi stub được thay bằng bản thật, người chủ đẩy lên nhánh chung và nhắn người kia pull; hành vi thật phải khớp mô tả trong `DOC.md`.

---

## 2. Bảng tổng quan task

Trạng thái: `TODO` / `DOING` / `DONE`. Ước lượng tính bằng giờ làm việc thực.

| ID | Người | Tên task | Phụ thuộc | Ước lượng | Trạng thái |
| -- | ----- | -------- | --------- | --------- | ---------- |
| L1a | L | `GameEnums` + class packet gameplay (khung, compile được) | – | 1.5h | TODO |
| L1b | L | Serialize, `MessageType`, `NetEndpoint` (DeliveryMethod) + sửa packet Lobby | L1a | 2.5h | TODO |
| L2 | L | Nối `GameClient` (event, hàm gửi, SceneReady, ReturnToLobby) | L1b | 4h | TODO |
| L3 | L | Scene Game + `TerrainView` | B1 | 4h | TODO |
| L4 | L | `PlayerView` | L3 | 4h | TODO |
| L5 | L | `InputHandler` (đi, ngắm, nạp lực, bắn, item) | L2 | 5h | TODO |
| L6 | L | `HUDController` + `ItemBarView` | L2 | 5h | TODO |
| L7 | L | `AimIndicatorView` | L4 | 1h | TODO |
| L8 | L | `ProjectileView` + vụ nổ + xóa đất + hiệu ứng item | B3, L3 | 5h | TODO |
| L9 | L | `ClientGameController` (nối event → view) | L2, L4 | 5h | TODO |
| L10 | L | `CameraFollow` | L4 | 2h | TODO |
| L11 | L | Game Over, người thua, thoát, về Lobby | L9 | 4h | TODO |
| A1 | A | Khung hợp đồng: `GameConfig`, `PlayerIngameData`, `MatchState`, `FakeMatchNet` | – | 1.5h | TODO |
| A2 | A | Dọn `GameServer` (phase phòng, host, slot, validate item Lobby) | L1b | 3h | TODO |
| A3 | A | `TurnManager` + test | A1 | 3h | TODO |
| A4 | A | `DamageSystem` + test | A1 | 2h | TODO |
| A5 | A | Khởi tạo trận (Loading, SceneReady, spawn, `TurnStart` đầu) | A1, A2, A3 | 4h | TODO |
| A6 | A | Handler input phase Acting (Move/Aim/UseItem/Fire) + hết giờ | A5 | 5h | TODO |
| A7 | A | Vòng tick + `SyncPlayers` + Settling + `MatchEnd` | A5, A6 | 6h | TODO |
| A8 | A | Thoát, rớt mạng, host rời, về Lobby | A7 | 4h | TODO |
| B1 | B | `TerrainMask` rà soát (CarveCircle số nguyên, SolidCount) + test | – | 2h | TODO |
| B2 | B | `PlayerSim` + test | A1, B1 | 6h | TODO |
| B3 | B | `ProjectileSimMath` + `ProjectileSim` (đạn) + test | A1, B1 | 4h | TODO |
| B4 | B | `ItemData` mở rộng + `ItemSystem` (hồi chiêu, Hồi máu) + test | A1 | 4h | TODO |
| B5 | B | `MatchResolver` lõi: đạn thường, nổ, Fizzle, Exploded + test | A4, B2, B3 | 6h | TODO |
| B6 | B | Dịch chuyển + Hoán đổi trong resolver + test | B4, B5 | 4h | TODO |
| B7 | B | Mưa bom trong resolver + test | B5 | 3h | TODO |
| T1 | A+B+L | Tích hợp & chơi thử 2–4 máy, sửa lỗi | A8, B7, L11 | 1–1.5 ngày | TODO |
| T2 | L | Build Windows + hướng dẫn chơi | T1 | 2h | TODO |

Tổng khối lượng: L ≈ 44h, A ≈ 28.5h, B ≈ 29h. A và B xong sớm thì nhận bớt việc từ L (xem mục 7, "Việc có thể chuyển").

---

## 3. Task của L (client + UI + packet)

Dùng **hình khối placeholder** (Sprite vuông/tròn của Unity), không art. L không tự tính logic gameplay: chỉ gửi input và vẽ theo event. Riêng quỹ đạo đạn thì dùng `ProjectileSimMath.Integrate` của B (chỉ để hiển thị, không va chạm).

### L1a – `GameEnums` + class packet (khung)
- **Files**: `Shared/GameEnums.cs`, `Network/Packets/*.cs` (chỉ cần khai báo field + constructor, compile được)
- **Việc cần làm**: tạo `LostReason`, `ProjectileOutcome`, `ProjectileKind`, `ItemType`, `HitInfo` (DOC mục 5.3). Tạo class cho **mọi packet mới** ở DOC mục 5.2 (đúng tên, đúng field, đúng kiểu). **Làm trong 1.5h đầu ngày 1** vì A và B cần import.
- **Xong khi**: [ ] Project compile; [ ] tên và field khớp 100% DOC 5.2.

### L1b – Serialize, `MessageType`, `NetEndpoint`
- **Files**: `Network/Packets/*.cs`, `Network/MessageType.cs`, `Network/NetEndpoint.cs`
- **Việc cần làm**: cài `Serialize/Deserialize` theo mẫu packet Lobby; thêm id vào `MessageType`; `Send/SendToAll` nhận `DeliveryMethod`; sửa packet cũ: `S2CJoinAcceptedPacket` (+`MySlotIdx`), `S2CPlayerLeftPacket` (`PlayerName` → `PlayerSlotIdx`).
- **Xong khi**: [ ] mỗi packet gửi và nhận được (1 host + 1 client, log giá trị); [ ] hai kênh Reliable/Unreliable Sequenced hoạt động.

### L2 – Nối `GameClient`
- **Files**: `GameCore/GameClient.cs`, `UI/Scenes/LobbyScene.cs` (chuyển scene)
- **Việc cần làm**
  - Event cho mọi packet S2C gameplay: `TurnStarted`, `PlayerMoveStateChanged`, `PlayerAimChanged`, `ItemUsed`, `PlayerFired`, `ProjectileSpawned`, `ProjectileExploded`, `ItemEffectApplied`, `PlayerPositionUpdated`, `PlayerLost`, `MatchEnded`, `ReturnedToLobby`.
  - Hàm gửi: `SendSceneReady()`, `SendMove(int dir)`, `SendAim(float angle)`, `SendUseItem(int itemSlotIdx)`, `SendFire(float angle, float power, int itemSlotIdx)`, `SendReturnToLobby()`.
  - Lưu `MySlotIdx`; xử lý `S2CPlayerLeftPacket` theo slot; `GameStarted` → load scene `Game`; `ReturnedToLobby` → load scene `Lobby`.
- **Xong khi**: [ ] code compile khi gọi `GameManager.Instance.Client.SendMove(1)` và đăng ký event; [ ] bấm Bắt đầu ở Lobby → mọi máy vào scene Game (scene rỗng cũng được).

### L3 – Scene Game + `TerrainView`
- **Files**: `Scenes/Game.unity`, `UI/Game/Views/TerrainView.cs`, `UI/Scenes/GameScene.cs`
- **Việc cần làm**: camera 2D cố định nhìn toàn map; `GameScene` nạp map theo `SelectedMapId` bằng `TerrainLoader` (tạo `TerrainMask`); `TerrainView` dựng `Texture2D` từ mask (Point filter); `Apply(RectInt dirty)` cập nhật vùng thay đổi. Thêm scene Game vào Build Settings. Làm độc lập, không cần mạng (chờ B1 để có `CarveCircle`).
- **Xong khi**: [ ] vào scene Game thấy đúng map đã chọn; [ ] gọi thử `CarveCircle` rồi `Apply(dirty)` thấy lỗ.

### L4 – `PlayerView`
- **Files**: `Prefabs/Player.prefab`, `UI/Game/Views/PlayerView.cs`
- **Việc cần làm**: prefab hình khối + tên + thanh HP + nòng súng xoay; `SetState(position, facing, hp, isSnap)` (nội suy Lerp; **isSnap = đặt thẳng, không nội suy**); `SetAim(angle)`; `SetAlive(bool)`. Mỗi người một màu. Dùng skin từ `PlayerData` nếu có.
- **Xong khi**: [ ] spawn đủ người đúng vị trí; [ ] đi mượt, không giật theo gói 20 Hz; [ ] `isSnap` nhảy thẳng.

### L5 – `InputHandler`
- **Files**: `UI/Game/InputHandler.cs`
- **Việc cần làm** (chỉ hoạt động khi đang là lượt của mình, còn sống, phase Acting):
  - A/D: nhấn → `SendMove(±1)`, thả → `SendMove(0)`; chỉ gửi khi trạng thái đổi.
  - Lên/Xuống: đổi góc cục bộ `AimSpeedDegPerSec`, kẹp `[-90,90]`, gửi `SendAim` tối đa ~20 lần/giây (+1 lần cuối khi thả phím).
  - Phím 1–3 / click ô item: **Hồi máu** → `SendUseItem(slot)` ngay; **item đạn** → chọn/bỏ chọn cục bộ (HUD highlight). Không cho chọn khi ô còn hồi chiêu, đã dùng item trong lượt, hoặc đã bắn.
  - Giữ Space: `Power` tăng 0→1 trong `ChargeTimeSeconds`; thả: `SendFire(angle, power, selectedItemSlot hoặc -1)` rồi khóa input tới lượt sau. Hết giờ khi đang giữ Space thì **không** bắn.
- **Xong khi**: [ ] bấm phím → server nhận đúng packet (xem log); [ ] không điều khiển được khi không phải lượt; [ ] chỉ bắn 1 lần/lượt; [ ] chỉ dùng 1 item/lượt.

### L6 – `HUDController` + `ItemBarView`
- **Files**: `UI/Game/HUDController.cs`, `UI/Game/ItemBarView.cs`, Canvas trong scene Game
- **Việc cần làm**: "Đến lượt <tên>"; đồng hồ đếm ngược (dừng khi đã bắn); gió (text/mũi tên + số); thanh lực khi giữ Space; danh sách người chơi + HP + trạng thái "đã thua"; thanh item (icon, phím tắt, số lượt hồi chiêu từ `ItemCooldowns`, highlight ô đang chọn, làm mờ khi không dùng được); thông báo "<tên> dùng <item>" khi nhận `ItemUsed`.
- **Xong khi**: [ ] mỗi `TurnStart` cập nhật tên, đồng hồ, gió, hồi chiêu trên mọi máy.

### L7 – `AimIndicatorView`
- **Files**: `UI/Game/AimIndicatorView.cs`
- **Việc cần làm**: đoạn thẳng từ người có lượt theo hướng `(Facing*cos(a), sin(a))`; cập nhật theo `PlayerAim`; ẩn khi không phải lượt hoặc đã bắn.
- **Xong khi**: [ ] mọi máy thấy đường ngắm của người có lượt đổi theo phím Lên/Xuống.

### L8 – `ProjectileView` + nổ + xóa đất + hiệu ứng item
- **Files**: `Prefabs/Projectile.prefab`, `Prefabs/ExplosionVFX.prefab`, `UI/Game/Views/ProjectileView.cs`
- **Việc cần làm**
  - Nhận `PlayerFired`/`ProjectileSpawned`: tạo đạn tại `Origin` với `Velocity`, mỗi bước 50 Hz (tích lũy `Time.deltaTime`) gọi `ProjectileSimMath.Integrate` với `Wind` của lượt. **Không kiểm tra va chạm.** Màu/hình theo `ProjectileKind`.
  - Nhận `ProjectileExploded`: snap đạn về `Position`, xóa đạn, rồi theo `Outcome`: `Explode` → `mask.CarveCircle(CenterPx, RadiusPx)` + `TerrainView.Apply(dirty)` + vòng tròn nổ ~0.3s + số sát thương từ `Hits`; `Touch` → hiệu ứng nhỏ; `Fizzle` → chỉ xóa.
  - Nhận `ItemEffectApplied`: Dịch chuyển/Hoán đổi — chớp tại `FromPos`/`ToPos`; Hoán đổi `TargetSlot = -1` → hiện "Trượt!". (Vị trí thật đặt bởi `S2CPlayerPositionPacket` với `IsSnap`.)
- **Xong khi**: [ ] lỗ địa hình khớp giữa các máy (`TerrainSolidCount` ở `S2CTurnStartPacket` khớp); [ ] nhiều bom con nổ chồng nhau vẫn đúng; [ ] không để lại đối tượng đạn/nổ thừa.

### L9 – `ClientGameController`
- **Files**: `UI/Game/ClientGameController.cs`
- **Việc cần làm**: khi scene Game load: spawn `PlayerView` từ `Client.Players`, dựng `TerrainMask`, gọi `SendSceneReady()`. Đăng ký mọi event của `GameClient` và đẩy vào view/HUD/Input: `PlayerPositionUpdated → PlayerView` (**lọc theo `Tick`: bỏ gói có Tick ≤ Tick đã áp dụng của người đó, trừ `IsSnap`**), `PlayerMoveStateChanged`, `PlayerAimChanged` (cũng lọc Tick), `TurnStarted → HUD + Input.SetMyTurn + so TerrainSolidCount (lệch thì Debug.LogError)`, `ItemUsed`, `PlayerFired/ProjectileSpawned/ProjectileExploded/ItemEffectApplied → L8`, `PlayerLost`, `MatchEnded`. Hủy đăng ký khi `OnDestroy`.
- **Xong khi**: [ ] mọi event đều được xử lý, không `NullReference`; [ ] quay về Menu rồi vào lại vẫn chạy (không rò handler).

### L10 – `CameraFollow`
- **Files**: `UI/Game/CameraFollow.cs`
- **Việc cần làm**: camera mượt theo người có lượt → theo đạn/bom khi bay → về người kế tiếp; không ra ngoài map. Nếu map vừa màn hình thì camera cố định (task này có thể cắt).
- **Xong khi**: [ ] camera không giật, không ra ngoài map.

### L11 – Game Over, thua, thoát, về Lobby
- **Files**: `UI/Game/GameOverPanel.cs`, `UI/Game/ClientGameController.cs`
- **Việc cần làm**
  - `PlayerLost`: `PlayerView.SetAlive(false)`; nếu là mình thì hiện "Bạn đã thua" (vẫn xem tiếp).
  - `MatchEnded` (**không tự đếm người sống**): hiện `GameOverPanel` ("<tên> thắng" hoặc "Hòa" khi `WinnerSlotIdx = -1`). Nút **Thoát** (đóng kết nối, về MainMenu); nút **Về Lobby** chỉ host thấy (`SendReturnToLobby`), người khác thấy "Chờ host...".
  - `ReturnedToLobby` → load Lobby.
  - `Esc`: nút "Thoát trận" → đóng kết nối, về MainMenu. `Client.Disconnected` (mất host): hiện thông báo rồi về MainMenu.
- **Xong khi**: [ ] chơi tới còn 1 người → đúng người thắng ở mọi máy; [ ] hai người cuối thua cùng lúc → Hòa; [ ] host bấm Về Lobby → mọi máy về Lobby với đúng danh sách; [ ] Esc hoặc host thoát → về Menu, vào lại phòng mới được.

---

## 4. Task của A (luồng trận & mạng)

Toàn bộ code của A là C# thuần, kiểm thử bằng EditMode test với `FakeMatchNet` và stub của B (mục 1.6).

### A1 – Khung hợp đồng
- **Files**: `Shared/GameConfig.cs`, `GameCore/Data/PlayerIngameData.cs`, `GameCore/Match/MatchState.cs`, `Tests/EditMode/Harness/FakeMatchNet.cs`
- **Việc cần làm**: tạo đúng như mục 1.4: hằng số theo bảng 6.7 DOC.md (kèm `FixedDt`), `PlayerIngameData`, `MatchState`, `IMatchNet`, `FakeMatchNet`. **Đẩy lên nhánh chung trong 1.5h đầu ngày 1** (B đang chờ).
- **Xong khi**: [ ] compile; [ ] B và L đọc được; [ ] `FakeMatchNet` ghi lại được packet đã gửi.

### A2 – Dọn `GameServer`
- **Files**: `GameCore/GameServer.cs`
- **Việc cần làm** (kiểm tra từng mục, đã đúng thì bỏ qua)
  - Phase phòng theo DOC mục 4: `Lobby → Countdown → Loading → InGame → GameOver → Lobby`; phòng khóa ở mọi phase trừ `Lobby`.
  - `_hostId` gán bằng `peerId` của người vào slot 0; chỉ host đổi map/bắt đầu/về Lobby.
  - `HandleClientDisconnected`: giải phóng slot, xóa khỏi `_connectionMappings`; gửi `S2CPlayerLeftPacket` theo `PlayerSlotIdx`.
  - `S2CJoinAcceptedPacket`: điền `MySlotIdx`.
  - `HandleUpdateItems`: validate (`Items == null || ...`, độ dài ≤ `MaxItemSlots`, không trùng id, id tồn tại trong `ItemDataList`, chỉ nhận ở `Lobby`); chốt item khi bắt đầu đếm ngược.
  - Đếm ngược chạy trên main thread (không gọi `SendToAll` từ thread pool).
  - `GameServer` không gọi `GameManager.Instance`; truyền `MapDataList` và `ItemDataList` lúc `Start()`.
  - `GameServer` cài `IMatchNet` (bọc `_endpoint.SendToAll(m, method)`).
- **Xong khi**: [ ] host có `_hostId` đúng; [ ] sau khi bắt đầu, người mới bị từ chối "Phòng đang chơi rồi"; [ ] người rời Lobby xong thì người khác vào lại được slot đó; [ ] item trùng/quá số ô bị server từ chối.

### A3 – `TurnManager`
- **Files**: `GameCore/Match/TurnManager.cs`, `Tests/EditMode/TurnManagerTests.cs`
- **Việc cần làm**: giữ người có lượt; thứ tự theo slot tăng dần (vòng lại), bỏ qua `!IsAlive`; `NextTurn()` random `Wind` trong `[-WindRange, WindRange]`, reset `MoveBudgetLeft`, `HasFired = false`, `MoveDirection = 0`, gọi `ItemSystem.OnTurnStart(p)`; đếm `TurnTimeSeconds` theo tick; `bool IsTimeUp`. Nhận `Random` có seed để test.
- **Xong khi**: [ ] 4 người, slot 1 đã thua → thứ tự 0,2,3,0,2,3; [ ] hết giờ → `IsTimeUp = true`; [ ] gió luôn trong khoảng cho phép; [ ] `HasFired`/`MoveBudgetLeft` được reset mỗi lượt.

### A4 – `DamageSystem`
- **Files**: `GameCore/Match/DamageSystem.cs`, `Tests/EditMode/DamageSystemTests.cs`
- **Việc cần làm**: theo chữ ký 1.4 và DOC mục 6.8: tính cho mọi người sống (kể cả người bắn), tuyến tính, knockback theo hướng từ tâm ra, `Apply` trừ Hp (không âm), cộng `Velocity`, đặt `NeedsReliableSync`.
- **Xong khi**: [ ] test: tại tâm = `MaxDamage`, giữa bán kính = một nửa, ngoài bán kính = 0 và không knockback; [ ] người bắn đứng trong bán kính vẫn bị trúng; [ ] người đã chết không bị tính.

### A5 – Khởi tạo trận
- **Files**: `GameCore/GameServer.cs`, `GameCore/Match/MatchState.cs`
- **Việc cần làm**: sau `S2CGameStartedPacket`: phase `Loading`; tạo `MatchState` (`TerrainMask` theo `SelectedMapId`, `PlayerIngameData` cho từng người từ `Players` + item đã chốt, cooldown = 0); chờ `C2SSceneReadyPacket` của tất cả (timeout `SceneLoadTimeoutSeconds`, ai chưa sẵn sàng → xử lý như `Disconnected`); chọn vị trí spawn (`MapData.SpawnPoints` nếu có, không thì rải đều + `PlayerSim.FindSpawn`); gửi `S2CPlayerPositionPacket` (Reliable, `IsSnap = true`) cho từng người; gọi `TurnManager` để gửi `S2CTurnStartPacket` đầu (kèm `TerrainSolidCount`, `ItemCooldowns`).
- **Xong khi**: [ ] 2 client cùng thấy vị trí spawn, cùng người có lượt đầu, cùng gió; [ ] client load chậm vẫn nhận đủ sự kiện; [ ] client không báo Ready → bị loại sau timeout, trận vẫn bắt đầu với người còn lại.

### A6 – Handler input phase Acting
- **Files**: `GameCore/GameServer.cs`
- **Việc cần làm**: mọi handler kiểm tra: đúng người có lượt, còn sống, phase = `Acting`, và các điều kiện ở bảng "Server từ chối input" trong DOC mục 6.3. Gói không hợp lệ thì bỏ qua, không crash.
  - `C2SMoveInput`: đặt `MoveDirection` (chỉ khi còn `MoveBudgetLeft`); gửi `S2CPlayerMoveStatePacket` khi đổi hướng/dừng.
  - `C2SAim`: kẹp `Angle` vào `[-90, 90]`; gửi `S2CPlayerAimPacket` (có `Tick`).
  - `C2SUseItem`: kiểm tra chưa bắn rồi gọi `ItemSystem.TryUseInstant`. (Vị trí/Hp mới do `SyncPlayers` gửi.)
  - `C2SFire`: chưa bắn trong lượt; `Power` ngoài [0,1] thì bỏ; gọi `resolver.TryBeginShot(...)`; nếu `true`: `HasFired = true`, dừng di chuyển người bắn (gửi MoveState dir 0), phase = `Resolving`, dừng đồng hồ lượt.
  - Hết giờ mà chưa bắn: dừng di chuyển (MoveState dir 0), bỏ lượt (item không bị trừ), sang `Settling`.
- **Xong khi**: [ ] gửi sai lượt/spam/sai phase không làm hỏng trạng thái; [ ] sau khi bắn không đi/ngắm/dùng item được nữa; [ ] hết giờ khi đang giữ Space → không bắn; [ ] kiểm thử bằng `FakeResolver` và stub B.

### A7 – Vòng tick + `SyncPlayers` + Settling + `MatchEnd`
- **Files**: `GameCore/GameServer.cs`, `GameCore/Match/MatchState.cs`
- **Việc cần làm**: cài đúng vòng tick ở mục 1.3. `GameServer.Update(dt)` tích lũy `dt`, chạy bước cố định `FixedDt`. `SyncPlayers`: gửi Position Reliable khi `NeedsReliableSync`, Unreliable Sequenced ~`PositionSendRate` khi đang đi/rơi, gói cuối Reliable khi đứng yên; đặt `Tick` đúng; phát hiện `Hp <= 0`/`FellOff` → `IsAlive = false` + `S2CPlayerLostPacket`; `ResolveTimeoutSeconds` → `AbortAll()`. Settling: chờ resolver idle và mọi người `IsSettled` (hoặc `SettleTimeoutSeconds`), rồi `NextTurn()` hoặc `S2CMatchEndPacket` (phase `GameOver`) khi còn ≤ 1 người sống; hai người cuối chết cùng lúc → `WinnerSlotIdx = -1`.
- **Mốc nhỏ để L test sớm** (làm theo thứ tự): (a) ready + position + `TurnStart` + move/aim → (b) fire + resolver + Position/Lost → (c) MatchEnd.
- **Xong khi**: [ ] mốc (a) xong ngày 3 (**M1**); [ ] bắn → `S2CPlayerFire`, … , `S2CProjectileExploded`, `S2CPlayerPosition` (Hp mới), rồi `TurnStart` kế tiếp; [ ] không bao giờ gửi `S2CMatchEndPacket` khi còn đạn đang bay; [ ] người rơi vực → `Lost(FellOff)` đúng một lần.

### A8 – Thoát, rớt mạng, host rời, về Lobby
- **Files**: `GameCore/GameServer.cs`, `GameCore/Match/MatchState.cs`
- **Việc cần làm**: `HandleClientDisconnected` khi `InGame`: nếu còn sống → `S2CPlayerLostPacket(Quit/Disconnected)` rồi `S2CPlayerLeftPacket`; nếu đang có lượt ở `Acting` → sang `Settling` ngay; nếu đã bắn → đạn vẫn chạy hết (đạn thuộc server). Host rời (mọi phase) → đóng phòng. Ở `GameOver`: nhận `C2SReturnToLobbyPacket` từ host → reset `MatchState`, phase `Lobby`, giữ Players/map/item, gửi `S2CReturnToLobbyPacket`.
- **Xong khi**: [ ] tắt app 1 client giữa trận: các máy còn lại chơi tiếp; [ ] người có lượt thoát: lượt chuyển sang người kế trong ~1 giây; [ ] host thoát: client nhận `Disconnected`; [ ] về Lobby xong chơi lại trận thứ hai bình thường (địa hình dựng lại từ PNG, cooldown về 0).

---

## 5. Task của B (mô phỏng)

Toàn bộ code của B là C# thuần, kiểm thử bằng EditMode test với `MatchState` dựng tay và `FakeMatchNet` (do A viết ở A1).

### B1 – `TerrainMask`
- **Files**: `Shared/Terrain/TerrainMask.cs`, `Tests/EditMode/TerrainMaskTests.cs`
- **Việc cần làm**: đảm bảo có `Width/Height`, `IsSolid` (ngoài biên = false), `CarveCircle(cx, cy, r)` chỉ dùng số nguyên và trả dirty rect, `SolidCount`, `WorldToPixel`. **Làm trước tiên** vì L3/L8 cần.
- **Xong khi**: [ ] test: `IsSolid` đúng trên mask mẫu; [ ] `CarveCircle` xóa đúng các pixel trong bán kính và `SolidCount` giảm tương ứng; [ ] gọi 2 lần cùng tham số cho cùng kết quả (tất định); [ ] carve sát biên không lỗi.

### B2 – `PlayerSim`
- **Files**: `GameCore/Match/PlayerSim.cs`, `Tests/EditMode/PlayerSimTests.cs`
- **Việc cần làm**: `Step` theo `FixedDt`: nếu có `MoveDirection` và còn `MoveBudgetLeft` thì đi `MoveSpeed*dt`, trừ budget, cập nhật `Facing`; bám mặt đất (dò `IsSolid` theo cột); leo dốc nhỏ, đứng lại nếu vách quá cao; nếu dưới chân trống thì rơi theo `Gravity`; áp `Velocity` (knockback) rồi giảm dần; rơi qua đáy/ra ngoài map thì trả `FellOff` (không tự gửi packet). `IsSettled`, `FitPosition`, `FindSpawn`. **Thay stub bằng bản thật trước giữa ngày 2** (A cần cho M1).
- **Xong khi**: [ ] test: đi đúng quãng `MoveBudget` rồi dừng; [ ] đào mất đất dưới chân → rơi → đáp xuống đất mới; [ ] rơi qua đáy → `FellOff`; [ ] knockback đẩy người đi rồi rơi đúng; [ ] `FitPosition` đưa điểm nằm trong đất lên chỗ trống; [ ] `FindSpawn` trả điểm trên mặt đất.

### B3 – `ProjectileSimMath` + `ProjectileSim`
- **Files**: `GameCore/Match/ProjectileSim.cs`, `Tests/EditMode/ProjectileSimTests.cs`
- **Việc cần làm**: `ProjectileSimMath.Integrate` và `MakeShot` (vận tốc đầu = `Power * MaxProjectileSpeed` theo hướng bắn, `Origin` = vị trí + `MuzzleOffset` theo hướng bắn). Lớp `ProjectileSim` (đạn trên server): `Id`, `Kind`, `ItemId`, `OwnerSlotIdx`, `Position`, `Velocity`, tuổi; `Step(terrain, wind, players)` trả trạng thái `Flying`/`Hit`/`OutOfMap`/`Expired`; đạn chạm điểm đặc của mask hoặc hitbox người chơi (`PlayerHitRadius`, bỏ qua người bắn trong `ShooterGraceSeconds`) → `Hit`; ra ngoài biên trái/phải/đáy → `OutOfMap`; quá `ProjectileMaxLifetimeSeconds` → `Expired`; bay lên cao hơn đỉnh map thì vẫn tiếp tục. **Tất định**: không `Random`, không `Time.deltaTime`. **Thay stub `ProjectileSimMath` bằng bản thật trước ngày 3** (L8 cần).
- **Xong khi**: [ ] test: bắn lên không gió → rơi lại trong phạm vi tính tay; có gió thì lệch đúng chiều; [ ] bắn vào tường đất → `Hit` tại điểm chạm; [ ] bắn ra ngoài map → `OutOfMap`; [ ] không chạm người bắn trong `ShooterGraceSeconds`; [ ] cùng input chạy 2 lần cho cùng quỹ đạo.

### B4 – `ItemData` mở rộng + `ItemSystem`
- **Files**: `GameCore/Data/ItemData.cs`, `GameCore/Data/ItemDataList.cs`, `GameCore/Match/ItemSystem.cs`, `Tests/EditMode/ItemSystemTests.cs`, asset 4 item
- **Việc cần làm**: thêm vào `ItemData` các trường ở DOC mục 7.4 (`Type`, `CooldownTurns`, `HealAmount`, `SwapSearchRadius`, `Child*`); `ItemDataList.Get(short id)`; tạo 4 asset item với giá trị khởi điểm ở DOC mục 7.2. `ItemSystem`: `OnTurnStart` (reset `ItemUsedThisTurn`, giảm cooldown), `TryUseInstant` (Hồi máu), hàm dùng nội bộ `ValidateForFire(p, itemSlotIdx)` (ô hợp lệ, hết hồi chiêu, chưa dùng item trong lượt, loại phải là item đạn) và `CommitUse(p, itemSlotIdx)` (đặt cooldown, `ItemUsedThisTurn = true`).
- **Xong khi**: [ ] test: Hồi máu cộng `HealAmount`, không vượt `PlayerHp`; [ ] Hồi máu khi đầy máu bị từ chối và **không** trừ item/cooldown; [ ] dùng xong ô có `ItemCooldownLeft = CooldownTurns`, giảm 1 mỗi lần `OnTurnStart`, dùng lại được đúng lượt thứ N; [ ] chỉ 1 item mỗi lượt; [ ] Hồi máu bị từ chối khi gọi từ đường bắn, item đạn bị từ chối khi gọi `TryUseInstant`; [ ] `S2CItemUsedPacket` được gửi đúng một lần.

### B5 – `MatchResolver` lõi
- **Files**: `GameCore/Match/MatchResolver.cs`, `Tests/EditMode/MatchResolverTests.cs`
- **Việc cần làm** (chỉ đạn thường): `TryBeginShot` (item = -1): `MakeShot`, tạo `ProjectileSim` với `Id` tăng dần, gửi `S2CPlayerFirePacket`. `Step`: duyệt đạn theo `Id` tăng dần; `Hit` + `Normal` → `Explode`: `CarveCircle(WorldToPixel(center), RadiusPx)` → `DamageSystem.Compute/Apply` → gửi `S2CProjectileExplodedPacket` (`Outcome = Explode`, `CenterPx`, `RadiusPx`, `Hits`); `OutOfMap`/`Expired` → `Fizzle`. `IsIdle`, `AbortAll`. **B không gửi Position/Lost** (mục 1.3).
- **Xong khi**: [ ] test: bắn vào tường → đúng một `S2CProjectileExplodedPacket(Explode)` với `CenterPx/RadiusPx` nguyên, `SolidCount` giảm; [ ] người trong bán kính bị trừ Hp, `NeedsReliableSync = true`, có trong `Hits`; [ ] bắn trượt ra ngoài map → `Fizzle`, `IsIdle` thành true; [ ] `AbortAll` Fizzle mọi đạn; [ ] hai resolver chạy cùng input cho cùng chuỗi packet.

### B6 – Dịch chuyển + Hoán đổi
- **Files**: `GameCore/Match/MatchResolver.cs`, `GameCore/Match/ItemSystem.cs`, `Tests/EditMode/MatchResolverTests.cs`
- **Việc cần làm**: `TryBeginShot` với item đạn: `ValidateForFire`, `CommitUse`, gửi `S2CItemUsedPacket` rồi `S2CPlayerFirePacket` (`ItemId`, `Kind = Teleport/Swap`). Khi `Hit` → `Outcome = Touch`, **không** đục/sát thương:
  - **Dịch chuyển**: `ToPos = PlayerSim.FitPosition(...)` tại điểm chạm; đặt người bắn, `NeedsReliableSync = true`, `SyncIsSnap = true`; gửi `Exploded(Touch)` rồi `S2CItemEffectPacket(Teleport, TargetSlot = -1, FromPos, ToPos)`.
  - **Hoán đổi**: tìm người sống, khác người bắn, gần điểm chạm nhất trong `SwapSearchRadius`; có → đổi chỗ hai bên (giữ `Facing`), cả hai `NeedsReliableSync` + `SyncIsSnap`, gửi Effect với `TargetSlot` đúng; không có → Effect `TargetSlot = -1`, không đổi gì.
  - `Fizzle` với item đạn: item mất, vẫn tính cooldown.
- **Xong khi**: [ ] test: Dịch chuyển đặt đúng vị trí, điểm chạm nằm trong đất thì được đẩy lên; [ ] Hoán đổi có mục tiêu → vị trí hai bên đổi, Effect đúng `SourceSlot/TargetSlot/FromPos/ToPos`; [ ] Hoán đổi không có ai trong bán kính → Effect `TargetSlot = -1`, vị trí giữ nguyên; [ ] không chọn người đã chết hoặc chính người bắn; [ ] Dịch chuyển không đục đất, `SolidCount` giữ nguyên.

### B7 – Mưa bom
- **Files**: `GameCore/Match/MatchResolver.cs`, `Tests/EditMode/MatchResolverTests.cs`
- **Việc cần làm**: đạn đánh dấu (`Kind = BombMarker`) chạm → `Touch`, không đục/sát thương, rồi đưa `ChildCount` bom vào hàng đợi: quả `i` có `Origin.x = Position.x + (i − (ChildCount−1)/2) × ChildSpread`, `Origin.y = min(Position.y + ChildDropHeight, đỉnh map)`, `Velocity = (0,0)`, sinh sau `i × ChildSpawnInterval` giây; mỗi lần sinh gửi `S2CProjectileSpawnPacket` (`ParentId` = id marker, `Kind = Bomb`). Bom nổ như đạn thường nhưng dùng `ChildExplosionRadius`/`ChildMaxDamage`. `IsIdle` chỉ true khi marker, mọi bom và hàng đợi đều xong. Marker `Fizzle` thì không có bom.
- **Xong khi**: [ ] test: `ChildCount` quả được sinh đúng vị trí và thứ tự thời gian; [ ] mỗi bom có `S2CProjectileExplodedPacket` riêng, đúng thứ tự `ProjectileId`; [ ] nhiều bom chồng nhau cho `SolidCount` xác định (chạy 2 lần như nhau); [ ] `IsIdle` đúng trong lúc còn hàng đợi.

---

## 6. Tích hợp & hoàn thiện

### T1 – Tích hợp và chơi thử (A + B + L, cùng làm)
- Kịch bản kiểm tra (đánh dấu khi pass):
  - [ ] 2 máy: chơi trọn trận đến Game Over, rồi Về Lobby và chơi trận thứ hai.
  - [ ] 4 máy: thứ tự lượt đúng, người thua bị bỏ qua.
  - [ ] Hết 30s không bắn → sang lượt kế; item không bị trừ.
  - [ ] Bắn trượt (ra ngoài map) → lượt kết thúc, không treo.
  - [ ] Đào đất làm người khác rơi → thua `FellOff`.
  - [ ] Hồi máu: tăng HP, không kết thúc lượt, đúng hồi chiêu, đầy máu thì bị từ chối.
  - [ ] Dịch chuyển: người bắn xuất hiện tại điểm chạm, không nội suy trượt; dịch chuyển xuống vực → thua.
  - [ ] Hoán đổi: có mục tiêu → đổi chỗ; không có mục tiêu → "Trượt!".
  - [ ] Mưa bom: các bom nổ lần lượt, lượt chỉ kết thúc sau quả cuối; không hiện Game Over giữa lúc bom còn rơi.
  - [ ] Hai người thua cùng lúc → Hòa.
  - [ ] Người không có lượt rớt mạng → trận tiếp tục; người có lượt rớt mạng → chuyển lượt; người bắn rớt mạng khi đạn còn bay → đạn vẫn xử lý xong.
  - [ ] Host thoát → client về Menu.
  - [ ] Địa hình sau nhiều vụ nổ giống nhau trên các máy (`TerrainSolidCount` không báo lỗi).
  - [ ] Firewall Windows: đã cho phép UDP khi chạy lần đầu.
- Chỉnh số cho dễ chơi trong `GameConfig` và `ItemData` (không thêm tính năng).

### T2 – Build (L)
- Build Windows x86_64, thứ tự scene `MainMenu → Customize → Lobby → Game`, nén .zip, thử chạy trên máy không có Unity Editor, viết 5 dòng hướng dẫn chơi nhanh.

---

## 7. Lịch 7 ngày

| Ngày | L (client/UI/packet) | A (luồng trận) | B (mô phỏng) | Mốc cuối ngày |
| ---- | -------------------- | -------------- | ------------ | ------------- |
| 1 | **L1a (sáng)**, L1b, bắt đầu L3 | **A1 (sáng)**, A2, bắt đầu A3 | **B1**, stub PlayerSim/Item/Resolver (sáng), bắt đầu B2 | **C0**: hợp đồng code + packet merge vào nhánh chung |
| 2 | L2, L3, L4 | A3, A4, A5 | B2 xong (bản thật), B3 bắt đầu | `GameClient` có event + hàm gửi; `PlayerSim` thật |
| 3 | L5 (đi, ngắm), L9 (lõi), L6 (lượt, gió) | A6, **A7 mốc (a)** | B3 xong, B4 | **M1**: 2 máy thấy nhau, đi và ngắm theo lượt |
| 4 | L5 (bắn, item), L8 | A7 mốc (b) | B4 xong, B5 | **M2**: bắn, nổ, trừ máu |
| 5 | L6 (thanh item), L9 xong, L11, L7, L10 | A7 mốc (c), A8 | B6, B7 | **M3**: item hoạt động, chơi trọn 1 trận có item |
| 6 | T1 | T1 | T1 | Sửa lỗi, chơi thử 2–4 máy |
| 7 | T2 | dự phòng | dự phòng | Bản build chạy được |

**Việc có thể chuyển** để cân tải khi A/B xong sớm: L7 (`AimIndicatorView`), L10 (`CameraFollow`), phần "Game Over/Quit" của L11 → giao cho A hoặc B sau khi xong task của mình (nhắn L, tránh sửa trùng file).

**Nếu trễ, cắt theo thứ tự**: B7 Mưa bom → L10 camera cố định → thanh lực/gió dạng text đơn giản → hiệu ứng nổ (chỉ xóa đất) → nội suy vị trí (nhảy thẳng tới vị trí mới) → Hoán đổi. **Không cắt**: ready/lượt/gió, đi, ngắm, bắn, nổ phá đất, sát thương, thua, `MatchEnd`, rớt mạng, Hồi máu, Dịch chuyển, về Lobby.

---

## 8. Ngoài phạm vi (không làm tuần này)

Âm thanh, VFX đẹp, art thật, nhảy, thêm item ngoài 4 item, nhiều loại vũ khí, chat, discovery, tạm dừng trận, replay, bot, team, đổi trang phục khi đang trong phòng.


## Cập nhật bàn giao A (17/11/2026)

- A1–A8 đã có implementation luồng server và test: khởi tạo, countdown/loading/ready, input theo lượt, tick/sync/lost/match end, disconnect và quay về Lobby.
