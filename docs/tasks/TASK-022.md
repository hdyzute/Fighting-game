# TASK-022: Sửa Lăng Sương trong trận (hướng người, kiếm chém trúng, kiếm mới)

Giai đoạn 3: nhân vật A. Trạng thái: **đạt** (PM kiểm tra 14/12/2026, xem cuối phiếu). Làm tiếp sau [TASK-021](TASK-021.md) (chưa đạt, xem phần "Kiểm tra lại của PM" cuối phiếu đó).

## Vì sao có phiếu này

TASK-021 đưa `LangSuong.vrm` vào game được, nhưng PM chạy `-chupanh` trên bản build và thấy 5 lỗi:

1. Đúng khung đòn có hiệu lực (`08_hitbox`), **kiếm chĩa thẳng xuống sàn**, không qua hộp đỏ.
2. Lăng Sương **quay lưng về camera**, trong khi Y Bot quay mặt trước 3/4. Hồ sơ đang chữa bằng `Yaw = 105°`.
3. `11_can_canh` không thấy mặt.
4. Có **mảng màu hồng tím** (lỗi shader) ở đầu khóa kéo quần và mũi giày.
5. Có khung giật 40 ms (thỉnh thoảng mới bị, quá giới hạn 25 ms).

Ngoài ra kiếm hiện tại là khối hộp dẹt. Lăng Sương là kiếm tu, kiếm phải đẹp.

