# GunGunAZ – Game Unity 2D bắn súng theo lượt – Chơi LAN

## 1. Tổng quan

Game 2D bắn súng theo lượt, lấy cảm hứng từ Worms. Hỗ trợ tối đa 4 người chơi trong cùng mạng LAN/Wi-Fi trên nền tảng **PC (Windows)**. Mỗi người chơi (`Player`) điều khiển 1 nhân vật của mình trong trận.

**Tính năng chính**

| # | Màn hình / Tính năng | Mô tả |
| - | -------------------- | ----- |
| 1 | Main Menu | Nhập tên người chơi, tạo phòng (host) hoặc kết nối tới phòng bằng IP:Port |
| 2 | Lobby | Danh sách người chơi (slot 0 là host), host đổi map, host bấm Bắt đầu (yêu cầu $\ge 2$ người) → đếm ngược `SecondsToStart` giây rồi vào trận |
| 3 | Customize | Mỗi người chọn tối đa `MaxItemSlots` item (kéo-thả từ danh sách nguồn vào ô) trước khi bắt đầu |
| 4 | Game | Bắn theo lượt: di chuyển trái/phải, chỉnh góc bắn, giữ Space nạp lực, thả để bắn, có gió |
| 5 | Game Over | Hiển thị người thắng cuộc, quay về Lobby/Menu |

**Ngoài phạm vi MVP**: vũ khí đa dạng, sử dụng item trong trận, dây thừng, nước/chết đuối, chat, internet/relay, bot AI, nhảy, đội (team), replay, dò host tự động (discovery).

**Tiêu chí hoàn thành MVP (Definition of Done)**

- 2–4 máy Windows trong cùng LAN tạo phòng, vào phòng và chơi trọn một trận từ Lobby đến Game Over.
- Vị trí, HP, lượt chơi, gió trên mọi máy giống nhau (server là nguồn sự thật).
- Người chơi thoát/rớt mạng giữa trận không làm treo trận đấu.
- Có bản build Windows chạy độc lập (không cần Unity Editor).

---

## 2. Công nghệ

| Hạng mục | Lựa chọn | Ghi chú |
| -------- | -------- | ------- |
| Unity | Unity 6 | |
| Nền tảng | Windows (PC) | |
| Render | URP 2D | |
| Mạng (transport) | **LiteNetLib** (UDP) | Bọc qua `LiteNetTransport` |
| Lớp gói tin | `NetEndpoint` + `INetMessage` | `Subscribe<T>` đăng ký handler theo kiểu packet, `Send(peerId, packet)`, `SendToAll(packet)`, `Disconnect(peerId, reason)`, `Poll()` |
| Async | **UniTask** (Cysharp) | Dùng cho đếm ngược, tác vụ chờ |
| Dữ liệu cấu hình | ScriptableObject (`ItemDataList`, `MapDataList`) | Gắn vào `GameManager` |
| Input | Unity Input System hoặc Input cũ | Trái/Phải (A/D), Lên/Xuống, Space |
| UI | uGUI + TextMeshPro | |
| Lưu cục bộ | `PlayerPrefs` | Tên người chơi, âm lượng |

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

1. **Server là nguồn sự thật duy nhất (authoritative)**: vị trí, hướng, góc, HP, lượt, gió, đạn, địa hình, ai còn sống.
2. **Client chỉ** gửi *Input/Intent* (di chuyển, góc, bắn) và render theo *Event* nhận từ server.
3. Mọi input đều được server kiểm tra hợp lệ (đúng lượt, còn `moveBudget`, góc/lực trong giới hạn, chưa bắn trong lượt) trước khi áp dụng.
4. Định danh người chơi trong trận là **`PlayerSlotIdx`** (chỉ số slot 0..3, trùng với chỉ số trong mảng `Players`), không dùng `peerId` ở phía client.
5. `GameServer` và code logic trận **không** kế thừa `MonoBehaviour`, không dùng UI/Renderer. (Cho phép `Vector2`, `Debug.Log`.)

