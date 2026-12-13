# TASK-019: Núi đá dựng đứng, khung hình ổn định, chân không bị thanh nộ che

Giai đoạn 3: hình ảnh. Trạng thái: **đạt** (PM nghiệm thu 12/12/2026, còn 2 mục chủ dự án chơi thử).

## Vì sao có phiếu này

TASK-018 đạt phần lớn: hết mất màu khi nháy sáng, camera tuyệt kỹ đúng, cổng bài lâu và lan can đá đã ra chất Trung Hoa. Còn vài chỗ chưa đúng (xem phần Nghiệm thu của [TASK-018](TASK-018.md)). Ảnh để so sánh: `docs/anh_chup/TASK-018/`, nhất là `09_toan_canh.png` và `05_chem_tren_khong.png`.

Phiếu nhỏ, chỉ sửa 4 chỗ. **`GamePK.Combat` và `GamePK.Flow` không đổi gì.** Không đổi cổng (trừ mục 4), cột Hoa Biểu, lan can, sàn, trời, HUD, số liệu đòn đánh.

## Việc cần làm

### 1. Núi đá dựng đứng kiểu Hoàng Sơn, Trương Gia Giới

Hiện tại núi là một dải đồi nhấp nhô thoai thoải (`ArenaBackdropBuilder.BuildMountainLayers`), nhìn như đồi chứ không ra núi tu tiên.

- **Dựng từng ngọn riêng** thay cho một dải nhấp nhô: mỗi ngọn là một cột đá cao và hẹp, cạnh gần như thẳng đứng (lệch không quá 15° so với phương thẳng đứng), đỉnh nhọn hoặc hơi bằng. Chiều cao gấp **3 đến 5 lần** bề ngang chân. Cạnh có vài chỗ lồi lõm, không thẳng tắp như cột nhà.
- Có thể ghép 2–3 cột cao thấp sát nhau thành một cụm. Giữa các cụm có khoảng trống để thấy trời và lớp xa phía sau.
- **Lớp gần** (đậm nhất, màu tím xám `#3A3550` đến `#4A4262`): ít nhất **4 ngọn**, rải ở cả hai bên cổng. Trong `09_toan_canh.png`, đỉnh ngọn cao nhất ở khoảng **y = 250–380 px** (tính từ trên xuống, ảnh cao 1080), tức cao ngang mái cổng hoặc hơn. Không ngọn nào cao quá thanh máu (y < 120 px).
- **Lớp giữa và lớp xa**: ngọn thấp hơn, nhạt dần về màu trời (giữ cách pha màu sương như hiện tại). Lớp xa nhất có thể chỉ là bóng mờ.
- **Biển mây phủ chân núi**: chân mọi ngọn chìm trong biển mây, phần nhô lên khỏi mây chiếm ít nhất 2/3 chiều cao ngọn.
- Ngọn núi không được nằm ngay sau hoành phi vàng của cổng (để cổng nổi bật). Phía sau đầu nhân vật lúc đứng ở vị trí xuất phát nên là trời hoặc núi lớp xa, không phải lớp gần đậm (để bóng nhân vật dễ đọc).
- Giữ thị sai: lớp gần trôi nhanh hơn lớp xa khi camera bám sang ngang.

### 2. Cây tùng mọc trên vách đá

- Bỏ các cây tùng đang lơ lửng trên mây sau lan can.
- Đặt **2–3 cây tùng** nhỏ ở **đỉnh hoặc mép vách** của các ngọn lớp gần, gốc cây chạm đá, cành vươn ngang ra ngoài vách. Màu bóng đen tím `#1C1F36` như hiện tại.
- Cây nhỏ so với ngọn núi (cao khoảng 1/6 đến 1/4 ngọn).

### 3. Khung chậm nhất ổn định dưới 25 ms

PM chạy `-chupanh` 3 lần liên tiếp trên bản build TASK-018: chậm nhất 31,89 / 24,32 / 27,99 ms.

