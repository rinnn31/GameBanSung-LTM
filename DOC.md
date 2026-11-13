# GunGunAZ – Game Unity 2D bắn súng theo lượt – Chơi LAN

## 1. Tổng quan

Game 2D bắn súng theo lượt, lấy cảm hứng từ Worms. Hỗ trợ tối đa 4 người chơi trong cùng mạng LAN/Wi-Fi trên nền tảng **PC (Windows)**. Mỗi người chơi (`Player`) điều khiển 1 nhân vật của mình trong trận. Mỗi lượt, người có lượt có thể dùng **1 item** (Hồi máu, Đạn dịch chuyển, Hoán đổi, Mưa bom).

**Tính năng chính**


| # | Màn hình / Tính năng | Mô tả                                                                                                                                                                                                   |
| - | ------------------------ | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1 | Main Menu                | Nhập tên người chơi, mở Customize, tạo phòng (host) hoặc kết nối tới phòng bằng IP:Port                                                                                                     |
| 2 | Customize                | Đổi trang phục (skin). Mở từ Main Menu, lưu`PlayerPrefs`, gửi cho server trong `PlayerData` lúc vào phòng                                                                                       |
| 3 | Lobby                    | Danh sách người chơi (slot 0 là host), host đổi map, mỗi người chọn tối đa`MaxItemSlots` item (kéo-thả), host bấm Bắt đầu (yêu cầu $\ge 2$ người) → đếm ngược rồi vào trận |
| 4 | Game                     | Bắn theo lượt: di chuyển trái/phải, chỉnh góc bắn, giữ Space nạp lực, thả để bắn, có gió, dùng item (tối đa 1/lượt, có hồi chiêu theo lượt)                                   |
| 5 | Game Over                | Hiển thị người thắng/hòa; host đưa cả phòng về Lobby để chơi tiếp, hoặc mọi người thoát về Main Menu                                                                                 |

**Ngoài phạm vi MVP**: vũ khí đa dạng, dây thừng, nước/chết đuối, chat, internet/relay, bot AI, nhảy, đội (team), replay, dò host tự động (discovery), thay đổi trang phục khi đã ở trong phòng.

**Tiêu chí hoàn thành MVP (Definition of Done)**

- 2–4 máy Windows trong cùng LAN tạo phòng, vào phòng và chơi trọn một trận từ Lobby đến Game Over, rồi quay về Lobby chơi tiếp.
- Vị trí, HP, lượt chơi, gió, hồi chiêu item trên mọi máy giống nhau (server là nguồn sự thật).
- Địa hình bị phá giống nhau trên mọi máy (`TerrainSolidCount` khớp ở mỗi đầu lượt).
- Cả 4 item hoạt động đúng, kể cả các trường hợp biên (Hoán đổi không có mục tiêu, Hồi máu khi đầy máu, Dịch chuyển rơi vực).
- Người chơi thoát/rớt mạng giữa trận không làm treo trận đấu.
- Có bản build Windows chạy độc lập (không cần Unity Editor).

---

## 2. Công nghệ


| Hạng mục           | Lựa chọn                                       | Ghi chú                                                                                                                                 |
| -------------------- | ------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------- |
| Unity                | Unity 6                                          |                                                                                                                                          |
| Nền tảng           | Windows (PC)                                     |                                                                                                                                          |
| Render               | URP 2D                                           |                                                                                                                                          |
| Mạng (transport)    | **LiteNetLib** (UDP)                             | Bọc qua`LiteNetTransport`                                                                                                               |
| Lớp gói tin        | `NetEndpoint` + `INetMessage`                    | `Subscribe<T>` đăng ký handler theo kiểu packet, `Send(peerId, packet)`, `SendToAll(packet)`, `Disconnect(peerId, reason)`, `Poll()` |
| Async                | **UniTask** (Cysharp)                            | Dùng cho đếm ngược, tác vụ chờ                                                                                                   |
| Dữ liệu cấu hình | ScriptableObject (`ItemDataList`, `MapDataList`) | Gắn vào`GameManager`; server và client đọc cùng dữ liệu theo id                                                                  |
| Input                | Unity Input System hoặc Input cũ               | Trái/Phải (A/D), Lên/Xuống, Space, phím 1–3 (item)                                                                                 |
| UI                   | uGUI + TextMeshPro                               |                                                                                                                                          |
| Lưu cục bộ        | `PlayerPrefs`                                    | Tên người chơi, skin                                                                                                                 |

---

## 3. Kiến trúc

### 3.1 Mô hình: Host = Server + Client (Listen Server)

```
┌──────────────────── Máy Host ─────────────────────┐        ┌──── Máy Client ────┐
│  GameManager (MonoBehaviour, singleton,           │        │  GameManager       │
│               DontDestroyOnLoad)                  │        │                    │
│   ├─ GameServer (C# thuần)  ◄── UDP loopback ──┐  │  UDP   │   └─ GameClient    │
│   └─ GameClient (C# thuần)  ───────────────────┘  │◄──────►│                    │
└───────────────────────────────────────────────────┘        └────────────────────┘
```

- `GameManager` giữ `Server` và `Client`, gọi `Server.Update()` và `Client.Update()` mỗi frame (mỗi hàm gọi `_endpoint.Poll()`).
- Host chạy cả `GameServer` lẫn `GameClient`; `GameClient` của host kết nối tới server của chính nó qua `127.0.0.1:<port>` như mọi client khác (không có đường tắt in-process).
- `GameServer.Start()` mở cổng ngẫu nhiên (`StartServer(0)`); host đọc cổng bằng `GetServerPort()` để hiển thị cho người khác nhập.

**Nguyên tắc**

1. **Server là nguồn sự thật duy nhất (authoritative)**: vị trí, hướng, góc, HP, lượt, gió, item/hồi chiêu, đạn, **thời điểm và vị trí nổ**, địa hình, ai còn sống.
2. **Client chỉ** gửi *Input/Intent* (di chuyển, góc, dùng item, bắn) và render theo *Event* nhận từ server.
3. Mọi input đều được server kiểm tra hợp lệ (đúng lượt, đúng phase, còn `MoveBudget`, góc/lực trong giới hạn, chưa bắn trong lượt, item hợp lệ và hết hồi chiêu, chưa dùng item trong lượt) trước khi áp dụng.
4. Định danh người chơi trong trận là **`PlayerSlotIdx`** (chỉ số slot 0..3, trùng với chỉ số trong mảng `Players`), không dùng `peerId` ở phía client. Slot 0 là host.
5. `GameServer` và code logic trận **không** kế thừa `MonoBehaviour`, không dùng UI/Renderer. (Cho phép `Vector2`, `Debug.Log`.)
6. **Client mô phỏng quỹ đạo đạn chỉ để hiển thị mượt; không tự quyết định va chạm hay nổ.** Mọi vụ nổ, hiệu ứng item và thay đổi địa hình chỉ xảy ra khi client nhận packet tương ứng từ server (xem 6.4 và 8).

### 3.2 Phân tầng

```
Presentation (Unity)  : Scenes, Prefabs, UI, Camera, VFX, Audio, Views
Client logic          : GameClient, ClientGameController, InputHandler, Interpolation
Network               : NetEndpoint, LiteNetTransport, Packets
Server logic (C#)     : GameServer, MatchState, TurnManager, PlayerSim, ProjectileSim, DamageSystem, ItemSystem
Shared                : Constants, GameConfig, GameEnums, PlayerData, TerrainMask, TerrainLoader
```

**Quy tắc phụ thuộc**: `Presentation → Client logic → Network ← Server logic`; tất cả có thể dùng `Shared`. Server logic không phụ thuộc Presentation/Client logic. Không dùng Assembly Definition; cấu trúc được giữ bằng thư mục và namespace.

### 3.3 Cấu trúc thư mục

`[có]` = đã có trong project, `[mới]` = sẽ thêm cho gameplay, `[sửa]` = đã có nhưng cần chỉnh.