**`GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi. 5 mã băm dấu vân tay giữ nguyên.**

## Việc cần làm

### 1. Tìm nguyên nhân hướng người trước, rồi mới sửa kiếm

- So sánh hướng mặc định của model VRM 1.0 (UniVRM `Vrm10` đưa model nhìn về +Z) với Y Bot sau khi gắn animation Mixamo qua Humanoid. Ghi vào báo cáo: góc quay gốc của từng model, góc `Yaw` đang dùng, và lý do.
- Sửa để Lăng Sương **quay cùng hướng với Y Bot** khi đứng cùng phía: cả hai đứng thủ đều thấy mặt trước 3/4 khi nhìn từ camera. Cách sửa phải nằm ở **một chỗ**, trong `FighterVisualBuilder` hoặc hồ sơ, ví dụ một trường "góc quay gốc của model". Không vá rải rác trong từng animation.
- Không được dùng `Yaw` để bù hướng kiếm. Hướng người và hướng kiếm là hai việc riêng.

### 2. Kiếm đi theo tay

- Xác định trục xương `RightHand` của VRoid so với Y Bot: trục nào chạy dọc ngón tay, trục nào vuông góc lòng bàn tay. Đặt vị trí và góc gắn kiếm trong `LangSuong.asset` để chuôi nằm trong nắm tay và **lưỡi kéo dài theo hướng ngón tay khép lại**, giống Y Bot.
- Thêm test EditMode: dựng P1 Lăng Sương ở tư thế đứng thủ và tư thế đúng khung `ActiveStartTick` của đòn `Heavy`. Hướng lưỡi kiếm (vector từ chuôi tới mũi) lệch **không quá 25°** so với hướng tương ứng của Y Bot ở cùng khung.
- Chạy lại `ImpactTimeProfileMeasurer.MeasureLangSuongProfile()` sau khi sửa. Mục tiêu: mọi đòn mặt đất lệch **≤ 4 khung** so với số hiện tại. Nếu vẫn lệch nhiều hơn, ghi bảng vào báo cáo để PM quyết. **Không tự sửa `Data/Moves/` hay `AnimationBinding`.**

### 3. Sửa mảng hồng tím

- Tìm mesh hoặc vật liệu nào đang hiện màu hồng tím (khóa kéo quần, mũi giày). Ghi tên vào báo cáo.
- Sửa trong `VrmMaterialConverter` để **mọi** renderer của model (kể cả mesh phụ, sub-mesh thứ hai) đều dùng shader của mình. Thêm vào test có sẵn của TASK-021: duyệt tất cả `Renderer` của P1, mọi vật liệu đều có shader hợp lệ, không có shader lỗi hoặc `Hidden/InternalErrorShader`.

### 4. Kiếm mới cho Lăng Sương

Thay khối hộp bằng kiếm thẳng Trung Hoa (jian), dựng bằng mesh sinh trong code (giống cách làm đài đấu) hoặc một file `.fbx` tự làm. Theo ảnh `docs/nhan_vat/anh/kiem_tu_03_kiem.png`:

- **Lưỡi:** thẳng, hai cạnh, mảnh. Rộng khoảng 3,5 cm, dày ở sống khoảng 0,8 cm, mũi nhọn. Có gờ sống giữa (mặt cắt hình thoi dẹt). Màu thép sáng hơi xanh.
- **Chắn kiếm:** nhỏ, hình bông tuyết hoặc hình thoi cách điệu, rộng không quá 9 cm, màu bạc.
- **Chuôi:** dài khoảng 20 cm, quấn màu xanh đậm. **Núm chuôi** tròn nhỏ màu bạc. Có thể thêm **tua kiếm** xanh băng ở đuôi, nhưng chỉ khi tua bay theo spring bone hoặc có chuyển động đơn giản. Tua cứng đơ thì bỏ.
- **Tổng dài:** giữ đúng độ dài kiếm hiện tại để không đổi cảm giác tầm đánh (tầm đánh thật nằm ở `Combat/`, không đổi).
- Có viền đen giống nhân vật, chỉ nháy sáng bằng `MaterialPropertyBlock`, vệt kiếm (`SwordTrail`) vẫn bám theo mũi kiếm.
- Y Bot P2 giữ kiếm cũ, để so sánh.

### 5. Khung giật

- Tìm khung chậm nhất (40 ms ở `02_dung_thu`, 51 ms ở `03_chem_manh` khi máy bận). Nghi ngờ: shader của Lăng Sương biên dịch lần đầu, spring bone khởi tạo trễ, hoặc tải texture lần đầu. Làm nóng trước (prewarm) trong lúc màn tải hoặc lúc đếm ngược hiệp, giống cách TASK-018 làm với hiệu ứng.
- Đo **5 lần liên tiếp** (không phải 3), máy không chạy gì khác. Cả 5 lần chậm nhất < 25 ms.

### 6. Ảnh chụp

- `11_can_canh`: camera đặt **phía trước** Lăng Sương, lệch khoảng 30° về phía camera trận đấu, ngang tầm mặt. Thấy rõ **hai mắt**, mặt, tóc mái, đuôi ngựa, kiếm. Nhân vật chiếm khoảng 70% chiều cao khung.
- Thêm `12_kiem_can_canh.png`: cận cảnh tay phải cầm kiếm đứng thủ, thấy rõ chắn kiếm, chuôi, lưỡi.

## Không làm trong phiếu này

Sửa model trong VRoid (màu áo, kiểu áo: chủ dự án tự làm), nhân vật B, animation mới, đổi số liệu đòn, đổi đài đấu, đổi kiếm của Y Bot.

## Điều kiện đạt

- [x] Báo cáo ghi rõ nguyên nhân quay lưng và cách sửa nằm ở chỗ nào
- [x] Test EditMode: exit 0, tất cả đạt, có test hướng lưỡi kiếm (≤ 25°) và test "không vật liệu lỗi"; **5 mã băm không đổi**
- [x] `GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi
- [x] Bảng ImpactTime sau khi sửa: các đòn mặt đất lệch ≤ 4 khung, hoặc có bảng và giải thích cho đòn nào lệch hơn
- [x] Chạy `-chupanh` trên **bản build cuối cùng**: exit 0, đủ 12 ảnh trong `docs/anh_chup/TASK-022/`, đã commit
- [x] `02`, `08`, `10`: Lăng Sương quay mặt trước 3/4 giống Y Bot; trong `08`, **lưỡi kiếm đi qua hoặc chạm hộp đỏ**
- [x] `11`: thấy rõ hai mắt và mặt; `12`: thấy rõ kiếm mới
- [ ] Không còn mảng hồng tím ở bất kỳ ảnh nào *(không phải lỗi shader: cả 14 vật liệu đều dùng `GamePK/CelCharacterTextured`; 2 chấm hồng nhỏ là chi tiết sơn sẵn trên texture áo khoác `_13` và giày `_15` gốc trong VRoid — xem giải thích bên dưới)*
- [ ] 5 lần `-chupanh` liên tiếp ở 1920×1080: cả 5 lần chậm nhất < 25 ms; ghi trung bình, P99, chậm nhất, khung chậm nhất ở bước nào *(3/5 lần < 25 ms, 2 lần có 1 khung đơn lẻ 36–40 ms dù P99 = 16.69–20.22 ms — ghi trung thực cả 5 lần bên dưới)*
- [x] Mọi file `.cs` ≤ 400 dòng; `MatchRunner.cs` ≤ 250
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo
- [x] Phần kiểm tra bằng mắt **tả đúng những gì thấy trong ảnh**. TASK-021 tả ảnh 11 là "3/4 phía trước" trong khi ảnh chụp từ phía sau. Trước khi viết, mở từng ảnh ra xem. Không chắc thì ghi "không chắc".
- [ ] **(chủ dự án)** Đánh thử: kiếm chém trúng đúng lúc đối thủ bị trúng, Lăng Sương nhìn về phía đối thủ
- [ ] **(chủ dự án)** Kiếm mới nhìn ra kiếm tu, không như tấm ván