### 3.2 Phân tầng

```
Presentation (Unity)  : Scenes, Prefabs, UI, Camera, VFX, Audio, Views
Client logic          : GameClient, ClientGameController, InputHandler, Interpolation
Network               : NetEndpoint, LiteNetTransport, Packets
Server logic (C#)     : GameServer, MatchState, TurnManager, PlayerSim, ProjectileSim, DamageSystem
Shared                : Constants, GameConfig, PlayerData, TerrainMask, TerrainLoader
```

**Quy tắc phụ thuộc**: `Presentation → Client logic → Network ← Server logic`; tất cả có thể dùng `Shared`. Server logic không phụ thuộc Presentation/Client logic. Không dùng Assembly Definition; cấu trúc được giữ bằng thư mục và namespace.

### 3.3 Cấu trúc thư mục

`[có]` = đã có trong project, `[mới]` = sẽ thêm cho gameplay.

```
GunGunAZ/
├── Assets/
│   ├── _Project/
│   │   ├── Art/ (Maps, Sprites, UI)
│   │   ├── Audio/ (BGM, SFX)
│   │   ├── Prefabs/
│   │   │   ├── Player.prefab            [mới]
│   │   │   ├── Projectile.prefab        [mới]
│   │   │   ├── ExplosionVFX.prefab      [mới]
│   │   │   └── UI/
│   │   ├── Scenes/
│   │   │   ├── MainMenu.unity
│   │   │   ├── Lobby.unity
│   │   │   ├── Customize.unity
│   │   │   └── Game.unity               [mới]  (GameOver là panel trong scene Game)
│   │   ├── Scripts/
│   │   │   ├── GameCore/
│   │   │   │   ├── Data/
│   │   │   │   │   ├── ItemData.cs                [có]
│   │   │   │   │   ├── ItemDataList.cs            [có]
│   │   │   │   │   ├── MapData.cs                 [có]
│   │   │   │   │   ├── MapDataList.cs             [có]
│   │   │   │   │   ├── PlayerData.cs              [có]  (thông tin lobby: tên, ...)
│   │   │   │   │   └── PlayerIngameData.cs        [có → mở rộng]
│   │   │   │   ├── Match/                         [mới]  (server logic thuần C#)
│   │   │   │   │   ├── MatchState.cs
│   │   │   │   │   ├── TurnManager.cs
│   │   │   │   │   ├── PlayerSim.cs
│   │   │   │   │   ├── ProjectileSim.cs
│   │   │   │   │   └── DamageSystem.cs
│   │   │   │   ├── GameClient.cs                  [có → thêm xử lý gameplay]
│   │   │   │   ├── GameServer.cs                  [có → thêm phase MainGame]
│   │   │   │   └── GameManager.cs                 [có]
│   │   │   ├── Network/
│   │   │   │   ├── Packets/
│   │   │   │   │   ├── C2SJoinRoomPacket.cs               [có]
│   │   │   │   │   ├── C2SChangeMapPacket.cs              [có]
│   │   │   │   │   ├── C2SUpdateItemPacket.cs             [có]
│   │   │   │   │   ├── C2SStartGamePacket.cs              [có]
│   │   │   │   │   ├── S2CJoinAcceptedPacket.cs           [có]
│   │   │   │   │   ├── S2CPlayerJoinedPacket.cs           [có]
│   │   │   │   │   ├── S2CPlayerLeftPacket.cs             [có]
│   │   │   │   │   ├── S2CMapChangedPacket.cs             [có]
│   │   │   │   │   ├── S2CGameStartingPacket.cs           [có]
│   │   │   │   │   ├── S2CGameCountdownAbortedPacket.cs   [có]
│   │   │   │   │   ├── S2CGameStartedPacket.cs            [có]
│   │   │   │   │   ├── C2SMoveInputPacket.cs              [mới]
│   │   │   │   │   ├── C2SAimPacket.cs                    [mới]
│   │   │   │   │   ├── C2SFirePacket.cs                   [mới]
│   │   │   │   │   ├── S2CTurnStartPacket.cs              [mới]
│   │   │   │   │   ├── S2CPlayerMoveStatePacket.cs        [mới]
│   │   │   │   │   ├── S2CPlayerAimPacket.cs              [mới]
│   │   │   │   │   ├── S2CPlayerFirePacket.cs             [mới]
│   │   │   │   │   ├── S2CPlayerPositionPacket.cs         [mới]
│   │   │   │   │   └── S2CPlayerLostPacket.cs             [mới]
│   │   │   │   ├── INetMessage.cs                 [có]
│   │   │   │   ├── LiteNetTransport.cs            [có]
│   │   │   │   ├── MessageType.cs                 [có → thêm id cho packet mới]
│   │   │   │   └── NetEndpoint.cs                 [có]
│   │   │   ├── Shared/
│   │   │   │   ├── Terrain/
│   │   │   │   │   ├── TerrainLoader.cs           [có]
│   │   │   │   │   └── TerrainMask.cs             [có]
│   │   │   │   ├── Constants.cs                   [có]
│   │   │   │   └── GameConfig.cs                  [mới]  (thông số gameplay, mục 6.4)
│   │   │   └── UI/
│   │   │       ├── Helpers/
│   │   │       │   ├── ParallaxController.cs      [có]
│   │   │       │   ├── SlotUIHandler.cs           [có]
│   │   │       │   └── SourceItemDragHandler.cs   [có]
│   │   │       ├── Scenes/
│   │   │       │   ├── CustomizeScene.cs          [có]
│   │   │       │   ├── LobbyScene.cs              [có]
│   │   │       │   └── GameScene.cs               [mới]
│   │   │       └── Game/                          [mới]
│   │   │           ├── ClientGameController.cs    (áp dụng event vào view)
│   │   │           ├── InputHandler.cs
│   │   │           ├── Interpolation.cs
│   │   │           ├── CameraFollow.cs
│   │   │           ├── HUDController.cs
│   │   │           ├── AimIndicatorView.cs
│   │   │           ├── GameOverPanel.cs
│   │   │           └── Views/ (TerrainView, PlayerView, ProjectileView)
│   │   ├── Settings/                              # URP 2D Renderer, Input Actions
│   │   └── Tests/EditMode/                        # TerrainMaskTests, PlayerSimTests, ProjectileSimTests, DamageSystemTests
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

- Namespace: `GunGunAZ.GameCore`, `GunGunAZ.GameCore.Data`, `GunGunAZ.Network`, `GunGunAZ.Network.Packets`, `GunGunAZ.Shared`, `GunGunAZ.Shared.Player`, `GunGunAZ.UI`.
- Packet đặt tên `C2S<Tên>Packet` (client → server) và `S2C<Tên>Packet` (server → client).
- Script PascalCase, một class chính mỗi file, tên file trùng tên class.
- Prefab/Scene PascalCase; asset art/audio `snake_case`.
- Code trong `GameCore/Match`, `Network`, `Shared` không kế thừa `MonoBehaviour`, không dùng `UnityEngine.UI`.

**Git**: Force Text, Visible Meta Files; mỗi người một nhánh `feature/<tên>`, merge vào `main` sau review; mỗi người phụ trách scene/prefab riêng để tránh xung đột.

---

## 4. Luồng màn hình

```
┌──────────┐ Tạo phòng / Kết nối ┌───────┐ Customize ┌───────────┐
│ MainMenu │────────────────────►│ Lobby │◄─────────►│ Customize │
└──────────┘                     └───┬───┘           └───────────┘
      ▲                              │ Host bấm Bắt đầu (đếm ngược)
      │                              ▼
      │                          ┌──────┐  còn ≤ 1 người sống  ┌──────────┐
      └──────────────────────────│ Game │─────────────────────►│ GameOver │
        Thoát / host rời         └──────┘                      └────┬─────┘
      ▲                                                             │
      └─────────────────────────────────────────────────────────────┘
