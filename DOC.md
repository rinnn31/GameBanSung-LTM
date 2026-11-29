# GunGunAZ – Game Unity 2D bắn súng platformer thời gian thực (kiểu Gun Mayhem) – Chơi LAN

> Tài liệu này mô tả đúng theo mã nguồn hiện tại. Phiên bản trước (bắn theo lượt kiểu Worms) đã bị thay thế hoàn toàn: không còn lượt, gió, địa hình phá huỷ, HP hay item hồi chiêu. Những phần chưa làm được ghi rõ ở mục 13.

## 1. Tổng quan

GunGunAZ là game 2D **platformer bắn súng thời gian thực**, lấy cảm hứng từ **Gun Mayhem**. Hỗ trợ tối đa **4 người chơi** (người thật hoặc bot AI) trong cùng mạng LAN/Wi-Fi trên **PC (Windows)**.

**Cách chơi tóm tắt**

- Mọi người chơi cùng hoạt động trong một đấu trường gồm nhiều bục (platform). Không có thanh máu.
- Đạn trúng người **không gây sát thương mà đẩy lùi** (knockback). Nhân vật bị đẩy rơi khỏi bản đồ sẽ **mất 1 mạng** (`StarterLives` = 5), sau `RespawnTime` = 2 giây thì hồi sinh trên cao.
- Hòm vũ khí rơi từ trên cao; nhặt hòm để đổi sang súng ngẫu nhiên (có số đạn, hết đạn trở về súng mặc định).
- Mỗi lần hồi sinh có 3 quả **mìn** để ném.
- Người cuối cùng còn mạng thắng.

**Tính năng chính**

| # | Màn hình / Tính năng | Mô tả |
|---|---|---|
| 1 | Main Menu | Nhập tên, mở Customize, tạo phòng (host) hoặc kết nối tới phòng bằng IP:Port |
| 2 | Customize | Đổi trang phục (tóc, mặt nạ, mũ, giáp + màu HSV). Lưu `PlayerPrefs`, gửi cho server trong `PlayerInfo` lúc vào phòng |
| 3 | Lobby | Danh sách người chơi (slot 0 là host), host đổi map, thêm bot, kick người chơi/bot, bấm Bắt đầu → đếm ngược 5 giây → vào trận |
| 4 | Game | Chiến đấu thời gian thực: chạy, nhảy (nhảy đôi), thả xuống bục, bắn, ném mìn, nhặt hòm vũ khí |
| 5 | Game Over | Hiển thị người thắng; mỗi người bấm "Về Lobby" hoặc thoát; phòng mở lại khi mọi người đã về Lobby |
| 6 | Bot AI | Bot dùng Unity ML-Agents (mạng nơ-ron đã huấn luyện), host có thể thêm bot vào các slot trống |

**Ngoài phạm vi MVP**: chat, internet/relay, dò host tự động (discovery), đội (team), replay, hệ thống hiệu ứng (`Effects`: Shield, Invisibility, Tiny chỉ mới khai báo enum), đổi trang phục khi đang ở trong phòng.

**Tiêu chí hoàn thành (Definition of Done)**

- 1–4 máy Windows (kể cả bot) cùng LAN tạo phòng, vào phòng và chơi trọn một trận từ Lobby đến Game Over, rồi quay về Lobby chơi tiếp.
- Vị trí, hướng, mạng sống, vũ khí, hòm, mìn giống nhau trên mọi máy (server là nguồn sự thật).
- Người chơi thoát/rớt mạng giữa trận không làm treo trận.
- Có bản build Windows chạy độc lập.

---

## 2. Công nghệ

| Hạng mục | Lựa chọn | Ghi chú |
|---|---|---|
| Engine | Unity 6 | |
| Nền tảng | Windows (PC) | |
| Render | URP 2D | |
| Mạng (transport) | **LiteNetLib** (UDP) | Bọc qua `LiteNetTransport` |
| Lớp gói tin | `NetEndpoint` + `INetMessage` | `Subscribe<T>`, `Send(peerId, msg, delivery)`, `SendToAll(msg, delivery)`, `Disconnect`, `Poll`, `Close` |
| Async | **UniTask** (Cysharp) | Đếm ngược trên thread pool, chờ `ReadyCounter` |
| AI | **Unity ML-Agents** | `BotAgent` (69 quan sát, 4 nhánh hành động rời rạc) |
| Dữ liệu cấu hình | ScriptableObject (`MapList`, `WeaponList`) + `SpriteCollection` (trang phục) | Gắn vào `GameManager`; server và client đọc theo `Id` |
| Hằng số | `GameConfig` (static readonly) | Dùng chung server/client |
| UI | uGUI + TextMeshPro | `PlayerNameValidator` giới hạn tên 16 ký tự, chỉ chữ/số/`@ # _` |
| Lưu cục bộ | `PlayerPrefs` | Tên người chơi, trang phục |

---

## 3. Kiến trúc

### 3.1 Mô hình: Host = Server + Client (Listen Server)

```
┌──────────────────── Máy Host ─────────────────────┐        ┌──── Máy Client ────┐
│  GameManager (MonoBehaviour, singleton,           │        │  GameManager       │
│               DontDestroyOnLoad)                  │        │                    │
│   ├─ GameServer (C# thuần)  ◄── UDP loopback ──┐  │  UDP   │   └─ GameClient    │
│   ├─ GameClient (C# thuần)  ───────────────────┘  │◄──────►│                    │
│   └─ RuntimeBotManager (BotAgent chạy trên host)  │        │                    │
└───────────────────────────────────────────────────┘        └────────────────────┘
```

- `GameManager.Update()` gọi `Server.Update(Time.deltaTime)` và `Client.Update()` mỗi frame; mỗi hàm gọi `_endpoint.Poll()`.
- Host chạy cả `GameServer` lẫn `GameClient`; client của host kết nối tới server của chính nó qua `127.0.0.1:<port>`.
- `GameServer.Start()` mở cổng ngẫu nhiên (`StartServer(0)`); host đọc cổng bằng `GetServerPort()` để hiển thị.
- **Bot chạy trên host**: `RuntimeBotManager` nghe sự kiện `OnMatchBotsRequired` của server, tạo `BotAgent` và gắn trực tiếp vào `MatchController`. Bot không có kết nối mạng và không có `peerId`; nó gọi thẳng `MatchController.HandlePlayerInput`.

### 3.2 Nguyên tắc