```
GunGunAZ/
├── Assets/
│   ├── _Project/
│   │   ├── Art/ (Maps, Sprites, UI)
│   │   ├── Audio/ (BGM, SFX)
│   │   ├── Prefabs/
│   │   │   ├── Player.prefab            [mới]
│   │   │   ├── Projectile.prefab        [mới]  (đổi sprite theo ProjectileKind)
│   │   │   ├── ExplosionVFX.prefab      [mới]
│   │   │   └── UI/
│   │   ├── Scenes/
│   │   │   ├── MainMenu.unity
│   │   │   ├── Customize.unity                 (mở từ MainMenu, chỉ đổi trang phục)
│   │   │   ├── Lobby.unity                     (chọn item nằm ở đây)
│   │   │   └── Game.unity               [mới]  (GameOver là panel trong scene Game)
│   │   ├── Scripts/
│   │   │   ├── GameCore/
│   │   │   │   ├── Data/
│   │   │   │   │   ├── ItemData.cs                [sửa]  (thêm Type, CooldownTurns, thông số theo loại – mục 7.4)
│   │   │   │   │   ├── ItemDataList.cs            [có]
│   │   │   │   │   ├── MapData.cs                 [có]   (nên có SpawnPoints – mục 6.2)
│   │   │   │   │   ├── MapDataList.cs             [có]
│   │   │   │   │   ├── PlayerData.cs              [có]   (thông tin lobby: tên, skin, ...)
│   │   │   │   │   └── PlayerIngameData.cs        [sửa]  (mục 6.9)
│   │   │   │   ├── Match/                         [mới]  (server logic thuần C#)
│   │   │   │   │   ├── MatchState.cs
│   │   │   │   │   ├── TurnManager.cs
│   │   │   │   │   ├── PlayerSim.cs
│   │   │   │   │   ├── ProjectileSim.cs
│   │   │   │   │   ├── DamageSystem.cs
│   │   │   │   │   └── ItemSystem.cs
│   │   │   │   ├── GameClient.cs                  [sửa → thêm xử lý gameplay]
│   │   │   │   ├── GameServer.cs                  [sửa → thêm phase MainGame / GameOver]
│   │   │   │   └── GameManager.cs                 [có]
│   │   │   ├── Network/
│   │   │   │   ├── Packets/                       (danh sách đầy đủ: mục 5.2)
│   │   │   │   │   ├── C2SJoinRoomPacket.cs               [có]
│   │   │   │   │   ├── C2SChangeMapPacket.cs              [có]
│   │   │   │   │   ├── C2SUpdateItemPacket.cs             [có]
│   │   │   │   │   ├── C2SStartGamePacket.cs              [có]
│   │   │   │   │   ├── C2SReturnToLobbyPacket.cs          [mới]
│   │   │   │   │   ├── C2SSceneReadyPacket.cs             [mới]
│   │   │   │   │   ├── C2SMoveInputPacket.cs              [mới]
│   │   │   │   │   ├── C2SAimPacket.cs                    [mới]
│   │   │   │   │   ├── C2SUseItemPacket.cs                [mới]
│   │   │   │   │   ├── C2SFirePacket.cs                   [mới]
│   │   │   │   │   ├── S2CJoinAcceptedPacket.cs           [sửa]
│   │   │   │   │   ├── S2CPlayerJoinedPacket.cs           [có]
│   │   │   │   │   ├── S2CPlayerLeftPacket.cs             [sửa]
│   │   │   │   │   ├── S2CMapChangedPacket.cs             [có]
│   │   │   │   │   ├── S2CGameStartingPacket.cs           [có]
│   │   │   │   │   ├── S2CGameCountdownAbortedPacket.cs   [có]
│   │   │   │   │   ├── S2CGameStartedPacket.cs            [có]
│   │   │   │   │   ├── S2CTurnStartPacket.cs              [mới]
│   │   │   │   │   ├── S2CPlayerMoveStatePacket.cs        [mới]
│   │   │   │   │   ├── S2CPlayerAimPacket.cs              [mới]
│   │   │   │   │   ├── S2CItemUsedPacket.cs               [mới]
│   │   │   │   │   ├── S2CPlayerFirePacket.cs             [mới]
│   │   │   │   │   ├── S2CProjectileSpawnPacket.cs        [mới]
│   │   │   │   │   ├── S2CProjectileExplodedPacket.cs     [mới]
│   │   │   │   │   ├── S2CItemEffectPacket.cs             [mới]
│   │   │   │   │   ├── S2CPlayerPositionPacket.cs         [mới]
│   │   │   │   │   ├── S2CPlayerLostPacket.cs             [mới]
│   │   │   │   │   ├── S2CMatchEndPacket.cs               [mới]
│   │   │   │   │   └── S2CReturnToLobbyPacket.cs          [mới]
│   │   │   │   ├── INetMessage.cs                 [có]
│   │   │   │   ├── LiteNetTransport.cs            [có]
│   │   │   │   ├── MessageType.cs                 [sửa → thêm id cho packet mới]
│   │   │   │   └── NetEndpoint.cs                 [sửa → Send/SendToAll nhận DeliveryMethod]
│   │   │   ├── Shared/
│   │   │   │   ├── Terrain/
│   │   │   │   │   ├── TerrainLoader.cs           [có]
│   │   │   │   │   └── TerrainMask.cs             [sửa → CarveCircle số nguyên, SolidCount]
│   │   │   │   ├── Constants.cs                   [có]
│   │   │   │   ├── GameConfig.cs                  [mới]  (thông số gameplay, mục 6.7)
│   │   │   │   └── GameEnums.cs                   [mới]  (LostReason, ProjectileOutcome, ProjectileKind, ItemType; struct HitInfo)
│   │   │   └── UI/
│   │   │       ├── Helpers/
│   │   │       │   ├── ParallaxController.cs      [có]
│   │   │       │   ├── SlotUIHandler.cs           [có]  (dùng trong LobbyScene để chọn item)
│   │   │       │   └── SourceItemDragHandler.cs   [có]  (dùng trong LobbyScene để chọn item)
│   │   │       ├── Scenes/
│   │   │       │   ├── CustomizeScene.cs          [sửa → chỉ còn đổi trang phục]
│   │   │       │   ├── LobbyScene.cs              [sửa → thêm chọn item]
│   │   │       │   └── GameScene.cs               [mới]
│   │   │       └── Game/                          [mới]
│   │   │           ├── ClientGameController.cs    (áp dụng event vào view)
│   │   │           ├── InputHandler.cs
│   │   │           ├── Interpolation.cs
│   │   │           ├── CameraFollow.cs
│   │   │           ├── HUDController.cs
│   │   │           ├── ItemBarView.cs             (ô item, hồi chiêu, ô đang chọn)
│   │   │           ├── AimIndicatorView.cs
│   │   │           ├── GameOverPanel.cs
│   │   │           └── Views/ (TerrainView, PlayerView, ProjectileView)
│   │   ├── Settings/                              # URP 2D Renderer, Input Actions
│   │   └── Tests/EditMode/                        # TerrainMaskTests, PlayerSimTests, ProjectileSimTests, DamageSystemTests, ItemSystemTests, TurnManagerTests
│   ├── Plugins/LiteNetLib/
│   └── TextMesh Pro/
├── Packages/
├── ProjectSettings/
├── Builds/                                        # không commit
├── DOC.md
├── TASKS.md
└── .gitignore
```

**Quy ước đặt tên**

- Namespace: `GunGunAZ.GameCore`, `GunGunAZ.GameCore.Data`, `GunGunAZ.GameCore.Match`, `GunGunAZ.Network`, `GunGunAZ.Network.Packets`, `GunGunAZ.Shared`, `GunGunAZ.Shared.Player`, `GunGunAZ.UI`, `GunGunAZ.UI.Game`.
- Packet đặt tên `C2S<Tên>Packet` (client → server) và `S2C<Tên>Packet` (server → client).
- Script PascalCase, một class chính mỗi file, tên file trùng tên class.
- Prefab/Scene PascalCase; asset art/audio `snake_case`.
- Code trong `GameCore/Match`, `Network`, `Shared` không kế thừa `MonoBehaviour`, không dùng `UnityEngine.UI`.

**Git**: Force Text, Visible Meta Files; mỗi người một nhánh `feature/<tên>`, merge vào `main` sau review; mỗi người phụ trách scene/prefab riêng để tránh xung đột.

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
│ MainMenu │────────────────────►│ Lobby │◄────────────────────────────┐
└──────────┘                     └───┬───┘                             │
      ▲                              │ Host bấm Bắt đầu                │ Host bấm "Về Lobby"
      │                              │ (đếm ngược → tải scene)         │ (S2CReturnToLobbyPacket)
      │                              ▼                                 │
      │                          ┌──────┐  S2CMatchEndPacket   ┌───────┴──┐
      │◄─────────────────────────│ Game │─────────────────────►│ GameOver │
      │   Thoát / host rời       └──────┘                      └────┬─────┘
      │◄────────────────────────────────────────────────────────────┘
                  Thoát / host rời (đóng phòng)
