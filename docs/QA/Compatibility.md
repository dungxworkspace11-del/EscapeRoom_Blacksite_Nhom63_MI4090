# Ma trận Tương thích QA (`BTL_OOP_Nhom63_BLACKSITE09` vs `BanGa_Nhom29_v2026`)

Tài liệu đối chiếu kỹ thuật các hạng mục QA chuẩn hóa tham khảo từ `BanGa_Nhom29_v2026/Docs/QA/` sang dự án **`BTL_OOP_Nhom63_BLACKSITE09`** (Unity `6000.3.29f1` 3D URP FPS + kiến trúc Core thuần C# `netstandard2.1`, kiểm thử trên `.NET 10.0.12` / xUnit `2.9.3`), nêu rõ hạng mục nào **tương thích & đã đo thực tế** và hạng mục nào **không tương thích / kiên quyết không bịa số liệu**.

---

## 1. Bảng Đánh giá Tương thích theo Hạng mục QA

| # | Hạng mục QA (tham chiếu `BanGa_Nhom29_v2026`) | Trạng thái với `BLACKSITE09` | Bằng chứng thực tế trong repo | Ghi chú phạm vi & kỹ thuật |
| :---: | :--- | :---: | :--- | :--- |
| 1 | `AutomatedTests` (`core-results.csv`) | **Tương thích — Đã kiểm chứng** | [AutomatedTests/README.md](AutomatedTests/README.md), [core-results.csv](AutomatedTests/core-results.csv) | `44/44 PASS` (24 TV1 + 20 TV2) chạy bằng `dotnet test` + `tests/Run-AllChecks.ps1`, 0% phụ thuộc `UnityEngine` trong `EscapeRoom.Core` & `EscapeRoom.Data`. |
| 2 | `MutationTesting` (`mutations.csv`) | **Tương thích — Đã kiểm chứng** | [MutationTesting/README.md](MutationTesting/README.md), [mutations.csv](MutationTesting/mutations.csv) | **8/8 đột biến bị tiêu diệt (`100%` Killed)** trên bản sao cô lập (4 TV1 + 4 TV2: `RuleEngine`, `AStarPathfinder`, `DroneFsm`, `ScoreCalculator`, `CollisionDetector`, `PuzzleHintSolver`, `LockedAtmDecorator`, `JsonSaveManager`); mã nguồn gốc hoàn nguyên sạch `44/44 PASS`. |
| 3 | `Regression` (`regression-before-after.csv`) | **Tương thích — Đã kiểm chứng** | [Regression/README.md](Regression/README.md), [regression-before-after.csv](Regression/regression-before-after.csv) | Tái hiện thực `before=FAIL -> after=PASS` cho toàn bộ 6 ca hồi quy của 5 lỗi Core (`BUG-TV1-01`..`BUG-TV1-05`), kèm 38 ca nền `PASS -> PASS`; riêng `BUG-INT-01` (xung đột controller trên `Scene_Gameplay.unity`, commit `2828ab8`) ghi nhận trung thực là `N/A (Unity Scene Integration)`. |
| 4 | `Performance` — Headless Core/Data (`headless-performance.csv`) | **Tương thích — Đã kiểm chứng** | [Performance/README.md](Performance/README.md), [headless-performance.csv](Performance/headless-performance.csv) | Đo Release `.NET 10.0.12` thực tế trên 6 kịch bản trọng tâm (`GameSession` `LV10` Normal & Endurance `36.000` tick, `AStarPathfinder`, `PuzzleHintSolver` BFS 10 màn, `Swept AABB`, `JSON Save/Load` `LV10`), `0` vi phạm bất biến. |
| 5 | `Playtesting` (`playtest-15.csv`) | **Tương thích — Đã kiểm chứng Core + mở phiếu thủ công** | [Playtesting/README.md](Playtesting/README.md), [playtest-15.csv](Playtesting/playtest-15.csv) | 10/10 màn `LV01..LV10` đã xác minh JSON, tọa độ waypoint đi được và chuỗi bấm ATM ngắn nhất bằng BFS (`OptimalStepCount = 3..10`, thực thi mở cửa `100%`), cộng 5 luồng UX (`PT-11..PT-15`). Toàn bộ cột kết quả người chơi (`0/15`) được giữ trống trung thực cho phiên chạy Unity. |
| 6 | `WindowsIntegration` (UGUI callback probe: `unity-first.csv`, `unity-restart.csv`, `unity-bad-settings.csv`) | **Không tương thích — Không bịa dữ liệu** | *Không tạo file giả* | Xem mục 2.1 bên dưới. |
| 7 | `Performance` — Unity Display Benchmark (`display-benchmark.csv`) | **Không tương thích trong phạm vi headless — Không bịa dữ liệu** | *Không tạo file giả* | Xem mục 2.2 bên dưới. |

---

## 2. Lý do Kỹ thuật Không áp dụng / Không tạo số liệu giả cho 2 Hạng mục Unity Runtime

### 2.1. `WindowsIntegration` (Bộ dò tự động callback UGUI)

- **Kiến trúc đặc thù của `BLACKSITE09`:** Đây là game giải đố **3D góc nhìn thứ nhất (FPS)** trên Unity `6000.3.29f1` sử dụng **Universal Render Pipeline (URP `17.3.0`)**, **New Input System (`1.20.1`)**, **Starter Assets** (`CharacterController` 3D + cơ chế khóa/mở `CursorLockMode`), **LeanTween** cho hoạt ảnh UI/cửa/cột hình và âm thanh không gian (`SpatialAudioEmitter`). Luồng tương tác phụ thuộc di chuyển 3D trong không gian phòng (`Room_01`..`Room_10`), hướng nhìn camera, vùng kích hoạt ATM/thẻ từ/Laser/Drone và khóa con trỏ chuột.
- **Không có probe tiêm sẵn trong bản build:** Khác với bản QA Windows của `BanGa_Nhom29_v2026` (game 2D có gắn harness tự gọi callback UGUI và thao tác slider trong runtime để xuất `unity-first.csv`, `unity-restart.csv`, `unity-bad-settings.csv`), `src/EscapeRoom.App` (`Scene_MainMenu.unity`, `Scene_Gameplay.unity`, `GameplayController.cs`, `HudView.cs`) **không nhúng** bộ dò tự động UGUI hay cờ CLI QA vào bản chạy sản phẩm.
- **Nguyên tắc trung thực:** Không tự chế file CSV kết quả `UP-01..UP-13` hay ảnh chụp giả. Thay vào đó, mọi logic trạng thái/dữ liệu được khóa chặt bởi 44 ca xUnit + 8 ca Mutation + 6 ca Regression Before/After, còn kiểm thử giao diện và tương tác FPS thực tế được chuyển minh bạch sang phiếu thủ công [Playtesting/playtest-15.csv](Playtesting/playtest-15.csv) (`PT-01..PT-15`).

### 2.2. Unity URP `display-benchmark.csv` (FPS / 1% Low / GPU / VRAM)

- **Headless .NET không phản ánh tải đồ họa 3D URP:** Môi trường kiểm thử dòng lệnh (`dotnet test` / benchmark `net10.0`) chỉ thực thi `EscapeRoom.Core` và `EscapeRoom.Data` trên CPU mà không dựng cảnh 3D URP, không chạy ánh sáng động (`EmergencyBeaconLight`, `FacilityLightingPreset`), hậu kỳ, đổ bóng, `Starter Assets` physics hay `LeanTween`.
- **Không quy đổi hay ngụy tạo FPS:** Một bước `FixedUpdate` Core đo được ~`0.026–0.029 ms` (p95) chỉ chứng minh tầng logic chiếm `< 0.2%` ngân sách khung hình `16.67 ms` (60 FPS) — hoàn toàn không thể quy đổi thành `FPS trung bình`, `1% low FPS` hay `VRAM/Mono memory` của Unity Player. Do đó `display-benchmark.csv` được cố ý không phát sinh cho tới khi có phiên đo trực tiếp trên bản build Windows có bật Unity Profiler / frame-time logger thật.

---

## 3. Tổng hợp Đường dẫn Bằng chứng QA Hiện có

- [TestTraceability_And_BugLog.md](TestTraceability_And_BugLog.md) — Ma trận truy vết 24 ca TV1, Test Doubles, Bug Log 6 cột & checklist Playtest.
- [AutomatedTests/README.md](AutomatedTests/README.md) — 44/44 xUnit PASS ([core-results.csv](AutomatedTests/core-results.csv)).
- [MutationTesting/README.md](MutationTesting/README.md) — 8/8 Killed mutants ([mutations.csv](MutationTesting/mutations.csv)).
- [Regression/README.md](Regression/README.md) — 6/6 Core `FAIL -> PASS` + `BUG-INT-01` + 38 ca nền ([regression-before-after.csv](Regression/regression-before-after.csv)).
- [Performance/README.md](Performance/README.md) — 6 kịch bản hiệu năng headless Core+Data ([headless-performance.csv](Performance/headless-performance.csv)).
- [Playtesting/README.md](Playtesting/README.md) — Ma trận BFS 10 màn + phiếu thủ công 15 kịch bản ([playtest-15.csv](Playtesting/playtest-15.csv)).