```

### 4.1 Main Menu

- Ô nhập **tên người chơi** (lưu `PlayerPrefs`, 3–16 ký tự).
- **Tạo phòng**: `GameServer.Start()` + `GameClient.Connect("127.0.0.1", port, player)` rồi chuyển sang Lobby; hiển thị port để người khác nhập.
- **Kết nối**: nhập IP + port của host, gọi `GameClient.Connect(host, port, player)`.
- Hiển thị lý do khi bị từ chối (nhận qua `Disconnected(reason)`): "Phòng đang chơi rồi", "Tên đã có người trong phòng sử dụng", "Phòng đầy người".

### 4.2 Lobby

- Danh sách `Players[0..3]` (slot null = trống). Người vào đầu tiên ở slot 0 là host.
- Host đổi map bằng `RequestChangeMap(delta)` (vòng quanh `MapDataList`); mọi client nhận `S2CMapChangedPacket`.
- Mỗi người chỉnh item ở scene Customize; gửi `C2SUpdateItemPacket` (tối đa `MaxItemSlots`).
- Host bấm **Bắt đầu** (cần $\ge 2$ người) → `S2CGameStartingPacket { SecondsToStart }`. Nếu có người rời trong lúc đếm ngược → `S2CGameCountdownAbortedPacket`.
- Hết đếm ngược → `S2CGameStartedPacket`, mọi client load scene Game.
- Phòng khóa khi đang đếm ngược hoặc đang trong trận (người mới bị từ chối).

### 4.3 Game

Xem mục 6.

### 4.4 Game Over

Hiển thị người thắng (người còn sống cuối cùng), nút quay về Lobby hoặc Menu. Nếu những người cuối cùng thua cùng lúc → hiển thị **hòa**.

---

## 5. Mạng và Giao thức

### 5.1 Kết nối

- Host mở server ở cổng tự cấp; client kết nối bằng `host:port` với `Constants.ConnectionKey`.
- Sau `PeerConnected`, client gửi `C2SJoinRoomPacket { Player }`; server trả `S2CJoinAcceptedPacket` hoặc `Disconnect(peerId, reason)`.
- Discovery (UDP broadcast) **chưa có**, nằm ngoài MVP; dùng nhập IP:Port.

### 5.2 Packet Lobby (đã có)

| Hướng | Packet | Trường chính |
| ----- | ------ | ------------ |
| C→S | `C2SJoinRoomPacket` | `Player` |
| C→S | `C2SChangeMapPacket` | `Delta` (chỉ host) |
| C→S | `C2SUpdateItemPacket` | `Items` (danh sách id item) |
| C→S | `C2SStartGamePacket` | – (chỉ host) |
| S→C | `S2CJoinAcceptedPacket` | `Players`, `SelectedMapId`, `HostPlayerName`, `IsHost` |
| S→C | `S2CPlayerJoinedPacket` | `PlayerSlotIdx`, `Player` |
| S→C | `S2CPlayerLeftPacket` | `PlayerName` |
| S→C | `S2CMapChangedPacket` | `NewMapId` |
| S→C | `S2CGameStartingPacket` | `SecondsToStart` |
| S→C | `S2CGameCountdownAbortedPacket` | – |
| S→C | `S2CGameStartedPacket` | – |

### 5.3 Packet Gameplay (mới)

Gameplay chỉ gồm các sự kiện sau.

| # | Sự kiện | Chiều | Packet | Trường dữ liệu |
| - | ------- | ----- | ------ | -------------- |
| 1 | Đến lượt người chơi (+ cập nhật gió) | S→C | `S2CTurnStartPacket` | `PlayerSlotIdx`, `TurnTimeMs`, `MoveBudget`, `Wind` |
| 2a | Yêu cầu di chuyển / dừng | C→S | `C2SMoveInputPacket` | `Direction` (-1 / 0 / +1; 0 = dừng) |
| 2b | Người chơi di chuyển / dừng | S→C | `S2CPlayerMoveStatePacket` | `PlayerSlotIdx`, `Direction`, `Position` |
| 3a | Yêu cầu chỉnh góc bắn | C→S | `C2SAimPacket` | `Angle` |
| 3b | Người chơi chỉnh góc bắn | S→C | `S2CPlayerAimPacket` | `PlayerSlotIdx`, `Angle` |
| 4a | Yêu cầu bắn | C→S | `C2SFirePacket` | `Angle`, `Power` (0–1) |
| 4b | Người chơi bắn | S→C | `S2CPlayerFirePacket` | `PlayerSlotIdx`, `Angle`, `Power`, `Origin`, `Wind` |
| 5 | Cập nhật vị trí | S→C | `S2CPlayerPositionPacket` | `PlayerSlotIdx`, `Position`, `Facing`, `Hp` |
| 6 | Người chơi thua | S→C | `S2CPlayerLostPacket` | `PlayerSlotIdx`, `Reason` (`HpZero`, `FellOff`, `Quit`, `Disconnected`) |
| 7 | Thoát | C→S | đóng kết nối (`Disconnect`) | Server xử lý như thua với `Reason = Quit/Disconnected`, rồi gửi `S2CPlayerLeftPacket` |

Ghi chú:

- Không có packet `TurnEnd`: `S2CTurnStartPacket` của người kế tiếp ngầm kết thúc lượt trước.
- Không có packet `MatchEnd`: client đếm số người còn sống từ các `S2CPlayerLostPacket`; còn $\le 1$ → hiện Game Over (0 người = hòa).
- `Hp` được đồng bộ kèm `S2CPlayerPositionPacket` (gửi sau khi vụ nổ xử lý xong và khi người chơi bị đẩy/rơi).
- Kết quả vụ nổ (đạn trúng đâu, HP trừ bao nhiêu) không có packet riêng: client tái hiện đạn bay và vụ nổ một cách tất định từ `S2CPlayerFirePacket`, còn kết quả quyết định bởi server được gửi qua `S2CPlayerPositionPacket` và `S2CPlayerLostPacket`.

### 5.4 Kênh truyền & tần suất

| Packet | Kênh | Ghi chú |
| ------ | ---- | ------- |
| Packet Lobby, `S2CTurnStartPacket`, `C2SFirePacket`, `S2CPlayerFirePacket`, `S2CPlayerLostPacket` | Reliable Ordered | Không được mất, đúng thứ tự |
| `S2CPlayerMoveStatePacket` | Reliable Ordered | Chỉ gửi khi bắt đầu/dừng di chuyển nên số lượng ít |
| `C2SMoveInputPacket` | Reliable Ordered | Chỉ gửi khi đổi hướng (nhấn / thả phím), không gửi mỗi frame |
| `C2SAimPacket`, `S2CPlayerAimPacket` | Unreliable Sequenced | Gửi tối đa ~20 lần/giây khi đang giữ Lên/Xuống; gói cuối khi thả gửi Reliable |
| `S2CPlayerPositionPacket` | Unreliable Sequenced | ~20 lần/giây khi có người đang di chuyển/rơi; gói cuối khi dừng gửi Reliable |

`NetEndpoint.Send/SendToAll` cần hỗ trợ tham số kiểu gửi (delivery method); nếu chưa có thì thêm khi làm gameplay.

- Server mô phỏng với bước thời gian cố định **50 Hz** (tích lũy `deltaTime` trong `GameServer.Update`).
- Client nội suy (`Interpolation`) vị trí giữa các snapshot để hiển thị mượt.

### 5.5 Mất kết nối & timeout

- Đặt `DisconnectTimeout` khoảng 5 giây.
- Trong Lobby: người rời bị xóa khỏi phòng, server gửi `S2CPlayerLeftPacket`; hủy đếm ngược nếu đang chạy.
- Trong trận: xử lý theo mục 6.3.
- Client mất kết nối tới host (`Disconnected(reason)`) → hiện thông báo và quay về Main Menu.

---

## 6. Gameplay chi tiết

### 6.1 Luật chơi cốt lõi

- **Số người chơi**: 2–4. Mỗi người điều khiển đúng 1 nhân vật.
- **HP**: 100.
- **Thời gian lượt**: 30 giây.
- **Di chuyển**: chỉ đi trái/phải trong `MoveBudget` của lượt, không nhảy. Rơi xuống vực/đáy map = thua ngay.
- **Gió**: mỗi lượt server random `Wind` trong `[-WindRange, WindRange]` và gửi trong `S2CTurnStartPacket`.
- **Thứ tự lượt**: theo `PlayerSlotIdx` tăng dần, bỏ qua người đã thua.
- **Điều kiện thắng**: chỉ còn 1 người sống → người đó thắng; không còn ai → hòa.

### 6.2 Vòng đời một lượt

```
Server: chọn người kế tiếp còn sống, random gió ──► S2CTurnStartPacket (broadcast)
Người có lượt (trong 30s):
    giữ A/D        ─► C2SMoveInputPacket(±1)  ─► server mô phỏng ─► S2CPlayerMoveStatePacket
                                                                      + S2CPlayerPositionPacket (~20Hz)
    thả A/D        ─► C2SMoveInputPacket(0)   ─► S2CPlayerMoveStatePacket (dừng, vị trí cuối)
    Lên/Xuống      ─► C2SAimPacket            ─► S2CPlayerAimPacket
    giữ Space      ─► (cục bộ) nạp lực 0→100% trong ChargeTimeSeconds
    thả Space      ─► C2SFirePacket(angle, power) ─► S2CPlayerFirePacket
