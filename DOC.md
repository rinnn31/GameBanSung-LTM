# Game Unity 2D bắn súng theo lượt kiểu Worms – Chơi LAN

## 1. Tổng quan

Game 2D bắn súng theo lượt, lấy cảm hứng từ Worms. Hỗ trợ tối đa 4 người chơi trong cùng mạng LAN/Wi-Fi trên nền tảng **PC (Windows)**. Mỗi người chơi điều khiển 1 worm trong trận đấu.

**Tính năng chính**

| # | Màn hình / Tính năng | Mô tả |
| - | ------------------------ | --------------------------------------------------------------------------------------------------------------------------- |
| 1 | Main Menu                | Đổi tên người chơi, dò host trong mạng, tạo phòng, kết nối tới phòng qua IP thủ công hoặc discovery |
| 2 | Lobby                    | Danh sách người chơi trong phòng, nút Bắt đầu (chỉ host bấm được, yêu cầu $\ge 2$ người) |
| 3 | Game                     | Bắn theo lượt, di chuyển trái/phải có giới hạn (không nhảy, có gió), căn góc bằng phím Lên/Xuống, giữ phím Space để nạp lực, đạn nổ phá địa hình, gây sát thương |
| 4 | Game Over                | Hiển thị người chiến thắng, tùy chọn quay lại Lobby/Menu |

**Ngoài phạm vi MVP**: vũ khí đa dạng, dây thừng, nước/chết đuối, chat trong game, internet/relay, bot AI, nhảy, đội (team), lưu replay.

**Tiêu chí hoàn thành MVP (Definition of Done)**
- 2–4 máy Windows trong cùng LAN tạo phòng, tìm phòng, vào phòng và chơi trọn một trận từ Lobby đến Game Over.
- Trạng thái worm, HP, lượt chơi, địa hình trên mọi máy giống nhau (server là nguồn sự thật).
- Người chơi rớt mạng giữa trận không làm treo trận đấu.
- Có bản build Windows chạy độc lập (không cần Unity Editor).

---

## 2. Công nghệ đề xuất