1. **Server là nguồn sự thật duy nhất (authoritative)**: vị trí, vận tốc, hướng, đạn, va chạm, mạng sống, hòm, mìn, hồi sinh, điều kiện thắng.
2. **Client chỉ gửi trạng thái phím** (`InputState`) và hiển thị theo snapshot/sự kiện từ server.
3. Định danh người chơi trong trận là **`PlayerName`** (không phân biệt hoa thường khi so sánh, `PlayerInfo.IsSamePlayer`). Tên là duy nhất trong phòng.
4. `GameServer`, `MatchController` và các manager trong `GameCore/Match` **không** kế thừa `MonoBehaviour`, không dùng UI (cho phép `Vector2`, `Debug.Log`, `Time.time`).
5. Server mô phỏng với `dt` của frame host (`Time.deltaTime`), **không** dùng bước cố định. Bot huấn luyện (`BotTrainingArena`) chạy `MatchController` bằng `FixedUpdate`.

### 3.3 Phân tầng

```
Presentation (Unity)  : Scenes, Prefabs, UI, Camera, VFX, Audio, Views
Client logic          : GameClient (sự kiện cho Presentation)
Network               : NetEndpoint, LiteNetTransport, Packets, MessageType
Server logic (C#)     : GameServer, MatchController, MovementManager, AttackManager,
                        LifeManager, CrateManager, MineManager
AI                    : BotAgent, RuntimeBotManager, BotTrainingArena
Shared / Data         : GameConfig, PlayerInfo, InputState, PlayerSnapshot, Projectile,
                        Crate, Mine, WalkMask, WeaponData, MapData, ...
```

Quy tắc phụ thuộc: `Presentation → Client logic → Network ← Server logic`; tất cả dùng được `Data/GameConfig`.

### 3.4 Cấu trúc thư mục (code hiện có)

```
Assets/Scripts/
├── GameCore/
│   ├── GameClient.cs / GameServer.cs / GameManager.cs / GameConfig.cs
│   ├── AI/        BotAgent, BotTrainingArena, RuntimeBotManager
│   ├── Data/      Crate, Effects, InputState, MapData, MapList, MatchStarterInfo, Mine,
│   │              PlayerInfo, PlayerSnapshot, Projectile, ServerPlayer, ServerProjectile,
│   │              WalkMask, WeaponData, WeaponList
│   └── Match/     MatchController, MovementManager, AttackManager, LifeManager,
│                  CrateManager, MineManager, EffectSystem (rỗng)
├── Network/       INetMessage, LiteNetTransport, MessageType, NetEndpoint, Packets/*
└── Utils/         PlayerNameValidator, ReadyCounter
```

**Quy ước**: packet đặt tên `C2S<Tên>Packet` / `S2C<Tên>Packet`; namespace chính `GunGunAZ.GameCore`, `.Data`, `.Match`, `.AI`, `GunGunAZ.Network`, `.Packets`, `GunGunAZ.Utils`.

---

## 4. Luồng màn hình

```
              ┌───────────┐
   Trang phục │ Customize │
      ┌──────►│           │
      │       └─────┬─────┘
      │             │ Lưu / Quay lại
      │             ▼
┌─────┴────┐ Tạo phòng / Kết nối ┌───────┐
│ MainMenu │────────────────────►│ Lobby │◄──────────────────────┐
└──────────┘                     └───┬───┘                       │
      ▲                              │ Host bấm Bắt đầu          │ Bấm "Về Lobby"
      │                              │ (đếm ngược 5s → tải scene)│ (C2SReturnToLobby)
      │                              ▼                           │
      │                          ┌──────┐  S2CGameEnded    ┌─────┴────┐
      │◄─────────────────────────│ Game │─────────────────►│ GameOver │
      │   Thoát / host rời       └──────┘                  └────┬─────┘
      │◄────────────────────────────────────────────────────────┘
                    Thoát (LeaveToMenu) / host rời (đóng phòng)
```

**Trạng thái phòng (server)**: `GamePhase { Lobby, MainGame, PostGame }` kèm cờ `_isCountdown`.

- `Lobby` (+ `_isCountdown`) → `MainGame` → `PostGame` → `Lobby`.
- Người mới chỉ được vào khi `phase == Lobby`, không đếm ngược và **mọi người trong phòng đều đã ở Lobby** (`AllPlayersInLobby`). Ngược lại bị từ chối "Phòng đang chơi rồi".

### 4.1 Main Menu

- Nhập **tên người chơi** (lưu `PlayerPrefs`, tối đa 16 ký tự, chỉ `a-z A-Z 0-9 @ # _`).
- Nút **Customize** mở scene Customize.
- **Tạo phòng**: `GameServer.Start()` rồi `GameClient.Connect("127.0.0.1", port, PlayerInfo.FromPrefs())`, chuyển sang Lobby, hiển thị port.
- **Kết nối**: nhập IP + port, gọi `GameClient.Connect(host, port, player)`.
- Hiển thị lý do bị từ chối khi nhận `Disconnected(reason)`: "Phòng đang chơi rồi", "Tên đã có người trong phòng sử dụng", "Phòng đầy người", "Bạn đã bị chủ phòng mời ra ngoài".

### 4.2 Customize

- Chọn tóc, mặt nạ, mũ, giáp và màu (chuỗi `"H:S:V"` cho từng phần) từ `SpriteCollection`; lưu `PlayerPrefs` bằng `PlayerInfo.SaveToPrefs()`.
- Trang phục nằm trong `PlayerInfo` gửi qua `C2SJoinRoomPacket`; **không đổi được khi đã ở trong phòng**.

### 4.3 Lobby

- Danh sách `LobbyPlayers[0..3]` (null = trống). Người vào đầu tiên ở slot 0 là host.
- Host: **đổi map** (`SendChangeMap(delta)`, vòng quanh `MapList`), **thêm bot** (`AddBot`), **kick** người/bot (`KickPlayer(name)`), **Bắt đầu** (`SendStartGame`).
- Bắt đầu hợp lệ khi: là host, phase `Lobby`, chưa đếm ngược, có ít nhất 1 người kết nối và mọi người đều đang ở Lobby. Có thể chơi một mình với bot.
- Server gửi `S2CGameStartingPacket { SecondsToStart = 5 }`; đếm ngược chạy bằng UniTask trên thread pool, cập nhật mỗi 200 ms. Nếu có người rời trong lúc đếm ngược → `S2CGameCountdownAbortedPacket`.
- Khi hết đếm ngược, server chuyển về main thread và gọi `StartGame()` (mục 6.1).
- Host rời Lobby: phòng đóng (client nhận `Disconnected`), mọi người về Main Menu. Client thường rời: server xóa slot, gửi `S2CPlayerLeftPacket`.

### 4.4 Game

Xem mục 6.

