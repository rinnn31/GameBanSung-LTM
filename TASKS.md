# Kế hoạch phân chia công việc dự án Worms LAN (2 tuần - 3 thành viên)

Dự án kéo dài trong **14 ngày** (tương đương 2 tuần làm việc), chia làm 3 nhân sự với các vai trò chuyên trách để tối ưu hóa tiến độ.

---

## Phân công nhân sự

1. **Thành viên 1 (Lead & Network / Server):**
   - Đảm nhận toàn bộ hệ thống mạng (LiteNetLib), Discovery, Server Authoritative logic (`GameServer`, `MatchController`, `TurnManager`), mô phỏng vật lý server (`WormSim`, `ProjectileSim`, `TerrainMask`, `DamageSystem`).
2. **Thành viên 2 (Gameplay & Client Physics/Sync):**
   - Đảm nhận Input xử lý (phím Space nạp lực, Lên/Xuống căn góc, Trái/Phải di chuyển), Client game state, kết nối dữ liệu từ Server, hệ thống camera theo dõi, nội suy trạng thái worm/đạn.
3. **Thành viên 3 (UI, Views, Audio & Presentation):**
   - Đảm nhận toàn bộ giao diện (Main Menu, Lobby, HUD trong trận, Panel Game Over), hiển thị đồ họa Placeholder, `TerrainView` (cập nhật Texture2D khi nổ), tích hợp Âm thanh (SFX/BGM) và các hiệu ứng trực quan.

---

## Lộ trình chi tiết theo tuần

### Tuần 1: Xây dựng nền tảng cốt lõi và kết nối mạng

#### **Ngày 1–2: Khởi tạo dự án & Hệ thống mạng cơ bản**
- **Mọi người**: Thống nhất cấu trúc thư mục dự án trên Unity 6, import thư viện LiteNetLib và TextMeshPro.
- **Thành viên 1**: Viết khung `NetworkManager`, thiết lập `LiteNetTransport` và cấu trúc gói tin cơ bản (`INetMessage`, `MessageType`).
- **Thành viên 2**: Xây dựng module nhận Input cơ bản từ người chơi (di chuyển, đổi hướng).
- **Thành viên 3**: Thiết kế bố cục UI Main Menu (nhập tên, nút tạo phòng, kết nối IP thủ công).

#### **Ngày 3–4: Discovery mạng LAN & Phòng chờ (Lobby)**
- **Thành viên 1**: Hoàn thiện `HostBroadcaster` và `HostScanner` để dò tìm phòng qua UDP broadcast cùng mạng.
- **Thành viên 2**: Xử lý logic kết nối `JoinAccepted`, `JoinRejected` và đồng bộ danh sách người chơi.
- **Thành viên 3**: Thiết kế và lập trình giao diện Lobby (`LobbyController`, danh sách người chơi, nút Bắt đầu cho host, nút Rời phòng).

#### **Ngày 5–7: Bản đồ địa hình (`TerrainMask`) & Mô phỏng di chuyển**
- **Thành viên 1**: Viết lớp pure C# `TerrainMask` (đọc ảnh PNG, hàm `CarveCircle`, kiểm tra va chạm `IsSolid`). Viết Unit test cơ bản cho server logic.
- **Thành viên 2**: Lập trình logic di chuyển của worm trên server (`WormSim`) với giới hạn `moveBudget`, không nhảy, rơi tự do.
- **Thành viên 3**: Lập trình `TerrainView` hiển thị bản đồ PNG lên màn hình và cập nhật `Texture2D` khi nhận sự kiện đục lỗ. Tạo các Prefab Placeholder cho Worm.

---

### Tuần 2: Hoàn thiện Gameplay, Đồng bộ & Đóng gói MVP

#### **Ngày 8–10: Hệ thống Lượt chơi, Ngắm súng, Bắn & Đạn nổ**
- **Thành viên 1**: Hoàn thiện `TurnManager` (chuyển lượt sau 30 giây hoặc sau khi bắn), lập trình `ProjectileSim` (quỹ đạo đạn bay có tính trọng lực và gió) và `DamageSystem` (tính sát thương tuyến tính, knockback).
- **Thành viên 2**: Tích hợp điều khiển căn góc bằng phím Lên/Xuống và nạp lực bằng giữ phím Space. Gửi `FireRequest` lên server và đồng bộ hiển thị quỹ đạo đạn/vụ nổ phía client.
- **Thành viên 3**: Xây dựng UI trong trận (HUDController hiển thị thanh lực, đồng hồ đếm ngược lượt đi, HP của worm). Xử lý hiển thị đường ngắm góc bắn (`AimIndicatorView`).

#### **Ngày 11–12: Xử lý ngoại lệ, Disconnect & Màn hình kết thúc**
- **Thành viên 1**: Viết logic xử lý khi người chơi mất kết nối giữa trận (tự động loại bỏ worm / worm chết).
- **Thành viên 2**: Kiểm tra độ mượt của việc đồng bộ vị trí, khắc phục các lỗi lệch vị trí nhỏ giữa client và server.
- **Thành viên 3**: Lập trình màn hình `GameOverPanel` hiển thị kết quả trận đấu, nút quay về Lobby. Tích hợp hệ thống âm thanh (SFX tiếng nổ, tiếng bắn, nhạc nền BGM).

#### **Ngày 13–14: Kiểm thử tổng thể (Playtest) & Polish**
- **Cả team**: Cùng chạy thử nghiệm thực tế trên 2–4 máy tính trong cùng mạng LAN. Sửa các lỗi phát sinh (bug sync, kẹt vị trí, lỗi UI).
- Hoàn thiện bản 빌드 (Build) cho hệ thống Windows để nghiệm thu sản phẩm MVP.