# Đánh giá Hiệu năng & Kiểm thử Độ bền Headless (Performance & Endurance Benchmark)

Tài liệu này ghi nhận kết quả đo hiệu năng thực tế của tầng **Core** (`src/EscapeRoom.Core`, `netstandard2.1`, 0% phụ thuộc `UnityEngine`) và tầng **Data** (`src/EscapeRoom.Data`) bằng bộ đo độc lập biên dịch ở chế độ **Release** trên **.NET 10** (headless, không bật Unity rendering).

- Tệp dữ liệu thô chuẩn CSV: [headless-performance.csv](headless-performance.csv)

---

## 1. Môi trường phần cứng & thực thi

| Thông số | Giá trị thực đo |
| :--- | :--- |
| **CPU** | 11th Gen Intel(R) Core(TM) i7-11850H @ 2.50GHz (16 luồng logic) |
| **RAM** | 31.73 GB |
| **Hệ điều hành** | Microsoft Windows 10.0.26300 (x64) |
| **Runtime / SDK** | `.NET 10.0.12` (SDK `10.0.401`, kiến trúc `x64`) |
| **Cấu hình build** | `Release` (`Optimize=true`), tham chiếu trực tiếp `EscapeRoom.Core.csproj` và `EscapeRoom.Data.csproj` |
| **Đồng hồ đo** | `System.Diagnostics.Stopwatch` (độ phân giải cao `10,000,000 Hz`, tương đương `100 ns/tick`) |
| **Phương pháp đo** | Chạy JIT warm-up trước mỗi kịch bản + ổn định Tiered Compilation + `GC.Collect()` trước khi bấm giờ; tính phân vị (`p50`, `p95`, `p99`) theo chuẩn nearest-rank; đo cấp phát bộ nhớ bằng `GC.GetAllocatedBytesForCurrentThread()` |
| **Dữ liệu đầu vào** | Nạp trực tiếp tệp thực `src/EscapeRoom.Data/Config/config.json` và 10 màn chơi `src/EscapeRoom.Data/Levels/level_01.json` .. `level_10.json` qua `JsonLevelLoader` |

---

## 2. Kết quả đo thực tế (6 kịch bản)

Ngân sách khung hình mục tiêu ở **60 FPS** là **`16.67 ms/frame`** (`1000 / 60`).

| Kịch bản | Số lượt (`iterations`) | Tổng (`total_ms`) | Trung bình (`mean_ms`) | `p50_ms` | `p95_ms` | `p99_ms` | `max_ms` | Cấp phát (`B/op`) | Vi phạm bất biến | % Ngân sách 16.67 ms (`p95`) |
| :--- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: | ---: |
| `GameSession_LV10_Normal` | 1,800 | 30.8934 | 0.017163 | 0.016100 | **0.029300** | 0.037100 | 0.175400 | 5,657.02 | 0 | **0.18%** |
| `GameSession_LV10_Endurance` | 36,000 | 443.7031 | 0.012325 | 0.010500 | **0.025800** | 0.039600 | 0.483200 | 6,528.60 | 0 | **0.15%** |
| `AStar_Grid_Pathfinding` | 2,000 | 20.2371 | 0.010119 | 0.008100 | **0.024600** | 0.034500 | 0.175300 | 15,571.50 | 0 | **0.15%** |
| `BFS_HintSolver_All10Levels` | 2,000 | 137.7243 | 0.068862 | 0.033400 | **0.277000** | 0.305800 | 0.414800 | 55,123.20 | 0 | **1.66%** |
| `SweptAABB_Collision_Stress` | 10,000 | 7.4522 | 0.000745 | 0.000700 | **0.001000** | 0.001500 | 0.016600 | 417.34 | 0 | **0.006%** |
| `Json_SaveLoad_RoundTrip_LV10` | 500 | 252.3377 | 0.504675 | 0.488600 | **0.607200** | 0.775700 | 1.581700 | 30,498.62 | 0 | **3.64%** |

---

## 3. Chi tiết từng kịch bản & Phân tích kỹ thuật

