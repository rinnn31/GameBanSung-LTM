# GunGunAZ

Bài tập lớn môn Lập trình mạng - Game bắn súng đối kháng 2D nhiều người chơi (2–4 người) qua mạng LAN/Internet, xây dựng trên Unity (C#) sử dụng giao thức UDP thông qua thư viện LiteNetLib.

## Thành viên nhóm

| STT | Họ và tên | Mã sinh viên |
| :--- | :--- | :--- |
| 1 | Đàm Quang Phong | B23DCCN642 |
| 2 | Hà Khánh Quân | B23DCCN... |
| 3 | Hoàng Mạnh Hiệp | B23DCCN... |

* **Giảng viên hướng dẫn:** ThS. Nguyễn Quốc Huy
* **Đơn vị:** Khoa Công nghệ thông tin 1 - Học viện Công nghệ Bưu chính Viễn thông

## Chức năng chính

* **Phòng chờ (Lobby):** Tạo phòng (mở cổng UDP động) và tham gia phòng qua địa chỉ IP:Port. Chủ phòng có quyền đổi bản đồ, đuổi người chơi (kick), thêm bot AI và bắt đầu trận đấu (đếm ngược 5 giây).
* **Chiến đấu & Vật lý:** Game không dùng thanh máu mà tính sát thương bằng lực đẩy lùi (knockback). Người chơi bị hất rơi khỏi bản đồ sẽ mất 1 mạng (tối đa 5 mạng) và hồi sinh sau 2 giây.
* **Tương tác môi trường:** Địa hình bục nhảy một chiều, hòm vũ khí rơi ngẫu nhiên mỗi 15 giây và mìn hẹn giờ nảy theo quỹ đạo parabol.
* **Bot AI:** Tích hợp bot huấn luyện bằng Unity ML-Agents (thuật toán PPO + Self-Play), chạy suy luận thời gian thực qua tệp `.onnx` (Unity Sentis).

## Kiến trúc hệ thống

Hệ thống hoạt động theo mô hình **Listen Server** kết hợp **Server-Authoritative**:

* Máy chủ phòng (Host) chạy đồng thời `GameServer` và `GameClient` (kết nối nội bộ qua `127.0.0.1`).
* Toàn bộ logic vật lý, va chạm địa hình (`WalkMask`), đường đạn (thuật toán cắt đoạn thẳng Slab) và điều kiện thắng/thua đều do Server tính toán.
* Client chỉ gửi trạng thái phím bấm với tần số 30Hz và nội suy hiển thị dựa trên dữ liệu Server gửi về. Tự động xử lý ngắt kết nối nếu không nhận được phản hồi sau 5 giây.

## Thiết kế giao thức và gói tin

Dữ liệu được tuần tự hóa nhị phân theo cấu trúc: `[MessageType: 1 byte] + [Payload]`. Trạng thái 6 phím điều khiển được nén vào 1 byte bit-mask (`InputState`), giúp gói tin input chỉ chiếm 2 byte.

### 1. Gói tin từ Client gửi lên Server (C2S)

| Gói tin | Dữ liệu | Kênh truyền | Chức năng |
| :--- | :--- | :--- | :--- |
| `C2SJoinRoomPacket` | `PlayerInfo` (tên, trang phục) | `ReliableOrdered` | Xin vào phòng sau khi kết nối UDP. |
| `C2SChangeMapPacket` | `Delta` (`+1` / `-1`) | `ReliableOrdered` | Chủ phòng đổi bản đồ. |
| `C2SKickPlayerPacket` | Tên người bị mời ra | `ReliableOrdered` | Chủ phòng đuổi người chơi khỏi phòng. |
| `C2SAddBotPacket` | Không có | `ReliableOrdered` | Chủ phòng thêm Bot AI vào phòng. |
| `C2SStartGamePacket` | Không có | `ReliableOrdered` | Chủ phòng bắt đầu trận (tối thiểu 2 người). |
| `C2SSceneReadyPacket` | Không có | `ReliableOrdered` | Báo đã tải xong màn chơi. |
| `C2SInputPacket` | `InputState` (1 byte bit-mask) | `Unreliable` | Gửi trạng thái phím điều khiển (30Hz). |
| `C2SReturnToLobbyPacket` | Không có | `ReliableOrdered` | Yêu cầu quay lại phòng chờ sau khi hết trận. |

### 2. Gói tin từ Server gửi xuống Client (S2C)

| Gói tin | Dữ liệu | Kênh truyền | Chức năng |
| :--- | :--- | :--- | :--- |
| `S2CJoinAcceptedPacket` | Danh sách người chơi, bản đồ, chủ phòng | `ReliableOrdered` | Xác nhận vào phòng và đồng bộ Lobby. |
| `S2CPlayerJoinedPacket` | `PlayerInfo`, vị trí ô | `ReliableOrdered` | Báo có người mới vào phòng. |
| `S2CPlayerLeftPacket` | Tên người chơi | `ReliableOrdered` | Báo có người rời phòng hoặc rớt mạng. |
| `S2CPlayerLobbyStatusPacket` | Tên người chơi, trạng thái | `ReliableOrdered` | Cập nhật trạng thái về phòng chờ. |
| `S2CMapChangedPacket` | Mã bản đồ | `ReliableOrdered` | Đồng bộ bản đồ mới trong Lobby. |
| `S2CGameStartingPacket` | Số giây đếm ngược (5s) | `ReliableOrdered` | Bắt đầu đếm ngược vào trận. |
| `S2CGameCountdownAborted` | Không có | `ReliableOrdered` | Hủy đếm ngược nếu có người thoát. |
| `S2CGameStartedPacket` | Danh sách người chơi, thông số khởi đầu, mã bản đồ | `ReliableOrdered` | Chuyển sang màn hình thi đấu. |
| `S2CSnapshotPacket` | `Tick`, mảng `PlayerSnapshot` | `Unreliable` | Cập nhật vị trí, vận tốc, trạng thái nhân vật. |
| `S2CPlayerFiredPacket` | Người bắn, mảng đạn, số đạn còn lại | `ReliableOrdered` | Sự kiện bắn đạn. |
| `S2CPlayerHitPacket` | Người trúng, ID đạn, chuỗi trúng | `ReliableOrdered` | Sự kiện đạn trúng mục tiêu. |
| `S2CPlayerDiedPacket` | Người chơi, nguồn sát thương, mạng còn lại | `ReliableOrdered` | Sự kiện rơi khỏi bản đồ và trừ mạng. |
| `S2CPlayerRespawnedPacket` | Người chơi, súng, đạn, tọa độ | `ReliableOrdered` | Hồi sinh nhân vật sau 2 giây. |
| `S2CPlayerLoadoutPacket` | Người chơi, mã súng, số đạn | `ReliableOrdered` | Cập nhật súng khi nhặt hòm hoặc hết đạn. |
| `S2CCrateSpawnedPacket` | ID hòm, tọa độ, độ cao rơi | `ReliableOrdered` | Sinh hòm vũ khí từ trên cao. |
| `S2CCrateCollectedPacket` | ID hòm | `ReliableOrdered` | Hòm vũ khí đã được nhặt. |
| `S2CMineSpawnedPacket` | ID mìn, chủ mìn, thông số quỹ đạo & ngòi nổ | `ReliableOrdered` | Đồng bộ thông số ném mìn để Client tự tính quỹ đạo. |
| `S2CMineExplodedPacket` | ID mìn | `ReliableOrdered` | Kích hoạt hiệu ứng nổ mìn. |
| `S2CGameEndedPacket` | Tên người thắng | `ReliableOrdered` | Kết thúc trận đấu. |

## Cách chơi và điều khiển

1. **Vào game:** Tùy chỉnh tên và ngoại hình nhân vật ở menu chính. Chọn **Tạo phòng** (lấy địa chỉ IP và Port để gửi cho bạn bè) hoặc chọn **Tham gia** và nhập IP:Port của chủ phòng.
2. **Phím điều khiển:**
   * `A` / `D`: Di chuyển trái / phải.
   * `W`: Nhảy (bấm 2 lần để nhảy đôi).
   * `S`: Nhảy xuyên xuống bục bên dưới.
   * `F`: Bắn.
   * `X`: Ném mìn (nổ sau 2,5 giây).
3. **Luật chơi:** Bắn hoặc ném mìn để đẩy đối thủ rơi khỏi bản đồ. Thu thập hòm tiếp tế để đổi vũ khí mạnh hơn. Người cuối cùng còn mạng sẽ thắng.
