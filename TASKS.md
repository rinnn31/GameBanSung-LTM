# TASKS.md – Phân công gameplay (1 tuần)

> **File này viết cho cả người và AI (ChatGPT/Claude) đọc.** Đọc theo thứ tự: mục 0 → mục 1 (hợp đồng) → task của mình. Thiết kế tổng thể nằm ở `DOC.md`; khi mâu thuẫn, **mục 1 của file này thắng** (đây là bản chốt cho đợt gameplay).

## 0. Bối cảnh & quy tắc

**Đã xong (không làm lại)**: MainMenu, kết nối LiteNetLib, Lobby, Customize, đếm ngược, `S2CGameStartedPacket`.

**Mục tiêu tuần này**: chơi trọn 1 trận 2–4 người: *đi → ngắm → bắn → nổ phá đất → trừ máu → thua → Game Over*. Chỉ làm đúng các việc trong file này.

**Vai trò**

| Mã | Ai | Phạm vi |
| -- | -- | ------- |
| **L** | Trưởng nhóm (đã làm Lobby) | Packet, nối `GameClient`/`GameServer`, sửa lỗi Lobby |
| **A** | Thành viên 1 | Server gameplay (logic thuần C#) |
| **B** | Thành viên 2 | UI/Client gameplay (scene Game) |

**Quy tắc code (AI phải tuân thủ)**

1. Namespace `GunGunAZ.*`. Packet đặt tên `C2S<Tên>Packet` / `S2C<Tên>Packet` trong `Scripts/Network/Packets/`, theo đúng mẫu các packet Lobby đang có.
2. Code server (`Scripts/GameCore/Match/*`, `GameServer.cs`) và `Scripts/Shared/*` **không** kế thừa `MonoBehaviour`, không dùng UI/Renderer. Được dùng `Vector2`, `Debug.Log`.
3. **Server là nguồn sự thật.** Client chỉ gửi ý định (input) và vẽ theo event nhận về. Mọi input phải được server kiểm tra.
4. Người chơi định danh bằng `PlayerSlotIdx` (0..3, trùng chỉ số trong `GameClient.Players`).
5. Mọi hằng số gameplay nằm trong `Shared/GameConfig.cs`, không hard-code số trong logic.
6. **Không thêm tính năng ngoài danh sách.** Dùng hình khối placeholder, không art, không âm thanh, không VFX.
7. Mỗi người làm trên nhánh `feature/<tên>`; mỗi người chỉ sửa file của mình (cột *Files*). Cần sửa file của người khác thì nhắn người đó.
8. Khi đổi hợp đồng ở mục 1 phải sửa file này **và** báo cả nhóm.

**Prompt mẫu cho AI** (dán kèm `DOC.md`, `TASKS.md` và các file liên quan):

```
Mình là thành viên <A|B> của dự án Unity GunGunAZ. Đọc DOC.md và TASKS.md.
Hãy làm task <ID> trong TASKS.md. Tuân thủ mục 0 (quy tắc) và mục 1 (hợp đồng).
Chỉ sửa các file ghi ở cột Files. Tạo đủ tiêu chí "Xong khi" của task. Nếu thiếu thông tin thì hỏi lại, đừng tự thêm tính năng.
```

---

## 1. Hợp đồng chung (A và B cùng bám theo)

### 1.1 Quy ước dữ liệu

| Mục | Quy ước |
| --- | ------- |
| Tọa độ | Đơn vị thế giới Unity (`Vector2`), gốc ở góc dưới-trái của map, 1 đơn vị = `Constants.PixelsPerUnit` pixel của PNG |
| `Facing` | `+1` nhìn phải, `-1` nhìn trái. Đổi theo hướng di chuyển gần nhất |
| `Angle` | **Độ**, tương đối so với `Facing`, trong `[-90, 90]` (`+` là hướng lên). Hướng bắn thực tế = `(Facing * cos(a), sin(a))` |
| `Power` | `float` 0..1 |
| `Wind` | `float` trong `[-WindRange, WindRange]`, là gia tốc ngang áp lên đạn (đơn vị/s²), dương = thổi sang phải |
| Thời gian | Server mô phỏng bước cố định `GameConfig.FixedDt = 0.02s` (50 Hz). `TurnTimeMs` tính bằng ms; client tự đếm ngược từ lúc nhận `S2CTurnStartPacket` |

### 1.2 Packet gameplay (L tạo ở task L2)

Tất cả packet dùng `PlayerSlotIdx` (`int`) để chỉ người chơi.

| Packet | Hướng | Kênh | Trường |
| ------ | ----- | ---- | ------ |
| `C2SGameSceneReadyPacket` | C→S | Reliable | – (client báo đã load xong scene Game) |
| `C2SMoveInputPacket` | C→S | Reliable | `int Direction` (-1/0/+1; 0 = dừng) |
| `C2SAimPacket` | C→S | Unreliable Sequenced | `float Angle` |
| `C2SFirePacket` | C→S | Reliable | `float Angle`, `float Power` |
| `S2CTurnStartPacket` | S→C | Reliable | `int PlayerSlotIdx`, `int TurnTimeMs`, `float MoveBudget`, `float Wind` |
| `S2CPlayerMoveStatePacket` | S→C | Reliable | `int PlayerSlotIdx`, `int Direction`, `int Facing`, `Vector2 Position` |
| `S2CPlayerAimPacket` | S→C | Unreliable Sequenced | `int PlayerSlotIdx`, `float Angle` |
| `S2CPlayerFirePacket` | S→C | Reliable | `int PlayerSlotIdx`, `float Angle`, `float Power`, `int Facing`, `Vector2 Origin`, `float Wind` |
| `S2CPlayerPositionPacket` | S→C | Unreliable Sequenced (gói cuối: Reliable) | `int PlayerSlotIdx`, `Vector2 Position`, `int Facing`, `int Hp` |
| `S2CPlayerLostPacket` | S→C | Reliable | `int PlayerSlotIdx`, `LoseReason Reason` |

`enum LoseReason : byte { HpZero, FellOff, Quit, Disconnected }` (đặt trong `Shared`).

Không có packet `TurnEnd`/`MatchEnd`/`Explosion`: lượt kết thúc khi `S2CTurnStartPacket` kế tiếp tới; client tự đếm người còn sống để hiện Game Over; vụ nổ do client tự mô phỏng từ `S2CPlayerFirePacket`.

### 1.3 Luồng một trận

```
Server gửi S2CGameStartedPacket (đã có) ─► mọi client load scene Game ─► mỗi client gửi C2SGameSceneReadyPacket
Server đợi tất cả sẵn sàng (hoặc timeout 10s) ─► gửi S2CPlayerPositionPacket cho từng người (vị trí spawn, Hp=100)
                                              ─► gửi S2CTurnStartPacket đầu tiên
Trong lượt: C2SMoveInput / C2SAim / C2SFire  ─►  server kiểm tra rồi broadcast S2CPlayerMoveState / S2CPlayerAim / S2CPlayerFire
Sau khi bắn: server mô phỏng đạn, nổ, trừ máu ─► S2CPlayerPositionPacket (Hp mới) và S2CPlayerLostPacket (nếu có)
Mọi thứ đứng yên ─► S2CTurnStartPacket của người kế tiếp (bỏ qua người đã thua)
Còn ≤ 1 người sống: client hiện Game Over (0 người = hòa).
```

### 1.4 API dùng chung (A viết, B gọi)

Đề xuất chữ ký; A được đổi nhưng phải báo B và sửa tại đây.

```csharp
// Shared/GameConfig.cs  (static class, hằng số, mục 6.4 của DOC.md)
// FixedDt, PlayerHp, TurnTimeMs, MoveBudget, MoveSpeed, Gravity, MaxProjectileSpeed,
// ChargeTimeSeconds, AimSpeedDegPerSec, WindRange, ExplosionRadius, MaxDamage, MuzzleOffset, PositionSendRate

// Shared/Terrain/TerrainMask.cs  (đã có; giữ chữ ký sẵn có, bổ sung nếu thiếu)
bool IsSolid(int px, int py);
RectInt CarveCircle(int cx, int cy, int radius);   // tất định, trả về vùng thay đổi (dirty rect) để client Apply texture
// quy đổi world <-> pixel: Constants / hàm tiện ích trong Shared

// GameCore/Match/ProjectileSim.cs  (thuần C#, server VÀ client cùng dùng)
public sealed class ProjectileSim {
    public ProjectileSim(Vector2 origin, float angle, int facing, float power, float wind);
    public Vector2 Position { get; }
    public bool Finished { get; }          // đã nổ hoặc bay ra ngoài map
    public bool Exploded { get; }          // true nếu nổ (chạm đất/chạm người)
    public Vector2 ExplosionCenter { get; }
    // Tiến 1 bước GameConfig.FixedDt. targets = vị trí người chơi còn sống, KHÔNG gồm người bắn.
    public void Step(TerrainMask terrain, IReadOnlyList<Vector2> targets);
}
```

---

## 2. Bảng tổng quan task

Trạng thái: `TODO` / `DOING` / `DONE`. Ước lượng tính bằng giờ làm việc thực.

| ID | Người | Tên task | Phụ thuộc | Ước lượng | Trạng thái |
| -- | ----- | -------- | --------- | --------- | ---------- |
| L1 | L | Sửa lỗi Lobby trong `GameServer` | – | 2h | TODO |
| L2 | L | Tạo toàn bộ packet gameplay | – | 3h | TODO |
| L3 | L | Nối `GameClient`/`GameServer` (event, hàm gửi, load scene Game) | L2 | 3h | TODO |
| A1 | A | `GameConfig` + mở rộng `PlayerIngameData` | – | 1h | TODO |
| A2 | A | Rà soát `TerrainMask` + test | – | 2h | TODO |
| A3 | A | `PlayerSim` (đi, bám đất, rơi, budget) + test | A1, A2 | 5h | TODO |
| A4 | A | `TurnManager` (thứ tự, gió, hết giờ) + test | A1 | 3h | TODO |
| A5 | A | `ProjectileSim` + test | A1, A2 | 4h | TODO |
| A6 | A | `DamageSystem` + test | A1 | 2h | TODO |
| A7 | A | Nối vào `GameServer`: phase MainGame, xử lý packet, vòng lặp trận | L3, A3–A6 | 8h | TODO |
| A8 | A | Thua, thoát, mất kết nối trong trận | A7 | 3h | TODO |
| B1 | B | Scene Game + `TerrainView` + camera cố định | – | 4h | TODO |
| B2 | B | `PlayerView` (hình khối, tên, thanh HP, nội suy vị trí) | B1 | 4h | TODO |
| B3 | B | `InputHandler` (đi, ngắm, nạp lực, bắn) | L3 | 4h | TODO |
| B4 | B | `HUDController` (đồng hồ lượt, lượt của ai, gió, thanh lực) | L3 | 4h | TODO |
| B5 | B | `AimIndicatorView` (đường ngắm đơn giản) | B2 | 1h | TODO |
| B6 | B | `ProjectileView` + vụ nổ + xóa đất trên texture | A5, B1 | 5h | TODO |
| B7 | B | `ClientGameController` (nối event → view) | L3, B2 | 4h | TODO |
| B8 | B | `CameraFollow` đơn giản | B2 | 2h | TODO |
| B9 | B | `GameOverPanel` + người thua + thoát/mất kết nối | B7 | 4h | TODO |
| T1 | A+B | Tích hợp & chơi thử 2–4 máy, sửa lỗi | A7, B7 | cả ngày 5–6 | TODO |
| T2 | L | Build Windows + hướng dẫn chơi | T1 | 2h | TODO |

---

## 3. Task của L (trưởng nhóm)

### L1 – Sửa lỗi Lobby trong `GameServer`
- **Files**: `GameCore/GameServer.cs`
- **Việc cần làm**
  - `HandleHostStartGame`: sau khi đếm ngược xong phải đặt `_phase = GamePhase.MainGame` (hiện đang đặt `Lobby`).
  - `_hostId` phải được gán bằng `peerId` của người vào slot 0 (hiện không gán).
  - `HandleClientDisconnected`: giải phóng slot trong `_players` và xóa khỏi `_connectionMappings`.
  - `HandleUpdateItems`: điều kiện `packet.Items == null && ...` sửa thành `||`.
  - Đếm ngược chạy trên main thread (không gọi `SendToAll` từ thread pool), ví dụ đếm bằng `Update(dt)` hoặc `UniTask` chạy main thread.
  - Không để `GameServer` gọi `GameManager.Instance`; truyền `MapDataList` vào lúc `Start()`.
- **Xong khi**
  - [ ] Host có `_hostId` đúng; chỉ host đổi map/bắt đầu được.
  - [ ] Sau khi bắt đầu, người mới vào bị từ chối ("Phòng đang chơi rồi").
  - [ ] Người rời lobby xong thì người khác vào lại được slot đó.

### L2 – Tạo packet gameplay
- **Files**: `Network/Packets/*.cs`, `Network/MessageType.cs`, `Shared/LoseReason.cs`
- **Việc cần làm**: tạo đủ 10 packet ở mục 1.2, theo đúng mẫu serialize của các packet Lobby, thêm id vào `MessageType`. Kiểm tra `NetEndpoint.Send/SendToAll` có chọn được kiểu gửi (Reliable/Unreliable Sequenced) không; nếu chưa thì thêm tham số.
- **Xong khi**
  - [ ] Mỗi packet gửi và nhận được (test bằng 1 host + 1 client, log giá trị).
  - [ ] Tên và trường khớp 100% mục 1.2.

### L3 – Nối `GameClient` / `GameServer`
- **Files**: `GameCore/GameClient.cs`, `GameCore/GameServer.cs` (chỉ phần subscribe), `UI/Scenes/LobbyScene.cs` (load scene Game)
- **Việc cần làm**
  - `GameClient`: thêm event cho từng packet S2C gameplay (`TurnStarted`, `PlayerMoveStateChanged`, `PlayerAimChanged`, `PlayerFired`, `PlayerPositionUpdated`, `PlayerLost`); thêm hàm `SendSceneReady()`, `SendMove(int dir)`, `SendAim(float angle)`, `SendFire(float angle, float power)`.
  - `GameServer`: `Subscribe` các packet C2S gameplay, mỗi handler gọi vào hàm rỗng (A điền ở A7).
  - `GameStarted` → load scene `Game`.
  - Thêm scene `Game` vào Build Settings.
- **Xong khi**
  - [ ] B có thể gọi `GameManager.Instance.Client.SendMove(1)` và đăng ký event mà code compile được.
  - [ ] Bấm Bắt đầu ở Lobby → mọi máy vào scene Game (scene rỗng cũng được).

---

## 4. Task của A (server gameplay)

Toàn bộ code của A là C# thuần, kiểm thử bằng EditMode test (`Tests/EditMode`), không cần mở Unity scene.

### A1 – `GameConfig` + `PlayerIngameData`
- **Files**: `Shared/GameConfig.cs`, `GameCore/Data/PlayerIngameData.cs`
- **Việc cần làm**: tạo hằng số theo bảng mục 6.4 của `DOC.md` (bỏ `KnockbackForce`). Mở rộng `PlayerIngameData`: `PlayerSlotIdx, Position, Facing, AimAngle, Hp, IsAlive, MoveBudgetLeft, MoveDirection`.
- **Xong khi**: [ ] Compile; B và L đọc được các hằng số.

### A2 – Rà soát `TerrainMask`
- **Files**: `Shared/Terrain/TerrainMask.cs`, `Tests/EditMode/TerrainMaskTests.cs`
- **Việc cần làm**: đảm bảo có `IsSolid`, `CarveCircle` trả về dirty rect, chỉ dùng phép toán số nguyên (tất định), ngoài biên coi là trống. Viết test.
- **Xong khi**
  - [ ] Test: mask mẫu → `IsSolid` đúng; `CarveCircle` làm các pixel trong bán kính thành trống; gọi 2 lần cùng tham số cho cùng kết quả.
  - [ ] Ghi chữ ký cuối cùng vào mục 1.4 nếu khác.

### A3 – `PlayerSim`
- **Files**: `GameCore/Match/PlayerSim.cs`, `Tests/EditMode/PlayerSimTests.cs`
- **Việc cần làm**: hàm `Step(PlayerIngameData p, TerrainMask t)` theo bước `FixedDt`: nếu đang có `MoveDirection` và còn `MoveBudgetLeft` thì đi `MoveSpeed*dt`, trừ budget, cập nhật `Facing`; bám mặt đất (dò `IsSolid` theo cột); leo dốc nhỏ, đứng lại nếu vách quá cao; nếu dưới chân trống thì rơi theo `Gravity`; rơi qua đáy/ra ngoài map thì đánh dấu `FellOff` (trả về cờ, không tự gửi packet). Hàm `IsSettled(p)` để biết đã đứng yên.
- **Xong khi**
  - [ ] Test: đi trên đất bằng đúng quãng `MoveBudget` rồi dừng.
  - [ ] Test: đào mất đất dưới chân → rơi → đáp xuống đất mới.
  - [ ] Test: rơi qua đáy → `FellOff`.

### A4 – `TurnManager`
- **Files**: `GameCore/Match/TurnManager.cs`, `Tests/EditMode/TurnManagerTests.cs`
- **Việc cần làm**: giữ người có lượt, thứ tự theo slot tăng dần bỏ qua người `!IsAlive`, `NextTurn()` random `Wind` trong `[-WindRange, WindRange]` và reset `MoveBudgetLeft`, đếm `TurnTimeMs`, `bool IsTimeUp`.
- **Xong khi**
  - [ ] Test: 4 người, người slot 1 đã thua → thứ tự 0,2,3,0,2,3.
  - [ ] Test: hết giờ → `IsTimeUp = true`.
  - [ ] Test: gió luôn trong khoảng cho phép.

### A5 – `ProjectileSim`
- **Files**: `GameCore/Match/ProjectileSim.cs`, `Tests/EditMode/ProjectileSimTests.cs`
- **Việc cần làm**: theo chữ ký mục 1.4. Vận tốc đầu = `Power * MaxProjectileSpeed` theo hướng bắn; mỗi bước: cộng gia tốc `(Wind, Gravity)`, di chuyển, nổ khi chạm pixel đất hoặc cách một `target` dưới `ProjectileHitRadius`; `Finished` khi nổ hoặc ra khỏi map. **Phải tất định**, không dùng `Random`, không dùng `Time.deltaTime`. **A5 cần xong sớm vì B6 phụ thuộc.**
- **Xong khi**
  - [ ] Test: bắn lên không gió → rơi lại trong phạm vi tính tay; có gió thì lệch đúng chiều.
  - [ ] Test: bắn vào tường đất → `Exploded` tại điểm chạm.
  - [ ] Test: bắn ra ngoài map → `Finished` nhưng `Exploded = false`.
  - [ ] Cùng input chạy 2 lần cho cùng quỹ đạo.

### A6 – `DamageSystem`
- **Files**: `GameCore/Match/DamageSystem.cs`, `Tests/EditMode/DamageSystemTests.cs`
- **Việc cần làm**: `int ComputeDamage(Vector2 center, Vector2 playerPos)` giảm tuyến tính: tại tâm `MaxDamage`, tại `ExplosionRadius` bằng 0, ngoài bán kính bằng 0. (Không làm knockback.)
- **Xong khi**: [ ] Test: tại tâm = 50, giữa bán kính = 25, ngoài = 0.

### A7 – Nối vào `GameServer`
- **Files**: `GameCore/GameServer.cs`, `GameCore/Match/MatchState.cs`
- **Việc cần làm**
  - `Update(float dt)`: tích lũy `dt`, chạy các bước cố định `FixedDt` khi `_phase == MainGame`.
  - Khi bắt đầu trận: tạo `MatchState` (danh sách `PlayerIngameData`, `TerrainMask` theo `SelectedMapId`, spawn rải đều trên mặt đất), đợi `C2SGameSceneReadyPacket` của tất cả (timeout 10s), gửi vị trí ban đầu rồi `S2CTurnStartPacket` đầu tiên.
  - Handler input (đều phải kiểm tra: đúng người có lượt, còn sống, đúng phase):
    - `C2SMoveInput`: đặt `MoveDirection`; broadcast `S2CPlayerMoveState` (khi đổi hướng và khi dừng).
    - `C2SAim`: kẹp `Angle` vào `[-90, 90]`; broadcast `S2CPlayerAim`.
    - `C2SFire`: chỉ chấp nhận 1 lần mỗi lượt; kẹp `Power` vào `[0,1]`; tính `Origin = Position + MuzzleOffset`; broadcast `S2CPlayerFire`; tạo `ProjectileSim` chạy ở server.
  - Khi đạn nổ: `CarveCircle` trên mask server; tính sát thương từng người; trừ `Hp`; ai `Hp<=0` thì `S2CPlayerLost(HpZero)`.
  - Trong lúc có người đi/rơi: gửi `S2CPlayerPositionPacket` ~20 Hz; khi đứng yên gửi 1 gói cuối Reliable.
  - Khi `TurnManager.IsTimeUp` mà chưa bắn: bỏ lượt.
  - Lượt kết thúc khi: đã bắn **và** đạn xong **và** mọi người đã `IsSettled`; hoặc hết giờ; hoặc người có lượt thua. Sau đó `NextTurn()` và gửi `S2CTurnStartPacket`.
  - Người rơi qua đáy → `S2CPlayerLost(FellOff)`.
  - Khi còn ≤ 1 người sống: dừng nhận input, không gửi `TurnStart` nữa.
  - Gói không hợp lệ thì bỏ qua, không crash.
- **Mốc nhỏ để B test sớm** (làm theo thứ tự): (a) ready + position + `TurnStart` → (b) move + aim → (c) fire + projectile + damage.
- **Xong khi**
  - [ ] Mốc (a),(b) xong vào ngày 3; B test được với host thật.
  - [ ] 2 client thấy cùng vị trí, cùng người có lượt, cùng gió.
  - [ ] Bắn → có `S2CPlayerFire`, rồi `S2CPlayerPosition` (Hp mới), rồi `TurnStart` kế tiếp.
  - [ ] Client gửi sai lượt/spam không làm hỏng trạng thái.

### A8 – Thua, thoát, mất kết nối
- **Files**: `GameCore/GameServer.cs`, `GameCore/Match/MatchState.cs`
- **Việc cần làm**: trong `HandleClientDisconnected` khi `MainGame`: nếu người đó còn sống → `S2CPlayerLost(Disconnected)` rồi `S2CPlayerLeftPacket`; nếu đang có lượt thì chuyển lượt ngay. Host rời → trận kết thúc, đóng server. Hai người thua cùng lúc xử lý được (gửi cả hai `S2CPlayerLost`).
- **Xong khi**
  - [ ] Tắt app 1 client giữa trận: các máy còn lại chơi tiếp bình thường.
  - [ ] Người có lượt thoát: lượt chuyển sang người kế tiếp trong vòng ~1 giây.
  - [ ] Host thoát: client nhận `Disconnected` (B xử lý quay Menu ở B9).

---

## 5. Task của B (UI / client gameplay)

Dùng **hình khối placeholder** (Sprite vuông/tròn của Unity), không art. B không tự tính logic gameplay: chỉ gửi input và vẽ theo event (riêng vụ nổ thì dùng `ProjectileSim`/`CarveCircle` từ A).

### B1 – Scene Game + `TerrainView` + camera
- **Files**: `Scenes/Game.unity`, `UI/Game/Views/TerrainView.cs`, `UI/Scenes/GameScene.cs`
- **Việc cần làm**: scene Game có camera 2D cố định nhìn toàn map; `GameScene` nạp map theo `Client.SelectedMapId` bằng `TerrainLoader` (tạo `TerrainMask`); `TerrainView` dựng `Texture2D` từ mask (Point filter) hiển thị bằng `SpriteRenderer`; hàm `Apply(RectInt dirty)` cập nhật lại vùng thay đổi. Có thể làm độc lập, không cần mạng.
- **Xong khi**
  - [ ] Vào scene Game thấy map đúng với map đã chọn ở Lobby.
  - [ ] Gọi thử `mask.CarveCircle` rồi `Apply(dirty)` thấy lỗ trên màn hình.

### B2 – `PlayerView`
- **Files**: `Prefabs/Player.prefab`, `UI/Game/Views/PlayerView.cs`
- **Việc cần làm**: prefab hình khối + tên + thanh HP (UI đơn giản) + nòng súng (một thanh xoay); `SetState(position, facing, hp)`; nội suy (Lerp) tới vị trí mục tiêu; `SetAim(angle)`; `SetAlive(bool)` (ẩn hoặc xám khi thua). Mỗi người một màu để phân biệt.
- **Xong khi**
  - [ ] Spawn đủ `Players` không null, đặt đúng vị trí khi nhận position.
  - [ ] Di chuyển mượt (không giật theo gói 20 Hz).

### B3 – `InputHandler`
- **Files**: `UI/Game/InputHandler.cs`
- **Việc cần làm** (chỉ hoạt động khi đang là lượt của mình và còn sống):
  - A/D hoặc Trái/Phải: nhấn → `SendMove(±1)`, thả → `SendMove(0)`. Chỉ gửi khi trạng thái đổi.
  - Lên/Xuống: đổi góc cục bộ `AimSpeedDegPerSec`, kẹp `[-90,90]`, gửi `SendAim` tối đa ~20 lần/giây (và 1 lần cuối khi thả phím).
  - Giữ Space: `Power` tăng từ 0 đến 1 trong `ChargeTimeSeconds`; thả Space: `SendFire(angle, power)` rồi khóa input cho tới lượt sau. Nếu hết giờ khi đang giữ Space thì **không** bắn.
- **Xong khi**
  - [ ] Bấm phím → server nhận đúng packet (xem log).
  - [ ] Không điều khiển được khi không phải lượt mình.
  - [ ] Chỉ bắn được 1 lần mỗi lượt.

### B4 – `HUDController`
- **Files**: `UI/Game/HUDController.cs`, Canvas trong scene Game
- **Việc cần làm**: text "Đến lượt <tên>"; đồng hồ đếm ngược (từ `TurnTimeMs`); gió hiển thị dạng text/mũi tên + số; thanh lực khi đang giữ Space; danh sách người chơi và HP (hoặc dùng thanh HP trên `PlayerView`).
- **Xong khi**: [ ] Mỗi `TurnStart` cập nhật tên, đồng hồ, gió trên mọi máy.

### B5 – `AimIndicatorView`
- **Files**: `UI/Game/AimIndicatorView.cs`
- **Việc cần làm**: một đoạn thẳng (LineRenderer hoặc sprite) từ người có lượt theo hướng `(Facing*cos(a), sin(a))`. Cập nhật theo `S2CPlayerAimPacket`; ẩn khi không phải lượt.
- **Xong khi**: [ ] Mọi máy thấy đường ngắm của người đang có lượt đổi theo phím Lên/Xuống.

### B6 – `ProjectileView` + vụ nổ + xóa đất
- **Files**: `Prefabs/Projectile.prefab`, `Prefabs/ExplosionVFX.prefab` (hình tròn đơn giản), `UI/Game/Views/ProjectileView.cs`
- **Việc cần làm**: khi nhận `S2CPlayerFirePacket` tạo `new ProjectileSim(Origin, Angle, Facing, Power, Wind)`; chạy `Step()` theo `FixedDt` (tích lũy `Time.deltaTime`) với `targets` là vị trí hiện tại của người chơi còn sống **trừ người bắn**; vẽ đạn theo `Position`. Khi `Exploded`: gọi `mask.CarveCircle` ở tâm, `TerrainView.Apply(dirty)`, hiện vòng tròn nổ ~0.3s. Khi `Finished` mà không nổ: xóa đạn.
- **Xong khi**
  - [ ] Đạn bay giống nhau trên mọi máy và nổ cùng vị trí.
  - [ ] Lỗ trên địa hình khớp giữa các máy.
  - [ ] Không để lại đối tượng đạn/nổ thừa.

### B7 – `ClientGameController`
- **Files**: `UI/Game/ClientGameController.cs`
- **Việc cần làm**: khi scene Game load: spawn `PlayerView` từ `Client.Players`, gọi `SendSceneReady()`; đăng ký event của `GameClient` và đẩy vào view/HUD/Input: `PlayerPositionUpdated → PlayerView.SetState`, `PlayerMoveStateChanged`, `PlayerAimChanged → SetAim + AimIndicator`, `PlayerFired → ProjectileView`, `TurnStarted → HUD + InputHandler.SetMyTurn`. Hủy đăng ký event khi `OnDestroy`.
- **Xong khi**
  - [ ] Đủ các event đều được xử lý, không lỗi `NullReference` khi chạy trận.
  - [ ] Thoát scene không còn handler rò rỉ (quay về Menu rồi vào lại vẫn chạy).

### B8 – `CameraFollow`
- **Files**: `UI/Game/CameraFollow.cs`
- **Việc cần làm**: camera mượt đi theo người đang có lượt, theo đạn khi bay, trở lại người kế tiếp. Có giới hạn không ra ngoài map. Nếu map vừa màn hình thì chỉ cần camera cố định (task này có thể cắt).
- **Xong khi**: [ ] Camera không bị giật, không ra ngoài map.

### B9 – Game Over, thua, thoát
- **Files**: `UI/Game/GameOverPanel.cs`, `UI/Game/ClientGameController.cs`
- **Việc cần làm**
  - Nhận `PlayerLost`: `PlayerView.SetAlive(false)`; nếu là mình thì hiện "Bạn đã thua" (vẫn xem tiếp).
  - Đếm số người còn sống: ≤ 1 thì hiện `GameOverPanel` ("<tên> thắng" hoặc "Hòa") với nút **Về Menu** (đóng kết nối, `Client.Close()`, về MainMenu). MVP không quay về Lobby.
  - `Esc`: hiện nút "Thoát trận" → đóng kết nối, về MainMenu.
  - Sự kiện `Client.Disconnected` (mất host): hiện thông báo rồi về MainMenu.
- **Xong khi**
  - [ ] Chơi tới khi còn 1 người → hiện đúng người thắng ở mọi máy.
  - [ ] Hai người cuối thua cùng lúc → hiện Hòa.
  - [ ] Thoát bằng Esc hoặc host thoát → về Menu, vào lại phòng mới được.

---

## 6. Tích hợp & hoàn thiện

### T1 – Tích hợp và chơi thử (A + B, cùng làm)
- Kịch bản kiểm tra (đánh dấu khi pass):
  - [ ] 2 máy: chơi trọn trận đến Game Over.
  - [ ] 4 máy: thứ tự lượt đúng, người thua bị bỏ qua.
  - [ ] Hết 30s không bắn → sang lượt kế.
  - [ ] Bắn trượt (ra ngoài map) → lượt kết thúc, không treo.
  - [ ] Đào đất làm người khác rơi → thua `FellOff`.
  - [ ] Hai người thua cùng lúc → Hòa.
  - [ ] Người không có lượt rớt mạng → trận tiếp tục.
  - [ ] Người có lượt rớt mạng → chuyển lượt.
  - [ ] Host thoát → client về Menu.
  - [ ] Địa hình sau nhiều vụ nổ vẫn giống nhau trên các máy.
  - [ ] Firewall Windows: đã cho phép UDP khi chạy lần đầu.
- Chỉnh số cho dễ chơi trong `GameConfig` (không thêm tính năng).

### T2 – Build (L)
- Build Windows x86_64, thứ tự scene `MainMenu → Lobby → Customize → Game`, nén .zip, thử chạy trên máy không có Unity Editor, viết 5 dòng hướng dẫn chơi nhanh.

---

## 7. Lịch 7 ngày

| Ngày | L | A | B | Mốc cuối ngày |
| ---- | - | - | - | ------------- |
| 1 | L1, L2 | A1, A2, bắt đầu A3 | B1, bắt đầu B2 | Packet có đủ, `GameConfig` có |
| 2 | L3 | A3, A4, bắt đầu A5 | B2, B3 (đi + ngắm) | `GameClient` có event + hàm gửi |
| 3 | hỗ trợ | A5 xong, A6, **A7(a)(b)** | B4, B5, B7 | **M1**: 2 máy thấy nhau, đi và ngắm theo lượt |
| 4 | hỗ trợ | A7(c) | B3 (bắn), B6, B8 | **M2**: bắn, nổ, trừ máu |
| 5 | hỗ trợ | A8 | B9 | **M3**: chơi trọn 1 trận |
| 6 | T1 | T1 | T1 | Sửa lỗi, chơi thử 2–4 máy |
| 7 | T2 | dự phòng | dự phòng | Bản build chạy được |

**Nếu trễ, cắt theo thứ tự**: B8 (camera cố định) → thanh lực/gió dạng text đơn giản → hiệu ứng nổ (chỉ xóa đất) → nội suy vị trí (nhảy thẳng tới vị trí mới). **Không cắt**: ready/lượt/gió, đi, ngắm, bắn, nổ phá đất, sát thương, thua, Game Over, xử lý rớt mạng.

---

## 8. Ngoài phạm vi (không làm tuần này)

Âm thanh, VFX, art thật, knockback, nhảy, item trong trận, nhiều vũ khí, chat, discovery, quay lại Lobby sau trận, tạm dừng trận, replay, bot, team.