### 3.1. `GameSession_LV10_Normal` (1,800 ticks `FixedUpdate` = 30 giây ở 60 Hz)
- **Thiết lập:** Chạy màn chơi nặng nhất `LV10` (`level_10.json`: lưới `18×18`, 2 Drone gồm `DRONE_PATROL` chiến lược `Easy` và `DRONE_CHASE` chiến lược `Hard` dùng A*, 2 cụm Laser luân phiên `LASER_01`/`LASER_02`, 5 máy ATM có Decorator khóa/liên kết, 2 thẻ từ `KEY_01`/`KEY_02`, gắn Observer HUD và Audio). Nhân vật di chuyển liên tục qua hành lang, vùng ATM, tia Laser và vùng phát hiện của Drone (`590/1,800` ticks Drone ở trạng thái `Chase`, phát sinh `26` sự kiện âm thanh và `1,810` sự kiện cập nhật HUD Timer).
- **Đánh giá:** `p95 = 0.0293 ms` và `max = 0.1754 ms` - chỉ chiếm **0.18%** ngân sách khung hình `16.67 ms` (dư địa ~569× cho Unity rendering và vật lý). Không có bất kỳ vi phạm nào đối với bất biến `RemainingTime >= 0`, `Score >= 0` hay tọa độ hữu hạn của Drone (`0` vi phạm).

### 3.2. `GameSession_LV10_Endurance` (36,000 ticks `FixedUpdate` = 10 phút mô phỏng ở 60 Hz)
- **Thiết lập:** Mô phỏng liên tục 10 phút ở 60 Hz trên `LV10` (tự động `StartLevel("LV10")` sạch khi phiên hết giờ về `GameOver`, tổng cộng `11` lần khởi động lại màn chơi; ghi nhận `8,614` ticks Drone truy đuổi bằng A*). Thời gian đồng hồ tường gồm cả 11 lần nạp lại màn là `478.81 ms`; riêng 36,000 ticks `FixedUpdate` tốn tổng `443.7031 ms`.
- **Ổn định bộ nhớ & GC:**
  - Số lần thu gom rác trong suốt 10 phút mô phỏng: **Gen0 = 19**, **Gen1 = 1**, **Gen2 = 0** (không phát sinh bất kỳ đợt Full GC Gen2 nào gây giật khung hình).
  - Bộ nhớ managed heap: trước đo `826.0 KB` -> sau đo trước GC `2,767.9 KB` -> sau `GC.Collect()` còn `1,066.6 KB` (mức tăng ~`240.6 KB` chủ yếu đến từ mảng `double[36000]` lưu mẫu đo của bộ benchmark và trạng thái phiên `LV10` đang sống), xác nhận **không có rò rỉ bộ nhớ** qua 36,000 ticks và 11 chu kỳ khởi động lại màn chơi.
- **Đánh giá:** `p95 = 0.0258 ms` (**0.15%** ngân sách 60 FPS), `0` vi phạm bất biến.

### 3.3. `AStar_Grid_Pathfinding` (2,000 truy vấn `AStarPathfinder.FindPath`)
- **Thiết lập:** 2,000 cặp tọa độ đi được có khoảng cách Manhattan $\ge 6$ trên các bản đồ lưới `18×18` thực tế của `LV08`, `LV09`, `LV10` (với vách ngăn kính và hành lang hẹp). Độ dài đường đi trung bình đạt `16.52` ô.
- **Đánh giá:** `p95 = 0.0246 ms`, `p99 = 0.0345 ms` (**0.15%** khung hình 60 FPS). Toàn bộ 2,000 đường đi đều vượt qua kiểm tra tính hợp lệ (liên tiếp bước Manhattan = 1, mọi ô đều đi được, đúng điểm đầu và điểm đích). Cấp phát trung bình `15.2 KB/lần` do khởi tạo `MinHeap`, `Dictionary` và `HashSet` mới mỗi lần tìm đường - hoàn toàn an toàn vì `LV10` chỉ có 1–2 Drone và chỉ tính A* khi ở trạng thái `Chase`/`Return`.

