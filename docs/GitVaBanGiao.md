# Git và Hồ sơ Bàn giao - `BTL_OOP_Nhom63_BLACKSITE09`

Tài liệu tổng hợp toàn bộ hồ sơ bàn giao đồ án môn **Lập trình hướng đối tượng (MI4090)** - lớp `174374-MI4090`, **Nhóm 63**, GVHD: **TS. Trần Ngọc Thăng**.

---

## 1. Bảng kiểm Hồ sơ Bàn giao

| Hạng mục | Vị trí trong dự án | Trạng thái |
| :--- | :--- | :--- |
| Solution & Mã nguồn 3 tầng | `EscapeRoom.sln`, `src/EscapeRoom.Core/`, `src/EscapeRoom.Data/`, `src/EscapeRoom.App/` | Đầy đủ (`netstandard2.1` + Unity `6000.3.29f1`) |
| Bộ kiểm thử tự động & Script | `tests/EscapeRoom.Core.Tests/`, [Run-AllChecks.ps1](../tests/Run-AllChecks.ps1) | 44/44 xUnit PASS |
| Script đồng bộ Core/Data ↔ Unity | [sync-to-unity.ps1](../sync-to-unity.ps1) | Có xác thực hash SHA-256 & `-VerifyOnly` |
| Hướng dẫn cài đặt, build & chạy | [README.md](../README.md) | Cập nhật khớp cấu trúc mới |
| Bản đồ Kiến trúc & Luật chơi | [AsBuilt.md](AsBuilt.md) | Hoàn thiện |
| Tài liệu Thiết kế & UML | [Design/Algorithms_And_Specs.md](Design/Algorithms_And_Specs.md), [Design/UML_Diagrams.md](Design/UML_Diagrams.md), [Design/GameDesign_Lore.md](Design/GameDesign_Lore.md), [Design/UnityMap_And_ModelGuide.md](Design/UnityMap_And_ModelGuide.md) | Hoàn thiện |
| Hồ sơ Kiểm thử & QA | [QA/TestTraceability_And_BugLog.md](QA/TestTraceability_And_BugLog.md), [QA/Compatibility.md](QA/Compatibility.md), [QA/AutomatedTests](QA/AutomatedTests/README.md), [QA/MutationTesting](QA/MutationTesting/README.md), [QA/Performance](QA/Performance/README.md), [QA/Regression](QA/Regression/README.md), [QA/Playtesting](QA/Playtesting/README.md) | Hoàn thiện |
| Báo cáo học thuật LaTeX (47 trang) | [BTL_OOP_Nhom63_BLACKSITE09_BaoCao.pdf](../BTL_OOP_Nhom63_BLACKSITE09_BaoCao.pdf) & [docs/latex_report/](latex_report/) | Đã biên dịch PDF chuẩn (47 trang, đầy đủ Lời mở đầu & Kết luận) |
| Slide bảo vệ & Video demo | [Presentation/Blacksite_Slide_OOP.pptx](Presentation/Blacksite_Slide_OOP.pptx), [Presentation/video_demo.mp4](Presentation/video_demo.mp4) | Đã tích hợp |
| Gói thực thi Windows x64 | `Builds/BLACKSITE09_Win64/BLACKSITE09.exe` (bỏ qua trong `.gitignore`, đóng kèm khi nộp gói chạy) | Đã build |
| Minh chứng Git & Phân công | [Delivery/TeamContributions.md](Delivery/TeamContributions.md), [Delivery/file-ownership.csv](Delivery/file-ownership.csv), [Delivery/git-history.txt](Delivery/git-history.txt), [Delivery/CleanRoom.md](Delivery/CleanRoom.md) | Đã xuất tự động |

---

## 2. Kiểm tra nhanh từ mã nguồn (.NET CLI + Đồng bộ)

Mở PowerShell tại thư mục gốc dự án và chạy duy nhất 1 lệnh:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Run-AllChecks.ps1
```

Lệnh này lần lượt xác minh:
1. **0% `UnityEngine`** trong toàn bộ `src/EscapeRoom.Core` và `src/EscapeRoom.Data`.
2. **Build `Release`** toàn bộ `EscapeRoom.sln` (0 lỗi).
3. **44/44 xUnit tests PASS** và xuất log + `.trx` + `.csv` vào `TestResults/`.
4. **Không lệch đồng bộ (Drift Check)** giữa `src/EscapeRoom.Data/{Config,Levels}/*.json` với `src/EscapeRoom.App/Assets/StreamingAssets/`, và giữa 2 DLL vừa build với `Assets/_Project/Plugins/`.

---

## 3. Lưu ý vệ sinh trước khi đóng gói `.zip` nộp bài

Trước khi nén thư mục `BTL_OOP_Nhom63_BLACKSITE09` thành file `.zip` nộp trên hệ thống, loại bỏ các thư mục cache/tạm và tệp ghi chú AI nội bộ:
- Cache Unity & .NET: `src/EscapeRoom.App/Library/`, `Temp/`, `Logs/`, `UserSettings/`, `src/EscapeRoom.App/*.csproj`, `src/*/bin/`, `src/*/obj/`, `tests/*/bin/`, `tests/*/obj/`, `TestResults/`, `.git/`.
- Tệp ghi chú nội bộ quy trình AI (nếu không muốn gửi kèm bản nộp): `AI_SESSION_RULES.md`, `docs/TV1_TO_TV2_AI_HANDOFF_LOG.md`.
- Lưu ý dung lượng: `docs/Presentation/video_demo.mp4` nặng ~291,4 MB; phù hợp để nộp trực tiếp qua ổ đĩa/Google Drive/ZIP offline, nhưng vượt giới hạn 100 MB/file của GitHub nếu push không dùng Git LFS.
