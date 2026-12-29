# Ma trận Kiểm chứng 10 Màn chơi & Phiếu Playtest Thủ công (15 Kịch bản)

- **Phiếu CSV dùng cho Excel / kiểm chéo trên Unity:** [playtest-15.csv](playtest-15.csv) (`15` kịch bản: `PT-01..PT-10` cho toàn bộ 10 màn `LV01..LV10` + `PT-11..PT-15` cho 5 luồng UX trọng yếu).
- **Trạng thái nghiệm thu thủ công hiện tại:** **0/15 lượt được người chơi điền tay** — toàn bộ 4 cột thủ công (`Nguoi_choi`, `Ngay_gio`, `Quan_sat_thuc_te`, `Ket_qua_thu_cong`) trong [playtest-15.csv](playtest-15.csv) được giữ trống trung thực để thành viên nhóm tự chạy và điền trên Unity `6000.3.29f1` (`Scene_MainMenu.unity` -> `Scene_Gameplay.unity`) hoặc bản build Windows `Builds/BLACKSITE09_Win64/BLACKSITE09.exe`.
- **Đối chiếu checklist 8 kịch bản gốc TV1 (`PT-TV1-01..08`):** [TestTraceability_And_BugLog.md](../TestTraceability_And_BugLog.md#5-danh-sách-8-ca-playtest-thủ-công-trên-unity-editor-scene_mainmenu--scene_gameplay).

---

## 1. Bảng Kiểm chứng Tự động Toàn bộ 10 Màn JSON (Core + `PuzzleHintSolver` BFS)

Toàn bộ 10 tệp `src/EscapeRoom.Data/Levels/level_01.json` .. `level_10.json` đã được kiểm chứng thực tế qua `JsonLevelLoader`, `RoomLevel`, `RoomGrid` và `PuzzleHintSolver.SolveForLevel(..., ignoreLockedState: true)` tại commit `d238f9f` (tương ứng ca tích hợp `PuzzleHintSolverTests.Integration_AllTenJsonLevels_LoadValidHaveWalkableWaypointsAndSolvedByBfs` — **10/10 PASS**):

| Màn | Tên phân khu (`RoomPrefab`) | Thời gian | Lưới | Cột × Hình (Không gian) | ATM (Khóa / Liên kết / Chồng) | Thẻ từ | Laser | Drone (Chế độ / Waypoint đi được) | Số bước BFS tối ưu | Chuỗi bấm ATM ngắn nhất (BFS thực thi mở cửa 100%) |
| :--- | :--- | ---: | :---: | :---: | :---: | ---: | ---: | :---: | ---: | :--- |
| `LV01` | Phân Khu A1 - Khu Buồng Giam (`Room_01`) | `120s` | `12×12` | `3×3` (`27`) | `3` (`0 / 0 / 0`) | `0` | `0` | `0` (`None`) | **3** | `ATM_RED -> ATM_PURPLE -> ATM_PURPLE` |
| `LV02` | Phân Khu A2 - Buồng Khử Trùng (`Room_02`) | `110s` | `12×12` | `3×3` (`27`) | `3` (`0 / 0 / 0`) | `0` | `0` | `0` (`None`) | **3** | `ATM_PURPLE -> ATM_GREEN -> ATM_RED` |
| `LV03` | Phân Khu B1 - Phòng Máy Chủ (`Room_03`) | `105s` | `12×12` | `4×3` (`81`) | `4` (`0 / 0 / 0`) | `0` | `0` | `0` (`None`) | **5** | `ATM_GREEN -> ATM_RED -> ATM_PURPLE -> ATM_YELLOW -> ATM_YELLOW` |
| `LV04` | Phân Khu B2 - Kho Mẫu Vật (`Room_04`) | `130s` | `18×12` | `3×3` (`27`) | `3` (`1 / 0 / 0`) | `1` | `0` | `0` (`None`) | **5** | `ATM_GREEN -> ATM_GREEN -> ATM_RED -> ATM_PURPLE -> ATM_PURPLE` |
| `LV05` | Phân Khu C1 - Phòng Mạch Điện (`Room_05`) | `135s` | `18×12` | `3×3` (`27`) | `3` (`0 / 1 / 0`) | `0` | `0` | `0` (`None`) | **3** | `ATM_GREEN -> ATM_RED -> ATM_PURPLE` |
| `LV06` | Phân Khu C2 - Khoang Ngủ Đông (`Room_06`) | `155s` | `18×12` | `4×4` (`256`) | `4` (`1 / 2 / 1`) | `1` | `0` | `0` (`None`) | **6** | `ATM_GREEN -> ATM_RED -> ATM_RED -> ATM_PURPLE -> ATM_PURPLE -> ATM_YELLOW` |
| `LV07` | Phân Khu D1 - Hành Lang Cách Ly Laser (`Room_07`) | `180s` | `18×18` | `4×4` (`256`) | `4` (`0 / 0 / 0`) | `0` | `2` | `0` (`None`) | **8** | `ATM_GREEN -> ATM_GREEN -> ATM_GREEN -> ATM_RED -> ATM_PURPLE -> ATM_PURPLE -> ATM_PURPLE -> ATM_YELLOW` |
| `LV08` | Phân Khu D2 - Trạm An Ninh (`Room_08`) | `170s` | `18×18` | `4×4` (`256`) | `4` (`0 / 0 / 0`) | `0` | `0` | `1` (`Easy`, `8/8`) | **8** | `ATM_GREEN -> ATM_RED -> ATM_RED -> ATM_RED -> ATM_PURPLE -> ATM_YELLOW -> ATM_YELLOW -> ATM_YELLOW` |
| `LV09` | Phân Khu E1 - Kho Lưu Trữ Ký Ức (`Room_09`) | `200s` | `18×18` | `4×4` (`256`) | `4` (`1 / 1 / 1`) | `1` | `0` | `1` (`Hard`, `6/6`) | **5** | `ATM_GREEN -> ATM_GREEN -> ATM_PURPLE -> ATM_YELLOW -> ATM_YELLOW` |
| `LV10` | Phân Khu E2 - Lõi MNEMOS (`Room_10`) | `240s` | `18×18` | `5×4` (`1024`) | `5` (`2 / 2 / 1`) | `2` | `2` | `2` (`Easy+Hard`, `10/10`) | **10** | `ATM_GREEN -> ATM_RED -> ATM_RED -> ATM_PURPLE -> ATM_YELLOW -> ATM_YELLOW -> ATM_YELLOW -> ATM_CYAN -> ATM_CYAN -> ATM_CYAN` |

> **Cấu hình luật chung đã nạp hợp lệ từ `src/EscapeRoom.Data/Config/config.json`:** `BaseClearScore=1000`, `TimeBonusPerSecond=10`, `OptimalStepBonus=300`, `LaserPenaltySeconds=10`, `LaserPenaltyScore=150`, `LaserHitCooldownSeconds=1.5`, `DroneCatchPenaltySeconds=15`, `DroneCatchPenaltyScore=200`, `DroneHitCooldownSeconds=2`, `HintPenaltyScore=50`.

---

## 2. Năm Luồng UX Trọng yếu (`PT-11`..`PT-15`)

| Mã PT | Luồng kiểm thử trên Unity | Ánh xạ kịch bản cũ | Phép thử Core/Data liên quan | Trạng thái thủ công |
| :--- | :--- | :---: | :--- | :---: |
| `PT-11` | Pause (`Esc`) đóng băng thời gian, khóa/mở chuột & `GameOver` ở `0s` | `PT-TV1-02` | `FixedUpdate_DeductsTime_FreezesWhenPaused_AndTriggersGameOverAtZero` | Chưa chạy |
| `PT-12` | Hoán đổi `Drone AI: Easy <-> Hard` lúc chạy & truy đuổi A* vòng tường | `PT-TV1-03` | `SecurityDrone_CanSwapStrategyAtRuntime_AndNotifiesAudioObserver` | Chưa chạy |
| `PT-13` | Hoán đổi `Scoring: Standard (1.0x) <-> TimeBonus (1.5x)` qua `StartLevel` | `PT-TV1-04` | `GameSession_SetScoringStrategy_PersistsAcrossStartLevel_AndAffectsVictoryScore` | Chưa chạy |
| `PT-14` | Slider BGM/SFX, `Mute` (`PlayerPrefs`) & Rebind phím `Interact`/`Hint` | `PT-TV1-05`, `PT-TV1-06` | Observer self-unsubscribe (phần Audio/UI/Rebind bắt buộc test tay trên Unity) | Chưa chạy |
| `PT-15` | Save/Load slot (vị trí, thẻ, hình, giờ, điểm, Drone) & BXH không trùng tên | `PT-TV1-07`, `PT-TV1-08` | `SaveAndLoad_RoundTripOnLevel10_...` & `HighScoreBoard_SaveMultipleEntries_...` | Chưa chạy |

---

## 3. Hướng dẫn Điền Phiếu Thủ công

1. Mở dự án `src/EscapeRoom.App` bằng Unity `6000.3.29f1` (bắt đầu từ `Assets/_Project/Scenes/Scene_MainMenu.unity`) hoặc chạy bản build `Builds/BLACKSITE09_Win64/BLACKSITE09.exe`.
2. Thực hiện lần lượt `PT-01..PT-15` trong [playtest-15.csv](playtest-15.csv) và điền trung thực 4 cột cuối: `Nguoi_choi`, `Ngay_gio`, `Quan_sat_thuc_te`, `Ket_qua_thu_cong` (`Dat` / `Khong dat`).
3. Cột `Core_Data_Check` chỉ phản ánh phần logic thuần C# và dữ liệu JSON đã kiểm chứng tự động — **không thay thế** việc quan sát đồ họa 3D URP, âm thanh không gian, góc nhìn FPS và thao tác UI của người chơi thật.
