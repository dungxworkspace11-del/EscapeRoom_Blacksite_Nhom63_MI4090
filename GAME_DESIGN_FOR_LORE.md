# GAME_DESIGN_FOR_LORE — Bản Tóm Tắt Lối Chơi & Cấu Trúc 10 Phòng (Dùng để viết Lore cùng Claude)

> **Cách dùng file này:** Gửi thẳng nội dung file này cho Claude kèm ý tưởng bối cảnh bạn muốn (ví dụ: biệt thự cổ, tháp đồng hồ, hầm lưu trữ, phòng thí nghiệm bỏ hoang...), rồi yêu cầu Claude viết `LoreTitle`, `LoreText` (nhật ký/mảnh giấy) và `ClueText` (manh mối giải đố lồng vào Lore) cho đủ 10 phòng `LV01`–`LV10`.

---

## 1. Khái niệm Lối chơi Cốt lõi (Cố định)
- **Thể loại:** Classic 3D First-Person Escape Room xuyên suốt (đi bộ liền mạch từ **Phòng 1 → Phòng 10**, không cắt cảnh giữa các phòng).
- **Trải nghiệm tại mỗi phòng:**
  1. Người chơi bước vào phòng, đọc **Vật ghi chép** đặt trong phòng (và có thể bấm **`[J]`** mở **Sổ tay Lore** bất cứ lúc nào để đọc lại nhật ký + manh mối từ Phòng 1 tới hiện tại).
  2. Thu thập **Chìa khóa / Vật mở khóa** (nếu có trụ giải mã bị niêm phong).
  3. Né **Bẫy tia** bật/tắt theo chu kỳ và **Kẻ canh gác** tuần tra/truy đuổi (nếu có).
  4. Tương tác với các **Trụ giải mã** để xoay **Cột biểu tượng** trên cửa về đúng **tổ hợp đáp án** của phòng.
  5. Khi mọi biểu tượng khớp đáp án → **Cửa thoát hiểm** trượt mở lộ thẳng Phòng tiếp theo phía sau → người chơi bước qua ngưỡng cửa, cửa sau lưng đóng khóa lại và sang chương tiếp theo.

---

## 2. Bảng 7 Vai trò Vật thể Trung tính (Để bạn & Claude tự đặt tên theo Lore)

| Tên kỹ thuật trong code | Vai trò gameplay cố định | Ví dụ đổi tên theo Lore cổ điển |
| :--- | :--- | :--- |
| **Trụ giải mã** (`ATM`, tối đa 5 màu định danh: *Xanh lá, Đỏ, Tím, Vàng, Xanh lam*) | Bấm `[E]` để xoay 1 (hoặc nhiều) biểu tượng mật mã | Bệ đá cổ, Tủ cơ khí, Trụ đồng hồ, Bàn thờ nguyên tố |
| **Cột biểu tượng** (`ShapeSlot`, 4 trạng thái cố định ứng với 4 hình khối `Cube`, `Sphere`, `Cylinder`, `Capsule`) | Hiển thị trạng thái hiện tại phía trên cửa thoát | Ấn ký, Con dấu, Khối cổ ngữ, Bánh răng hình học *(Lưu ý: `ClueText` cần nhắc rõ người chơi xoay về 4 hình khối hoặc quy ước ký hiệu tương ứng)* |
| **Vật mở khóa** (`Keycard`, ví dụ `KEY_01`, `KEY_02`) | Nhặt để mở khóa Trụ giải mã bị niêm phong | Chìa khóa đồng, Huy hiệu cổ, Mảnh ấn tín |
| **Bẫy tia** (`Laser`) | Bật/tắt theo chu kỳ; chạm phải khi đang bật sẽ mất thời gian & điểm | Tia cảm biến cổ, Mạng lưới ánh sáng/bẫy nhiệt |
| **Kẻ canh gác** (`Drone`: *Easy = Tuần tra + Báo động*, *Hard = Truy đuổi vòng vách ngăn*) | Canh giữ phòng; phát hiện ở khoảng cách gần, trừ thời gian/điểm nếu bắt trúng | Cỗ máy canh gác, Bóng ma tuần tra, Con rối cơ khí |
| **Vật ghi chép** (`ClueBoard` + `Journal [J]`) | Hiển thị `LoreTitle`, `LoreText` (câu chuyện) và `ClueText` (manh mối giải đố) | Trang nhật ký rách, Thư viết tay, Bia khắc cổ |
| **Cửa thoát hiểm** (`Door`) | Mở ra khi giải đúng toàn bộ Cột biểu tượng, nối thẳng sang Phòng kế tiếp | Cửa sắt hầm, Cổng vòm đá, Cánh cửa bí mật |

---

## 3. Cấu trúc & Đường cong Tiến triển 10 Phòng (`LV01` → `LV10`)