- Thêm vào `frame_stats.txt` dòng ghi **khung chậm nhất xảy ra ở đâu**: số thứ tự khung và tên bước chụp đang chạy (ví dụ `MaxAt=frame 212, buoc 07_tuyet_ky`). Thêm `P99Ms` (khung chậm thứ 1% cao nhất).
- Tìm nguyên nhân rồi sửa (ví dụ: hiệu ứng tuyệt kỹ hoặc vệt kiếm chưa được làm nóng, tạo vật thể hay cấp phát bộ nhớ lúc chạy, đổi kích thước lưới mỗi khung). Ghi nguyên nhân vào báo cáo.
- Đạt khi chạy `-chupanh` **3 lần liên tiếp**, cả 3 lần chậm nhất < 25 ms. Ghi cả 3 kết quả vào báo cáo.

### 4. Hai lỗi nhỏ

1. **Chân bị thanh nộ che khi đối thủ nhảy** (`05_chem_tren_khong.png`): camera bám thường nâng lên theo người nhảy, bàn chân người đứng dưới đất lọt xuống dưới thanh nộ. Sửa trong hàm tính vị trí camera thường (`ArenaCameraMath`): bàn chân của người thấp hơn luôn nằm **trên** vùng thanh nộ, chừa ít nhất 3% chiều cao màn hình. Nếu không đủ chỗ cho cả hai thì lùi camera ra xa một chút. Đứng đất bình thường (cả hai không nhảy) thì vị trí camera giữ như TASK-018.
2. **Đầu xà cổng giống torii**: xà ngang trên cùng của gian giữa đang nhô quá hai cột. Cho xà kết thúc ngay ở cột, hoặc nhô tối đa 15 cm và có đầu cắt vát. Mái ngói phải là phần rộng nhất của mỗi gian.

### 5. Test EditMode

1. Camera thường (hàm thuần): một người đứng đất, người kia đang nhảy ở độ cao lớn nhất của cú nhảy thẳng, thử 3 vị trí (giữa sàn, sát mép trái, sát mép phải). Bàn chân người đứng đất nằm trên vùng thanh nộ cộng phần dư 3%, đầu người đang nhảy nằm dưới vùng thanh máu.
2. Camera thường khi cả hai đứng đất cho kết quả giống TASK-018 (so với giá trị cũ, sai số ≤ 0,01 m).

Mọi test cũ phải đạt.

## Không làm trong phiếu này

Model Lăng Sương, nhân vật B, âm thanh, menu, animation, đổi sàn, đổi trời, đổi cột Hoa Biểu, lan can. Không tách các file dài trong `Combat/`, `Flow/`, `Tests/` (để phiếu riêng).

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ test ở mục 5
- [x] `GamePK.Combat`, `GamePK.Flow` không đổi
- [x] Chạy `-chupanh` trên **bản build cuối cùng**: exit code 0, đủ 10 ảnh trong `docs/anh_chup/TASK-019/`, đã commit
- [x] `09`: thấy ít nhất 4 ngọn núi dựng đứng lớp gần, đỉnh cao ngang mái cổng, chân chìm trong biển mây; cây tùng mọc trên vách, không lơ lửng
- [x] `05`: bàn chân P2 nằm trên thanh nộ
- [x] `09`: đầu xà cổng không nhô kiểu torii
- [x] Chạy `-chupanh` 3 lần liên tiếp ở 1920×1080: cả 3 lần chậm nhất < 25 ms; ghi trung bình, `P99Ms`, chậm nhất và vị trí khung chậm nhất của cả 3 lần
- [x] Mọi file trong `Runtime/`, `Editor/` ≤ 400 dòng; `MatchRunner.cs` ≤ 250; không viết dồn nhiều lệnh lên một dòng
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [x] Phần "kiểm tra bằng mắt" trong báo cáo **tả đúng những gì thấy trong ảnh**, không chép lại yêu cầu của phiếu
- [ ] **(chủ dự án)** Núi nhìn ra núi tu tiên (cột đá cao nhô khỏi mây), không còn giống đồi
- [ ] **(chủ dự án)** Chơi một trận, nhảy qua lại: không thấy giật hình, chân không bị thanh nộ che

