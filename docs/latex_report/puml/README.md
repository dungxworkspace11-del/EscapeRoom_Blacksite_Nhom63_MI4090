# Bộ 07 sơ đồ PlantUML — MI4090 Nhóm 63 (BLACKSITE-09)

Tất cả **07 sơ đồ thiết kế kiến trúc & hành vi** trong báo cáo học thuật `BTL_OOP_Nhom63_BLACKSITE09_BaoCao.pdf` được lưu dưới dạng mã nguồn mở **PlantUML** (`.puml`) chuẩn học thuật thuần trắng-đen (`#FFFFFF` / `#1E293B`) và xuất sẵn ảnh độ phân giải cao (`220 DPI`) trong thư mục `png/`:

| STT | Hình trong báo cáo | File `.puml` | Phân hệ |
| :---: | :--- | :--- | :---: |
| 1 | Sơ đồ Phân rã Chức năng 3 mức | `Hinh_2_1_PhanRaChucNang.puml` | TV1 + TV2 |
| 2 | Sơ đồ Gói Kiến trúc 3 tầng & DIP | `Hinh_3_1_KienTruc_3Tang_DIP.puml` | TV1 + TV2 |
| 3 | 01 Sơ đồ Lớp UML Tổng thể duy nhất (6 quan hệ UML) | `Hinh_3_2_UML_TongThe.puml` | TV1 + TV2 |
| 4 | Sơ đồ Trạng thái `GameStateMachine` & `DroneFsm` | `Hinh_3_3_State_GameAndDrone.puml` | TV1 |
| 5 | Sơ đồ Trạng thái `AtmDevice`/`LockedAtmDecorator` & `DoorLock` | `Hinh_3_4_State_AtmAndDoor.puml` | TV2 |
| 6 | Sơ đồ Tuần tự 1: Tương tác Khóa ATM, Decorator & Mở cửa | `Hinh_3_5_Sequence_TuongTacATM.puml` | TV1 ↔ TV2 |
| 7 | Sơ đồ Tuần tự 2: Lưu & Tải tiến trình JSON đồng bộ 2 phân hệ | `Hinh_3_6_Sequence_SaveLoadJSON.puml` | TV2 ↔ TV1 |

## Cách xuất lại ảnh PNG / SVG từ `.puml`

- **Trực tuyến:** Mở `https://www.plantuml.com/plantuml/uml` hoặc POST tới `https://kroki.io/plantuml/png`.
- **Offline bằng `plantuml.jar`:**
  ```powershell
  java -jar plantuml.jar -tpng -charset UTF-8 -DPLANTUML_LIMIT_SIZE=8192 .\puml\*.puml -o png
  ```