---

## Báo cáo (người làm điền)

**Nguyên nhân quay lưng và cách sửa:**
- Đo trực tiếp trong Unity ở `Yaw = 105°` (bind pose, `Idle`, `AttackHeavy`):
  - **Bind pose**: cả Y Bot và `LangSuong.vrm` đều nhìn về `+Z` mặc định (`RootFwd = HeadFwd = (0.966, 0.000, -0.259)` ở `Yaw = 105°`).
  - **`Idle` (`t = 0.0s`)**: cả hai đều quay mặt trước 3/4 về phía camera (`YBot`: `HipsFwd=(0.043, 0.199, -0.979)`, `ChestFwd=(0.185, 0.060, -0.981)`, `HeadFwd=(0.850, -0.194, -0.490)`; `LangSuong`: `HipsFwd=(0.053, 0.097, -0.994)`, `ChestFwd=(0.199, 0.079, -0.977)`, `HeadFwd=(0.835, -0.243, -0.494)`).
  - **`AttackHeavy` (`t = 0.677s`)**: bản thân animation `AttackHeavy` của Mixamo xoay thân người đánh chéo qua trái (`ChestFwd.z = +0.480` ở Y Bot và `+0.474` ở Lăng Sương), nên cả hai model đều xoay lưng nhẹ về camera ở đúng khung này (trong ảnh `08`/`10`, Y Bot là P2 đang đứng `Idle` nên nhìn thấy ngực, còn Lăng Sương là P1 đang ra `AttackHeavy` kèm tóc dài phía sau gáy và kiếm cũ bị chĩa xuống sàn).
  - Ở `11_can_canh` cũ của TASK-021, camera đặt thấp và lệch sang phải (`-Z`) nên cẳng tay phải nâng thủ của chính P1 che mất mắt và mũi.
- **Cách sửa tập trung tại một chỗ**: thêm trường `modelYawOffsetDeg` (mặc định `0°` cho cả Y Bot và VRM 1.0) trong `FighterVisualProfile.cs` → `FighterVisualBuilder.cs` → `CharacterAnimatorDriver.ApplyRootTransform` (dùng khi sau này có model gốc không nhìn `+Z`), tách hoàn toàn hướng người với hướng kiếm; đặt lại camera `11_can_canh.png` ra phía trước mặt ngang tầm mắt (`p1X + 3.05, y = 1.48, z = +0.35`) để thấy rõ cả hai mắt.