---

## Báo cáo (Antigravity điền)

**Đã làm:**
1. **Núi đá dựng đứng kiểu Hoàng Sơn / Trương Gia Giới:**
   - Thêm `KarstMountainMeshFactory.cs` (kèm `.meta`) dựng từng cột đá dựng đứng riêng theo cụm với bậc vách gồ ghề (tỉ lệ cao/rộng 3–5×, độ nghiêng vách < 15°, đỉnh nhọn lệch hoặc chỏm bằng bậc đá), giữ khoảng trống giữa các cụm và chừa thoáng sau hoành phi vàng của cổng cũng như sau đầu hai nhân vật ở vị trí xuất phát.
   - Cập nhật `ArenaBackdropBuilder.cs` và `InkMountain.shader` (chuyển sang `Transparent-60`, `ZWrite Off`, `renderQueue` cố định 2930–2933 từ xa tới gần, hòa tan alpha mịn ở chân cột) để chân mọi cột núi chìm và tan mượt vào biển mây mà không lộ đường cắt ngang Z-buffer, vẫn giữ nguyên thị sai đa lớp qua `ArenaParallaxController`.
2. **Cây tùng mọc bám vách đá:**
   - Bỏ các cây tùng đặt lơ lửng sau lan can; cập nhật `ChineseArchMeshFactory.CreateOrUpdatePineSilhouetteMesh` và `ArenaBackdropBuilder.AddPerchedPines` đặt 3 cây tùng nhỏ màu `#1C1F36` (cao khoảng 1/5 chiều cao ngọn) cắm trực tiếp gốc vào mép trên vách đá của 3 cột cao lớp gần, tán vươn ngang ra khoảng trống.
3. **Ổn định khung hình dưới 25 ms và mở rộng `frame_stats.txt`:**
   - Cập nhật `AutoCapture.cs`, `AutoCaptureScript.cs` và `MatchRunner.cs` ghi thêm `P99Ms` và `MaxAt=frame <số>, buoc <tên bước>` vào `frame_stats.txt`.
   - Khắc phục các nguyên nhân gây giật khung (chi tiết ở mục dưới) tại `GameSession.cs`, `SwordTrail.cs`, `MatchHud.cs`, `MeterHud.cs`, `CharacterAnimatorDriver.cs`, `FighterView.cs`, `HitEffects.cs`, `SpecialEffectsView.cs`, `CombatVisualOverlay.cs`, `CombatAudio.cs`, `MatchRunner.cs`, `AutoCaptureScript.cs`.
4. **Sửa 2 lỗi nhỏ và bổ sung test EditMode:**
   - Cập nhật `ArenaCameraMath.ComputePose`: giữ nguyên hoàn toàn vị trí camera của TASK-018 khi cả hai đứng đất; khi có người nhảy, tự động lùi camera vừa đủ và kẹp `camY` để bàn chân người thấp hơn luôn nằm trên vùng thanh nộ cộng thêm 3% chiều cao màn hình, đồng thời đầu người nhảy nằm dưới vùng thanh máu.
   - Thu gọn chiều rộng `CenterBeamLow`, `CenterBeamMid`, `CenterGoldTrim` (và `SideBeam`/`SideGold`) trong `ArenaEnvironmentBuilder.BuildChinesePaiLou` để xà ngang kết thúc gọn ngay tại cột trụ đỏ, mái ngói cong là phần rộng nhất của mỗi gian.
   - Thêm 2 test EditMode mới trong `ArenaVisualAndCameraTests.cs` (và dọn 2 cảnh báo biên dịch cũ ở `ChineseArchMeshFactory.cs` và `ArenaVisualAndCameraTests.cs` về 0 `warning CS`).

