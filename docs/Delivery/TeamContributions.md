# Phân công Nhóm & Minh chứng Đóng góp Git — Nhóm 63

- **Môn học:** Lập trình hướng đối tượng (`MI4090`) — Lớp `174374-MI4090`
- **Thành viên:**
  - **TV1:** Nguyễn Huy Đức (`202418871`) — tài khoản Git: `jackOfNoneTrade`
  - **TV2:** Nguyễn Tiến Dũng (`202418878`) — tài khoản Git: `Nguyen Tien Dung` (merge PR qua `dungxworkspace11-del`)

---

## 1. Tổng quan Lịch sử Git (tính đến `HEAD = d238f9f`)

- **Tổng số commit:** **45 commit** (gồm **29 commit thực chất non-merge** + **16 commit merge**, trong đó có **14 Pull Request** từ PR `#1` đến PR `#14`).
- **Khoảng thời gian thực hiện:** từ `2026-11-27` đến `2026-12-29` (**32 ngày**, vượt mốc tối thiểu 3 tuần và >= 24 commit thực chất).
- **Lịch sử non-merge theo tác giả (`git shortlog -sn --no-merges HEAD`):**
  - `Nguyen Tien Dung` (TV2): **16 commit**
  - `jackOfNoneTrade` (TV1): **13 commit**
- **Tệp minh chứng đi kèm:**
  - [git-history.txt](git-history.txt): nhật ký commit đầy đủ kèm danh sách tệp thay đổi (`git log --no-renames --name-status`).
  - [file-ownership.csv](file-ownership.csv): thống kê sở hữu khởi tạo, tác giả cập nhật gần nhất, số lượt commit và số dòng thực tế cho toàn bộ 111 tệp `.cs` mã logic & kiểm thử (`src/EscapeRoom.Core`, `src/EscapeRoom.Data`, `src/EscapeRoom.App/Assets/_Project/Scripts`, `tests/EscapeRoom.Core.Tests`).

---

## 2. Phân bổ Khối lượng Mã Logic (trích từ `file-ownership.csv`)

> *Ghi chú phương pháp:* Kho lưu trữ cục bộ là bản partial clone (`blob:none`), nên số liệu dưới đây được thống kê trực tiếp từ lịch sử cây commit nội bộ (`--no-merges --no-renames`) kết hợp số dòng `.cs` thực tế hiện tại (loại trừ `.meta`, tài nguyên 3D/âm thanh, thư viện bên thứ 3 và thư mục `bin/`/`obj/`).

### 2.1. Theo từng tầng kiến trúc (theo tác giả khởi tạo tệp)

| Tầng | TV1 (`jackOfNoneTrade`) | TV2 (`Nguyen Tien Dung`) | Tổng tầng |
| :--- | :---: | :---: | :---: |
| `src/EscapeRoom.Core` | 19 tệp — 2.201 dòng | 25 tệp — 2.835 dòng | 44 tệp — 5.036 dòng |
| `src/EscapeRoom.Data` | 0 tệp — 0 dòng | 5 tệp — 693 dòng | 5 tệp — 693 dòng |
| `tests/EscapeRoom.Core.Tests` | 3 tệp — 1.168 dòng | 4 tệp — 782 dòng | 7 tệp — 1.950 dòng |
| **Tổng Core + Data + Tests** | **22 tệp — 3.369 dòng (43,9%)** | **34 tệp — 4.310 dòng (56,1%)** | **56 tệp — 7.679 dòng (100%)** |
| `src/EscapeRoom.App` (`_Project/Scripts`) | 38 tệp — 18.996 dòng | 17 tệp — 11.303 dòng | 55 tệp — 30.299 dòng |
| **Tổng toàn bộ mã logic & test** | **60 tệp — 22.365 dòng (58,9%)** | **51 tệp — 15.613 dòng (41,1%)** | **111 tệp — 37.978 dòng (100%)** |

Cả hai phép đo (**Core + Data + Tests: 43,9% / 56,1%** và **Toàn bộ mã logic: 58,9% / 41,1%**) đều nằm trọn trong vùng cân bằng **40%–60%** của tiêu chí phân công Nhóm 02 người.

---

## 3. Phân công Dọc theo Mô-đun & Pull Request tiêu biểu

| Thành viên | Phạm vi sở hữu chính | Pull Request / Mốc tiêu biểu |
| :--- | :--- | :--- |
| **TV1 — Nguyễn Huy Đức** (`jackOfNoneTrade`) | `Core/States/`, `Core/Commands/`, `Core/Rules/`, `Core/AI/` (`AStarPathfinder`, `DroneFsm`, `SecurityDrone`), tích hợp Pha 5 `GameplayController`, hệ thống K.A.I / Walkie-Phone / Computer Hologram / SaveSlotRegistry / AdminConsole, 24 test TV1 + `Tv1TestDoubles`, báo cáo LaTeX | PR `#11` (`feat/core-tv1-integration`), nhánh `feat/tv1-checklist-polish`, merge release `ae53c39` |
| **TV2 — Nguyễn Tiến Dũng** (`Nguyen Tien Dung` / `dungxworkspace11-del`) | `Core/Interfaces/`, `Enums/`, `DTOs/`, `Entities/`, `Devices/` (Factory + Decorator), `World/`, `Collision/` (Swept AABB), `Solver/` (BFS), toàn bộ `EscapeRoom.Data/` + 10 màn JSON, Unity URP Rooms/Prefabs/Views/Audio/Input/Pool/HUD nền, 20 test TV2 | PR `#1`–`#10`, PR `#12`–`#14` (`shared-contracts`, `core-world-devices`, `core-factory-decorator`, `core-algorithms`, `data-json-save-highscore`, `data-10-levels`, `tv2-core-data-tests`, `unity-bridge/views/ui-hud`, `unity-continuous-10rooms`, `balance-drones-timers`) |