```

**Trạng thái phòng (server)**: `Lobby` → `Countdown` → `Loading` → `InGame` → `GameOver` → (host bấm Về Lobby) → `Lobby`. Phòng **khóa** (người mới bị từ chối "Phòng đang chơi rồi") ở mọi trạng thái trừ `Lobby`.

### 4.1 Main Menu

- Ô nhập **tên người chơi** (lưu `PlayerPrefs`, 3–16 ký tự).
- Nút **Customize** mở scene Customize (đổi trang phục), quay lại Main Menu khi xong.
- **Tạo phòng**: `GameServer.Start()` + `GameClient.Connect("127.0.0.1", port, player)` rồi chuyển sang Lobby; hiển thị port để người khác nhập.
- **Kết nối**: nhập IP + port của host, gọi `GameClient.Connect(host, port, player)`.
- Hiển thị lý do khi bị từ chối (nhận qua `Disconnected(reason)`): "Phòng đang chơi rồi", "Tên đã có người trong phòng sử dụng", "Phòng đầy người".

### 4.2 Customize

- Chọn trang phục (skin), lưu `PlayerPrefs`.
- Skin nằm trong `PlayerData` gửi qua `C2SJoinRoomPacket` khi vào phòng; **không thể đổi khi đã ở trong phòng** (muốn đổi phải thoát về Main Menu).

### 4.3 Lobby

- Danh sách `Players[0..3]` (slot null = trống). Người vào đầu tiên ở slot 0 là host.
- Host đổi map bằng `RequestChangeMap(delta)` (vòng quanh `MapDataList`); mọi client nhận `S2CMapChangedPacket`.
- Mỗi người chọn item bằng kéo-thả vào ô, gửi `C2SUpdateItemPacket` (tối đa `MaxItemSlots` ô, **mỗi loại item tối đa 1 ô**). Danh sách item của người khác không hiển thị.
- Host bấm **Bắt đầu** (cần $\ge 2$ người) → `S2CGameStartingPacket { SecondsToStart }`. Nếu có người rời trong lúc đếm ngược → `S2CGameCountdownAbortedPacket`. Danh sách item được **chốt** khi bắt đầu đếm ngược (không nhận `C2SUpdateItemPacket` nữa).
- Hết đếm ngược → `S2CGameStartedPacket`, mọi client load scene Game rồi gửi `C2SSceneReadyPacket` (xem 6.2).
- Host rời Lobby: phòng đóng, mọi client quay về Main Menu. Client thường rời: server xóa slot, gửi `S2CPlayerLeftPacket`.

### 4.4 Game

Xem mục 6 (luồng) và 7 (item).

### 4.5 Game Over

- Client hiện panel Game Over khi nhận `S2CMatchEndPacket` (không tự suy ra từ số người sống).
- Hiển thị người thắng (`WinnerSlotIdx`) hoặc **hòa** (`-1`).
- Nút **Thoát**: ngắt kết nối, về Main Menu (server xử lý như rời phòng).
- Nút **Về Lobby**: chỉ host thấy; gửi `C2SReturnToLobbyPacket`. Người không phải host thấy "Chờ host...".
- Nhận `S2CReturnToLobbyPacket` → mọi client load scene Lobby, giữ nguyên map, danh sách người còn lại và item đã chọn. Host rời → phòng đóng, mọi người về Main Menu.

---

## 5. Mạng và Giao thức

### 5.1 Kết nối

- Host mở server ở cổng tự cấp; client kết nối bằng `host:port` với `Constants.ConnectionKey`.
- Sau `PeerConnected`, client gửi `C2SJoinRoomPacket { Player }`; server trả `S2CJoinAcceptedPacket` hoặc `Disconnect(peerId, reason)`.
- Discovery (UDP broadcast) **chưa có**, nằm ngoài MVP; dùng nhập IP:Port.

### 5.2 Bảng gói tin (tất cả)

Ký hiệu kênh: **R** = Reliable Ordered, **US** = Unreliable Sequenced. Nhãn: `[có]` đã có, `[sửa]` đã có nhưng đổi, `[mới]` thêm mới. Kiểu của packet `[có]` lấy theo code hiện tại; cột kiểu ở đây là kiểu đề xuất, cần đối chiếu khi cài đặt. `Vector2Int` là `UnityEngine.Vector2Int`. Các enum xem 5.3. Mọi packet C→S **không** chứa `PlayerSlotIdx` (server suy ra từ peer).


| #                                  | Hướng | Packet                                | Kênh                                                                                | Khi nào gửi                                                                                                   | Field (kiểu — ý nghĩa)                                                                                                                                                                                                                                                                                                                                                                                                                                                                                |
| ---------------------------------- | ------- | ------------------------------------- | ------------------------------------------------------------------------------------ | --------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **A. Kết nối & Lobby**           |         |                                       |                                                                                      |                                                                                                                 |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| 1                                  | C→S    | `C2SJoinRoomPacket` [có]             | R                                                                                    | Ngay sau khi kết nối                                                                                          | `Player` PlayerData — thông tin người chơi: tên (3–16 ký tự), skin, các trường lobby khác                                                                                                                                                                                                                                                                                                                                                                                                    |
| 2                                  | C→S    | `C2SChangeMapPacket` [có]            | R                                                                                    | Host đổi map (chỉ ở Lobby)                                                                                  | `Delta` sbyte — -1 hoặc +1, vòng quanh`MapDataList`                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| 3                                  | C→S    | `C2SUpdateItemPacket` [có]           | R                                                                                    | Người chơi đổi ô item (chỉ ở Lobby, trước khi đếm ngược)                                          | `Items` short[] — id item theo thứ tự ô; độ dài ≤`MaxItemSlots`; không trùng id; server loại id không tồn tại trong `ItemDataList`                                                                                                                                                                                                                                                                                                                                                          |
| 4                                  | C→S    | `C2SStartGamePacket` [có]            | R                                                                                    | Host bấm Bắt đầu                                                                                            | – (chỉ host, ≥`MinPlayersToStart` người, phòng ở `Lobby`)                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| 5                                  | C→S    | `C2SReturnToLobbyPacket` [mới]       | R                                                                                    | Host bấm "Về Lobby" ở Game Over                                                                              | – (chỉ host, chỉ khi phòng ở`GameOver`)                                                                                                                                                                                                                                                                                                                                                                                                                                                              |
| 6                                  | S→C    | `S2CJoinAcceptedPacket` [sửa]        | R                                                                                    | Chấp nhận vào phòng                                                                                         | `Players` PlayerData[4] — danh sách slot (null = trống)<br>`SelectedMapId` int — map đang chọn<br>`HostPlayerName` string — tên host<br>`IsHost` bool — người nhận có phải host<br>`MySlotIdx` byte — **[mới]** slot của chính người nhận                                                                                                                                                                                                                                            |
| 7                                  | S→C    | `S2CPlayerJoinedPacket` [có]         | R                                                                                    | Có người vào phòng                                                                                         | `PlayerSlotIdx` byte — slot được cấp<br>`Player` PlayerData — thông tin người mới                                                                                                                                                                                                                                                                                                                                                                                                               |
| 8                                  | S→C    | `S2CPlayerLeftPacket` [sửa]          | R                                                                                    | Có người rời phòng (ở Lobby, trong trận sau Lost, hoặc ở Game Over)                                    | `PlayerSlotIdx` byte — slot người rời (**đổi từ `PlayerName`** để thống nhất định danh)                                                                                                                                                                                                                                                                                                                                                                                                      |
| 9                                  | S→C    | `S2CMapChangedPacket` [có]           | R                                                                                    | Host đổi map                                                                                                  | `NewMapId` int — id map mới                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |
| 10                                 | S→C    | `S2CGameStartingPacket` [có]         | R                                                                                    | Bắt đầu đếm ngược                                                                                        | `SecondsToStart` byte — số giây đếm ngược (`GameConfig.CountdownSeconds`)                                                                                                                                                                                                                                                                                                                                                                                                                          |
| 11                                 | S→C    | `S2CGameCountdownAbortedPacket` [có] | R                                                                                    | Hủy đếm ngược (có người rời)                                                                           | –                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| 12                                 | S→C    | `S2CGameStartedPacket` [có]          | R                                                                                    | Hết đếm ngược                                                                                              | – (client load scene Game)                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| **B. Khởi tạo trận**            |         |                                       |                                                                                      |                                                                                                                 |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| 13                                 | C→S    | `C2SSceneReadyPacket` [mới]          | R                                                                                    | Client load xong scene Game và dựng xong`TerrainMask`                                                         | –                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| **C. Lượt chơi**                |         |                                       |                                                                                      |                                                                                                                 |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| 14                                 | S→C    | `S2CTurnStartPacket` [mới]           | R                                                                                    | Bắt đầu mỗi lượt (ngầm kết thúc lượt trước)                                                        | `PlayerSlotIdx` byte — người có lượt<br>`TurnTimeMs` int — thời gian lượt (ms)<br>`MoveBudget` float — quãng đi tối đa (đơn vị thế giới)<br>`Wind` float — gió của lượt, dùng cho mọi đạn trong lượt<br>`TerrainSolidCount` int — số pixel đặc của địa hình ở server; client so sánh để phát hiện lệch<br>`ItemCooldowns` byte[] — số lượt còn phải chờ của từng ô item của người có lượt (0 = dùng được)                               |
| 15                                 | C→S    | `C2SMoveInputPacket` [mới]           | R                                                                                    | Khi nhấn/thả phím di chuyển (không gửi mỗi frame)                                                        | `Direction` sbyte — -1 (trái), 0 (dừng), +1 (phải)                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| 16                                 | S→C    | `S2CPlayerMoveStatePacket` [mới]     | R                                                                                    | Người chơi bắt đầu/dừng di chuyển                                                                       | `PlayerSlotIdx` byte<br>`Direction` sbyte — -1/0/+1<br>`Position` Vector2 — vị trí tại thời điểm đổi trạng thái                                                                                                                                                                                                                                                                                                                                                                               |
| 17                                 | C→S    | `C2SAimPacket` [mới]                 | US (gói cuối khi thả: R)                                                          | Khi giữ Lên/Xuống, tối đa ~20 lần/giây                                                                   | `Angle` float — góc bắn (độ, -90..+90, tương đối hướng nhìn)                                                                                                                                                                                                                                                                                                                                                                                                                                  |
| 18                                 | S→C    | `S2CPlayerAimPacket` [mới]           | US (gói cuối: R)                                                                   | Server chấp nhận góc mới                                                                                    | `PlayerSlotIdx` byte<br>`Angle` float — góc đã được kẹp vào`AimAngleRange`<br>`Tick` uint — tick server, client bỏ gói có Tick cũ hơn gói đã áp dụng                                                                                                                                                                                                                                                                                                                                  |
| 19                                 | C→S    | `C2SUseItemPacket` [mới]             | R                                                                                    | Dùng item**tức thời** (Hồi máu)                                                                            | `ItemSlotIdx` byte — ô item (0..`MaxItemSlots`-1)                                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| 20                                 | S→C    | `S2CItemUsedPacket` [mới]            | R                                                                                    | Server chấp nhận dùng item (item tức thời: ngay lúc dùng; item đạn: ngay trước`S2CPlayerFirePacket`) | `PlayerSlotIdx` byte — người dùng<br>`ItemSlotIdx` byte — ô item<br>`ItemId` short — id item                                                                                                                                                                                                                                                                                                                                                                                                       |
| 21                                 | C→S    | `C2SFirePacket` [sửa]                | R                                                                                    | Thả Space                                                                                                      | `Angle` float — góc bắn (độ)<br>`Power` float — lực 0..1<br>`ItemSlotIdx` sbyte — **[mới]** ô item đạn đặc biệt đi kèm; -1 = đạn thường                                                                                                                                                                                                                                                                                                                                              |
| 22                                 | S→C    | `S2CPlayerFirePacket` [sửa]          | R                                                                                    | Server chấp nhận phát bắn                                                                                   | `PlayerSlotIdx` byte — người bắn<br>`Angle` float — góc (dùng cho animation súng)<br>`Power` float — lực (dùng cho animation)<br>`ItemId` short — **[mới]** item đi kèm, -1 = đạn thường<br>`ProjectileId` ushort — **[mới]** id đạn chính của phát bắn<br>`Origin` Vector2 — điểm xuất phát (đầu nòng)<br>`Velocity` Vector2 — **[mới]** vận tốc ban đầu server đã tính (client không tự tính lại)<br>*(bỏ `Wind`: dùng gió ở `S2CTurnStartPacket`)* |
| **D. Đạn, nổ, hiệu ứng item** |         |                                       |                                                                                      |                                                                                                                 |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| 23                                 | S→C    | `S2CProjectileSpawnPacket` [mới]     | R                                                                                    | Sinh thêm đạn sau phát bắn (bom con của Mưa bom)                                                         | `ProjectileId` ushort — id đạn mới (tăng dần)<br>`ParentId` ushort — id đạn cha (65535 = không có)<br>`Kind` ProjectileKind — loại đạn, quyết định sprite/VFX<br>`ItemId` short — item nguồn<br>`Origin` Vector2 — điểm xuất phát<br>`Velocity` Vector2 — vận tốc ban đầu                                                                                                                                                                                                   |
| 24                                 | S→C    | `S2CProjectileExplodedPacket` [mới]  | R                                                                                    | Mỗi viên đạn kết thúc (nổ/chạm/ra khỏi map)                                                            | `ProjectileId` ushort — đạn kết thúc<br>`Outcome` ProjectileOutcome — kết quả<br>`Position` Vector2 — vị trí kết thúc (client snap đạn về đây)<br>`CenterPx` Vector2Int — tâm lỗ đục (pixel địa hình, nguyên)<br>`RadiusPx` int — bán kính lỗ đục (pixel, nguyên); 0 nếu không đục<br>`Hits` HitInfo[] — người bị trúng:`PlayerSlotIdx` byte, `Damage` byte (chỉ dùng cho số sát thương/VFX; HP thật ở `S2CPlayerPositionPacket`)                      |
| 25                                 | S→C    | `S2CItemEffectPacket` [mới]          | R                                                                                    | Hiệu ứng Dịch chuyển / Hoán đổi đã được áp dụng                                                   | `Type` ItemType — Teleport hoặc Swap<br>`SourceSlot` byte — người dùng item<br>`TargetSlot` sbyte — người bị hoán đổi; -1 = không có mục tiêu (Swap trượt) hoặc không áp dụng (Teleport)<br>`FromPos` Vector2 — vị trí cũ của người dùng<br>`ToPos` Vector2 — vị trí mới của người dùng (Swap: mục tiêu đi từ`ToPos` về `FromPos`)                                                                                                                            |
| **E. Trạng thái người chơi**  |         |                                       |                                                                                      |                                                                                                                 |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| 26                                 | S→C    | `S2CPlayerPositionPacket` [sửa]      | US khi đang di chuyển/rơi; R khi`IsSnap`, sau nổ/Hồi máu, gói cuối khi dừng | ~20 lần/giây khi có người đang di chuyển/rơi; ngoài ra như cột Kênh                                 | `PlayerSlotIdx` byte<br>`Position` Vector2<br>`Facing` sbyte — hướng nhìn -1/+1<br>`Hp` byte — HP hiện tại (0..100)<br>`IsSnap` bool — **[mới]** true = đặt thẳng vị trí, không nội suy (Dịch chuyển, Hoán đổi, đặt chỗ ban đầu)<br>`Tick` uint — **[mới]** tick server; client bỏ gói có Tick cũ hơn gói đã áp dụng của cùng người chơi                                                                                                                       |
| 27                                 | S→C    | `S2CPlayerLostPacket` [mới]          | R                                                                                    | Người chơi thua                                                                                              | `PlayerSlotIdx` byte<br>`Reason` LostReason — `HpZero`, `FellOff`, `Quit`, `Disconnected`                                                                                                                                                                                                                                                                                                                                                                                                                |
| **F. Kết thúc trận**            |         |                                       |                                                                                      |                                                                                                                 |                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| 28                                 | S→C    | `S2CMatchEndPacket` [mới]            | R                                                                                    | Sau khi lượt cuối ổn định và còn ≤ 1 người sống                                                     | `WinnerSlotIdx` sbyte — slot người thắng; -1 = hòa                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
| 29                                 | S→C    | `S2CReturnToLobbyPacket` [mới]       | R                                                                                    | Host yêu cầu về Lobby (phòng chuyển sang`Lobby`)                                                           | –                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                        |
| 30                                 | C→S    | đóng kết nối (`Disconnect`)       | –                                                                                   | Người chơi thoát/rớt mạng                                                                                 | – (không phải packet). Server xử lý như thua với`Reason = Quit/Disconnected`, rồi gửi `S2CPlayerLeftPacket`                                                                                                                                                                                                                                                                                                                                                                                      |

### 5.3 Enum & struct dùng chung (`Shared/GameEnums.cs`)


| Tên                | Giá trị                                                                                                                                                                                                             | Ý nghĩa                                  |
| ------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------ |
| `LostReason`        | `HpZero`, `FellOff`, `Quit`, `Disconnected`                                                                                                                                                                           | Lý do thua                                |
| `ProjectileOutcome` | `Explode` (đục + sát thương + đẩy lùi), `Touch` (chạm nhưng không đục: đạn Dịch chuyển, Hoán đổi, đạn đánh dấu Mưa bom), `Fizzle` (ra khỏi map hoặc hết thời gian bay, chỉ xóa đạn) | Kết quả kết thúc của một viên đạn |
| `ProjectileKind`    | `Normal`, `Teleport`, `Swap`, `BombMarker`, `Bomb`                                                                                                                                                                    | Loại đạn (chọn sprite/VFX)             |
| `ItemType`          | `Heal`, `Teleport`, `Swap`, `BombRain`                                                                                                                                                                                | Loại item (mục 7)                        |
| `HitInfo` (struct)  | `PlayerSlotIdx` byte, `Damage` byte                                                                                                                                                                                   | Một người trúng trong một vụ nổ     |

### 5.4 Kênh truyền, thứ tự & tần suất

- Mọi packet liên quan đến **lượt, bắn, item, đạn, nổ, vị trí sau nổ/teleport/swap/hồi máu, thua, kết thúc** đều đi **Reliable Ordered trên cùng một kênh**, nên client nhận đúng thứ tự server gửi (ví dụ `S2CItemUsedPacket` → `S2CPlayerFirePacket` → … → `S2CProjectileExplodedPacket` → `S2CPlayerPositionPacket` → `S2CPlayerLostPacket`).
- Unreliable Sequenced chỉ dùng cho luồng liên tục (`C2SAimPacket`, `S2CPlayerAimPacket`, `S2CPlayerPositionPacket` khi đang di chuyển/rơi). Vì Unreliable Sequenced và Reliable Ordered là hai kênh độc lập nên **không đảm bảo thứ tự giữa chúng**: `S2CPlayerPositionPacket` và `S2CPlayerAimPacket` có thêm `Tick`; client giữ `Tick` lớn nhất đã áp dụng cho từng người chơi và **bỏ gói có Tick nhỏ hơn hoặc bằng** (trừ gói `IsSnap`, luôn áp dụng và cập nhật Tick).
- `NetEndpoint.Send/SendToAll` cần hỗ trợ tham số kiểu gửi (`DeliveryMethod`); nếu chưa có thì thêm khi làm gameplay.
- Server mô phỏng với bước thời gian cố định **50 Hz** (tích lũy `deltaTime` trong `GameServer.Update`); `Tick` tăng 1 mỗi bước.
- Client nội suy (`Interpolation`) vị trí giữa các snapshot để hiển thị mượt (bỏ qua nội suy khi `IsSnap`).

### 5.5 Mất kết nối & timeout

- Đặt `DisconnectTimeout` khoảng 5 giây.
- Trong Lobby: người rời bị xóa khỏi phòng, server gửi `S2CPlayerLeftPacket`; hủy đếm ngược nếu đang chạy. Host rời → đóng phòng.
- Trong trận: xử lý theo mục 6.5.
- Client mất kết nối tới host (`Disconnected(reason)`) → hiện thông báo và quay về Main Menu.

---

## 6. Gameplay chi tiết

### 6.1 Luật chơi cốt lõi

- **Số người chơi**: 2–4. Mỗi người điều khiển đúng 1 nhân vật.
- **HP**: 100.
- **Thời gian lượt**: 30 giây, chỉ đếm trong phase hành động; dừng khi đã bắn.
- **Di chuyển**: chỉ đi trái/phải trong `MoveBudget` của lượt, không nhảy. Rơi xuống vực/đáy map = thua ngay.
- **Gió**: mỗi lượt server random `Wind` trong `[-WindRange, WindRange]`, gửi trong `S2CTurnStartPacket`, áp dụng cho mọi đạn của lượt đó.
- **Item**: tối đa 1 item mỗi lượt, mỗi item có hồi chiêu tính theo số lượt của chính người dùng (mục 7).
- **Thứ tự lượt**: theo `PlayerSlotIdx` tăng dần (vòng lại), bỏ qua người đã thua.
- **Điều kiện thắng**: chỉ còn 1 người sống → người đó thắng; không còn ai → hòa.

### 6.2 Khởi tạo trận (phase `Loading`)

```
Server: hết đếm ngược ──► S2CGameStartedPacket (broadcast)
Mỗi client: load scene Game, dựng TerrainMask (TerrainLoader, cùng MapId) ──► C2SSceneReadyPacket
Server: chờ đủ C2SSceneReadyPacket của mọi người còn trong phòng (tối đa SceneLoadTimeoutSeconds)
        người chưa sẵn sàng khi hết giờ → xử lý như Disconnected