### 4.5 Game Over

- Client hiện panel khi nhận `S2CGameEndedPacket { WonPlayer }` (tên người thắng; rỗng/null khi hòa).
- Nút **Về Lobby**: gọi `GameClient.ReturnToLobby()` → đánh dấu mình đã ở Lobby cục bộ và gửi `C2SReturnToLobbyPacket`; server phát `S2CPlayerLobbyStatusPacket { PlayerName, IsInLobby = true }`.
- Nút **Thoát**: `LeaveToMenu()` (host thì dừng cả server) rồi về Main Menu.
- Server chuyển `PostGame → Lobby` khi **host đã về Lobby** hoặc **mọi người đã về**. Từ lúc đó mới cho người khác vào. Bot luôn được coi là đang ở Lobby.
- Map, danh sách người còn lại và bot được giữ nguyên để chơi tiếp.

---

## 5. Mạng và Giao thức

### 5.1 Kết nối

- Client kết nối bằng `host:port` với `GameConfig.ConnectionKey = "GunGunAZ"`. `LiteNetTransport` chỉ nhận khi đúng key và `ConnectedPeersCount < MaxPlayer` (4).
- Sau `PeerConnected`, client gửi `C2SJoinRoomPacket { Player }`. Server trả `S2CJoinAcceptedPacket` hoặc `Disconnect(peerId, reason)` (lý do gửi kèm trong `AdditionalData`).
- `DisconnectTimeout = 5000 ms`.
- Discovery (UDP broadcast) chưa có; dùng nhập IP:Port.

### 5.2 Khung gói tin

Mỗi gói: `byte MessageType` + payload do `Serialize` của từng packet ghi. `NetEndpoint.OnDataReceived` đọc `MessageType`, tìm handler đã `Subscribe<T>`, tạo `T`, `Deserialize`, gọi handler (bọc `try/catch`, lỗi ghi `Debug.LogError`). Mặc định gửi `ReliableOrdered`; luồng liên tục dùng `Unreliable`.

### 5.3 Bảng gói tin

**R** = ReliableOrdered, **U** = Unreliable.

| # | Hướng | Packet (`MessageType`) | Kênh | Khi nào gửi | Field |
|---|---|---|---|---|---|
| **A. Kết nối & Lobby** | | | | | |
| 1 | C→S | `C2SJoinRoomPacket` (`JoinRoom`) | R | Ngay sau khi kết nối | `Player` PlayerInfo |
| 2 | C→S | `C2SChangeMapPacket` (`ChangeMap`) | R | Host đổi map | `Delta` int (±1) |
| 3 | C→S | `C2SStartGamePacket` (`StartGame`) | R | Host bấm Bắt đầu | – |
| 4 | C→S | `C2SKickPlayerPacket` (`KickPlayer`) | R | Host kick người/bot | `PlayerName` string |
| 5 | C→S | `C2SAddBotPacket` (`AddBot`) | R | Host thêm bot | – |
| 6 | C→S | `C2SReturnToLobbyPacket` (`ReturnToLobby`) | R | Người chơi bấm Về Lobby ở Game Over | – |
| 7 | S→C | `S2CJoinAcceptedPacket` (`JoinAccepted`) | R | Chấp nhận vào phòng | `Players` PlayerInfo[4] (null = trống, mỗi phần tử có cờ bool trước), `SelectedMapId` string, `HostPlayerName` string, `IsHost` bool |
| 8 | S→C | `S2CPlayerJoinedPacket` (`PlayerJoined`) | R | Có người/bot vào phòng (gửi cho những người khác) | `Player` PlayerInfo, `PlayerSlotIdx` byte |
| 9 | S→C | `S2CPlayerLeftPacket` (`PlayerLeft`) | R | Có người rời/bị kick | `PlayerName` string |
| 10 | S→C | `S2CPlayerLobbyStatusPacket` (`PlayerLobbyStatus`) | R | Có người về lại Lobby sau trận | `PlayerName` string, `IsInLobby` bool |
| 11 | S→C | `S2CMapChangedPacket` (`MapChanged`) | R | Host đổi map | `NewMapId` string |
| 12 | S→C | `S2CGameStartingPacket` (`GameStarting`) | R | Bắt đầu đếm ngược | `SecondsToStart` int |
| 13 | S→C | `S2CGameCountdownAbortedPacket` (`GameCountdownAborted`) | R | Hủy đếm ngược (có người rời) | – |
| 14 | S→C | `S2CGameStartedPacket` (`GameStarted`) | R | Hết đếm ngược | `Players` PlayerInfo[], `StarterInfo` MatchStarterInfo (`Lives`, `StarterWeaponId`, `StarterWeaponAmmo`), `MapId` string |
| **B. Khởi tạo trận** | | | | | |
| 15 | C→S | `C2SSceneReadyPacket` (`SceneReady`) | R | Client load xong scene Game | – |
| **C. Trong trận** | | | | | |
| 16 | C→S | `C2SInputPacket` (`Input`) | U (R khi `force`) | Khi trạng thái phím thay đổi | `State` InputState (1 byte bitmask) |
| 17 | S→C | `S2CSnapshotPacket` (`Snapshot`) | U | Mỗi frame của host khi đang `MainGame` | `Tick` uint, `PlayerSnaps` PlayerSnapshot[] (chỉ người còn sống) |
| 18 | S→C | `S2CPlayerFiredPacket` (`PlayerFired`) | R | Có người bắn | `PlayerName`, `Projectiles` Projectile[], `RemainingBullets` int (chỉ người bắn nhận số thật, người khác nhận 0) |
| 19 | S→C | `S2CPlayerHitPacket` (`PlayerHit`) | R | Đạn trúng người | `PlayerName` (nạn nhân), `ProjectileId` uint, `HitStreak` int |
| 20 | S→C | `S2CPlayerDiedPacket` (`PlayerDied`) | R | Có người mất mạng | `PlayerName`, `DamagedSource` (người gây sát thương gần nhất, có thể rỗng), `RemainingLives` int |
| 21 | S→C | `S2CPlayerRespawnedPacket` (`PlayerRespawned`) | R | Hồi sinh | `PlayerName`, `WeaponId`, `Ammo` (chỉ chủ nhân nhận số thật), `SpawnPos` Vector2 |
| 22 | S→C | `S2CPlayerLoadoutPacket` (`PlayerLoadout`) | R | Đổi súng (nhặt hòm / hết đạn) | `PlayerName`, `WeaponId`, `Ammo` (chỉ chủ nhân nhận số thật) |
| 23 | S→C | `S2CCrateSpawnedPacket` (`CrateSpawned`) | R | Hòm xuất hiện | `Crate` |
| 24 | S→C | `S2CCrateCollectedPacket` (`CrateCollected`) | R | Hòm bị nhặt | `CrateId` uint |
| 25 | S→C | `S2CMineSpawnedPacket` (`MineSpawned`) | R | Có người ném mìn | `Mine` |
| 26 | S→C | `S2CMineExplodedPacket` (`MineExploded`) | R | Mìn nổ | `MineId` uint |
| **D. Kết thúc** | | | | | |
| 27 | S→C | `S2CGameEndedPacket` (`GameEnded`) | R | Có người thắng | `WonPlayer` string |