**Kết quả từng điều kiện đạt:**
- **Test EditMode:** Đạt — exit code `0`, `195/195` đạt (`0` lỗi, `0` `error CS`, `0` `warning CS`), gồm đủ 2 test mới ở mục 5 (`ArenaCameraMath_NormalJumpAtThreePositions_KeepsGroundedFeetAboveMeterAndJumperHeadBelowHealth` và `ArenaCameraMath_GroundedFighters_MatchesTask018PoseWithin1Cm`).
- **`GamePK.Combat`, `GamePK.Flow` không đổi:** Đạt — `git diff --stat -- game/Assets/_Game/Scripts/Combat game/Assets/_Game/Scripts/Flow` rỗng.
- **Chụp 10 ảnh trên bản build cuối cùng:** Đạt — exit code `0`, đủ 10 ảnh trong `docs/anh_chup/TASK-019/`, đã commit vào Git LFS ở commit `1d0bcb5`.
- **Kiểm tra bằng mắt trên bộ 10 ảnh cuối (`docs/anh_chup/TASK-019/`):**
  - `09_toan_canh.png`: Thấy rõ 8 cột đá lớp gần màu tím xám đậm chia làm 4 cụm ở hai bên cổng bài lâu (bên trái 2 cụm sát cột Hoa Biểu trái và cánh trái cổng; bên phải 2 cụm sát cánh phải cổng và bên phải gần mặt trời). Đỉnh các cột cao nhất nằm ngang tầm mái giữa cổng (dưới thanh máu rất xa). Khoảng trời sau hoành phi vàng của cổng hoàn toàn thoáng. Phía sau qua các khe trống có các cột đá lớp giữa và lớp xa nhạt dần. Chân tất cả các cột núi mờ dần và hòa tan êm vào dải biển mây trắng vàng/tím nhạt, thân đá nhô rõ khỏi mây trên 2/3 chiều cao. Có 3 cây tùng nhỏ màu đen tím mọc trên mép vách đá của 3 cột cao lớp gần (gốc bám vào vách đá, tán vươn ngang ra khoảng trống, không có cây nào lơ lửng trên mây). Xà đỏ gian giữa cổng bài lâu dừng gọn trong hai cột đỏ, không nhô ra ngoài kiểu torii; 3 mái ngói cong xanh đậm là phần rộng nhất mỗi gian.
  - `02_dung_thu.png`: Ở vị trí đứng xuất phát, sau đầu P1 là nền trời hoàng hôn và bóng cột núi lớp xa mờ (không bị cột lớp gần đậm nằm ngay sau đầu); sau đầu P2 là nền trời sáng và núi lớp giữa mờ, hai nhân vật nổi rõ.
  - `05_chem_tren_khong.png`: P1 đang ở trên không vung kiếm, đầu và kiếm của P1 nằm thấp hơn rõ rệt so với thanh máu trên; cả hai bàn chân P2 đứng dưới đất nằm hoàn toàn phía trên chữ `SUPER` và thanh nộ, còn chừa một khoảng sàn đá trống phía dưới chân P2.
  - `07_tuyet_ky.png`: P1 (kể cả kiếm giơ cao) và P2 nằm trọn giữa thanh máu và thanh nộ, màu cel-shading và viền đen nguyên vẹn.
  - `01_tieu_de.png`, `03_chem_manh.png`, `04_quet_thap.png`, `06_bi_trung.png`, `08_hitbox.png`, `10_nhay_sang.png`: Đầy đủ, rõ nét; bảng phòng tập chỉ hiện ở `08_hitbox.png`; P2 nháy sáng ở `10_nhay_sang.png` vẫn giữ màu cam và viền đen.
- **3 lần `-chupanh` liên tiếp < 25 ms:** Đạt — cả 3 lần chậm nhất đều ở mức `8.44–8.58 ms` (< 25 ms).
- **Giới hạn dòng & quy tắc code:** Đạt — mọi file trong `Runtime/` và `Editor/` đều ≤ 400 dòng (dài nhất là `AutoCaptureScript.cs` 399 dòng, `HitEffects.cs` 389 dòng, `ArenaSceneBuilder.cs` 389 dòng); `MatchRunner.cs` 249 dòng (≤ 250); không có dòng dồn nhiều lệnh.
- **Build Windows:** Đạt — exit code `0`.
- **Mục `(chủ dự án)`:** Để trống 2 ô để chủ dự án tự kiểm tra và đánh dấu.

