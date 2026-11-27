# Escape Room 3D - MI4090 (K69)

Dự án Bài tập lớn Lập trình hướng đối tượng (MI4090) — Kiến trúc 3 tầng tách biệt Core Logic (C# thuần) và Unity 3D (URP).

## Cấu trúc thư mục
- `src/EscapeRoom.Core`: Logic lõi thuần C# (0% UnityEngine).
- `src/EscapeRoom.Data`: Nạp màn chơi JSON, Save/Load, HighScore, Config & Custom Exceptions.
- `src/EscapeRoom.App`: Ứng dụng Unity 3D (Presentation, UI/HUD, Input, Audio, VFX).
- `tests/EscapeRoom.Core.Tests`: Bộ Unit Test & Integration Test (xUnit).
- `docs`: GDD, UML 2.5, Wireframe, Playtest Matrix.

## Chạy kiểm thử Core Logic
```bash
dotnet test