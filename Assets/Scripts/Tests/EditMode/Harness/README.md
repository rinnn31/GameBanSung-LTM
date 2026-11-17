# Kiểm thử mô phỏng A + B

Chạy từ thư mục gốc repo (PowerShell):

```powershell
& .\Assets\Scripts\Tests\EditMode\Harness\Run-SimulationTests.ps1 -Headless
```

- Dùng .NET SDK đi kèm Unity, NUnit 3.14 và NUnitLite. Lần đầu cần mạng để tải package.
- Biên dịch source thật với UnityEngine.CoreModule trước; sau đó chạy cùng test với double cho `ScriptableObject.CreateInstance`/`DestroyImmediate` (không yêu cầu license).
- Vector2, Vector2Int, RectInt, Mathf và serialize LiteNetLib vẫn là thư viện thật. Không thay logic mô phỏng bằng stub.
- Kết quả: `Temp/SimulationHeadless/results.xml`. Mọi bản sao/build/cache nằm trong `Temp`, không commit.
- Runner này không xác nhận scene, asset import, Unity native lifecycle, kết nối nhiều máy hay toàn bộ game.

Khi đã kích hoạt Unity Editor, chạy EditMode bằng engine thật:

```powershell
& .\Assets\Scripts\Tests\EditMode\Harness\Run-SimulationTests.ps1
```

Có thể truyền `-UnityPath '...\Editor\Unity.exe'`. Script tạo project tối giản tại `Temp/SimulationTests`, lấy trực tiếp source A+B, packet và LiteNetLib từ repo. Đây là project test riêng vì các task L và server flow A2/A5–A8 chưa hoàn chỉnh; không đổi asmdef của project game hiện tại. Kết quả Editor ở `Temp/SimulationTests/results.xml`, log ở `test.log`.

## Tích hợp

- Tạo `MatchState` với `Terrain`, `Players`, `Net`, `Items`. `MatchResolver(match, items)` cũng gán catalogue vào match cho đường Hồi máu.
- `ItemSystem.TryUseInstant` và `MatchResolver.TryBeginShot` vẫn cần A kiểm tra phase/người có lượt. A đặt `HasFired`, dừng MoveDirection và chuyển phase sau khi bắn thành công.
- A tăng `match.Tick` mỗi fixed step; `TurnManager.IsTimeUp` đọc tick trực tiếp. `NextTurn` mặc định gọi `ItemSystem.OnTurnStart`.
- `PlayerSim.Step` cập nhật `IsGrounded`; `IsSettled` cần một step để xác nhận đất dưới chân. Position là điểm chân nhân vật. `MaxStepHeight=0.2`, `KnockbackDrag=12` ở GameConfig là giá trị ban đầu để playtest.
- `Constants.PixelsPerUnit=100`, khớp importer terrain.png hiện có; `TerrainLoader.FromTexture` yêu cầu texture readable, pixel có alpha > 0 là đất theo DOC mục 8.
- B chỉ gửi 5 loại packet đạn/item. A gửi Position/Lost sau bước resolver/player sim.
- Hỗ trợ item ID số 1–4 song song các ID chuỗi Lobby; `ItemDataList.Get(short)` dành cho gameplay, `Get(string)` giữ tương thích UI.
- Mưa bom dùng spread=1, dropHeight=5, spawnInterval=0.2 vì DOC không ấn định ba thông số này. Chỉnh được qua asset.
- Đã bổ sung các contract tối thiểu do L sở hữu: GameEnums, 5 packet S2C và MessageType 20,22–25 (giữ các giá trị Lobby hiện có). `S2CItemEffectPacket.Type` là ItemType; `INetMessage.Type` được triển khai explicit để tránh trùng tên. L cần dùng lại các class này khi hoàn thiện packet còn lại.
- Không đánh dấu toàn bộ A là xong: GameServer chưa nối simulation, client gameplay và kiểm thử hai máy vẫn chờ tích hợp.

## Kết quả xác thực 15/11/2026

- Lần đầu: 34/34 test pass.
- Sau bổ sung: 36/37 pass; test bom chồng tại cùng tọa độ đã kỳ vọng sai rằng cả 5 bom nổ ngay một tick. Quả đầu đào đất làm các quả sau tiếp tục rơi, đúng với xử lý tuần tự của hợp đồng. Test đã được sửa để xác nhận marker/quả đầu kết thúc trước và AbortAll Fizzle 4 quả còn lại theo ID.
- Source và bộ 37 test cuối biên dịch thành công, bao gồm build với Unity ScriptableObject thật (0 lỗi). Chưa xác nhận 37/37: Windows Application Control chặn nạp DLL cuối, cả khi chạy ngoài sandbox.
- Unity EditMode bị chặn trước bước compile bởi lỗi license Editor (exit 198). NuGet báo NU1900 do không đọc được dữ liệu vulnerability; restore/build vẫn thành công.
- Tại thời điểm 15/11, results.xml là kết quả lần 36/37, chưa xác nhận bản test đã sửa.

## Kết quả xác thực 17/11/2026

- Headless: 37/37 Passed, 0 Failed, 0 Skipped. Cả NativeCompile và SimulationHeadless build với 0 lỗi, 0 cảnh báo.
- Unity EditMode (6000.6.9f1, project kiểm thử riêng): 37/37 Passed, 0 Failed, 0 Skipped; kết thúc lúc 16:30:19 (Asia/Saigon).
- Kết quả mới: `Temp/SimulationHeadless/results.xml` và `Temp/SimulationTests/results.xml`.
- License đã được Editor nhận qua Unity Hub; sau khi người dùng tắt Smart App Control, test runner và công cụ biên dịch Unity chạy được.
- NuGet ban đầu lỗi mạng/cache trên ổ C. Lần Headless thành công dùng TEMP/TMP, NUGET_HTTP_CACHE_PATH, NUGET_SCRATCH và DOTNET_CLI_HOME trong `Temp/TestRuntimeCache` trên ổ D, chỉ cho tiến trình chạy test.
- Kết quả xác nhận bộ test mô phỏng A+B và packet hiện có; không xác nhận toàn bộ project game, scene/UI, chơi LAN nhiều máy hoặc A2/A5–A8.