**Ghi chú**

- Các bit của `InputState`: `Left`(0), `Right`(1), `Jump`(2), `Down`(3), `Fire`(4), `Mine`(5). `Jump` và `Mine` chỉ là xung (xem 6.4).
- `MessageType` còn khai báo `UpdateItems` và `JoinRejected` nhưng **không dùng**.
- `Projectile` serialize: `Id`, `Source`, `Velocity`, `Position`, `MaxDistance`. `Mine`: `Id`, `OwnerName`, `Position`, `Velocity`, `LandPosition`, `LandTime`, `FuseDuration`. `Crate`: `Id`, `Position`, `LandY`, `Landed`.
- `PlayerSnapshot`: `Name`, `Position`, `Velocity`, `FacingRight`, `Flags` (`Alive`=1, `JumpEvent`=2, `OnGround`=4, `Aiming`=8). `JumpEvent` là cờ một lần, được xóa sau khi đưa vào snapshot.

### 5.4 Kênh truyền, thứ tự, tần suất

- Mọi **sự kiện** (bắn, trúng, chết, hồi sinh, đổi súng, hòm, mìn, kết thúc) đi **ReliableOrdered** để không mất và đúng thứ tự.
- **Snapshot** đi `Unreliable`, gửi mỗi lần `GameServer.Update` (mỗi frame host) khi phase `MainGame`; `Tick` tăng 1 mỗi lần. Client bỏ snapshot có `Tick <= _lastServerTick`; `_lastServerTick` đặt về 0 khi nhận `S2CGameStarted`.
- **Input** gửi `Unreliable` khi thay đổi phím thông thường; `force = true` (ví dụ lúc thả phím/xung quan trọng) gửi `ReliableOrdered` để tránh kẹt phím.
- Client trình bày vị trí bằng nội suy giữa các snapshot (phía Presentation).
- Thông tin riêng tư (`RemainingBullets`, `Ammo`) chỉ gửi giá trị thật cho chính chủ, người khác nhận 0 (server gửi từng peer một).

### 5.5 Mất kết nối & timeout

- Lobby: người rời bị xóa khỏi `_lobbyPlayers` và `_connectionMappings`, server phát `S2CPlayerLeftPacket`; hủy đếm ngược nếu đang chạy.
- Trong trận: `MatchController.RemovePlayer(name)` xóa người chơi khỏi `Players`; trận tiếp tục với những người còn lại, kết thúc theo điều kiện thắng bình thường.
- `PostGame`: nếu người rời là người cuối chưa về Lobby thì phòng chuyển sang `Lobby`.
- Client mất kết nối (`PeerDisconnected`): đóng endpoint, dọn state, bắn sự kiện `Disconnected(reason)` → quay về Main Menu.
- Host mất kết nối/thoát: server bị `Stop()`, mọi client nhận `Disconnected`.
- `ReadyCounter.WaitForAllReady(5s)`: quá thời gian chờ thì chờ thêm ít nhất 1 người sẵn sàng rồi vào trận (xem 6.1).

---

## 6. Gameplay chi tiết

### 6.1 Khởi tạo trận (`GameServer.StartGame`)

```
Server: hết đếm ngược
   ├─ chốt _ingamePlayer từ _lobbyPlayers; đặt _playerInLobby = false
   ├─ tạo ReadyCounter (danh sách tên)
   ├─ tạo MatchController(names, map) và đăng ký sự kiện
   ├─ gửi S2CGameStartedPacket (Players, StarterInfo, MapId)
   ├─ gọi OnMatchBotsRequired(match, botNames) → RuntimeBotManager tạo BotAgent
   ├─ await ReadyCounter.WaitForAllReady(5s)
   └─ phase = MainGame  (bắt đầu Update match + gửi snapshot)
Client: load scene Game → dựng map/nhân vật theo StarterInfo → gửi C2SSceneReadyPacket
```

- Tất cả `ServerPlayer` được tạo với `IsAlive = false`, `RemainingLives = StarterLives`, `RemainingMines = StartMines`, súng mặc định. Nhân vật xuất hiện nhờ **cơ chế hồi sinh** của `LifeManager` (người chưa sống và còn mạng sẽ được hồi sinh khi `RespawnTimerLeft` về 0), gửi `S2CPlayerRespawnedPacket` với vị trí.
- Bước chờ `C2SSceneReadyPacket` là bắt buộc để client không bỏ lỡ sự kiện trước khi load xong scene.
- Bot chỉ bị tạo sau khi gửi `S2CGameStarted` và bị hủy khi trận kết thúc (`OnMatchBotsCleared`).

### 6.2 Luật chơi cốt lõi

- **Số người chơi**: 1–4 (người thật + bot).
- **Mạng sống**: 5 (`StarterLives`). Không có HP.
- **Mất mạng** khi `Position.y < mapBounds.min.y × 3` (rơi/bị đẩy ra dưới bản đồ, `Map.Terrain.bounds`). `LifeManager` đặt `IsAlive = false`, `RemainingLives--`, `RespawnTimerLeft = 2s` và phát `PlayerDied`.
- **Hồi sinh** sau `RespawnTime = 2s` nếu còn mạng: vị trí an toàn ngẫu nhiên phía trên một bục (đủ rộng ≥ chiều rộng người chơi), cao hơn đỉnh map 5 đơn vị để rơi xuống; reset input, vận tốc, đặt lại **3 mìn**, súng mặc định với đạn vô hạn (`RemainingBullets = -1`).
- **Người gây chết**: `LastDamagedSource` ghi người bắn/chủ mìn gần nhất; bị xóa nếu quá `InvulnerabilityTime = 5s` kể từ lần bị đánh cuối. Giá trị này đi theo `S2CPlayerDiedPacket.DamagedSource`.
- **Điều kiện thắng** (kiểm tra mỗi frame): đếm số người còn `RemainingLives > 0`.
  - Chỉ có 1 người trong phòng: kết thúc khi người đó hết mạng.
  - Từ 2 người trở lên: kết thúc khi còn ≤ 1 người còn mạng.
  - Điều kiện phải giữ liên tục **2 giây** (`_firstOnePlayerTick`) rồi mới phát `GameEnded(lastPlayerName)`. Hòa khi không ai còn mạng (tên null/rỗng).