Server mô phỏng đạn (ProjectileSim): bay → nổ → CarveCircle → DamageSystem → knockback
    ├─ cập nhật vị trí/HP    ─► S2CPlayerPositionPacket
    └─ ai hết HP / rơi vực   ─► S2CPlayerLostPacket
Mọi thứ đã ổn định (đạn nổ xong, không ai đang rơi) ──► S2CTurnStartPacket kế tiếp
Hết 30s mà chưa bắn → bỏ lượt (không tự bắn kể cả đang giữ Space)
```

Server từ chối (bỏ qua) input khi: không phải lượt, đã bắn trong lượt, hết `MoveBudget`, góc ngoài `AimAngleRange`, `Power` ngoài [0, 1].

### 6.3 Thua, thoát, mất kết nối

- Thua do HP về 0 hoặc rơi vực: server gửi `S2CPlayerLostPacket`; người đó chuyển sang chế độ quan sát (vẫn ở trong phòng, không còn lượt).
- Người chơi thoát (Esc → rời trận) hoặc rớt mạng: server xử lý như thua (`Reason = Quit` hoặc `Disconnected`) rồi gửi `S2CPlayerLeftPacket`.
- Nếu người đó đang có lượt: lượt kết thúc ngay và chuyển cho người kế tiếp.
- Nếu **host** thoát/mất kết nối: trận kết thúc, các client quay về Main Menu.
- Sau mỗi `S2CPlayerLostPacket`, nếu còn $\le 1$ người sống thì kết thúc trận (xem 5.3).

### 6.4 Thông số mặc định (`GameConfig`, có thể tinh chỉnh)

| Thông số | Giá trị khởi điểm | Ghi chú |
| -------- | ----------------- | ------- |
| `MaxPlayers` (`Constants.MaxConnection`) | 4 | |
| `MinPlayersToStart` | 2 | |
| `PlayerHp` | 100 | |
| `TurnTimeSeconds` | 30 | |
| `MoveBudget` | ~6 đơn vị/lượt | |
| `MoveSpeed` | ~2 đơn vị/giây | |
| `Gravity` | ~ -20 đơn vị/s² | Đạn và người chơi rơi |
| `MaxProjectileSpeed` | ~25 đơn vị/s | Ứng với lực 100% |
| `AimAngleRange` | -90° đến +90° (theo hướng nhìn) | Lên/Xuống ~60°/giây |
| `ChargeTimeSeconds` | 1.5 | 0% → 100% |
| `WindRange` | -5 đến +5 | Gia tốc ngang lên đạn |
| `ExplosionRadius` | ~2.5 đơn vị | Lỗ đục và vùng sát thương |
| `MaxDamage` | 50 | Tại tâm nổ |
| `KnockbackForce` | ~8 đơn vị/s | |
| `PositionSendRate` | 20 Hz | |
| `ServerTickRate` | 50 Hz | |

### 6.5 Sát thương

- Giảm tuyến tính theo khoảng cách tới tâm nổ: tại tâm = `MaxDamage`, tại biên bán kính = 0.
- Người chơi trong bán kính bị đẩy lùi theo hướng từ tâm nổ ra.
- Bị đẩy ra ngoài bản đồ hoặc rơi xuống đáy → thua ngay (`FellOff`).

### 6.6 Mô phỏng người chơi (`PlayerSim`, server)

- Bám mặt đất dựa trên `TerrainMask.IsSolid`; leo dốc nhỏ, không leo được vách quá dốc.
- Khi bên dưới không còn đất (do nổ đục) → rơi tự do dưới trọng lực.
- Không di chuyển khi không phải lượt hoặc hết `MoveBudget`.
- Trạng thái trong trận lưu ở `PlayerIngameData`: `PlayerSlotIdx`, `Position`, `Velocity`, `Facing`, `AimAngle`, `Hp`, `IsAlive`, `MoveBudgetLeft`, `MoveDirection`.

---

## 7. Địa hình phá huỷ

- Bản đồ là ảnh **PNG vẽ sẵn** lấy theo `MapData` (alpha $> 0.5$ = đất, ngược lại = trống); `TerrainLoader` nạp PNG thành `TerrainMask`.
- `TerrainMask` (pure C#, `Shared/Terrain`) tồn tại ở cả server và client, cùng `MapId` nên mask khởi tạo giống nhau.
- Khi đạn nổ, server gọi `CarveCircle(center, radius)`; client tự gọi cùng hàm với cùng tham số khi tái hiện vụ nổ từ `S2CPlayerFirePacket`. `CarveCircle` phải **tất định** (chỉ dùng phép toán số nguyên / cùng công thức ở hai phía).
- Client cập nhật `Texture2D` vùng bị ảnh hưởng (dirty rect) rồi `Apply()`.
- PNG bật Read/Write Enabled, RGBA32, Filter Mode = Point. Quy đổi thế giới ↔ pixel qua `pixelsPerUnit` trong `Constants`.
- Phòng khóa sau khi bắt đầu nên không cần đồng bộ mask cho người vào muộn.

> Vì đạn được mô phỏng độc lập ở server và client, `ProjectileSim` phải dùng cùng bước thời gian cố định và cùng công thức ở hai phía (cùng `Origin`, `Angle`, `Power`, `Wind`).

---

## 8. Âm thanh & Hiệu ứng

- BGM cho menu/lobby và màn chơi; SFX: bấm nút, bước chân, bắn, nổ.
- `AudioManager` singleton, chỉnh âm lượng BGM/SFX (lưu `PlayerPrefs`).
- VFX: particle vụ nổ, vệt khói đạn, nháy HP / số sát thương.

---

## 9. Điều khiển

| Phím | Hành động |
| ---- | --------- |
| Trái / Phải (A / D) | Di chuyển (chỉ khi có lượt, trong `MoveBudget`); thả phím = dừng |
| Lên / Xuống | Tăng / giảm góc bắn |
| Giữ Space | Nạp lực (0% → 100%) |
| Thả Space | Bắn |
| Esc | Menu tạm dừng cục bộ / thoát trận (không dừng trận của người khác) |

---

## 10. HUD & Giao diện trong trận

- Thanh lực nạp khi giữ Space.
- Đồng hồ đếm ngược lượt (30 giây).
- Thanh HP và tên phía trên mỗi người chơi.
- Chỉ báo hướng và độ mạnh của gió (cập nhật mỗi `S2CTurnStartPacket`).
- Đường ngắm (`AimIndicatorView`).
- Thông báo "Đến lượt <tên>", làm nổi bật người có lượt.
- Camera theo người có lượt, sau đó theo đạn và vụ nổ (`CameraFollow`).
- Người đã thua hiển thị trạng thái "đã thua" trong danh sách.

---

## 11. Kiểm thử

- **EditMode**: `TerrainMask` (đọc PNG, `IsSolid`, `CarveCircle`, tính tất định), `PlayerSim` (di chuyển, rơi, `MoveBudget`), `ProjectileSim` (quỹ đạo, gió, va chạm), `DamageSystem` (sát thương theo khoảng cách), `TurnManager` (thứ tự lượt, bỏ qua người đã thua).
- **Mạng cục bộ**: 2 bản build trên cùng máy, sau đó 2–4 máy trong LAN.
- **Kịch bản thủ công**:
  - Tạo phòng, vào phòng bằng IP:Port; tên trùng, phòng đầy, vào phòng đang chơi bị từ chối.
  - Host đổi map, chọn item, đếm ngược bị hủy khi có người rời.
  - Hết giờ lượt, bắn trượt, rơi vực, hai người thua cùng lúc (hòa).
  - Người có lượt thoát giữa chừng; người không có lượt thoát; host thoát.
  - Windows Firewall: cho phép UDP cho cổng game (cổng do server cấp, hiển thị ở Lobby).

---

## 12. Build & Triển khai

- Windows x86_64 (Standalone), Mono (hoặc IL2CPP nếu cần).
- Thứ tự scene: `MainMenu` → `Lobby` → `Customize` → `Game`.
- Phát hành dạng thư mục .zip, không cần cài đặt.
- Chơi nhanh: mở game → nhập tên → một người **Tạo phòng** và đọc IP + port, những người còn lại nhập IP:port → host chọn map, bấm **Bắt đầu**.

---

## 13. Rủi ro & Lưu ý

| Rủi ro | Giảm thiểu |
| ------ | ---------- |
| Windows Firewall chặn UDP | Hướng dẫn cho phép khi mở game lần đầu |
| Mask địa hình / quỹ đạo đạn lệch giữa server và client | `CarveCircle` và `ProjectileSim` tất định, bước thời gian cố định, thêm checksum khi debug |
| Lệch vị trí giữa client và server | Server authoritative, snapshot ~20 Hz, nội suy ở client |
| Xử lý mạng trên thread pool (`UniTask.RunOnThreadPool` trong đếm ngược) | `NetEndpoint` chỉ nên được gọi từ main thread; chuyển sang `UniTask` trên main thread hoặc đếm bằng `Update` |
| `GameServer` đang phụ thuộc `GameManager.Instance` để lấy `MapDatas` | Truyền dữ liệu map vào `GameServer` khi khởi tạo |
| Namespace chưa thống nhất (`GunGi.Network.Packets` vs `GunGunAZ.Network.Packets`) | Đổi hết về `GunGunAZ.*` |
| Nhiều người sửa chung một Scene | Chia scene/prefab theo người phụ trách |

---

## 14. Lộ trình

Menu, Lobby và Customize đã ổn. Tập trung vào gameplay theo thứ tự:

1. Packet gameplay + đăng ký handler ở `GameServer`/`GameClient`, phase `MainGame`.
2. `MatchState`, `TurnManager`, `PlayerSim` (di chuyển + rơi) và scene Game hiển thị địa hình/người chơi.
3. `S2CTurnStartPacket` + gió + đồng hồ lượt; ngắm và nạp lực.
4. `ProjectileSim`, nổ phá địa hình, `DamageSystem`, knockback.
5. Thua/thoát/mất kết nối, Game Over.
6. Âm thanh, VFX, playtest, build.

Chi tiết phân công xem `TASKS.md`.