Server: khởi tạo PlayerIngameData cho từng người (Hp, vị trí spawn, Facing, ItemCooldowns = 0)
        ──► S2CPlayerPositionPacket (R, IsSnap = true) cho từng người
        ──► S2CTurnStartPacket đầu tiên (người còn sống có PlayerSlotIdx nhỏ nhất)
```

- Vị trí spawn: dùng `MapData.SpawnPoints` nếu có; nếu không, server rải đều theo chiều ngang (`x_i = chiều rộng × (i+1)/(n+1)`) rồi dò xuống tìm mặt đất đặc đầu tiên.
- Bước chờ `C2SSceneReadyPacket` là bắt buộc: nếu server gửi sự kiện trận trước khi client load xong scene thì gói bị mất.

### 6.3 Vòng đời một lượt

Server có 3 phase trong một lượt: `Acting → Resolving → Settling`.

```
Server: chọn người kế tiếp còn sống, random gió, MoveBudgetLeft = MoveBudget,
        HasFired = false, ItemUsedThisTurn = false,
        giảm CooldownLeft của từng ô item của người đó đi 1 (tối thiểu 0)
        ──► S2CTurnStartPacket (broadcast: gió, ItemCooldowns, TerrainSolidCount)

── Acting (đếm TurnTimeSeconds, server là đồng hồ chuẩn) ──────────────────────────
Người có lượt:
    giữ A/D        ─► C2SMoveInputPacket(±1)  ─► server mô phỏng ─► S2CPlayerMoveStatePacket
                                                                      + S2CPlayerPositionPacket (~20Hz, US)
    thả A/D        ─► C2SMoveInputPacket(0)   ─► S2CPlayerMoveStatePacket (dừng) + Position (R, gói cuối)
    Lên/Xuống      ─► C2SAimPacket            ─► S2CPlayerAimPacket
    phím 1–3       ─► Hồi máu : C2SUseItemPacket(slot) ─► S2CItemUsedPacket + S2CPlayerPositionPacket (R, Hp mới)
                      Item đạn: chọn/bỏ chọn cục bộ (HUD); chưa gửi gì
    giữ Space      ─► (cục bộ) nạp lực 0→100% trong ChargeTimeSeconds
    thả Space      ─► C2SFirePacket(angle, power, itemSlotIdx hoặc -1)