### 3.4. `BFS_HintSolver_All10Levels` (200 lượt quét × 10 màn = 2,000 lần `PuzzleHintSolver.Solve`)
- **Thiết lập:** Giải lại toàn bộ 10 màn chơi thực `LV01`..`LV10` nạp từ JSON 200 lần liên tiếp, đồng thời mô phỏng chạy lại chuỗi `AtmSequence` để kiểm chứng tổ hợp đích đạt khớp 100%.
- **Số bước tối ưu xác nhận trên cả 10 màn:**
  - `LV01: 3`, `LV02: 3`, `LV03: 5`, `LV04: 5`, `LV05: 3`, `LV06: 6`, `LV07: 8`, `LV08: 8`, `LV09: 5`, `LV10: 10`.
- **Đánh giá:** `mean = 0.0689 ms`, `p95 = 0.2770 ms` (chịu chi phối bởi `LV10` có không gian trạng thái lớn nhất $4^5 = 1,024$ trạng thái), `max = 0.4148 ms` - chỉ bằng **1.66%** ngân sách một khung hình `16.67 ms`, và trên thực tế hàm này chỉ chạy theo yêu cầu khi người chơi bấm phím gợi ý `[H]` hoặc lúc khởi tạo màn chơi.

### 3.5. `SweptAABB_Collision_Stress` (10,000 lượt `CollisionDetector.EvaluateFrame`)
- **Thiết lập:** Đẩy tải 10,000 bước va chạm tốc độ cao (quãng nhảy `8–16` đơn vị mỗi bước để ép thử chống xuyên vật thể - anti-tunneling) trên `LV10` khi cả 2 tia Laser đang bật, đi xuyên qua `LASER_01`, `LASER_02`, thẻ từ và hạ cánh vào vùng kích hoạt của 5 máy ATM.
- **Đánh giá:** `p50 = 0.0007 ms` (`0.7 µs`), `p95 = 0.0010 ms` (`1.0 µs`, tức **0.006%** khung hình 60 FPS), cấp phát rất thấp (`417.34 B/op`). Phát hiện chính xác 100% (`8,334/8,334` lần cắt Laser, `8,334/8,334` lần chạm vùng ATM, `0` lỗi xuyên tia).

### 3.6. `Json_SaveLoad_RoundTrip_LV10` (500 chu kỳ `JsonSaveManager.Save` + `Load`)
- **Thiết lập:** Ghi và đọc trọn vẹn tệp lưu trạng thái giữa màn `LV10` (`1,112 bytes` JSON trên ổ đĩa trong thư mục tạm, gồm 5 cột hình, 2 Drone, 2 Laser, thẻ từ đã nhặt, thời gian, điểm, số bước) bằng `JsonSaveManager` (Newtonsoft.Json) và đối chiếu toàn vẹn từng trường dữ liệu sau mỗi vòng.
- **Đánh giá:** `p50 = 0.4886 ms`, `p95 = 0.6072 ms` (**3.64%** ngân sách 1 khung hình 60 FPS), `max = 1.5817 ms`, `0` sai lệch dữ liệu. Vì Save/Load là thao tác không thường xuyên theo lệnh người chơi, mức độ trễ dưới `1 ms` đảm bảo không gây khựng khung hình rõ rệt.

---

## 4. Phạm vi & Giới hạn đo (Lưu ý trung thực về Unity 3D URP)

- Bộ đo này chỉ đánh giá **tầng logic thuần C# (`EscapeRoom.Core`) và tầng lưu trữ JSON (`EscapeRoom.Data`)** trong môi trường **headless `.NET 10`**.
- Dự án **KHÔNG tạo hoặc suy đoán tệp `display-benchmark.csv` (GPU/FPS hiển thị)** vì quá trình chạy headless `.NET` không khởi chạy Unity Engine, không thực thi pipeline đồ họa **Unity 3D URP**, không đo được Draw Calls, Shader/Shadow Pass, Post-Processing hay thời gian khung hình GPU thực tế trên card đồ họa.
- Tuy nhiên, kết quả đo chứng minh phần lõi mô phỏng C# (`GameSession.FixedUpdate`) chỉ chiếm dưới **0.2% ngân sách khung hình 60 FPS (`p95 <= 0.03 ms / 16.67 ms`)** và không phát sinh Gen2 GC pause trong suốt 10 phút liên tục, do đó tầng Core/Data không phải là nút cổ chai hiệu năng khi tích hợp vào Unity 3D.