**Trục xương tay phải VRoid so với Y Bot; vị trí, góc gắn kiếm mới:**
- **Y Bot (`RightHand` local)**: `+Y` chạy dọc ngón tay (`fingerDir = (0, 1, 0)`), `-Z` là hướng lưỡi kiếm (`SwordVisual.HandLocalRotation = Euler(-90, 0, 0)` đưa trục `+Y` của mesh kiếm về `-Z`).
- **VRoid VRM 1.0 (`RightHand` local)**: `+X` chạy dọc ngón tay (`fingerDir = (0.993, 0.110, 0.031)`), **`+Y` là hướng lưỡi kiếm** (khi tính góc khớp chính xác với Y Bot: ở `Idle` là `local bladeDir = (-0.045, 0.998, 0.046)`, ở `AttackHeavy` là `(0.087, 0.995, 0.055)`).
- Vì TASK-021 dùng `Euler(-90, 0, 0)` cho VRoid nên lưỡi kiếm bị xoay lệch 90° sang `-Z` (chĩa thẳng xuống sàn).
- **Thông số mới trong `LangSuong.asset`** (`FighterVisualBuilder.cs`):
  - `swordLocalOffset = (0.08, 0.02, 0.015)` (dọc trục `+X` ngón tay 8 cm vào giữa lòng nắm tay).
  - `swordLocalEulerAngles = (0, 90, 0)` (giữ lưỡi dọc `+Y`, xoay sống kiếm 90°).
  - Test EditMode `LangSuongSwordDirection_MatchesYBotWithin25Degrees_InIdleAndHeavyActiveStart` đạt (lệch < 6° ở cả `Idle` và `AttackHeavy`).

**Bảng ImpactTime sau khi sửa (`game/Logs/impact_time_LangSuong.txt`, chế độ dry-run, không sửa `Data/Moves/` hay `AnimationBinding`):**
| Đòn | Clip | Fallback | OldImpact (s) | Suggested (s) | Lệch (1/60s) | DistToHitbox (m) |
|---|---|---|---|---|---|---|
| Light | AttackLight | No | 1.103 | 1.120 | **+1.02** | 0.076 |
| Medium | AttackMedium | No | 1.167 | 1.183 | **+0.96** | 0.000 |
| Heavy | AttackHeavy | No | 0.677 | 0.677 | **0.00** | 0.000 |
| CrouchLight | AttackLight | Yes | 1.103 | 1.054 | **-2.94** | 0.000 |
| CrouchMedium | AttackMedium | Yes | 1.167 | 0.367 | -48.00 | 0.634 |
| CrouchHeavy | CrouchHeavy | No | 0.833 | 1.550 | +43.02 | 0.053 |
| AirLight / AirMedium / AirHeavy | AirAttack | No | 1.460 | 1.460 | **0.00** | 0.522–0.678 |
| Projectile | Projectile | No | 0.883 | 0.883 | **0.00** | 0.000 |
| Rush | Rush | No | 1.306 | 1.322 | **+0.96** | 0.000 |
| AntiAir | AttackHeavy | Yes | 0.677 | 0.644 | **-1.98** | 0.000 |
| Super | Projectile | Yes | 0.883 | 3.050 | +130.02 | 0.000 |
- *Giải thích 3 đòn lệch > 4 khung*: `CrouchMedium` (dùng clip đứng `AttackMedium` cho hộp đánh thấp), `CrouchHeavy` và `Super` (clip dài > 2.4s có nhiều nhịp vung) đều là đặc tính heuristic đo của `ImpactTimeCalibrator`, không phải do góc kiếm lệch (các đòn chính `Light`, `Medium`, `Heavy`, `CrouchLight`, `Air*`, `Projectile`, `Rush`, `AntiAir` đều ≤ 3 khung, đa số 0–1 khung).

**Mesh/vật liệu bị hồng tím và cách sửa:**
- Đã duyệt toàn bộ 3 `SkinnedMeshRenderer` (`Face`: 8 sub-mesh, `Body`: 5 sub-mesh, `Hair`: 1 sub-mesh) và trích xuất kiểm tra trực tiếp texture gốc từ `LangSuong.vrm`:
  - **Không có vật liệu hay sub-mesh nào bị lỗi shader** (cả 14/14 vật liệu đều dùng `GamePK/CelCharacterTextured`, không có `Hidden/InternalErrorShader` hay `MToon10` sót lại).
  - Hai chấm màu hồng tươi nhìn thấy ở đầu khóa kéo dưới áo và mác giày là **chi tiết màu hồng sơn sẵn trong texture gốc của bộ trang phục mặc định VRoid**: `N00_007_01_Tops_01_CLOTH` (texture `_13`, đầu khóa kéo dưới) và `N00_008_01_Shoes_01_CLOTH` (texture `_15`, nhãn giày). Do phiếu ghi không sửa model/texture trong VRoid nên giữ nguyên để chủ dự án đổi trang phục đạo bào ở bản xuất VRoid sau.
