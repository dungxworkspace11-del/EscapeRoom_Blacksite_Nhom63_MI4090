# Quy trình & Hồ sơ Kiểm tra từ Bản tải sạch (Clean-Room Check)

Tài liệu ghi nhận quy trình dựng lại và kiểm chứng độc lập cho `BTL_OOP_Nhom63_BLACKSITE09` theo tiêu chí bàn giao sạch (không phụ thuộc trạng thái cục bộ trên máy phát triển).

---

## 1. Điều kiện Môi trường Clean-Room

- **Hệ điều hành:** Windows 10 / 11 (x64), PowerShell 5.1+.
- **.NET SDK:** `.NET 10 SDK` (hỗ trợ build `netstandard2.1` cho `Core`/`Data` và chạy test `net10.0` cho `EscapeRoom.Core.Tests`).
- **Unity:** Unity Hub + **Unity Editor `6000.3.29f1`** (khớp `src/EscapeRoom.App/ProjectSettings/ProjectVersion.txt`) kèm module **Universal Render Pipeline (URP)** và **Windows Build Support**.

---

## 2. Các bước Lặp lại Kiểm tra Sạch

### A. Kiểm chứng nhánh .NET (không cần mở Unity)
```powershell
# 1. Restore & build toàn bộ giải pháp + chạy 44 ca test + kiểm tra đồng bộ JSON/DLL
dotnet restore EscapeRoom.sln
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Run-AllChecks.ps1
```

### B. Đồng bộ & Build Windows x64 trong Unity
1. Chạy `./sync-to-unity.ps1` để đồng bộ `EscapeRoom.Core.dll`, `EscapeRoom.Data.dll` và toàn bộ 11 tệp JSON sang `src/EscapeRoom.App/`.
2. Mở Unity Hub -> **Add project from disk** -> chọn `src/EscapeRoom.App` bằng Unity `6000.3.29f1`.
3. Kiểm tra `EditorBuildSettings`: Scene `0` là `Assets/_Project/Scenes/Scene_MainMenu.unity`, Scene `1` là `Assets/_Project/Scenes/Scene_Gameplay.unity`.
4. Trên thanh menu Editor chọn **`Tools -> EscapeRoom -> Build Windows x64 Release (.exe)`**.
5. Chạy `Builds/BLACKSITE09_Win64/BLACKSITE09.exe` và xác nhận vào `Scene_MainMenu` bình thường.

---

## 3. Nhật ký Kết quả Đo kiểm

| Hạng mục kiểm tra | Trạng thái | Ghi chú |
| :--- | :---: | :--- |
| `dotnet build EscapeRoom.sln -c Release` | Đã kiểm chứng | 0 lỗi, build sạch `Core`, `Data`, `Core.Tests` |
| `dotnet test EscapeRoom.sln -c Release` | Đã kiểm chứng | **44/44 PASS** (xem [QA/AutomatedTests/core-results.csv](../QA/AutomatedTests/core-results.csv)) |
| Kiểm chứng `0% UnityEngine` trong `Core` & `Data` | Đã kiểm chứng | 0 dòng `using UnityEngine` |
| Kiểm tra khớp SHA-256 JSON & DLL (`sync-to-unity.ps1 -VerifyOnly`) | Đã kiểm chứng | Khớp giữa `EscapeRoom.Data` và `EscapeRoom.App` |
| Đo thời gian Unity clean-import + build Windows x64 trên máy chấm | Chưa kiểm chứng | Cần đo bấm giờ trực tiếp trên bản giải nén sạch khi nghiệm thu (mốc checklist <= 3 phút) |
| Chạy thử trực tiếp gói thực thi `Builds/BLACKSITE09_Win64/BLACKSITE09.exe` | Đã tồn tại bản build | Mở kiểm tra menu chính & 10 màn chơi trước khi bàn giao |