- Sau khi kết thúc (`_gameEnded`), input và snapshot bị ngừng.

### 6.3 Di chuyển (`MovementManager`)

| Thông số (`GameConfig`) | Giá trị | Ý nghĩa |
|---|---|---|
| `WalkMoveSpeed` | 2.0 | Tốc độ tối đa trên mặt đất |
| `AirMoveSpeed` | 2.4 | Tốc độ ngang tối đa trên không |
| `AirAccel` | 7.5 | Gia tốc ngang trên không |
| `AirDrag` | 1.2 | Giảm tốc khi thả phím trên không |
| `Gravity` | 11 | Trọng lực |
| `JumpVelocity` | 3.55 | Vận tốc nhảy |
| `MaxJump` | 2 | Nhảy đôi |
| `KnockDecay` | 0.5 | Giảm dần vận tốc bị đẩy |
| `CounterKnockBrake` | 2.5 | Phanh thêm khi bấm ngược hướng bị đẩy |
| `PlayerSize` | (0.4, 0.8) | Hộp va chạm (gốc ở chân, giữa theo trục X) |
| `Grip` | (0.17, 0.13) | Vị trí tay cầm súng so với chân |

- Gia tốc/ma sát mặt đất lấy từ `MapData.GroundAccel` / `GroundFriction` (mặc định 10 / 8 nếu ≤ 0); quay đầu nhanh gấp 1.5 lần gia tốc.
- Vận tốc mỗi frame = `MoveVelX` (do phím) + `KnockVelX` (do bị đẩy). Bắn súng khóa điều khiển ngược chiều knockback `KnockControlLockTimer = 0.12s`.
- **Nhảy**: là xung (`JumpLatch`); nhảy lần 1 khi đứng đất, lần 2 trên không nếu còn `JumpsLeft`; đặt cờ `JumpEvent` để client phát animation.
- **Thả xuống bục**: giữ phím Xuống khi đứng trên bục và bên dưới còn bề mặt (`HasSurfaceBelow`) → `IsGrounded = false` và hạ 0.05 đơn vị.
- **Va chạm địa hình dạng bục một chiều**: chỉ bắt mặt bục khi đang rơi (`vy ≤ 0`) và đi xuyên từ trên xuống (`FindSurface` giữa vị trí cũ và mới). Đi từ dưới lên thì xuyên qua. Đang đi trên đất mà pixel dưới chân trống thì chuyển sang rơi.
- Hướng nhìn (`FacingRight`) thay đổi theo phím Trái/Phải.

### 6.4 Bản đồ (`WalkMask`) và địa hình

- Mỗi `MapData` có `WalkableMask` (Texture2D, bật Read/Write): pixel **trắng tuyệt đối (255,255,255,255)** là chỗ đứng được, còn lại là trống. Đây chỉ là mask va chạm; hình ảnh hiển thị dùng `MapData.Terrain`/`Background`.
- Gốc tọa độ thế giới (0,0) nằm **giữa ảnh**; `PixelsPerUnit = 100`. Có `HalfWidth`, `HalfHeight`.
- Địa hình **không bị phá huỷ**. `WalkMask` chỉ đọc, dựng một lần ở `MatchController`.
- `BuildLands()` quét từng hàng pixel, gom các đoạn trắng liên tiếp thành danh sách `Land { MinX, MaxX, Y (mép trên), Row, StartCol, EndCol }`, dùng để: chọn vị trí hồi sinh, chọn chỗ rơi hòm, và làm quan sát cho bot.
- API chính: `IsSolidAt(x, y)`, `FindSurface(x, lowerY, upperY, out surfaceY)`, `HasSurfaceBelow(pos)`.
- `MapData` gồm: `Id`, `Name`, `Overview`, `Background`, `Terrain`, `WalkableMask`, `GroundFriction`, `GroundAccel`. Danh sách map trong `MapList`; server/client tra theo `Id`.

### 6.5 Input (`InputState`)

| Phím (người chơi) | Trường | Ghi chú |
|---|---|---|
| Trái / Phải (A / D) | `LeftKeyPressed`, `RightKeyPressed` | Giữ để chạy; đồng thời cả hai = đứng yên |
| Nhảy (W / Space) | `JumpKeyPressed` | Xung: server chỉ nhận khi chuyển từ false → true (`JumpLatch`) |
| Xuống (S) | `DownKeyPressed` | Thả xuống bục bên dưới |
| Bắn (J / chuột) | `FireKeyPressed` | Giữ để bắn liên tục theo `FireCooldown` |
| Ném mìn (K) | `MineKeyPressed` | Xung (`MineLatch`) |

> Phím cụ thể do `InputHandler` phía Unity quyết định; bảng trên theo phím bot dùng ở `Heuristic` (A/D/W/S/J/K).

Server từ chối (bỏ qua) input khi: phase ≠ `MainGame`, chưa có `MatchController`, người gửi không có trong trận, nhân vật không còn sống, hoặc trận đã kết thúc.

### 6.6 Vũ khí và bắn (`AttackManager`)

`WeaponData` (ScriptableObject): `Id`, `Name`, `Sprite`, `MuzzleOffset`, `FireCooldown`, `BulletSpeed`, `Power`, `Ammo`, `ProjectileCount`, `SpreadAngle`, `StarterWeapon`, `MaxDistance`, `FireSfx`, `ReloadSfx`.

- Súng mặc định: `StarterWeapon = true` (hoặc phần tử đầu danh sách nếu không có). Đạn vô hạn (`RemainingBullets = -1`).
- **Bắn** khi `FireKeyPressed` và `FireCooldown ≤ 0` và `WeaponSwapTimer ≤ 0`.
  - `origin = Position + (face × (Grip.x + MuzzleOffset.x), Grip.y + MuzzleOffset.y)`.
  - Sinh `ProjectileCount` viên, rải đều trong `SpreadAngle` quanh hướng ngang; vận tốc `= (face·cos, sin) × BulletSpeed`.
  - Sau khi bắn: `FireCooldown = weapon.FireCooldown`, `KnockControlLockTimer = 0.12s`. Nếu có đạn hữu hạn thì trừ 1; về 0 thì **tự đổi về súng mặc định** với `WeaponSwapDelay = 2s`.
  - Phát `OnFired` → `S2CPlayerFiredPacket`.