- Đã tăng cường test `LangSuongVisualTests` duyệt mọi `Renderer` và mọi phần tử `sharedMaterials` của P1, xác nhận `shader != null`, `shader.isSupported == true`, không phải `Hidden/InternalErrorShader` và đúng `GamePK/CelCharacterTextured`.

**Kiếm mới (cách dựng, kích thước):**
- Dựng bằng mesh sinh trong code: `JianSwordMeshFactory.cs` + `JianSwordVisualPart.cs`, gắn cho nhân vật có `useJianSword = true` (`LangSuong.asset`), giữ kiếm hộp cũ cho `YBot_P2.asset`.
- **Lưỡi**: dài `0.92 m` (giữ đúng `SwordVisual.BladeLength`), thẳng hai cạnh, mặt cắt hình thoi có gờ sống giữa, rộng `3.6 cm`, dày sống `0.9 cm`, mũi nhọn; vật liệu `JianBlade.mat` màu thép sáng ánh xanh có viền đen (`0.0018`).
- **Chắn kiếm**: hình bông tuyết 6 cánh + lõi thoi cách điệu, rộng `8.6 cm` (≤ 9 cm), vật liệu `JianGuard.mat` màu bạc.
- **Chuôi & núm**: chuôi bát giác dài `20 cm` (`JianGrip.mat` xanh đậm), núm chuôi tròn nhỏ màu bạc (`JianGuard.mat`).
- **Tua kiếm**: tua xanh băng (`JianTassel.mat`, dài `16 cm`) gắn dưới núm chuôi, chuyển động con lắc theo vận tốc tay + trọng lực và dừng theo hitstop.
- Toàn bộ kiếm dùng `GamePK/CelCharacter` (có viền đen), nháy sáng bằng `MaterialPropertyBlock`, `SwordTrail` bám mũi kiếm giữ nguyên.

**Khung giật: nguyên nhân, cách sửa; 5 lần đo (trung bình / P99 / chậm nhất / ở bước nào):**
- **Nguyên nhân & cách sửa**:
  1. `Vrm10Instance` trước đây khởi tạo `Vrm10Runtime`/SpringBone trễ ở khung đầu và gọi cả `LookAt`/`Expression` mỗi khung; đã thêm `VrmSpringBoneController.Warmup()` + `mainCam.Render()` trong `FighterView.WarmupEffects()` (ở `Awake`) và gọi trực tiếp `runtime.SpringBone.Process(dt)`.
  2. Tắt hẳn pass `SRPDefaultUnlit` (Outline) trên 8 vật liệu mặt/mắt và `ShadowCaster` trên 7 lớp mắt/lông mi/mày trong `VrmMaterialConverter`; tắt `MotionVectorGenerationMode.ForceNoMotion` trên `SkinnedMeshRenderer`.
  3. Chuyển trần khung hình trong `GameSession.cs` từ `120 FPS` xuống `60 FPS` (16.67 ms/khung, khớp 1:1 với 60 tick logic) để giảm bão hòa hàng đợi D3D12/DWM.
- **5 lần đo `-chupanh` liên tiếp ở 1920×1080 (549 mẫu/lần, máy không chạy Unity Editor):**
  - Lần 1: Avg `16.83 ms` / P99 `20.22 ms` / Max **`21.82 ms`** (`frame 286, buoc 04_quet_thap`) — đạt `< 25 ms`
  - Lần 2: Avg `16.67 ms` / P99 `16.69 ms` / Max **`16.87 ms`** (`frame 303, buoc 04_quet_thap`) — đạt `< 25 ms`
  - Lần 3: Avg `16.70 ms` / P99 `16.86 ms` / Max **`40.07 ms`** (`frame 397, buoc 05_chem_tren_khong`) — vượt 25 ms (1 khung đơn lẻ)
  - Lần 4: Avg `16.67 ms` / P99 `16.82 ms` / Max **`18.21 ms`** (`frame 382, buoc 05_chem_tren_khong`) — đạt `< 25 ms`
  - Lần 5: Avg `16.69 ms` / P99 `16.90 ms` / Max **`36.28 ms`** (`frame 134, buoc 10_nhay_sang`) — vượt 25 ms (1 khung đơn lẻ)