| Hạng mục | Lựa chọn | Lý do |
| - | - | - |
| Unity | Unity 6 | Ổn định, hỗ trợ 2D tốt |
| Nền tảng | Windows (PC) | Tối ưu hóa input bàn phím/chuột và cấu hình mạng cục bộ |
| Render | URP 2D | Nhẹ, hiệu năng cao, đủ dùng cho placeholder art |
| Mạng (transport) | **LiteNetLib** (UDP, thuần C#) | Có sẵn NetManager, broadcast discovery, reliable/unreliable channel, dễ tự viết giao thức |
| Serialize | Tự viết `NetDataWriter/Reader` (LiteNetLib) | Gói tin nhỏ gọn, kiểm soát hoàn toàn |
| Input | Unity Input System hoặc Input cũ | Đọc phím Space, Lên/Xuống, Trái/Phải |
| UI | uGUI + TextMeshPro + Custom Font | Xây dựng giao diện Menu, Lobby, HUD đơn giản |
| Lưu trữ cục bộ | `PlayerPrefs` | Lưu tên người chơi, âm lượng |
| Kiểm thử logic | Unity Test Framework (EditMode) | Test `TerrainMask`, `WormSim`, `ProjectileSim` không cần chạy scene |

---

## 3. Kiến trúc

### 3.1 Mô hình: Host = Server + Client (Listen Server)

```
┌──────────────────── Máy Host ────────────────────┐        ┌──── Máy Client ────┐
│  ┌────────────┐   in-process   ┌──────────────┐  │  UDP   │  ┌──────────────┐  │
│  │ GameServer │◄──────────────►│ GameClient   │  │◄──────►│  │ GameClient   │  │
│  │ (logic)    │  (LocalLink)   │ (render/input│  │        │  │ (render/input│  │
│  └────────────┘                │  /UI)        │  │        │  │  /UI)        │  │
│                                └──────────────┘  │        │  └──────────────┘  │
└──────────────────────────────────────────────────┘        └────────────────────┘
```

**Nguyên tắc**

1. **Server là nguồn sự thật duy nhất (authoritative)**: vị trí worm, HP, lượt chơi, kết quả đạn, vụ nổ, trạng thái địa hình, gió.
2. **Client chỉ**: gửi *Input/Intent* (di chuyển, góc, lực, bắn), nhận *Event/Snapshot* và render.
3. **Host cũng có một GameClient** kết nối tới GameServer của chính nó qua `LocalTransport` (không qua socket) để dùng chung code path với client thường.
4. Code của `GameServer` **không được tham chiếu** `UnityEngine.MonoBehaviour/Renderer/UI`. Chỉ dùng struct thuần C# + `Vector2`.
5. Mọi thao tác của client đều được server **kiểm tra hợp lệ** (đúng lượt, còn `moveBudget`, góc/lực trong giới hạn) trước khi áp dụng.

### 3.2 Phân tách tầng

```
Presentation (Unity)    : Scenes, Prefabs, UI, Camera, VFX, Audio
Client logic            : ClientGameController, InputHandler, Interpolation
Network (shared)        : Messages, Serializer, Transport, Discovery
Server logic (pure C#)  : MatchState, TurnManager, WormSim, ProjectileSim, TerrainMask, DamageSystem
Shared                  : Constants, Enums, Config
```

**Quy tắc phụ thuộc**: `Presentation → Client logic → Network ← Server logic`, tất cả đều có thể dùng `Shared`. `Server logic` **không** phụ thuộc `Presentation` hay `Client logic`.

*(Lưu ý: Dự án không sử dụng Assembly Definition trong Unity 6 theo thỏa thuận ban đầu, cấu trúc được quản lý thông qua quy ước đặt tên thư mục và namespace.)*

### 3.3 Cấu trúc thư mục dự án

```
WormsLAN/
├── Assets/
│   ├── _Project/
│   │   ├── Art/
│   │   │   ├── Maps/                    # PNG bản đồ (Read/Write Enabled)
│   │   │   ├── Sprites/                 # Placeholder worm, đạn, hiệu ứng nổ
│   │   │   └── UI/                      # Icon, nền, custom font (TMP Font Asset)
│   │   ├── Audio/
│   │   │   ├── BGM/                     # Nhạc nền menu, nhạc trận đấu
│   │   │   └── SFX/                     # Bấm nút, bước chân, bắn, nổ, va chạm
│   │   ├── Prefabs/
│   │   │   ├── Worm.prefab
│   │   │   ├── Projectile.prefab
│   │   │   ├── ExplosionVFX.prefab
│   │   │   └── UI/                      # PlayerListItem, RoomListItem, ...
│   │   ├── Scenes/
│   │   │   ├── MainMenu.unity
│   │   │   ├── Lobby.unity
│   │   │   ├── Game.unity
│   │   │   └── GameOver.unity
│   │   ├── Scripts/
│   │   │   ├── Shared/                  # Dùng chung cho client và server
│   │   │   │   ├── Constants.cs
│   │   │   │   ├── Enums.cs
│   │   │   │   └── GameConfig.cs
│   │   │   ├── Network/
│   │   │   │   ├── NetworkManager.cs
│   │   │   │   ├── ITransport.cs
│   │   │   │   ├── LiteNetTransport.cs
│   │   │   │   ├── LocalTransport.cs    # Host-client in-process
│   │   │   │   ├── Discovery/
│   │   │   │   │   ├── HostBroadcaster.cs
│   │   │   │   │   └── HostScanner.cs
│   │   │   │   └── Messages/
│   │   │   │       ├── INetMessage.cs
│   │   │   │       ├── MessageType.cs
│   │   │   │       ├── ClientToServer.cs
│   │   │   │       └── ServerToClient.cs
│   │   │   ├── Server/                  # Pure C#, KHÔNG dùng UnityEngine.MonoBehaviour/UI
│   │   │   │   ├── GameServer.cs
│   │   │   │   ├── MatchController.cs
│   │   │   │   ├── MatchState.cs
│   │   │   │   ├── TurnManager.cs
│   │   │   │   ├── WormSim.cs
│   │   │   │   ├── ProjectileSim.cs
│   │   │   │   ├── TerrainMask.cs
│   │   │   │   └── DamageSystem.cs
│   │   │   ├── Client/
│   │   │   │   ├── GameClient.cs
│   │   │   │   ├── ClientGameController.cs
│   │   │   │   ├── InputHandler.cs
│   │   │   │   ├── Interpolation.cs
│   │   │   │   └── CameraFollow.cs
│   │   │   └── UI/
│   │   │       ├── MainMenuController.cs
│   │   │       ├── LobbyController.cs
│   │   │       ├── HUDController.cs
│   │   │       ├── AimIndicatorView.cs
│   │   │       ├── GameOverPanel.cs
│   │   │       ├── Views/
│   │   │       │   ├── TerrainView.cs
│   │   │       │   ├── WormView.cs
│   │   │       │   └── ProjectileView.cs
│   │   │       └── Audio/
│   │   │           └── AudioManager.cs
│   │   ├── Settings/                    # URP 2D Renderer, Input Actions
│   │   └── Tests/
│   │       └── EditMode/                # TerrainMaskTests, WormSimTests, ProjectileSimTests
│   ├── Plugins/
│   │   └── LiteNetLib/                  # Thư viện LiteNetLib
│   └── TextMesh Pro/                    # TMP Essentials
├── Packages/
├── ProjectSettings/
├── Builds/                              # Bản build Windows (không commit)
├── DOC.md
├── TASKS.md
└── .gitignore                           # Bỏ qua Library/, Temp/, Obj/, Builds/, *.csproj, *.sln
```

**Quy ước đặt tên**
- Namespace theo thư mục: `WormsLAN.Shared`, `WormsLAN.Network`, `WormsLAN.Server`, `WormsLAN.Client`, `WormsLAN.UI`.
- Script đặt tên PascalCase, một class chính mỗi file, tên file trùng tên class.
- Prefab/Scene đặt PascalCase; asset art/audio dùng `snake_case` (vd: `sfx_explosion.wav`).
- Thư mục `Scripts/Server` và `Scripts/Shared` không được `using UnityEngine.UI` hay kế thừa `MonoBehaviour`.

**Git**
- Dùng Git, bật *Force Text* cho Asset Serialization và *Visible Meta Files*.
- Mỗi thành viên làm việc trên nhánh riêng (`feature/<tên>`), merge vào `main` sau khi review.
- Tránh nhiều người cùng sửa một Scene: mỗi người phụ trách scene/prefab riêng, chia nhỏ thành prefab khi cần.

---

## 4. Luồng màn hình

```
┌───────────┐  Tạo phòng      ┌─────────┐  Bắt đầu   ┌──────┐   Kết thúc   ┌──────────┐
│ MainMenu  │────────────────►│  Lobby  │───────────►│ Game │─────────────►│ GameOver │
│           │  Kết nối phòng  │         │            │      │              │          │
└───────────┘────────────────►└─────────┘            └──────┘              └────┬─────┘
      ▲                           │ Rời phòng                                   │
      └───────────────────────────┴─────────────────────────────────────────────┘
```

### 4.1 Main Menu
- Ô nhập **tên người chơi** (lưu `PlayerPrefs`, mặc định `Player####`, 3–16 ký tự).
- Nút **Tạo phòng**: bật `GameServer` + `GameClient` local, chuyển sang màn hình Lobby.
- Nút **Dò host** (Scan): client phát UDP broadcast, hiển thị danh sách phòng tìm thấy. Chọn phòng và bấm **Kết nối**.
- Ô **nhập IP thủ công** dự phòng khi broadcast bị chặn.
- Hiển thị thông báo lỗi khi kết nối thất bại (phòng đầy, sai phiên bản giao thức, timeout).

### 4.2 Lobby
- Danh sách người chơi trong phòng, trạng thái, đánh dấu host.
- Nút **Bắt đầu** (chỉ host thấy và bấm được; yêu cầu $\ge 2$ người chơi).
- Nút **Rời phòng**. Nếu host rời, phòng đóng và mọi client quay về Main Menu.
- Tên trùng nhau trong phòng được server tự thêm hậu tố (vd: `Bob`, `Bob (2)`).

### 4.3 Game
- Màn hình thi đấu theo lượt (xem chi tiết mục 6).

### 4.4 Game Over
- Bảng hiển thị người thắng cuộc, nút quay về Lobby hoặc Menu.
- Trường hợp cả hai worm cuối cùng chết cùng lúc: hiển thị kết quả **hòa**.

---

## 5. Mạng và Giao thức

### 5.1 Dò host cùng mạng (Discovery)
- Host mở UDP listener ở cổng discovery (`47777`).
- Client gửi gói `DiscoveryRequest` tới `255.255.255.255:47777` mỗi 1 giây.
- Host phản hồi `DiscoveryResponse { roomName, hostName, playerCount, maxPlayers, gamePort, protocolVersion }`.
- Danh sách phòng ở client tự xóa mục nếu quá 3 giây không nhận được phản hồi mới.
- Khi broadcast bị chặn (router/firewall), người chơi dùng ô nhập IP thủ công.

### 5.2 Handshake & Tin nhắn
- Sử dụng LiteNetLib kết nối qua cổng game riêng (vd: `47778`).
- Khi kết nối, client gửi `connectionKey` kèm `protocolVersion` và tên người chơi; server trả `JoinAccepted { playerId }` hoặc `JoinRejected { reason }` (phòng đầy, đang trong trận, sai phiên bản).
- Danh sách message chính:
  - C→S: `RequestRename`, `StartGameRequest`, `MoveInput`, `AimInput`, `FireRequest`
  - S→C: `JoinAccepted`, `JoinRejected`, `LobbyUpdate`, `MatchStart`, `TurnStart`, `WormState`, `ProjectileSpawned`, `Explosion`, `WormDied`, `TurnEnd`, `MatchEnd`

### 5.3 Kênh truyền & tần suất

| Message | Kênh LiteNetLib | Ghi chú |
| - | - | - |
| `JoinAccepted/Rejected`, `LobbyUpdate`, `MatchStart`, `TurnStart`, `TurnEnd`, `MatchEnd`, `WormDied`, `Explosion`, `ProjectileSpawned`, `FireRequest`, `StartGameRequest`, `RequestRename` | Reliable Ordered | Sự kiện quan trọng, không được mất, giữ đúng thứ tự |
| `MoveInput`, `AimInput` | Unreliable Sequenced | Gửi liên tục khi giữ phím, mất vài gói không ảnh hưởng |
| `WormState` (snapshot vị trí) | Unreliable Sequenced | Server gửi ~20 lần/giây khi worm đang di chuyển hoặc rơi; gói cuối khi dừng gửi reliable |

- Server mô phỏng với bước thời gian cố định (fixed timestep) **50 Hz**.
- Client nội suy (`Interpolation`) vị trí worm/đạn giữa các snapshot để hiển thị mượt.
- Gói tin có `protocolVersion`; client/server khác phiên bản sẽ bị từ chối ở bước handshake.

### 5.4 Nội dung message chính

| Message | Trường dữ liệu |
| - | - |
| `MoveInput` | `direction` (-1/0/+1) |
| `AimInput` | `angleDelta` hoặc `angle` |
| `FireRequest` | `angle`, `power` (0–1) |
| `LobbyUpdate` | danh sách `{ playerId, name, isHost }` |
| `MatchStart` | `mapId`, `seed`, danh sách `{ playerId, spawnPos, hp }`, thứ tự lượt |
| `TurnStart` | `playerId`, `turnTime`, `moveBudget`, `wind` |
| `WormState` | `playerId`, `pos`, `facing`, `aimAngle`, `hp` |
| `ProjectileSpawned` | `projectileId`, `startPos`, `velocity` |
| `Explosion` | `center`, `radius`, danh sách `{ playerId, damage }` |
| `WormDied` | `playerId`, `reason` (HP về 0, rơi vực, mất kết nối) |
| `TurnEnd` | `nextPlayerId` |
| `MatchEnd` | `winnerPlayerId` (hoặc `-1` nếu hòa) |

### 5.5 Mất kết nối & timeout
- LiteNetLib `DisconnectTimeout` đặt khoảng 5 giây.
- Server nhận sự kiện ngắt kết nối → xử lý theo mục 6.3.
- Client mất kết nối tới host → hiển thị thông báo và quay về Main Menu.

---

## 6. Gameplay chi tiết

### 6.1 Luật chơi cốt lõi
- **Số người chơi**: Tối đa 4 người/phòng.
- **Worm**: Mỗi người chơi có đúng 1 worm.
- **HP**: Mặc định 100 HP.
- **Thời gian lượt**: 30 giây cho mỗi lượt đi.
- **Di chuyển**: Chỉ đi trái/phải trong giới hạn `moveBudget` mỗi lượt. **Không có tính năng nhảy**. Rơi xuống vực hoặc đáy map = chết ngay lập tức.
- **Gió**: Có yếu tố gió tác động nhẹ lên đường đạn ở mỗi lượt ngẫu nhiên hoặc cố định.
- **Thứ tự lượt**: Luân phiên theo thứ tự cố định, bỏ qua worm đã chết.
- **Điều kiện thắng**: Còn đúng 1 worm sống → người đó thắng. Nếu không còn worm nào → hòa.

### 6.2 Ngắm và Bắn
- **Căn góc**: Sử dụng phím **Lên / Xuống** để thay đổi góc nòng súng của worm.
- **Nạp lực**: Giữ phím **Space** để tích lũy lực bắn từ $0\%$ đến $100\%$, thả tay để bắn.
- **Vũ khí**: MVP chỉ tích hợp **1 loại vũ khí duy nhất** (Bazooka - đạn nổ khi va chạm với địa hình hoặc worm). Sau khi bắn, lượt kết thúc ngay lập tức (sau khi đạn nổ xong và worm ổn định vị trí).
- Nếu hết 30 giây mà chưa bắn, lượt tự kết thúc. Nếu người chơi đang giữ Space khi hết giờ, không tự bắn.

### 6.3 Xử lý mất kết nối
- Nếu một người chơi mất kết nối giữa trận, worm của họ sẽ bị xử lý là **chết / loại khỏi vòng đấu** ngay lập tức để trận đấu tiếp tục bình thường cho các người chơi còn lại.
- Nếu người mất kết nối đang là người có lượt, lượt kết thúc ngay và chuyển cho người kế tiếp.
- Nếu host mất kết nối, trận kết thúc và các client quay về Main Menu.

### 6.4 Thông số mặc định (đặt trong `GameConfig`, có thể tinh chỉnh)

| Thông số | Giá trị khởi điểm | Ghi chú |
| - | - | - |
| `MaxPlayers` | 4 | |
| `MinPlayersToStart` | 2 | |
| `WormHp` | 100 | |
| `TurnTimeSeconds` | 30 | |
| `MoveBudget` | ~6 đơn vị thế giới mỗi lượt | Quãng đường tối đa mỗi lượt |
| `MoveSpeed` | ~2 đơn vị/giây | |
| `Gravity` | ~ -20 đơn vị/s² | Dùng cho đạn và worm rơi |
| `MaxProjectileSpeed` | ~25 đơn vị/s | Ứng với lực 100% |
| `AimAngleRange` | -90° đến +90° (theo hướng nhìn) | Lên/Xuống thay đổi ~60°/giây |
| `ChargeTimeSeconds` | 1.5 | Thời gian nạp từ 0% đến 100% |
| `WindRange` | -5 đến +5 | Gia tốc ngang tác động lên đạn |
| `ExplosionRadius` | ~2.5 đơn vị | Bán kính lỗ đục và vùng sát thương |
| `MaxDamage` | 50 | Sát thương khi trúng tâm vụ nổ |
| `KnockbackForce` | ~8 đơn vị/s | Đẩy worm ra xa tâm nổ |

*(Các giá trị trên là điểm khởi đầu, sẽ cân bằng lại trong giai đoạn playtest.)*

### 6.5 Sát thương
- Sát thương giảm **tuyến tính** theo khoảng cách từ tâm vụ nổ: tại tâm = `MaxDamage`, tại biên bán kính = 0.
- Worm trong bán kính nổ bị đẩy lùi (knockback) theo hướng từ tâm vụ nổ.
- Worm bị đẩy ra khỏi bản đồ hoặc rơi xuống đáy sẽ chết ngay.

### 6.6 Mô phỏng worm (`WormSim`)
- Worm bám mặt đất dựa trên `TerrainMask.IsSolid`; leo dốc nhỏ, không leo được vách quá dốc.
- Khi bên dưới không còn đất (do bị nổ đục), worm rơi tự do dưới tác dụng trọng lực.
- Không cho phép di chuyển khi không phải lượt của mình hoặc khi `moveBudget` đã hết.

---

## 7. Địa hình phá huỷ (Destructible Terrain)

### 7.1 Dữ liệu & Render
- **Bản đồ**: Sử dụng ảnh **PNG vẽ sẵn** (alpha $> 0.5$ là đất vững chắc, alpha $\le 0.5$ là không gian trống).
- **Pixel mask (`TerrainMask`)**: Mảng dữ liệu pure C# (`bool[]` hoặc `byte[]`) lưu trạng thái địa hình trên cả server và client.
- **Phá hủy**: Khi đạn chạm, server gọi `CarveCircle(center, radius)`, đục lỗ trên mask, sau đó phát thông điệp `Explosion` đến client.
- **Client Render**: Client cập nhật `Texture2D` tương ứng tại vùng bị ảnh hưởng (dirty rect) và gọi `texture.Apply()` để đồng bộ hiển thị hình ảnh phá hủy.
- **Đồ họa**: Giai đoạn MVP sử dụng **placeholder shapes** (hình khối đơn giản, màu sắc phân biệt) trước khi áp dụng sprite art chi tiết.

### 7.2 Yêu cầu kỹ thuật
- Texture PNG bản đồ bật **Read/Write Enabled**, không nén (Format RGBA32), Filter Mode = Point để pixel sắc nét.
- Server và client cùng nạp một PNG (cùng `mapId`) nên mask khởi tạo giống nhau; sau đó chỉ đồng bộ qua sự kiện `Explosion` (center + radius), client tự gọi `CarveCircle` với cùng tham số để mask luôn khớp.
- `CarveCircle` phải **tất định (deterministic)** và chỉ dùng số nguyên/phép toán giống nhau trên cả hai phía.
- Quy đổi tọa độ thế giới ↔ pixel qua `pixelsPerUnit` thống nhất trong `Constants`.
- Client mới vào giữa trận không được phép (phòng khóa sau khi bắt đầu) nên không cần đồng bộ mask đầy đủ.

---

## 8. Âm thanh & Hiệu ứng

- Tích hợp nhạc nền (BGM) cho menu và màn chơi.
- Hiệu ứng âm thanh (SFX) cơ bản: tiếng bấm nút UI, tiếng bước chân, tiếng bắn súng, tiếng nổ, tiếng va chạm.
- `AudioManager` là singleton, có điều chỉnh âm lượng BGM/SFX (lưu `PlayerPrefs`).
- Hiệu ứng hình ảnh cơ bản: particle vụ nổ, vệt khói đạn, hiệu ứng sát thương (số/nhấp nháy HP).

---

## 9. Điều khiển

| Phím | Hành động |
| - | - |
| Trái / Phải (hoặc A / D) | Di chuyển worm (chỉ trong lượt của mình, trong `moveBudget`) |
| Lên / Xuống | Tăng / giảm góc nòng súng |
| Giữ Space | Nạp lực (0% → 100%) |
| Thả Space | Bắn |
| Esc | Mở menu tạm dừng cục bộ (không dừng trận của người khác) / rời trận |

---

## 10. HUD & Giao diện trong trận

- Thanh lực nạp (power bar) hiển thị khi giữ Space.
- Đồng hồ đếm ngược lượt (30 giây).
- Thanh HP và tên phía trên mỗi worm.
- Chỉ báo hướng và độ mạnh của gió.
- Đường ngắm góc bắn (`AimIndicatorView`).
- Thông báo lượt: "Đến lượt <tên>" và làm nổi bật worm đang có lượt.
- Camera theo dõi worm đang có lượt, sau đó theo đạn bay và về vị trí vụ nổ.

---

## 11. Kiểm thử

- **Unit test (EditMode)**: `TerrainMask` (đọc PNG, `IsSolid`, `CarveCircle`), `WormSim` (di chuyển, rơi, giới hạn `moveBudget`), `ProjectileSim` (quỹ đạo, gió, va chạm), `DamageSystem` (sát thương theo khoảng cách).
- **Kiểm thử mạng cục bộ**: chạy 2 bản build trên cùng một máy (khác cổng client) rồi trên 2–4 máy thật trong LAN.
- **Kịch bản cần kiểm tra thủ công**:
  - Tạo phòng, dò phòng, vào phòng bằng discovery và bằng IP thủ công.
  - Phòng đầy (người thứ 5 bị từ chối), vào phòng đang trong trận bị từ chối.
  - Rời phòng, host rời phòng, client rớt mạng (rút cáp / tắt Wi-Fi) giữa trận.
  - Hết giờ lượt, bắn trượt, worm rơi vực, hai worm chết cùng lúc (hòa).
  - Firewall Windows: lần đầu chạy cần cho phép UDP cổng `47777` và `47778`.

---

## 12. Build & Triển khai

- Build target: **Windows x86_64 (Standalone)**, scripting backend Mono (hoặc IL2CPP nếu cần).
- Thứ tự scene trong Build Settings: `MainMenu` → `Lobby` → `Game` → `GameOver`.
- Bản build gửi cho các máy khác trong LAN dưới dạng thư mục nén (.zip); không cần cài đặt.
- Hướng dẫn chơi nhanh: mở game → nhập tên → một người **Tạo phòng**, những người còn lại **Dò host** hoặc nhập IP của host → host bấm **Bắt đầu**.

---

## 13. Rủi ro & Lưu ý

| Rủi ro | Giảm thiểu |
| - | - |
| Broadcast bị chặn trên một số router/Wi-Fi (client isolation) | Luôn có ô nhập IP thủ công |
| Windows Firewall chặn UDP | Hướng dẫn cho phép khi mở game lần đầu; ghi rõ cổng trong tài liệu |
| Mask địa hình lệch giữa client và server | Dùng `CarveCircle` tất định; chỉ đồng bộ qua `Explosion`; thêm log/kiểm tra checksum khi debug |
| Lệch vị trí worm giữa client và server | Server authoritative + snapshot ~20 Hz + nội suy ở client |
| Nhiều người sửa chung một Scene gây xung đột Git | Chia scene/prefab theo người phụ trách; tách prefab nhỏ |
| Trễ tiến độ do học LiteNetLib | Ưu tiên hoàn thành mạng cơ bản ở Ngày 1–4 |

---

## 14. Lộ trình triển khai (2 tuần - 3 người)

Xem chi tiết phân chia công việc cụ thể trong file `TASKS.md`.

Tóm tắt:
- **Tuần 1**: Khởi tạo dự án, mạng cơ bản, Discovery, Lobby, `TerrainMask`, mô phỏng di chuyển, `TerrainView`.
- **Tuần 2**: Lượt chơi, ngắm/bắn, đạn nổ, sát thương, xử lý mất kết nối, màn hình Game Over, âm thanh, playtest và build MVP.