- **Ngắm**: `Aiming = true` khi bấm bắn và giữ 2 giây sau lần bắn cuối (`AimingTimer`); client dùng cờ `Flags.Aiming` để vẽ tư thế cầm súng.
- **Bay đạn**: server cập nhật `pos += velocity × dt`, cộng dồn `Traveled`. **Không có trọng lực hay gió, đạn bay thẳng.**
- **Va chạm đạn–người**: kiểm tra đoạn thẳng (frame trước → frame này) với hộp AABB của từng người còn sống, không đang hồi sinh, không phải người bắn (chọn người chạm sớm nhất). Đạn **không** va chạm địa hình (xuyên bục).
- **Khi trúng**: đẩy lùi nạn nhân theo hướng đạn với lực `Power`: `KnockVelX += dir.x × Power`; nếu `dir.y > 0` thì đặt `Velocity.y = dir.y × Power` và nhảy khỏi mặt đất. Đặt `IsHitKnockback`, `LastDamagedSource`, `LastDamagedTime`. Đạn bị xóa.
- **Combo (`HitStreak`)**: mỗi người bắn có bộ đếm số lần trúng liên tiếp; mỗi lần trúng làm mới cửa sổ 1.5 giây, hết cửa sổ thì reset. Giá trị gửi trong `S2CPlayerHitPacket.HitStreak`.
- **Xóa đạn** khi trúng người, hoặc `|x| ≥ 100`, hoặc `Traveled ≥ MaxDistance` (nếu `MaxDistance > 0`).
- `ProjectileCount > 1` cho phép shotgun; đạn của người đã bị xóa khỏi trận vẫn bay hết.

### 6.7 Hòm vũ khí (`CrateManager`)

| Thông số | Giá trị |
|---|---|
| `CrateSpawnInterval` | 15 giây (chỉ đếm khi chưa đủ hòm) |
| `MaxCrates` | 2 |
| `CrateMinSpacing` | 1.5 (khoảng cách ngang tối thiểu giữa 2 hòm) |
| `CrateSize` | (0.4, 0.4) |
| `CrateFallSpeed` | 7 |

- Hòm sinh trên đầu bản đồ (`HalfHeight + 10`) tại một `Land` ngẫu nhiên đủ rộng, rơi thẳng xuống `LandY` rồi `Landed = true`. Thử tối đa 20 lần để tránh quá gần hòm khác.
- Nhặt khi hộp người chơi giao hộp hòm, hòm đã chạm đất, và độ cao chênh ≤ 0.25 (cùng bục).
- Vũ khí nhặt được: ngẫu nhiên trong các súng **không phải starter**, loại trừ súng đang cầm (nếu còn lựa chọn). Phát `OnCrateCollected` rồi `EquipWeapon(weapon, swapDelay = 2s)` → `S2CCrateCollectedPacket` + `S2CPlayerLoadoutPacket`.
- Trong thời gian `WeaponSwapTimer` người chơi không bắn được.

### 6.8 Mìn (`MineManager`)

| Thông số | Giá trị |
|---|---|
| `StartMines` | 3 (cấp lại mỗi lần hồi sinh) |
| `MineFuseDuration` | 2.5 s |
| `MineGravity` | 13 |
| `MineThrowSpeedX / Y` | 1.5 / 0.65 |
| `MineBounceDamping` | 0.15 |
| `MineGroundSlideDamping` | 0.35 |
| `MineBounceMinVelocity` | 0.8 |
| `MineBlastRadius` | 1.5 |
| `MineMaxKnockbackX / Y` | 7.5 / 5.2 |

- **Ném**: xung `MineKeyPressed` khi còn mìn. Vị trí đầu `= Position + (±0.2, 0.22)`, vận tốc đầu `= (dir × 1.5 + MoveVelX × 0.2, 0.65)`.
- Server **mô phỏng trước toàn bộ quỹ đạo** (bước 1/60 s, nảy lên bục có giảm chấn) để tính `LandPosition` và `LandTime`, rồi gửi trong `S2CMineSpawnedPacket`. Client có thể nội suy/mô phỏng quỹ đạo để hiển thị (mìn không có packet cập nhật vị trí).
- Mìn **nổ sau đúng `FuseDuration`** tính từ lúc ném, kể cả đang bay. Phát `S2CMineExplodedPacket { MineId }` (client tự vẽ nổ tại vị trí mìn).
- **Vụ nổ**: mọi người còn sống trong `MineBlastRadius` bị đẩy: `falloff = clamp01(1 − dist/R × 0.75)`; `KnockVelX += dirX × 7.5 × falloff`, `Velocity.y = max(vy, 5.2 × falloff)`, nhảy khỏi mặt đất. Tính cả chủ mìn. Không có sát thương ngoài việc đẩy lùi.
- Ghi `LastDamagedSource = chủ mìn` để tính người gây chết.

### 6.9 Dữ liệu người chơi trong trận (`ServerPlayer`)

| Nhóm | Trường |
|---|---|
| Chuyển động | `Position`, `Velocity`, `KnockVelX`, `MoveVelX`, `FacingRight`, `JumpLatch`, `JumpsLeft`, `JumpEvent`, `KnockControlLockTimer`, `IsHitKnockback` |
| Vũ khí | `CurrentWeapon`, `RemainingBullets`, `FireCooldown`, `WeaponSwapTimer`, `RemainingMines`, `MineLatch` |
| Trạng thái | `InputState`, `IsGrounded`, `IsAlive`, `RemainingLives`, `RespawnTimerLeft`, `LastDamagedSource`, `LastDamagedTime`, `Aiming`, `AimingTimer` |

### 6.10 Vòng cập nhật server mỗi frame

```
GameServer.Update(dt):
    _endpoint.Poll()
    nếu phase == MainGame:
        MatchController.Update(dt):
            với mỗi người chơi: MovementManager.Step → AttackManager.StepPlayer → ném mìn nếu MineLatch
            nếu chưa kết thúc:
                LifeManager.Step (chết/hồi sinh)
                AttackManager.StepProjectiles (di chuyển đạn, va chạm, knockback)
                CrateManager.Step (sinh/rơi/nhặt hòm)
                MineManager.Step (mìn nổ, knockback)
                kiểm tra điều kiện thắng (giữ 2 giây)
        _tick++
        gửi S2CSnapshotPacket (Unreliable) cho mọi client
```

Các sự kiện của `MatchController` (`PlayerFired`, `PlayerHit`, `PlayerDied`, `PlayerRespawned`, `PlayerLoadout`, `CrateSpawned`, `CrateCollected`, `MineSpawned`, `MineExploded`, `GameEnded`) được `GameServer` chuyển thành packet tương ứng (mục 5.3).