> Độ dài gợi ý cho mỗi phòng: `LoreTitle` (3–7 từ), `LoreText` (2–4 câu ngắn gọn để đọc nhanh trong game), `ClueText` (1–2 câu lồng gợi ý tổ hợp đích / chìa khóa / liên kết).

| Phòng | Cơ chế xuất hiện trong phòng | Số trụ / Số biểu tượng | Đáp án đích cố định (`TargetShapes`) | Ràng buộc cơ chế cần lồng vào `ClueText` |
| :--- | :--- | :---: | :--- | :--- |
| **LV01** | Làm quen cơ bản, chưa có bẫy hay khóa | 3 trụ / 3 cột | `Cube, Sphere, Cylinder` | Mọi manh mối rõ ràng cho người mới (Xanh lá = Cube, Đỏ = Sphere, Tím = Cylinder) |
| **LV02** | Đảo vị trí trụ so với thứ tự cột trên cửa | 3 trụ / 3 cột | Đọc trong `level_02.json` | Gợi ý gián tiếp qua đặc điểm hình học (khối vuông, khối cầu, hình trụ) thay vì đọc thẳng tên |
| **LV03** | Tăng lên 4 trụ, rải xa nhau + ép thời gian (75s) | 4 trụ / 4 cột | Đọc trong `level_03.json` | Nhắc thứ tự 4 màu từ trái sang phải (Xanh lá, Đỏ, Tím, Vàng) |
| **LV04** | Xuất hiện **1 Vật mở khóa (`KEY_01`)** & **1 Trụ bị niêm phong** | 3 trụ / 3 cột | Đọc trong `level_04.json` | Nhắc phải tìm `KEY_01` mới mở được trụ bị khóa |
| **LV05** | Xuất hiện **Mạch liên kết** (bấm 1 trụ xoay cùng lúc 2 cột) | 3 trụ / 3 cột | Đọc trong `level_05.json` | Cảnh báo 1 trụ đang liên kết dây chuyền với trụ khác |
| **LV06** | Xuất hiện **hình thứ 4 (`Capsule`)**, kết hợp 1 Khóa + 2 Liên kết | 4 trụ / 4 cột | Đọc trong `level_06.json` | Nhắc sự xuất hiện của biểu tượng thứ 4 (`Capsule`) & cặp liên kết |
| **LV07** | Có vách ngăn + **2 Bẫy tia** bật/tắt theo chu kỳ | 4 trụ / 4 cột | Đọc trong `level_07.json` | Cảnh báo bẫy tia theo nhịp trong hành lang |
| **LV08** | Có vách ngăn + **1 Kẻ canh gác (Easy — tuần tra & báo động)** | 4 trụ / 4 cột | Đọc trong `level_08.json` | Cảnh báo kẻ canh gác xuất hiện đầu tiên trong khu vực |
| **LV09** | **1 Kẻ canh gác (Hard — truy đuổi vòng tường)** + Khóa + Liên kết | 4 trụ / 4 cột | Đọc trong `level_09.json` | Cảnh báo kẻ canh gác biết truy đuổi vòng qua vách ngăn |
| **LV10** | **Phòng cuối:** 5 trụ, 4 hình, 2 Khóa (`KEY_01`, `KEY_02`), 2 Liên kết, 2 Bẫy tia, **2 Kẻ canh gác (1 Easy + 1 Hard)** | 5 trụ / 5 cột | `Sphere, Capsule, Cylinder, Cube, Sphere` | Cao trào kết thúc hành trình + gợi ý `KEY_01 -> Xanh lá`, `KEY_02 -> Cyan`, `Xanh lá <-> Đỏ`, `Tím <-> Vàng` |

---

## 4. Định dạng Đầu ra Chuẩn để Dán vào `level_01..10.json`

Khi nhờ Claude viết xong, yêu cầu Claude xuất cho từng phòng `LV01`..`LV10` đúng 3 trường chuỗi (JSON hợp lệ, không xuống dòng thô hoặc dùng `\n` nếu muốn xuống dòng):

```json
{
  "LevelId": "LV01",
  "LevelName": "Chuong 1 - <Ten phong theo Lore>",
  "LoreTitle": "<Tieu de nhat ky / chuong>",
  "LoreText": "<Noi dung cau chuyen 2-4 cau, co the dung \\n de xuong dong>",
  "ClueText": "<Manh moi giai do cho phong nay>"
}
```

> **Lưu ý:** Sau khi có JSON từ Claude, bạn chỉ cần dán `LevelName`, `LoreTitle`, `LoreText`, `ClueText` vào cả `src/EscapeRoom.Data/Levels/level_XX.json` và `src/EscapeRoom.App/Assets/StreamingAssets/Levels/level_XX.json` (hoặc chạy `./sync-to-unity.ps1` để tự đồng bộ) — **không cần sửa bất kỳ dòng code C# nào!**