**Exit code và số test:**
- `GamePK.EditorTools.MenuSceneBuilder.BuildAllScenes`: exit code `0` (`0` `warning CS`).
- Test EditMode (`-runTests -testPlatform EditMode`): exit code `0` — **195/195 đạt, 0 lỗi**.

**Nguyên nhân khung chậm và cách đã sửa:**
1. **Nguyên nhân chính gây giật ngẫu nhiên 18–32 ms giữa các lần chạy liên tiếp:** Game chạy với `vSyncCount = 0` và `Application.targetFrameRate = -1` (không giới hạn, ~240 FPS ở chế độ cửa sổ 1920×1080), khiến GPU bị ghim 100% và làm đầy hàng đợi D3D12 DXGI flip-model/Windows DWM (đo thực tế trước khi khóa trần: lần 1 `7.73 ms`, lần 2 `18.55 ms`, lần 3 nhảy lên `27.74 ms` tại `frame 382, buoc 07_tuyet_ky` với `gcDelta=0`). **Cách sửa:** Đặt trần `Application.targetFrameRate = 120` trong `GameSession.ApplyGlobalSettings` khi tắt VSync để ổn định nhịp khung ở ~8.33 ms và giữ dư tải GPU.
2. **Các điểm cấp phát / dựng lại trong gameplay và chụp ảnh:**
   - `SwordTrail.RebuildMesh` gọi `_mesh.Clear()` và `RecalculateBounds()` mỗi khung vung kiếm -> chuyển sang buffer đỉnh/tam giác kích thước cố định cấp phát một lần, cập nhật tại chỗ.
   - `MatchHud` và `MeterHud` ghi đè style/chuỗi UI Toolkit mỗi khung (kể cả khi giá trị không đổi và nhịp nháy `SUPER` ở 240 Hz) -> thêm cache dirty-check chỉ cập nhật khi đổi giá trị và giới hạn tần suất nháy UI ở 20 Hz.
   - `CharacterAnimatorDriver` chỉ gắn xương/curve Humanoid lần đầu khi đổi sang clip mới; `CombatVisualOverlay` và voice clip của `CombatAudio` chưa được làm nóng lúc vào trận -> thêm `WarmupClips()`, `CombatVisualOverlay.Warmup()`, nạp trước voice clip trong `CombatAudio.PreloadAllClips()`, bổ sung làm nóng đầy đủ `SpecialEffectsView` + `HitEffects` (scale vòng sáng > 0) và cache `MoveSet` trong `MatchRunner`.
   - `AutoCaptureScript.CaptureNow` cấp phát và hủy mới `Texture2D` 1920×1080 mỗi ảnh chụp -> tái sử dụng một `Texture2D` RGB24 duy nhất bằng `ReadPixels`.

**Thời gian mỗi khung, 3 lần chạy (trung bình / P99 / chậm nhất / vị trí khung chậm nhất):**
Đo 3 lần liên tiếp ở `1920×1080` (`491` mẫu khung ổn định mỗi lần) trên bản build cuối cùng:
- **Lần 1:** `AvgMs = 8.33 ms` (~120.0 FPS) / `P99Ms = 8.40 ms` / `MaxMs = 8.57 ms` / `MaxAt = frame 540, buoc 09_toan_canh`
- **Lần 2:** `AvgMs = 8.33 ms` (~120.0 FPS) / `P99Ms = 8.37 ms` / `MaxMs = 8.58 ms` / `MaxAt = frame 55, buoc 02_dung_thu`
- **Lần 3:** `AvgMs = 8.33 ms` (~120.0 FPS) / `P99Ms = 8.36 ms` / `MaxMs = 8.44 ms` / `MaxAt = frame 40, buoc 02_dung_thu`