---

## 7. Bot AI (Unity ML-Agents)

### 7.1 Vai trò

- Host bấm **Thêm bot** → server tạo `PlayerInfo { PlayerName = "Bot_<slot+1>" }` (thêm hậu tố `_AI` nếu trùng), chiếm slot trống, báo `S2CPlayerJoinedPacket`. Bot luôn được coi là "đang ở Lobby".
- Khi vào trận, `RuntimeBotManager` tạo một `BotAgent` (prefab `runtimeBotPrefab`) cho mỗi bot và `BindMatch(match, botName)`. Khi hết trận hoặc đóng phòng, bot bị hủy.
- Bot điều khiển nhân vật bằng cách tạo `InputState` và gọi `MatchController.HandlePlayerInput`, **cùng đường đi với input của người thật**.

### 7.2 Quan sát (69 giá trị, đã chuẩn hóa)

| Nhóm | Số lượng | Nội dung |
|---|---|---|
| Bản thân | 12 | vị trí, vận tốc, knockback, hướng, trên đất, số lần nhảy, sẵn sàng bắn, sẵn sàng đổi súng, đạn, mìn |
| Súng hiện tại | 7 | loại starter, cooldown, tốc độ đạn, power, tầm, số viên, độ tản |
| Địa hình quanh chân | 7 | khoảng cách tới mép trái/phải, có bục nhảy tới được ở các độ lệch ±1.8 và ±3.5, có bề mặt bên dưới |
| Hướng tới bục khác gần nhất | 2 | |
| Đối thủ gần nhất | 15 | vị trí tương đối, vận tốc, hướng, mép, mìn, có thể bị bắn trúng ngay |
| Hòm gần nhất | 4 | |
| Mìn gần nhất (của mình, của địch) | 5 + 5 | điểm nổ tương đối, thời gian còn lại, trong tầm nổ |
| Đạn địch nguy hiểm nhất | 6 | trong `ThreatHorizon = 1.5s` |
| Dự đoán điểm rơi nếu ném mìn | 4 | |
| Tỉ lệ mạng | 2 | của mình, của địch ít mạng nhất |

### 7.3 Hành động (4 nhánh rời rạc)

| Nhánh | Giá trị |
|---|---|
| 0 – Di chuyển | 0 đứng, 1 trái, 2 phải |
| 1 – Dọc | 0 không, 1 nhảy, 2 thả xuống bục |
| 2 – Bắn | 0 không, 1 bắn |
| 3 – Mìn | 0 không, 1 ném |

`WriteDiscreteActionMask` chặn các hành động không hợp lệ (hết nhảy, không có bục bên dưới, đang đổi súng, hết mìn). Nhảy và ném mìn được chuyển thành **xung** (chỉ ở cạnh lên).

### 7.4 Phần thưởng (huấn luyện, `isTraining = true`)

- Kết thúc ván: +1 thắng, −1 thua, 0 hòa (`FinishEpisode`).
- Chết −0.2; đối thủ chết +0.2; tự tay hạ +0.1; trúng đối thủ +0.02 (cộng combo, power, đẩy về phía mép); bị trúng trừ tương ứng.
- Nhặt hòm +0.06 (khi cần súng) / +0.01.
- Mìn: chi phí ném −0.003, +0.006 nếu nhắm trúng địch, −0.004 nếu tự đặt rủi ro; trúng địch +0.03 (+falloff); tự trúng −0.01.
- Phạt bước nhỏ −0.00001.

### 7.5 Huấn luyện

`BotTrainingArena` tạo `MatchController` giả lập không mạng với nhiều `BotAgent`, chạy bằng `FixedUpdate`, ván tối đa `maxEpisodeSeconds = 60`, map ngẫu nhiên, mỗi bot `livesPerBot` mạng; hết giờ thì xét thắng theo số mạng còn lại. Kết quả xuất ra model `.onnx` gắn vào prefab bot runtime.

---

## 8. Dữ liệu cấu hình

- `GameManager` giữ: `MapList MapDatas`, `WeaponList WeaponDatas`, `SpriteCollection SkinCollections`, `RuntimeBotManager botManager`.
- Server và client cùng đọc các ScriptableObject này theo `Id` (chuỗi) nên chỉ cần truyền `Id` qua mạng (`MapId`, `WeaponId`).

### 8.1 `GameConfig` (tổng hợp)

| Nhóm | Thông số |
|---|---|
| Mạng | `DisconnectTimeout = 5000`, `ConnectionKey = "GunGunAZ"`, `MaxPlayer = 4`, `SecondsToStart = 5` |
| Nhân vật | `PlayerSize`, `Grip`, `WalkMoveSpeed`, `AirMoveSpeed`, `AirAccel`, `AirDrag`, `CounterKnockBrake`, `MaxJump`, `JumpVelocity`, `KnockDecay`, `Gravity`, `PixelsPerUnit = 100` |
| Mạng sống | `StarterLives = 5`, `RespawnTime = 2`, `InvulnerabilityTime = 5` (xóa người gây sát thương gần nhất) |
| Vũ khí | `WeaponSwapDelay = 2` |
| Hòm | `CrateSpawnInterval`, `MaxCrates`, `CrateMinSpacing`, `CrateSize`, `CrateFallSpeed` |
| Mìn | `StartMines`, `MineHeight`, `MineGravity`, `MineFuseDuration`, `MineThrowSpeedX/Y`, `MineBounceDamping`, `MineGroundSlideDamping`, `MineBounceMinVelocity`, `MineBlastRadius`, `MineMaxKnockbackX/Y` |
| Khác | `MapSizeMultiplier = 2.5`, `PlayerColors` (đỏ, xanh lá, xanh dương, tím) |

---

## 9. Âm thanh & Hiệu ứng

- BGM cho menu/lobby và màn chơi; SFX: bấm nút, bước chân, nhảy, bắn (`WeaponData.FireSfx`), đổi súng/nạp (`ReloadSfx`), mìn nổ, hồi sinh, nhặt hòm.
- `AudioManager` singleton, chỉnh âm lượng BGM/SFX (lưu `PlayerPrefs`).
- VFX: nổ mìn, đạn bay, khi trúng đạn (dựa `S2CPlayerHitPacket`, có thể hiển thị combo `HitStreak`), hồi sinh, chết, hòm rơi.

---

## 10. Điều khiển