Hết TurnTimeSeconds mà chưa bắn → server dừng di chuyển (gửi MoveState dir 0), bỏ lượt:
    item không bị trừ, không tính hồi chiêu → thẳng sang Settling (không tự bắn, kể cả đang giữ Space)

── Resolving (khóa input, dừng đồng hồ lượt) ──────────────────────────────────────
Server chấp nhận bắn: HasFired = true, dừng di chuyển người bắn (MoveState dir 0), phase = Resolving
    (nếu có item: ItemUsedThisTurn = true, CooldownLeft của ô = CooldownTurns)
    ──► S2CItemUsedPacket (nếu có item) ──► S2CPlayerFirePacket (ProjectileId #0, Velocity)
Mỗi tick 50 Hz:
    1. đến hạn sinh bom con (hàng đợi của Mưa bom)        ──► S2CProjectileSpawnPacket
    2. ProjectileSim.Step từng đạn theo ProjectileId tăng dần
       đạn kết thúc ──► xử lý theo Outcome (bảng 6.4) ──► S2CProjectileExplodedPacket
           ├─ Explode : CarveCircle → DamageSystem → knockback          ──► Exploded(Hits)
           │             rồi S2CPlayerPositionPacket (R) cho người đổi Hp/bị đẩy
           ├─ Touch   : Dịch chuyển / Hoán đổi ──► S2CItemEffectPacket
           │                                       + S2CPlayerPositionPacket (R, IsSnap)
           │            Đạn đánh dấu Mưa bom   ──► đưa bom con vào hàng đợi
           └─ Fizzle  : chỉ xóa đạn
    3. PlayerSim.Step cho mọi người (mất đất dưới chân thì rơi)
    4. gửi S2CPlayerPositionPacket (US ~20Hz) cho người đang rơi/bị đẩy; gói cuối khi dừng (R)
    5. ai hết HP / rơi vực ──► S2CPlayerLostPacket (R)

── Settling ───────────────────────────────────────────────────────────────────────
Điều kiện vào: không còn đạn đang bay, hàng đợi bom con rỗng.
Chờ không còn ai đang rơi/bị đẩy (tối đa SettleTimeoutSeconds, sau đó ép dừng).
Còn ≥ 2 người sống ──► S2CTurnStartPacket kế tiếp
Còn ≤ 1 người sống ──► S2CMatchEndPacket (phase GameOver, mục 6.6)
```

Server từ chối (bỏ qua, không phản hồi lỗi) input khi:


| Input                | Điều kiện bị từ chối                                                                                                                                                                                     |
| -------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `C2SMoveInputPacket` | Không phải lượt của người gửi, phase ≠`Acting`, đã bắn, hết`MoveBudgetLeft` (khi `Direction ≠ 0`)                                                                                                |
| `C2SAimPacket`       | Không phải lượt, phase ≠`Acting`, đã bắn; góc ngoài `AimAngleRange` bị kẹp lại                                                                                                                    |
| `C2SUseItemPacket`   | Không phải lượt, phase ≠`Acting`, đã bắn, `ItemUsedThisTurn`, `ItemSlotIdx` không hợp lệ, `CooldownLeft > 0`, item không phải loại tức thời, Hồi máu khi `Hp == PlayerHp` (không trừ item) |
| `C2SFirePacket`      | Không phải lượt, phase ≠`Acting`, đã bắn, `Power` ngoài [0, 1]; nếu `ItemSlotIdx ≥ 0`: `ItemUsedThisTurn`, ô không hợp lệ, `CooldownLeft > 0`, item là loại tức thời (Hồi máu)            |

### 6.4 Đồng bộ đạn (projectile)

**Nguyên tắc**: client bay đạn bằng vật lý (trọng lực + gió) để hiển thị mượt, **không kiểm tra va chạm**; thời điểm, vị trí và kết quả nổ do server quyết định và gửi trong `S2CProjectileExplodedPacket`.

- **Server** (`ProjectileSim`): giữ `List<Projectile>` với `ProjectileId` tăng dần (reset mỗi trận). Mỗi tick (dt = 1/50 s), theo thứ tự `ProjectileId` tăng dần:
  `v.x += Wind × dt; v.y += Gravity × dt; pos += v × dt`.
  Đạn kết thúc khi: chạm điểm đặc của `TerrainMask` → `Explode` hoặc `Touch` (theo loại đạn); chạm hitbox người chơi (bán kính `PlayerHitRadius`, bỏ qua người bắn trong `ShooterGraceSeconds` đầu) → như trên; ra ngoài biên trái/phải/đáy map hoặc quá `ProjectileMaxLifetimeSeconds` → `Fizzle`. Bay lên cao hơn đỉnh map thì vẫn tiếp tục.
- **Client** (`ProjectileView`): khi nhận `S2CPlayerFirePacket` / `S2CProjectileSpawnPacket`, tạo đạn tại `Origin` với `Velocity` rồi tích phân **cùng công thức, cùng bước 50 Hz, cùng `Wind` của lượt** (client dùng gió của `S2CTurnStartPacket` mới nhất). Khi nhận `S2CProjectileExplodedPacket`: snap đạn về `Position`, xóa đạn, rồi xử lý theo `Outcome`:
  - `Explode`: `TerrainMask.CarveCircle(CenterPx, RadiusPx)` + cập nhật texture + VFX nổ + số sát thương từ `Hits`.
  - `Touch`: VFX nhỏ tại `Position`, không đục.
  - `Fizzle`: chỉ xóa đạn.
- Không cần `Tick` trong `S2CPlayerFirePacket`: packet bắn và packet nổ đi cùng kênh, cùng độ trễ nên khoảng cách thời gian giữa chúng được giữ nguyên. Ở LAN, đạn client có thể bay xuyên đất vài frame trước khi packet nổ đến; chấp nhận được.
- **Đạn con (Mưa bom)**: khi đạn đánh dấu `Touch`, server đưa `ChildCount` bom vào hàng đợi, mỗi quả sinh cách nhau `ChildSpawnInterval` giây; tới hạn thì gửi `S2CProjectileSpawnPacket` với `Origin` và `Velocity` tường minh. Không dùng seed random chung.
- Lượt chỉ sang `Settling` khi `projectiles.Count == 0` và hàng đợi sinh bom rỗng. Phát bắn của người đã rớt mạng vẫn được server mô phỏng hết.
- **Safety net**: nếu `Resolving` kéo dài quá `ResolveTimeoutSeconds`, server cho mọi đạn còn lại `Fizzle` rồi sang `Settling`.

**Kết quả theo loại đạn**


| Loại đạn (`Kind`)          | Outcome khi chạm | Xử lý server                                                                                       |
| ----------------------------- | ----------------- | ---------------------------------------------------------------------------------------------------- |
| `Normal` (đạn thường)     | `Explode`         | Đục`ExplosionRadius`, sát thương `MaxDamage`, đẩy lùi                                        |
| `Bomb` (bom con Mưa bom)     | `Explode`         | Đục`ChildExplosionRadius`, sát thương `ChildMaxDamage`, đẩy lùi                              |
| `Teleport`                    | `Touch`           | `ItemSystem` dịch chuyển người bắn tới điểm chạm (mục 7.3), gửi `S2CItemEffectPacket`     |
| `Swap`                        | `Touch`           | `ItemSystem` hoán đổi với người gần điểm chạm nhất (mục 7.3), gửi `S2CItemEffectPacket` |
| `BombMarker`                  | `Touch`           | Không đục, không sát thương; sinh bom con                                                     |
| Bất kỳ, ra ngoài/quá hạn | `Fizzle`          | Xóa đạn; item đã dùng vẫn tính hồi chiêu                                                   |

### 6.5 Thua, thoát, mất kết nối

- Thua do HP về 0 hoặc rơi vực: server gửi `S2CPlayerLostPacket`; người đó chuyển sang chế độ quan sát (vẫn ở trong phòng, không còn lượt, nhân vật bị ẩn/làm mờ).
- Người chơi thoát (Esc → rời trận) hoặc rớt mạng: server xử lý như thua (`Reason = Quit` hoặc `Disconnected`) rồi gửi `S2CPlayerLeftPacket`.
- Nếu người đó đang có lượt ở phase `Acting`: lượt kết thúc ngay (sang `Settling`) và chuyển cho người kế tiếp.
- Nếu người đó đã bắn và đang ở `Resolving`: đạn vẫn được mô phỏng đến hết (đạn thuộc server), rồi `Settling` như bình thường.
- Nếu người đó là mục tiêu của Hoán đổi/Dịch chuyển, hoặc đang bị đẩy: xử lý như bình thường qua `S2CPlayerLostPacket`.
- Nếu **host** thoát/mất kết nối: phòng đóng, các client quay về Main Menu.
- Việc kiểm tra "còn ≤ 1 người sống" chỉ thực hiện ở cuối `Settling` (không kết thúc ngay giữa lúc đạn còn bay), để Mưa bom/nhiều người chết cùng lúc cho kết quả hòa/thắng đúng.

### 6.6 Kết thúc trận và quay về Lobby

```
Server (cuối Settling, còn ≤ 1 người sống) ──► S2CMatchEndPacket { WinnerSlotIdx (-1 = hòa) }
                                              phase = GameOver (phòng vẫn khóa)
Client: hiện GameOverPanel
    Thoát        ─► Disconnect ─► về MainMenu
    Về Lobby     ─► (chỉ host) C2SReturnToLobbyPacket
Server: reset MatchState (xóa PlayerIngameData, ItemCooldowns, projectile, TerrainMask), phase = Lobby (mở khóa phòng)
        giữ nguyên Players còn lại, map, danh sách item đã chọn
        ──► S2CReturnToLobbyPacket (broadcast)
Client: load scene Lobby
```

- Nếu những người cuối cùng thua cùng lúc → `WinnerSlotIdx = -1` (hòa).
- Host rời ở Game Over → phòng đóng, mọi người về Main Menu.

### 6.7 Thông số mặc định (`GameConfig`, có thể tinh chỉnh)


| Thông số                               | Giá trị khởi điểm                 | Ghi chú                                                  |
| ---------------------------------------- | -------------------------------------- | --------------------------------------------------------- |
| `MaxPlayers` (`Constants.MaxConnection`) | 4                                      |                                                           |
| `MinPlayersToStart`                      | 2                                      |                                                           |
| `CountdownSeconds`                       | 3                                      | Đếm ngược ở Lobby                                    |
| `SceneLoadTimeoutSeconds`                | 15                                     | Chờ`C2SSceneReadyPacket`                                 |
| `PlayerHp`                               | 100                                    |                                                           |
| `TurnTimeSeconds`                        | 30                                     | Chỉ đếm ở phase`Acting`                               |
| `MaxItemSlots`                           | 3                                      | Số ô item mỗi người                                  |
| `MoveBudget`                             | ~6 đơn vị/lượt                    |                                                           |
| `MoveSpeed`                              | ~2 đơn vị/giây                     |                                                           |
| `Gravity`                                | ~ -20 đơn vị/s²                    | Đạn và người chơi rơi                              |
| `MaxProjectileSpeed`                     | ~25 đơn vị/s                        | Ứng với lực 100%                                       |
| `MuzzleOffset`                           | ~0.6 đơn vị                         | Khoảng cách từ thân tới đầu nòng (`Origin`)       |
| `AimAngleRange`                          | -90° đến +90° (theo hướng nhìn) | Lên/Xuống ~60°/giây                                   |
| `ChargeTimeSeconds`                      | 1.5                                    | 0% → 100%                                                |
| `WindRange`                              | -5 đến +5                            | Gia tốc ngang lên đạn                                 |
| `ExplosionRadius`                        | ~2.5 đơn vị                         | Lỗ đục và vùng sát thương của đạn thường     |
| `MaxDamage`                              | 50                                     | Tại tâm nổ (đạn thường)                            |
| `KnockbackForce`                         | ~8 đơn vị/s                         | Nhân hệ số giảm tuyến tính theo khoảng cách       |
| `PlayerHitRadius`                        | ~0.5 đơn vị                         | Đạn chạm người chơi thì nổ                        |
| `ShooterGraceSeconds`                    | 0.2                                    | Đạn không chạm chính người bắn trong khoảng này |
| `ProjectileMaxLifetimeSeconds`           | 15                                     | Quá hạn →`Fizzle`                                      |
| `SettleTimeoutSeconds`                   | 5                                      | Chờ người rơi/bị đẩy ổn định                    |
| `ResolveTimeoutSeconds`                  | 30                                     | Safety net cho phase`Resolving`                           |
| `PositionSendRate`                       | 20 Hz                                  |                                                           |
| `ServerTickRate`                         | 50 Hz                                  |                                                           |

Thông số riêng của từng item nằm trong `ItemData` (mục 7.4).

### 6.8 Sát thương

- Áp dụng cho **mọi người trong bán kính, kể cả người bắn** (tự gây sát thương cho mình).
- Giảm tuyến tính theo khoảng cách `d` từ tâm nổ tới vị trí người chơi: `damage = round(MaxDamage × (1 − d / R))` với `d < R`; tại tâm = `MaxDamage`, tại biên bán kính = 0. (`MaxDamage`, `R` là của đạn thường hoặc của bom con.)
- Người chơi trong bán kính bị đẩy lùi theo hướng từ tâm nổ ra, lực `KnockbackForce × (1 − d / R)`.
- Bị đẩy ra ngoài bản đồ hoặc rơi xuống đáy → thua ngay (`FellOff`).
- Không có sát thương: đạn Dịch chuyển, Hoán đổi, đạn đánh dấu Mưa bom, Hồi máu.

### 6.9 Mô phỏng người chơi (`PlayerSim`, server)

- Bám mặt đất dựa trên `TerrainMask.IsSolid`; leo dốc nhỏ, không leo được vách quá dốc.
- Khi bên dưới không còn đất (do nổ đục, hoặc sau Dịch chuyển/Hoán đổi) → rơi tự do dưới trọng lực.
- Không di chuyển khi không phải lượt, ngoài phase `Acting`, hoặc hết `MoveBudgetLeft`.
- Trạng thái trong trận lưu ở `PlayerIngameData`:


| Field              | Kiểu   | Ý nghĩa                                                                                                  |
| ------------------ | ------- | ---------------------------------------------------------------------------------------------------------- |
| `PlayerSlotIdx`    | byte    | Slot (0..3)                                                                                                |
| `Position`         | Vector2 | Vị trí thế giới                                                                                        |
| `Velocity`         | Vector2 | Vận tốc (dùng khi rơi/bị đẩy)                                                                       |
| `Facing`           | sbyte   | Hướng nhìn -1/+1                                                                                        |
| `AimAngle`         | float   | Góc bắn hiện tại                                                                                       |
| `Hp`               | int     | Máu hiện tại                                                                                            |
| `IsAlive`          | bool    | Còn sống                                                                                                 |
| `MoveBudgetLeft`   | float   | Quãng đi còn lại trong lượt                                                                          |
| `MoveDirection`    | sbyte   | -1/0/+1                                                                                                    |
| `HasFired`         | bool    | **[mới]** Đã bắn trong lượt                                                                          |
| `ItemUsedThisTurn` | bool    | **[mới]** Đã dùng item trong lượt                                                                    |
| `ItemIds`          | short[] | **[mới]** Item đã chốt theo ô (từ lobby)                                                             |
| `ItemCooldownLeft` | byte[]  | **[mới]** Số lượt còn phải chờ của từng ô; giảm 1 ở đầu mỗi lượt của chính người đó |

---

## 7. Item

### 7.1 Quy tắc chung

- Mỗi người chọn tối đa `MaxItemSlots` (3) item ở Lobby; **mỗi loại tối đa 1 ô** (vì hồi chiêu tính theo ô, chọn trùng sẽ lách được hồi chiêu).
- **Tối đa 1 item mỗi lượt**, chỉ dùng được ở phase `Acting` và **trước khi bắn**.
- **Hồi chiêu theo lượt của chính người dùng**: khi dùng item, ô đó có `CooldownLeft = CooldownTurns`. Ở đầu mỗi lượt của người đó, `CooldownLeft` giảm 1 (tối thiểu 0) rồi mới gửi `S2CTurnStartPacket` (kèm `ItemCooldowns`). Item dùng được khi `CooldownLeft == 0`. Ví dụ `CooldownTurns = 3`: dùng ở lượt k thì dùng lại được ở lượt k+3 của người đó.
- Hồi chiêu **bắt đầu ngay khi dùng** (Hồi máu: lúc `S2CItemUsedPacket`; item đạn: lúc bắn), kể cả khi đạn sau đó `Fizzle` hoặc Hoán đổi không có mục tiêu. Hết giờ mà chưa bắn thì item đạn không bị dùng, không tính hồi chiêu.
- Hai nhóm item:
  - **Item tức thời** (Hồi máu): dùng bằng `C2SUseItemPacket`, tác dụng ngay, **không kết thúc lượt**, vẫn được di chuyển/ngắm/bắn sau đó (bằng đạn thường vì đã dùng item trong lượt).
  - **Item đạn** (Dịch chuyển, Hoán đổi, Mưa bom): người chơi chọn ô trên HUD, khi thả Space thì `C2SFirePacket` mang theo `ItemSlotIdx`; phát bắn đó thay cho đạn thường.
- Người chơi ngoài lượt, đã thua hoặc ở phase khác `Acting` không dùng được item.
- Mọi thứ do server quyết định; client chỉ hiển thị trạng thái hồi chiêu từ `ItemCooldowns` và `S2CItemUsedPacket`.

### 7.2 Danh sách item

Giá trị là khởi điểm, tinh chỉnh trong `ItemData`. Id gợi ý chỉ mang tính minh họa; id thật lấy theo `ItemDataList`.


| Id gợi ý | Tên                | Loại (`ItemType`) | Nhóm      | Hồi chiêu (lượt) | Tóm tắt tác dụng                                                                               |
| ---------- | ------------------- | ------------------ | ---------- | -------------------- | -------------------------------------------------------------------------------------------------- |
| 1          | Hồi máu           | `Heal`             | Tức thời | 3                    | Cộng`HealAmount` (30) HP, tối đa `PlayerHp`                                                     |
| 2          | Đạn dịch chuyển | `Teleport`         | Đạn      | 4                    | Người bắn dịch chuyển tới điểm đạn chạm                                                 |
| 3          | Hoán đổi         | `Swap`             | Đạn      | 4                    | Đổi chỗ người bắn với người gần điểm chạm nhất trong`SwapSearchRadius` (3 đơn vị) |
| 4          | Mưa bom            | `BombRain`         | Đạn      | 5                    | Đạn đánh dấu chạm đất rồi`ChildCount` (5) quả bom rơi từ trên cao quanh điểm đó   |

### 7.3 Mô tả chi tiết từng item

**1. Hồi máu (`Heal`)**

- Cách dùng: phím/ô item → `C2SUseItemPacket(slot)`.
- Server từ chối (không trừ item, không tính hồi chiêu) nếu `Hp == PlayerHp`.
- Server: `Hp = min(Hp + HealAmount, PlayerHp)`, `ItemUsedThisTurn = true`, bắt đầu hồi chiêu; gửi `S2CItemUsedPacket` rồi `S2CPlayerPositionPacket` (R, `Hp` mới).
- Sau khi dùng, người chơi vẫn di chuyển, ngắm và bắn (đạn thường) trong lượt; không thể dùng thêm item.
- Client: VFX hồi máu, thanh HP tăng; số hồi = `Hp` mới − `Hp` cũ.

**2. Đạn dịch chuyển (`Teleport`)**

- Cách dùng: chọn ô item → bắn (`C2SFirePacket` với `ItemSlotIdx`). Đạn bay theo vật lý như đạn thường nhưng **không đục đất, không sát thương** (`Kind = Teleport`).
- Đạn chạm địa hình/người chơi (`Outcome = Touch`) tại `Position`:
  - Server đặt người bắn tại điểm chạm; nếu điểm đó nằm trong đất thì dịch lên trên đến vị trí trống gần nhất (`ToPos`).
  - Gửi `S2CProjectileExplodedPacket(Touch)` → `S2CItemEffectPacket(Teleport, TargetSlot = -1, FromPos, ToPos)` → `S2CPlayerPositionPacket(IsSnap = true, R)`.
  - Sau đó `PlayerSim` xử lý bình thường: nếu dưới chân không có đất thì rơi, rơi xuống đáy/vực thì thua (`FellOff`).
- Đạn ra khỏi map (`Fizzle`): item mất, không dịch chuyển, vẫn tính hồi chiêu.
- Client: VFX biến mất tại `FromPos`, xuất hiện tại `ToPos`; đặt thẳng vị trí, **không nội suy**.

**3. Hoán đổi (`Swap`)**

- Cách dùng: như Dịch chuyển; đạn không đục đất, không sát thương (`Kind = Swap`).
- Khi chạm (`Touch`) tại `Position`:
  - Tìm người **còn sống, không phải người bắn**, gần điểm chạm nhất, trong `SwapSearchRadius`.
  - Có mục tiêu: hai bên đổi vị trí. `S2CItemEffectPacket(Swap, TargetSlot = slot mục tiêu, FromPos = vị trí cũ của người bắn, ToPos = vị trí cũ của mục tiêu)` rồi hai `S2CPlayerPositionPacket(IsSnap = true, R)`. Hướng nhìn giữ nguyên của mỗi người.
  - Không có mục tiêu: `S2CItemEffectPacket(Swap, TargetSlot = -1, ...)`, không đổi gì; client hiện "Trượt!". Item vẫn tính hồi chiêu.
- Sau hoán đổi, ai mất đất dưới chân thì rơi; xử lý thua như bình thường.

**4. Mưa bom (`BombRain`)**

- Cách dùng: chọn ô item → bắn. Đạn đánh dấu (`Kind = BombMarker`) **không đục, không sát thương**.
- Khi chạm (`Touch`) tại `Position` (hoặc người chơi): server tạo `ChildCount` bom con (`Kind = Bomb`), quả thứ `i` (0-based) có:
  - `Origin.x = Position.x + (i − (ChildCount−1)/2) × ChildSpread`
  - `Origin.y = min(Position.y + ChildDropHeight, đỉnh map)`
  - `Velocity = (0, 0)` (rơi tự do, chịu gió)
  - sinh ở thời điểm `i × ChildSpawnInterval` giây sau khi marker chạm, gửi bằng `S2CProjectileSpawnPacket` (`ParentId` = id marker).
- Mỗi bom con nổ như đạn thường nhưng dùng `ChildExplosionRadius` (1.5) và `ChildMaxDamage` (25); mỗi vụ nổ có `S2CProjectileExplodedPacket` riêng (Outcome `Explode` hoặc `Fizzle`), xử lý và gửi theo thứ tự `ProjectileId`.
- Marker `Fizzle` thì không có bom con.
- Lượt chỉ sang `Settling` khi tất cả bom con đã nổ/Fizzle.

### 7.4 Dữ liệu `ItemData` (ScriptableObject)

Server và client đọc cùng `ItemDataList` theo `ItemId`. Chỉ các trường theo loại mới dùng.


| Field                  | Kiểu    | Dùng cho | Ý nghĩa                                                            |
| ---------------------- | -------- | --------- | -------------------------------------------------------------------- |
| `ItemId`               | short    | Tất cả  | Id duy nhất                                                         |
| `DisplayName`          | string   | Tất cả  | Tên hiển thị                                                      |
| `Description`          | string   | Tất cả  | Mô tả ngắn cho Lobby/HUD                                          |
| `Icon`                 | Sprite   | Tất cả  | Icon ô item                                                         |
| `Type`                 | ItemType | Tất cả  | `Heal`, `Teleport`, `Swap`, `BombRain`                               |
| `CooldownTurns`        | int      | Tất cả  | Số lượt của chính người dùng phải chờ để dùng lại      |
| `HealAmount`           | int      | Heal      | HP hồi                                                              |
| `SwapSearchRadius`     | float    | Swap      | Bán kính tìm mục tiêu quanh điểm chạm (đơn vị thế giới) |
| `ChildCount`           | int      | BombRain  | Số bom con                                                          |
| `ChildSpread`          | float    | BombRain  | Khoảng cách ngang giữa các bom                                   |
| `ChildDropHeight`      | float    | BombRain  | Độ cao sinh bom so với điểm chạm                               |
| `ChildExplosionRadius` | float    | BombRain  | Bán kính nổ mỗi bom                                              |
| `ChildMaxDamage`       | int      | BombRain  | Sát thương tại tâm mỗi bom                                     |
| `ChildSpawnInterval`   | float    | BombRain  | Giây giữa hai lần sinh bom                                        |

---

## 8. Địa hình phá huỷ

- Bản đồ là ảnh **PNG vẽ sẵn** lấy theo `MapData` (alpha $> 0$ = đất, ngược lại = trống); `TerrainLoader` nạp PNG thành `TerrainMask`.
- `TerrainMask` (pure C#, `Shared/Terrain`) tồn tại ở cả server và client, cùng `MapId` nên mask khởi tạo giống nhau. Hệ tọa độ pixel: gốc (0,0) ở góc dưới-trái như `Texture2D`.
- **Đồng bộ vụ nổ**: server là bên duy nhất quy đổi tọa độ thế giới → pixel (`CenterPx = RoundToInt(pos × pixelsPerUnit)`, `RadiusPx = RoundToInt(R × pixelsPerUnit)`) rồi gửi **số nguyên** trong `S2CProjectileExplodedPacket`. Client gọi `CarveCircle(CenterPx, RadiusPx)` đúng tham số đó, không tự quy đổi từ số thực nên không thể lệch.
- `CarveCircle(cx, cy, r)` phải **tất định, chỉ dùng số nguyên**: xóa mọi pixel `(x, y)` thỏa `(x−cx)² + (y−cy)² ≤ r²`, kẹp trong biên ảnh. `TerrainMask` giữ bộ đếm `SolidCount` (số pixel đặc), cập nhật mỗi lần carve.
- **Thứ tự**: các vụ nổ đến client theo Reliable Ordered nên mọi máy carve cùng thứ tự (quan trọng khi nhiều bom nổ chồng lên nhau). Chỉ có `S2CProjectileExplodedPacket` mới làm thay đổi địa hình; client không bao giờ tự carve.
- **Thứ tự xử lý của server cho mỗi vụ nổ**: `CarveCircle` → `DamageSystem` (Hp, `Hits`) → knockback → `PlayerSim` (người mất đất thì rơi) → gửi `S2CProjectileExplodedPacket` → `S2CPlayerPositionPacket` (R) cho người bị ảnh hưởng → `S2CPlayerLostPacket` nếu có.
- **Phát hiện lệch**: `S2CTurnStartPacket.TerrainSolidCount` là `SolidCount` của server ở đầu lượt; client so với `SolidCount` của mình, lệch thì `Debug.LogError` (chi phí gần bằng 0, bắt lỗi sớm).
- Client cập nhật `Texture2D` vùng bị ảnh hưởng (dirty rect) rồi `Apply()`.
- PNG bật Read/Write Enabled, RGBA32, Filter Mode = Point. Quy đổi thế giới ↔ pixel qua `pixelsPerUnit` trong `Constants`.
- Phòng khóa sau khi bắt đầu nên không cần đồng bộ mask cho người vào muộn. Mỗi trận dựng lại mask từ PNG (kể cả khi chơi lại sau Về Lobby).

> Client mô phỏng quỹ đạo đạn chỉ để hiển thị (xem 6.4); sai lệch số thực giữa server và client chỉ ảnh hưởng hình ảnh trong vài frame vì khi nhận `S2CProjectileExplodedPacket` đạn được snap về vị trí server.

---

## 9. Âm thanh & Hiệu ứng

- BGM cho menu/lobby và màn chơi; SFX: bấm nút, bước chân, bắn, nổ, dùng item (hồi máu, dịch chuyển, hoán đổi, bom rơi).
- `AudioManager` singleton, chỉnh âm lượng BGM/SFX (lưu `PlayerPrefs`).
- VFX: particle vụ nổ, vệt khói đạn, nháy HP / số sát thương (từ `Hits`), hiệu ứng hồi máu, hiệu ứng biến mất/xuất hiện (Dịch chuyển, Hoán đổi), chữ "Trượt!" khi Hoán đổi không có mục tiêu.

---

## 10. Điều khiển


| Phím                 | Hành động                                                                                                                                                        |
| --------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Trái / Phải (A / D) | Di chuyển (chỉ khi có lượt, trong`MoveBudget`); thả phím = dừng                                                                                             |
| Lên / Xuống         | Tăng / giảm góc bắn                                                                                                                                             |
| Click ô item         | Hồi máu: dùng ngay. Item đạn: chọn / bỏ chọn để phát bắn kế tiếp mang item. Chỉ khi đang`Acting`, chưa bắn, chưa dùng item, ô hết hồi chiêu |
| Giữ Space            | Nạp lực (0% → 100%)                                                                                                                                              |
| Thả Space            | Bắn (đạn thường hoặc đạn của ô item đang chọn)                                                                                                          |
| Esc                   | Menu tạm dừng cục bộ / thoát trận (không dừng trận của người khác)                                                                                     |

---

## 11. HUD & Giao diện trong trận

- Thanh lực nạp khi giữ Space.
- Đồng hồ đếm ngược lượt (30 giây); tạm dừng khi đã bắn.
- Thanh HP và tên phía trên mỗi người chơi.
- Chỉ báo hướng và độ mạnh của gió (cập nhật mỗi `S2CTurnStartPacket`).
- Đường ngắm (`AimIndicatorView`).
- Thanh item (`ItemBarView`): icon từng ô, phím tắt, số lượt hồi chiêu còn lại (từ `ItemCooldowns`), highlight ô đang chọn, làm mờ khi không dùng được.
- Thông báo "Đến lượt <tên>", làm nổi bật người có lượt; thông báo "<tên> dùng <item>" khi nhận `S2CItemUsedPacket`.
- Camera theo người có lượt, sau đó theo đạn, bom con và vụ nổ (`CameraFollow`).
- Người đã thua hiển thị trạng thái "đã thua" trong danh sách.
- Game Over: panel kết quả, nút Thoát / Về Lobby (chỉ host) hoặc "Chờ host...".

## 12. Build & Triển khai

- Windows x86_64 (Standalone), Mono (hoặc IL2CPP nếu cần).
- Thứ tự scene trong Build Settings: `MainMenu` → `Customize` → `Lobby` → `Game`.
- Phát hành dạng thư mục .zip, không cần cài đặt.
- Chơi nhanh: mở game → nhập tên (tùy chọn Customize) → một người **Tạo phòng** và đọc IP + port, những người còn lại nhập IP:port → mọi người chọn item → host chọn map, bấm **Bắt đầu**.

---

## 13. Phụ lục

### 13.1 Thay đổi so với bản trước

- Customize chỉ còn đổi trang phục, mở từ Main Menu; chọn item chuyển sang Lobby. Sửa sơ đồ luồng màn hình, thứ tự scene, mô tả `CustomizeScene`/`LobbyScene`.
- Thêm item (mục 7), hồi chiêu theo lượt, dữ liệu `ItemData` mở rộng.
- Gộp bảng packet Lobby + Gameplay thành một bảng (5.2) có kênh, thời điểm gửi và field kèm kiểu/ý nghĩa; thêm enum (5.3).
- Packet mới: `C2SReturnToLobbyPacket`, `C2SSceneReadyPacket`, `C2SUseItemPacket`, `S2CItemUsedPacket`, `S2CProjectileSpawnPacket`, `S2CProjectileExplodedPacket`, `S2CItemEffectPacket`, `S2CMatchEndPacket`, `S2CReturnToLobbyPacket`.
- Packet sửa: `S2CJoinAcceptedPacket` (+`MySlotIdx`), `S2CPlayerLeftPacket` (`PlayerName` → `PlayerSlotIdx`), `C2SFirePacket` (+`ItemSlotIdx`), `S2CPlayerFirePacket` (+`ItemId`, `ProjectileId`, `Velocity`; bỏ `Wind`), `S2CPlayerPositionPacket` (+`IsSnap`, `Tick`), `S2CTurnStartPacket` (+`TerrainSolidCount`, `ItemCooldowns`), `S2CPlayerAimPacket` (+`Tick`).
- Đồng bộ nổ: client không còn tự tái hiện vụ nổ từ `S2CPlayerFirePacket`; server quyết định thời điểm/vị trí nổ, gửi tọa độ pixel nguyên.
- `S2CPlayerPositionPacket` sau nổ/teleport/swap/hồi máu chuyển sang Reliable (trước đây Unreliable có thể đến lệch thứ tự với packet nổ).
- Thêm `S2CMatchEndPacket` thay cho việc client tự đếm người sống; thêm luồng Về Lobby giữ phòng.
- Thêm bước khởi tạo trận (`C2SSceneReadyPacket`) vì client phải load xong scene trước khi nhận sự kiện trận.
- Thêm phase `Acting → Resolving → Settling`, bảng input bị từ chối, thông số `GameConfig` mới.

### 13.2 Giả định đã chọn

- Mỗi loại item chỉ chọn tối đa 1 ô; hồi chiêu tính theo ô.
- Đạn nổ/chạm khi chạm địa hình hoặc hitbox người chơi (trừ người bắn trong `ShooterGraceSeconds`); người bắn có thể tự gây sát thương cho mình.
- Teleport đặt người bắn tại điểm chạm (đẩy lên khỏi đất nếu kẹt) rồi để `PlayerSim` xử lý rơi; có thể rơi vực và thua.
- Hoán đổi chỉ chọn người còn sống khác người bắn trong `SwapSearchRadius`; không có thì trượt.
- Hồi máu khi HP đầy bị từ chối và không trừ item/hồi chiêu.
- Host rời Lobby/GameOver/trận → đóng phòng, mọi người về Main Menu.
- Chỉ host bấm "Về Lobby"; phòng giữ map, danh sách người chơi và item đã chọn.
- Danh sách item của người chơi là riêng tư (không broadcast); chỉ hồi chiêu của người có lượt được gửi trong `S2CTurnStartPacket`.
- Giá trị thông số item/`GameConfig` là điểm khởi đầu để cân bằng khi playtest.
- `MapData.SpawnPoints` là trường nên thêm; nếu chưa có thì dùng cách rải đều ở 6.2.

---