**Exit code chế độ chụp, danh sách ảnh:**
- Cả 3 lần chạy `GamePK.exe -chupanh "C:\Dev\GamePK\docs\anh_chup\TASK-019" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0`: exit code `0`.
- Đủ 10 ảnh trong `docs/anh_chup/TASK-019/` (đã commit ở `1d0bcb5`):
  1. `01_tieu_de.png`
  2. `02_dung_thu.png`
  3. `03_chem_manh.png`
  4. `04_quet_thap.png`
  5. `05_chem_tren_khong.png`
  6. `06_bi_trung.png`
  7. `07_tuyet_ky.png`
  8. `08_hitbox.png`
  9. `09_toan_canh.png`
  10. `10_nhay_sang.png`

**Exit code build:**
- `GamePK.EditorTools.BuildScript.BuildWindows`: exit code `0` (`game/Builds/GamePK.exe`).

**Kết quả `git status` lúc viết báo cáo:**
- Ngay sau commit `1d0bcb5` (`TASK-019: nui da dung dung, tung bam vach, on dinh khung hinh va camera nhay`), toàn bộ thay đổi mã nguồn, scene, asset và 10 ảnh chụp của TASK-019 đã sạch; chỉ còn các file tài liệu của PM chưa commit từ trước (`M KE_HOACH.md`, `M docs/tasks/TASK-018.md`, `?? docs/HUONG_DAN_PM.md`) và chính phiếu `docs/tasks/TASK-019.md` (sẽ commit ở commit báo cáo tiếp theo).

**Vấn đề hoặc đề xuất:**
- Hai mục kiểm tra thủ công `**(chủ dự án)**` được giữ trống để chủ dự án xem bộ ảnh trong `docs/anh_chup/TASK-019/` và chơi thử trực tiếp bản build `game/Builds/GamePK.exe`.
- Các file `KE_HOACH.md`, `docs/tasks/TASK-018.md` và `docs/HUONG_DAN_PM.md` có sẵn sửa đổi từ trước trong working tree của PM nên không được đụng tới hay đưa vào commit của TASK-019.

---

## Nghiệm thu (PM, 12/12/2026)

**Đạt.** Đo trên commit `f3ab15c`.

**Đã kiểm tra, đúng:**
- Chạy lại test EditMode: exit code 0, 195/195 đạt, 0 `error CS`, 0 `warning CS`. Có đủ 2 test mới ở mục 5.
- `Combat/` và `Flow/` không đổi so với `d73ce95`. Kiểm tra tĩnh sạch. Không còn chỗ nào đổi vật liệu nhân vật.
- `git status`: chỉ còn các file tài liệu của PM (`KE_HOACH.md`, `TASK-018.md`, `HUONG_DAN_PM.md`), không có file của anti.
- PM tự chạy `-chupanh` 3 lần liên tiếp trên bản build: exit code 0 cả 3 lần. Trung bình 8,33 / 8,34 / 8,33 ms; P99 8,39 / 8,78 / 8,47 ms; chậm nhất **8,53 / 9,62 / 9,42 ms**. Khung hình rất đều nhờ giới hạn 120 khung/giây.
- `09`, `02`: núi đã thành cột đá dựng đứng cao, nhô khỏi biển mây, ba lớp nhạt dần. Cây tùng mọc trên đỉnh vách, không còn lơ lửng. Sau hoành phi cổng là trời thoáng. Xà cổng dừng ở cột, hết giống torii.
- `05`: P1 nhảy, chân P2 nằm trên thanh nộ, còn chừa một khoảng sàn.
- `07`, `10`: giữ màu cel-shaded và viền đen. `07` vẫn thấy P2 ở mép phải.

**Ghi chú (không chặn):**
- Các cột núi lớp gần cao gần bằng nhau và cùng dáng, nhìn hơi đều như hàng rào. Nếu chủ dự án muốn đẹp hơn thì sau này cho cao thấp chênh nhau nhiều hơn.
- `AutoCaptureScript.cs` 399 dòng, `MatchRunner.cs` 249 dòng: sát giới hạn, phiếu nào sửa tiếp hai file này phải tách trước. Đã đưa vào TASK-020.
- Nợ kỹ thuật có từ trước: các file dài hơn 400 dòng trong `Combat/`, `Flow/`, `Tests/`. Đã đưa vào TASK-020.