| Phím | Hành động |
|---|---|
| Trái / Phải (A / D) | Chạy |
| Nhảy (W) | Nhảy, bấm lần 2 trên không để nhảy đôi |
| Xuống (S) | Thả xuống bục bên dưới |
| Bắn (J / chuột) | Giữ để bắn liên tục |
| Ném mìn (K) | Ném 1 mìn (tối đa 3 mỗi mạng) |
| Esc | Menu tạm dừng cục bộ / thoát trận (không dừng trận của người khác) |

---

## 11. HUD & Giao diện trong trận

- Hiển thị số mạng còn lại của từng người, tên và màu (theo `PlayerColors`).
- Súng đang cầm, số đạn (chỉ của mình), số mìn còn lại.
- Hòm vũ khí rơi, mìn có đếm ngược fuse.
- Camera bao toàn đấu trường (theo vị trí các người chơi còn sống).
- Thông báo khi có người chết/hồi sinh, combo trúng liên tiếp.
- Người hết mạng chuyển sang chế độ quan sát cho tới khi trận kết thúc.
- Game Over: panel người thắng, nút Về Lobby / Thoát.

---

## 12. Build & Triển khai

- Windows x86_64 (Standalone), Mono (hoặc IL2CPP nếu cần).
- Thứ tự scene trong Build Settings: `MainMenu` → `Customize` → `Lobby` → `Game`.
- Phát hành dạng thư mục .zip, không cần cài đặt; cần mở cổng UDP cho firewall (cổng ngẫu nhiên do host cấp).
- Chơi nhanh: mở game → nhập tên (tùy chọn Customize) → một người **Tạo phòng** và đọc IP + port, những người còn lại nhập IP:port → host chọn map, (tùy chọn) thêm bot, bấm **Bắt đầu**.

---

## 13. Phụ lục

### 13.1 Thay đổi so với bản trước (turn-based → Gun Mayhem)

| Bản trước (Worms) | Bản hiện tại (Gun Mayhem) |
|---|---|
| Lượt chơi, đồng hồ lượt, phase `Acting/Resolving/Settling` | Thời gian thực, mọi người hành động cùng lúc |
| HP 100, sát thương theo bán kính nổ | Không có HP; đạn gây **knockback**, hết mạng khi rơi khỏi map |
| Gió, quỹ đạo parabol, lực nạp | Đạn bay thẳng theo `BulletSpeed`; không gió, không nạp lực |
| Địa hình phá huỷ (`TerrainMask`, `CarveCircle`) | Địa hình tĩnh, `WalkMask` bục một chiều, không bị phá |
| Item chọn ở Lobby (Hồi máu, Dịch chuyển, Hoán đổi, Mưa bom) + hồi chiêu | Hòm vũ khí rơi trong trận + 3 mìn mỗi mạng |
| Packet theo lượt (`TurnStart`, `MoveState`, `Aim`, `Fire`...) | `C2SInputPacket` (bitmask phím) + `S2CSnapshotPacket` + các sự kiện |
| Định danh `PlayerSlotIdx`, trang phục `PlayerData` | Định danh `PlayerName`, `PlayerInfo` (tóc, mũ, mặt nạ, giáp + màu HSV) |
| Không có bot | Bot ML-Agents (runtime + arena huấn luyện) |
| Điều kiện bắt đầu ≥ 2 người | ≥ 1 người (chơi với bot), mọi người đang ở Lobby |
| Về Lobby do host quyết định | Mỗi người tự về Lobby (`C2SReturnToLobby`), phòng mở lại khi host/tất cả đã về |

### 13.2 Giả định và hạn chế đã biết

- Server dùng `deltaTime` thay đổi theo frame host, snapshot gửi mỗi frame (không cố định 50 Hz); máy host yếu sẽ làm cả phòng giật.
- Đạn không va chạm địa hình (xuyên bục), kể cả trần/tường.
- Mìn không có packet cập nhật vị trí; client dựa vào `Position`, `Velocity`, `LandPosition`, `LandTime` để tự mô phỏng.
- Khi người chơi bị xóa khỏi trận (`RemovePlayer`), `_ingamePlayer` của server không được cập nhật; cần chú ý khi mở rộng (ví dụ xử lý Về Lobby).
- `PlayerInfo.Serialize` ghi `Helmet` hai lần (đáng ra phải là `HelmetColor`), làm màu mũ không được đồng bộ; nên sửa thành `writer.Put(Helmet); writer.Put(HelmetColor);`.
- `S2CGameCountdownAbortedPacket` đang nằm trong namespace `GunGi.Network.Packets` (khác phần còn lại `GunGunAZ.Network.Packets`); nên thống nhất.
- `MessageType.UpdateItems`, `MessageType.JoinRejected` và `EffectSystem`/`Effects` (Shield, Invisibility, Tiny) chưa được sử dụng.
- Khi host khởi tạo trận, `GameServer` dùng `GameManager.Instance` trực tiếp (singleton); không thể chạy server độc lập khỏi Unity.
- Tên người chơi so sánh không phân biệt hoa thường; bot không có peerId nên kick bot xử lý riêng.

### 13.3 Đối chiếu với yêu cầu tiểu luận môn Lập trình mạng

| Yêu cầu đề tài | Thể hiện trong dự án |
|---|---|
| Mô hình client/server, có GUI | Listen server (host = server + client), giao diện Unity uGUI |
| Kỹ thuật mạng | **UDP** qua LiteNetLib: kênh ReliableOrdered cho sự kiện, Unreliable cho snapshot/input |
| Multithreading / async | Đếm ngược Lobby chạy trên thread pool (UniTask), `ReadyCounter` có khóa `lock`, chuyển về main thread trước khi bắt đầu trận |
| Thiết kế giao thức | Bảng gói tin mục 5.3, khung `MessageType + payload`, `INetSerializable` cho cấu trúc dữ liệu |
| Phân tích thiết kế | Kiến trúc authoritative server, phân tầng (mục 3), luồng màn hình (mục 4) |
| Cài đặt client/server | `GameServer`, `GameClient`, `MatchController`, các manager (mục 6) |
| Điểm nhấn kỹ thuật | Đồng bộ trạng thái bằng snapshot + bỏ gói cũ theo `Tick`, che giấu thông tin riêng (đạn), xử lý rớt mạng, bot AI chạy trên server |

Gợi ý cấu trúc báo cáo (20–30 trang): (1) Đặt vấn đề; (2) Cơ sở lý thuyết (UDP, độ tin cậy, authoritative server, snapshot); (3) Phân tích thiết kế (mục 3–5); (4) Cài đặt (mục 6–8 kèm code, screenshot); (5) Đánh giá, kết luận (mục 13.2 làm hạn chế và hướng phát triển).