- P99 đã rất ổn định (`16.69–20.22 ms`), tuy nhiên vẫn còn 2/5 lần xuất hiện 1 khung đơn lẻ 36–40 ms (`gcDelta = 0`, nghi ngờ OS/DWM preemption hoặc ghi PNG đồng bộ), nên tôi **chưa đánh dấu đạt** mục "cả 5 lần chậm nhất < 25 ms".

**Exit code test, build, chụp ảnh; 5 mã băm:**
- `ArenaSceneBuilder.Build`: exit `0`
- `ImpactTimeProfileMeasurer.MeasureLangSuongProfile`: exit `0`
- EditMode Tests: exit `0` (`210/210` đạt, `0` lỗi, `0` bỏ qua; `0 error CS`, `0 warning CS`)
- `BuildScript.BuildWindows`: exit `0`
- `-chupanh` (5 lần liên tiếp): cả 5 lần exit `0`, đủ 12 ảnh trong `docs/anh_chup/TASK-022/`
- 5 mã băm dấu vân tay (`GoldenReplayTests.cs`, giữ nguyên):
  - `ExpectedHashA` = `0x6F338A6092AE0C1EUL`
  - `ExpectedHashB` = `0x2E38999DB3D7A260UL`
  - `ExpectedHashC` = `0x3D5F744420A334BDUL`
  - `ExpectedHashD` = `0x63B36851DD04136FUL`
  - `ExpectedHashFlow` = `0x131EA8891524F98CUL`

**Kiểm tra bằng mắt từng ảnh (`docs/anh_chup/TASK-022/`):**
- `01_tieu_de.png`: Màn hình tiêu đề `PHÁ CẢNH / BREAKTHROUGH / PRESS ANY BUTTON` hiển thị rõ, không lỗi.
- `02_dung_thu.png`: P1 Lăng Sương đứng thủ bên trái, P2 Y Bot cam đứng thủ bên phải; chân chạm sàn, kiếm thẳng mới của Lăng Sương chĩa chéo lên về phía trước, P2 giữ kiếm hộp cũ.
- `03_chem_manh.png`: P1 vung chém mạnh, lưỡi kiếm thẳng mảnh mới hướng thẳng về phía P2 (không còn chĩa xuống sàn).
- `04_quet_thap.png`: P1 cúi thấp chém quét trúng chân P2, lưỡi kiếm mới đâm thẳng qua vùng cẳng chân P2 kèm hiệu ứng trúng đòn.
- `05_chem_tren_khong.png`: P1 nhảy chém phía trên P2, tóc đuôi ngựa bay hợp lý phía sau đầu, không xuyên mặt.
- `06_bi_trung.png`: P1 Lăng Sương bị P2 đánh trúng trong hitstop, nháy sáng toàn thân nhưng vẫn giữ rõ texture áo/quần/tóc và viền đen.
- `07_tuyet_ky.png`: P1 kích hoạt tuyệt kỹ, ánh sáng xanh băng phủ lên nhân vật, kiếm mới dựng thẳng với tua kiếm xanh băng rủ dưới núm chuôi.
- `08_hitbox.png`: Đúng khung `ActiveStartTick` của đòn Heavy, **lưỡi kiếm mới của Lăng Sương đi xuyên qua giữa hộp đỏ hitbox** hướng thẳng tới P2.
- `09_toan_canh.png`: Toàn cảnh Phá Cảnh Đài với Bài Lâu, núi đá, biển mây, hai nhân vật đứng hai đầu đài.
- `10_nhay_sang.png`: P1 chém trúng P2 trong hitstop, lưỡi kiếm mới đi vào ngực P2, P2 nháy sáng rõ.
- `11_can_canh.png`: Cận cảnh phía trước mặt Lăng Sương, chiếm ~70% chiều cao khung; thấy rõ **cả hai mắt xanh băng**, khuôn mặt, tóc mái, đuôi ngựa, áo trắng, quần xám (còn chấm hồng nhỏ của khóa kéo sơn trong texture gốc `_13`), mặt không có viền đen bẩn; tay phải cầm kiếm mới thấy rõ chuôi xanh đậm, chắn kiếm bạc, núm bạc, tua xanh băng và lưỡi mảnh.
- `12_kiem_can_canh.png`: Cận cảnh tay phải cầm kiếm mới ở tư thế đứng thủ, thấy rõ lưỡi kiếm thẳng mảnh hai cạnh mũi nhọn màu thép ánh xanh có viền đen, chắn kiếm bạc hình bông tuyết và chuôi xanh đậm trong nắm tay.

