# UNITY_MAP_AND_MODEL_GUIDE - Cẩm Nang Tự Dựng Map & Thay Model (Dành Cho Người Mới 0 Biết Unity)

> Tài liệu này hướng dẫn từng bước để bạn **tự kiếm Model 3D trên mạng**, **tự dựng tay từng căn phòng (`Room_01`..`Room_10`)**, **thay hình dáng 7 vật thể gameplay**, và **kéo thả vị trí xuất thẳng ra file JSON** - không cần biết code vẫn làm được.

---

## Phần 1: 5 Khái Niệm Unity Bắt Buộc Phải Biết (Đọc 2 phút)

1. **Scene (Cảnh chơi):** Giống như một "sân khấu". Trong dự án này ta chỉ có 2 Scene: `Scene_MainMenu` và `Scene_Gameplay`. Bạn **không tạo 10 Scene rời** vì làm vậy sẽ vi phạm Khóa 2 của Checklist môn học.
2. **Prefab (Khuôn mẫu `.prefab`):** Là một vật thể hoặc cả một căn phòng đã lắp ghép sẵn và lưu lại thành khuôn. Khi cần, code sẽ tự lấy khuôn này đẻ ra trong `Scene_Gameplay`.
3. **Transform (Vị trí - Xoay - Tỉ lệ):**
   - `Position (X, Y, Z)`: đơn vị là **mét** (chiều cao 1 người chơi ≈ `1.8m`).
   - `Y` là chiều **cao/thấp** (`Y = 0` là mặt sàn). `X` là **trái/phải**, `Z` là **tiến/lùi** (về phía trước).
   - Phím tắt thao tác cực nhanh trong cửa sổ **Scene**: `W` (kéo vị trí), `E` (xoay), `R` (phóng to/nhỏ), `Giữ chuột phải + WASD` (bay camera đi quanh xem phòng).
4. **Collider (Khối va chạm vật lý):** Thứ vô hình giúp nhân vật **không đi xuyên tường** và **không rơi xuyên sàn**. Mọi sàn và tường bạn dựng bắt buộc phải có `BoxCollider` hoặc `MeshCollider`!
5. **Material hồng (Lỗi shader URP):** Nếu bạn tải model cũ từ mạng về mà thấy nó **tím/hồng chói**, nghĩa là model đó dùng shader Standard cũ chứ chưa chuyển sang **URP** (Universal Render Pipeline). Xem cách sửa chỉ với 3 cú click ở Phần 2.

---

## Phần 2: Kiếm Model 3D Miễn Phí & Nhập Vào Unity Không Bị Lỗi Hồng

### 2.1. Các nguồn kiếm Model 3D miễn phí tốt nhất
1. **Unity Asset Store** (`assetstore.unity.com`, lọc **Free Assets**):
   - Khuyên dùng nhất vì đã có sẵn Prefab & Collider.
   - Từ khóa hay cho game cổ điển: `Medieval`, `Dungeon`, `Victorian`, `Library`, `Vintage`, `Steampunk`, `Old Room`, `Modular`.
2. **Sketchfab / Poly Pizza / Quaternius / Kenney** (lọc giấy phép **CC0** hoặc **CC-BY**, ưu tiên định dạng `.fbx`):
   - Tải `.fbx` kèm thư mục texture ảnh (`.png`/`.jpg`) rồi đưa vào `Assets/_Project/Art/Models/<TenGoi>/` trong Unity.
   - **Lưu ý định dạng `.glb` / `.gltf`:** Unity không mở sẵn `.glb/.gltf` mặc định - nếu dùng 2 định dạng này cần cài thêm gói **glTFast** (`com.unity.cloud.gltfast`) trong `Window → Package Manager`, còn `.fbx` dùng được trực tiếp không cần cài thêm gì.
   - **Lưu ý bản quyền `CC-BY`:** Nếu dùng model giấy phép `CC-BY` (Creative Commons Attribution), bắt buộc phải có mục **Credits** ghi rõ tên tác giả & nguồn trong `README.md` / Báo cáo / màn hình Credits của game.
   - **Mẹo quan trọng cho `.fbx` ngoài:** Bấm vào file `.fbx` trong Unity → ở bảng **Inspector** bên phải → tab **Model** → tick vào ô **`Generate Colliders`** rồi bấm **Apply** để model tự có va chạm đứng được/chặn tường được!

### 2.2. Cách sửa Model bị màu Tím/Hồng (URP Converter)
1. Trên thanh menu trên cùng của Unity, chọn: **Window → Rendering → Render Pipeline Converter**.
2. Ở mục đầu tiên chọn **Built-in to URP**.
3. Tick chọn **Material Upgrade** (và **Rendering Settings** nếu muốn).
4. Bấm **`Initialize And Convert`** (hoặc trên một số bản Unity 6 tách làm 2 bước: bấm **`Initialize Converters`** rồi bấm **`Convert Assets`**). Toàn bộ model hồng sẽ hiện lại đúng chất liệu gỗ/đá/kim loại ngay lập tức!

---

## Phần 3: Quy Chuẩn Dựng Tay Từng Phòng (`Room_01` .. `Room_10`) Để Không Bao Giờ Lỗi / Rơi Map

> Để hệ thống **Airlock Streaming** nối Phòng 1 → Phòng 2 → ... → Phòng 10 mượt mà không hở lỗ rơi map, mỗi Prefab phòng bạn tự dựng **chỉ cần tuân thủ 4 quy tắc đơn giản sau**:

### 3.1. Tạo khung phòng mới ở đâu?
- Tạo/lưu toàn bộ Prefab phòng của bạn vào thư mục:
  `Assets/_Project/Prefabs/Rooms/`
- Đặt tên khớp với tên bạn sẽ ghi trong JSON, ví dụ: `Room_01`, `Room_02`, ..., `Room_10` (nếu một phòng chưa làm kịp, cứ để JSON trỏ tạm `Room_Small` / `Room_Medium` / `Room_Partitioned`).

### 3.2. 4 Quy tắc Vàng khi dựng 1 Prefab phòng
1. **Sàn đặt ở góc `(0, 0, 0)` hướng về `+X` và `+Z`:**
   - Ví dụ phòng rộng `9m × 9m`: mặt sàn trải từ `X = 0` đến `X = 9`, `Z = 0` đến `Z = 9`, mặt trên của sàn nằm ở **`Y = 0`**.
   - Như vậy tọa độ góc sàn luôn dương `[0..GridWidth] × [0..GridHeight]`, khớp 100% với lưới `A*` trong `level_XX.json`.
2. **Khép kín 4 bức tường + Trần + Đèn (0% lỗ hở):**
   - Bao kín 4 mặt Tây (`X = 0`), Đông (`X = Width`), Nam (`Z = 0`), Bắc (`Z = Height`).
   - **Mặt Nam (`Z = 0`):** chừa đúng **1 khung cửa vào** (nếu là phòng `LV02..LV10` để nối tiếp phòng trước). Phòng `LV01` bịt kín mặt Nam.
   - **Mặt Bắc (`Z = Height`):** chừa đúng **1 khung cửa ra** (đặt thẳng hàng với nơi bạn sẽ đặt `Door_Prefab`). Không để thừa bất kỳ khung cửa mở thông ra khoảng không nào khác!
3. **Gắn `RoomAnchorPoint` lên gốc Prefab phòng:**
   - Chọn GameObject gốc của Prefab phòng (ví dụ `Room_01`) → bấm **Add Component** → gõ **`RoomAnchorPoint`**.
   - Tạo 2 GameObject con rỗng (`Create Empty`) bên trong phòng:
     - `EntryAnchor`: đặt tại **giữa ngưỡng cửa vào ở mặt Nam** (`Z = 0`, `Y = 0`, hướng mũi tên xanh dương Z+ chĩa thẳng **vào trong phòng**).
     - `ExitAnchor`: đặt tại **giữa ngưỡng cửa ra ở mặt Bắc** (`Z = Height`, `Y = 0`, hướng mũi tên xanh dương Z+ chĩa thẳng **ra ngoài sang phòng sau**).
   - **BẮT BUỘC cho phòng `LV02`..`LV10` (`BackEntryDoor`):** Mọi phòng có cửa vào ở mặt Nam **bắt buộc** phải có cánh cửa chặn phía sau lưng có `BoxCollider` và kéo vào ô `BackEntryDoor` trên `RoomAnchorPoint`. Hệ thống Airlock sẽ khóa kín cửa sau kèm `Physics.SyncTransforms()` **trước khi** hủy phòng cũ để người chơi quay lui không bao giờ rơi khỏi map *(nếu lỡ quên gán, `LevelSceneBuilder` vẫn tự dựng một tường chắn dự phòng `__AutoBackEntryBarrier`)*.
4. **Khai báo Prefab phòng mới vào `Scene_Gameplay`:**
   - Mở `Scene_Gameplay.unity` → bấm chọn `GameSystems` → nhìn bảng **Inspector** của `LevelSceneBuilder` → mục **`Custom Room Prefabs`**: bấm dấu `+`, điền `RoomName` (ví dụ `Room_01`) và kéo `Room_01.prefab` vào ô `Prefab`. Lưu Scene (`Ctrl + S`).

---

## Phần 4: Cách Thay Ruột Model 3D Cho 7 Vật Thể Gameplay (Không Làm Hỏng Script)

Các script của game (`AtmView`, `DoorView`, `DroneView`, `KeycardView`...) gắn trên lớp **vỏ (Root)** của 7 Prefab trong `Assets/_Project/Prefabs/`. Để đổi ngoại hình sang model cổ điển mà **code vẫn chạy 100%**, hãy đổi **vật thể con bên trong**, **không xóa script ở Root**:

1. **`ATM_Prefab.prefab` (Trụ giải mã):**
   - Mở Prefab → giữ nguyên `ATM_Prefab` (có `AtmView`), `ScreenCanvas`/`ScreenPanel`/`ScreenText`.
   - Thay mesh thân máy ATM bên trong bằng model trụ cổ / bàn cơ khí của bạn. Kéo ô `ColorBeacon` (đèn báo màu) lên vị trí dễ thấy hoặc gán MeshRenderer của phần phát sáng vào ô `Accent Renderer` trên `AtmView`.
2. **`Door_Prefab.prefab` (Cửa thoát hiểm):**
   - Giữ nguyên `Door_Prefab` (có `DoorView`) - script này tự trượt cả Prefab lên cao `2.8m` (`_openSlideHeight`) khi mở khóa. Chỉ cần thay mesh cánh cửa con bên trong (đảm bảo có `Collider` để chặn người chơi khi chưa mở!).
3. **`ClueBoard_Prefab.prefab` (Bảng gợi ý / Vật ghi chép Lore):**
   - Giữ nguyên `ClueBoard_Prefab` (`ClueBoardView`) và `ClueCanvas`/`ClueText`. Có thể đổi `BoardMesh` thành tờ giấy da, bảng gỗ hay cuốn sách mở trên bệ.
4. **`Keycard_Prefab.prefab` (Vật mở khóa):**
   - Thay mesh thẻ từ bên trong thành chìa khóa cổ / bùa / đồng xu (nhớ tắt Collider hoặc để nhỏ để không cản bước chân, vì nhặt bằng Swept AABB trong `Core`).
5. **`ShapeHolder_Prefab.prefab` (4 Hình khối mật mã trên cửa):**
   - Giữ nguyên 4 con tên chính xác **`Cube`**, **`Sphere`**, **`Cylinder`**, **`Capsule`** (vì `ShapeHolderView` tìm đúng 4 tên này để bật/tắt!). Bạn có thể thay Mesh bên trong 4 con đó thành 4 cổ vật/tượng nhỏ nếu thích, miễn giữ nguyên tên GameObject!
6. **`LaserBeam_Prefab.prefab` & `Drone_Prefab.prefab`:**
   - `LaserBeam_Prefab`: thay 2 trụ phát tia hai bên bằng model phù hợp, giữ nguyên tia ở giữa để `LaserView` bật/tắt.
   - `Drone_Prefab`: thay model thân Drone bên trong thành cỗ máy bay/hiệp sĩ/bóng ma, giữ nguyên `DroneView` và giữ phần mắt/đèn phát sáng nếu muốn đổi màu theo trạng thái `Patrol / Alert / Chase`.

---

## Phần 5: Cách Kéo Thả Đặt Vật Thể & Xuất Thẳng Ra JSON (`Visual Level Editor`)

Bạn **không cần tự gõ tọa độ `(X, Y, Z)` vào file JSON**! Hãy làm đúng 4 bước sau:

1. Trên thanh menu trên cùng của Unity, bấm: **`Tools → EscapeRoom → Visual Level Editor`**.
2. Chọn màn muốn chỉnh (ví dụ **`LV01`**) → bấm **`1. Load Màn Vào Scene (Edit Mode)`**.
   - Cả căn phòng + mọi cây ATM, Chìa khóa, Cửa, Bảng Lore, Laser, Waypoints Drone sẽ hiện ra y như thật ngay trong cửa sổ **Scene**.
3. Dùng chuột & phím `W` (kéo vị trí), `E` (xoay hướng mặt máy ATM/Bảng Lore) đặt lại từng thứ cho đẹp mắt trong phòng:
   - Lưu ý: giữ `PlayerSpawn`, các `ATM`, `Keycard`, `Drone Waypoints` nằm bên trong diện tích sàn phòng (`[0..GridWidth] × [0..GridHeight]`).
   - Với `BlockedCells` (vách ngăn bên trong phòng `LV07`–`LV10`), nếu bạn dựng tường vách ngăn ở ô nào, đặt marker `BlockedCell_X_Z` tại tâm ô `(X + 0.5, 0, Z + 0.5)` để `A*` của Drone né đúng bức tường đó!
4. Bấm **`2. Export Tọa Độ Ra JSON`** → bấm **`3. Dọn Scene Sạch`**.
   - Tool tự động cập nhật cả `src/EscapeRoom.Data/Levels/level_XX.json` và `Assets/StreamingAssets/Levels/level_XX.json`, đồng thời **giữ nguyên toàn bộ `LoreTitle`, `LoreText`, `ClueText`, `TargetShapes`** bạn đã soạn!
   - Bấm **Play** từ `Scene_MainMenu` để test ngay thành quả!