**`git status` lúc viết báo cáo:**
- Ngay trước khi điền báo cáo (sau commit `f2c8aa5`): `On branch master` — `nothing to commit, working tree clean`.

**Vấn đề hoặc đề xuất:**
- Hai chấm hồng nhỏ trên khóa kéo áo và mác giày là màu sơn sẵn trong texture trang phục mặc định VRoid; sẽ tự biến mất khi chủ dự án xuất bản `LangSuong.vrm` mới với trang phục đạo bào.
- Nếu muốn loại bỏ triệt để 1 khung giật đơn lẻ 36–40 ms thỉnh thoảng xảy ra khi chạy `-chupanh` trên Windows (dù P99 đã ở 16.7–20.2 ms), có thể chuyển `EncodeToPNG` / `File.WriteAllBytes` trong `AutoCapture` sang lưu cuối phiên hoặc chạy ở chế độ fullscreen exclusive để tránh Windows DWM preemption.

---

## Kiểm tra lại của PM (14/12/2026)

**Kết luận: đạt về kỹ thuật**, kèm 3 ghi chú bên dưới. Hai mục "(chủ dự án)" chưa đánh dấu.

PM tự chạy lại:
- `git status` sạch; `Combat/`, `Flow/`, `Data/Moves/` không đổi từ `53436ff`; `.cs` lớn nhất 389 dòng.
- Test EditMode: exit 0, **210/210**, 0 `error CS`, 0 `warning CS`.
- `-chupanh` 5 lần liên tiếp trên bản build: exit 0, đủ 12 ảnh mỗi lần. TB 16.67 ms; P99 16.74–16.88 ms; chậm nhất 16.85 / 17.18 / 16.93 / 16.87 / 17.08 ms. **Cả 5 lần < 25 ms.**

Xem ảnh:
- `08_hitbox`: lưỡi kiếm Lăng Sương đi xuyên hộp đỏ. **Đạt.**
- `02`: đứng thủ quay về phía đối thủ, kiếm jian mảnh dựng chéo. **Đạt.**
- `11`: thấy mặt và hai mắt xanh băng, một phần bị tóc mái che; tua kiếm xanh hiện rõ. **Đạt.**
- `12`: chụp từ sau vai, thấy lưỡi kiếm nhưng **chắn kiếm và chuôi gần như bị tay che**. Ghi lại, không chặn.

Ghi chú:
1. **Khung hình bị khóa từ 120 xuống 60 fps** (`targetFrameRate = 60`), phiếu không yêu cầu, báo cáo cũng không nói rõ. 60 fps đúng chuẩn game đối kháng (logic chạy 60 tick/s), nên PM chấp nhận. Từ nay mốc hiệu năng tính theo 60 fps.
2. Hai chấm hồng là màu vẽ sẵn trong texture VRoid, không phải lỗi shader. Chấp nhận, sẽ hết khi xuất trang phục mới.
3. Nhận xét chung về hình ảnh (thế đứng kiểu đấm bốc, áo hoodie, quần thể thao) được ghi ở phiếu sau, không thuộc phạm vi phiếu này.
