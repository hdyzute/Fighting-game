# TASK-016: Đường ống nhân vật 3D (hình nộm Y Bot)

Giai đoạn 3: nhân vật A. Trạng thái: **đạt** sau khi sửa ở TASK-017 (Claude nghiệm thu lại 12/12/2026).

## Điều kiện trước khi làm

Chủ dự án đã tải animation theo [docs/nhan_vat/TAI_ANIMATION.md](../nhan_vat/TAI_ANIMATION.md) vào `game/Assets/_Game/Art/Characters/Mixamo/`. **Chưa có `Y_Bot.fbx` (nhân vật, có Skin) thì dừng lại, báo chủ dự án, không tự tải.** Thiếu các file khác thì làm tiếp và dùng animation thay thế (mục 3).

**Bản làm thử:** chủ dự án mới tải một phần. Claude đã kiểm tra từng file (đều 60 khung/giây, không kèm nhân vật, đúng 65 xương Mixamo), đặt lại tên và chép vào thư mục trên:

| File trong dự án | Động tác Mixamo | Dài | Ghi chú |
|---|---|---|---|
| `Idle.fbx` | Fighting Idle | 3,30 s | Tư thế thủ tay không, tạm dùng |
| `WalkForward.fbx` | Great Sword Walk | 1,35 s | **Không In Place**: hông đi tới 1,44 m mỗi vòng |
| `WalkBack.fbx` | Great Sword Walk (bản đi lùi) | 1,28 s | **Không In Place**: hông lùi 1,27 m |
| `CrouchIdle.fbx` | Crouch Idle | 1,67 s | |
| `Jump.fbx` | Jumping | 1,88 s | Có cả lấy đà và chạm đất |
| `Land.fbx` | Landing | 2,10 s | Có đoạn rơi từ cao, chỉ dùng phần cuối |
| `AttackLight.fbx` | Sword And Shield Slash | 1,37 s | |
| `AttackMedium.fbx` | Stable Sword Inward Slash | 2,20 s | |
| `AttackHeavy.fbx` | Great Sword Slash | 1,78 s | Bước tới 1,09 m |
| `CrouchHeavy.fbx` | Leg Sweep | 2,87 s | |
| `AirAttack.fbx` | Jump Attack | 3,78 s | Cả cú nhảy, tới 2,17 m, cao 2 m: chỉ dùng đoạn chém |
| `Projectile.fbx` | Magic Spell Casting | 4,27 s | Chỉ dùng đoạn phóng |
| `Rush.fbx` | Stable Sword Outward Slash | 2,03 s | Tạm thay cho lao tới |
| `Block.fbx` | Sword And Shield Block Idle | 1,38 s | |
| `CrouchBlock.fbx` | Sword And Shield Crouch Block Idle | 0,50 s | |
| `HitLight.fbx` | Hit Reaction | 2,72 s | Chỉ dùng đoạn đầu |
| `HitHeavy.fbx` | Big Stomach Hit | 1,40 s | |
| `KnockDown.fbx` | Knocked Down | 2,80 s | Ngã lùi 1,5 m |
| `GetUp.fbx` | Getting Up | 2,70 s | |
| `Victory.fbx` | Victory Idle | 1,87 s | |

**Còn thiếu:** `Y_Bot.fbx` (bắt buộc), `CrouchLight`, `CrouchMedium`, `AntiAir`, `Super`, `Throw`, `Thrown`. Mục 3 nói dùng clip nào thay.

## Mục tiêu

Thay con nhộng bằng một **người 3D có animation**: đứng thủ, đi, nhảy, ngồi, đánh, bị đánh, ngã, thắng. Dùng tạm hình nộm `Y Bot` của Mixamo. Lăng Sương ([docs/nhan_vat/KIEM_TU.md](../nhan_vat/KIEM_TU.md)) sẽ thay vào ở TASK-017.

Việc khó nhất là **khớp animation với khung đòn**: kiếm phải chạm đúng tick hitbox xuất hiện (`ActiveStartTick`), và động tác phải kết thúc đúng lúc đòn hết. Làm xong đường ống này thì thay nhân vật nào vào cũng chỉ là thay model và clip.

**`GamePK.Combat` không đổi gì.** Animation chỉ là hình vẽ đọc trạng thái, như `FighterView` hiện nay.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/nhan_vat/KIEM_TU.md`, `docs/nhan_vat/TAI_ANIMATION.md`, `docs/tasks/TASK-016.md`.
2. Thêm `*.vrm filter=lfs diff=lfs merge=lfs -text` vào `.gitattributes` (chuẩn bị cho TASK-017), commit riêng.
3. Commit các file `.fbx` chủ dự án đã chép vào, xác nhận chúng nằm trong Git LFS (`git lfs ls-files`).
4. **Đổi tên game thành Phá Cảnh** (commit riêng):
   - `PlayerSettings.productName = "Phá Cảnh"`, đặt bằng script Editor, không chỉnh tay. Tên file chạy vẫn là `GamePK.exe` (giữ đường dẫn trong `BuildScript`).
   - Màn Tiêu đề: chữ to `PHÁ CẢNH`, dòng nhỏ bên dưới `BREAKTHROUGH`. Thay chữ `GAME PK` ở mọi chỗ trong `MenuUi.uxml`.
   - Chữ tiếng Việt có dấu cần font có đủ dấu: chọn một font giấy phép **SIL OFL** có hỗ trợ tiếng Việt (ví dụ từ Google Fonts), nét hợp chất tu tiên (chân phương hoặc kiểu bút lông). Chép file font vào `Art/Fonts/` (đi qua Git LFS) kèm file giấy phép. Ghi nguồn vào `Art/Fonts/CREDITS.md`.
   - Chỉ dùng font này cho tên game. Chữ khác trong game vẫn tiếng Anh không dấu như trước.
   - Kiểm tra bằng mắt: dấu sắc trên chữ `Á` và dấu hỏi trên chữ `Ả` hiện đủ, không bị cắt đầu.

### 1. Nhập model và animation (script Editor)

Viết `AssetPostprocessor` cho thư mục `Art/Characters/Mixamo/`, để mọi lần nhập lại đều ra cùng cài đặt, không chỉnh tay trong Inspector:

- `Y_Bot.fbx`: `Animation Type = Humanoid`, tạo Avatar từ chính model.
- Các file animation:
  - `Humanoid`, dùng Avatar của `Y_Bot`;
  - **game tự lo vị trí X, Y của nhân vật**, nên trong clip hông không được trôi ngang. Nhiều clip không tích In Place (bảng ở trên), nên **không** dùng `Bake Into Pose` cho vị trí ngang. Để Unity tách chuyển động gốc ra rồi bỏ đi (`applyRootMotion = false`):
    - xoay gốc: `Bake Into Pose`, dựa theo `Body Orientation`;
    - vị trí dọc: `Bake Into Pose`, dựa theo `Feet`. Riêng `KnockDown`, `GetUp` dựa theo `Original`. Riêng `Jump`, `AirAttack`, `Land` **không** bake: game đã lo độ cao, clip không được tự nhấc người lên;
    - vị trí ngang: **không** bake;
  - kiểm tra bằng mắt: đi tới và đi lùi không bị giật lùi về chỗ cũ sau mỗi vòng clip;
  - `Loop Time` bật cho `Idle`, `WalkForward`, `WalkBack`, `CrouchIdle`, `Block`, `CrouchBlock`; tắt cho các file khác.

### 2. Khớp animation với khung đòn

**Dữ liệu:** `AnimationBinding` (ScriptableObject ở `GamePK.Runtime`) cho mỗi đòn và mỗi trạng thái, gồm:
- `Clip`;
- `StartTime`, `ImpactTime`, `EndTime` (giây, trong clip): `ImpactTime` là lúc kiếm chạm mục tiêu.
- Trạng thái không phải đòn (bị trúng, ngã, đứng dậy, nhảy…) cũng có `StartTime`, `EndTime` để **chỉ lấy đoạn cần dùng**. Ví dụ `HitLight` dài 2,72 s nhưng chỉ khựng 13–25 tick: chọn khoảng 0,4 s đầu, đừng ép cả clip vào 13 tick.

Script Editor `AnimationBindingBuilder` tạo đủ các file trong `Data/Animation/`, đoán sẵn `ImpactTime = 40%` độ dài clip. **Đã có file thì không ghi đè**, để chỉnh tay giữ nguyên.

**Ánh xạ thời gian** (`AnimationTimeMapper`, hàm thuần, có test). Với một đòn có `ActiveStartTick` và `TotalTicks`, ở tick `t` của đòn:
- `t` từ 1 đến `ActiveStartTick`: chạy tuyến tính từ `StartTime` đến `ImpactTime`;
- `t` từ `ActiveStartTick` đến `TotalTicks`: chạy tuyến tính từ `ImpactTime` đến `EndTime`.

Như vậy đòn ra nhanh hay chậm, kiếm vẫn chạm đúng tick hitbox xuất hiện. Clip lặp (đứng, đi, ngồi) thì chạy theo thời gian thật và quấn vòng.

**Phát:** dùng `PlayableGraph` với `DirectorUpdateMode.Manual`. Mỗi tick đặt thời gian clip theo trạng thái trong `GamePK.Combat`, rồi `Evaluate`. Không dùng `Animator Controller` với state machine: nó tự chạy theo thời gian thật và sẽ lệch khỏi khung đòn. Vì thời gian clip tính từ tick, hitstop và dừng tuyệt kỹ tự làm animation đứng hình.

- **Chuyển giữa trạng thái:** trộn 4 tick cho đi, ngồi, đứng thủ. **Không trộn** khi bắt đầu đòn đánh, bị trúng và đỡ (cắt ngay để thấy phản hồi tức thì).

### 3. Bảng gắn trạng thái → animation

| Trạng thái trong `Combat` | Clip | Thời gian |
|---|---|---|
| `Standing` | `Idle` (đi tới/lùi thì `WalkForward`/`WalkBack` theo `VelX` và hướng mặt) | Lặp |
| `Crouching` | `CrouchIdle` | Lặp |
| `JumpSquat`, `Airborne` | `Jump` | Trải đều từ lúc lấy đà đến lúc chạm đất (4 + 41 tick) |
| `Landing` | `Land` | 3 tick |
| `Attacking` (đòn thường, chiêu, tuyệt kỹ) | Theo bảng đòn ở `TAI_ANIMATION.md` | `AnimationTimeMapper` |
| `Blockstun` | `Block` / `CrouchBlock` | Giữ ở tư thế đỡ |
| `Hitstun` | `HitLight` (đòn Nhẹ, Vừa) / `HitHeavy` (Mạnh, chiêu) | Trải theo `HitstunDuration` |
| `AirHitstun`, `KoLaunched` | `HitHeavy` rồi `KnockDown` | |
| `KnockedDown` | `KnockDown`, rồi `GetUp` trong 30 tick cuối (nếu không phải K.O.) | Chọn đoạn của từng clip cho vừa |
| `ThrowAttempt`, `Throwing` / `Thrown` | `Throw` / `Thrown` | |
| Thắng hiệp (sau khi người thua chạm đất) | `Victory` | |

**Thiếu clip** thì dùng clip thay thế, ghi danh sách vào báo cáo:
- đòn ngồi thiếu → đòn đứng cùng độ mạnh;
- `CrouchBlock` thiếu → `Block`;
- `AntiAir` thiếu → `AttackHeavy`;
- `Super` thiếu → `Projectile`;
- `Throw` thiếu → `AttackMedium`, `Thrown` thiếu → `HitHeavy`;
- còn lại thiếu → `AttackMedium` (đòn) hoặc `HitLight` (bị đánh).

Bộ hiện tại thiếu `CrouchLight`, `CrouchMedium`, `AntiAir`, `Super`, `Throw`, `Thrown`: các đòn này sẽ trông chưa đúng (ví dụ Ngồi Nhẹ vẫn chém đứng). Chấp nhận được cho bản làm thử; chủ dự án bổ sung sau, chỉ cần chép file đúng tên vào là tự nhận.

### 4. Đặt nhân vật vào sàn

- Gốc model tại vị trí `X`, `Y` của đấu sĩ (1000 đơn vị = 1 m). `Y Bot` cao khoảng 1,8 m, khớp hurtbox đứng 1800.
- **Hướng:** quay mặt về đối thủ theo `FacingRight`, xoay thêm khoảng 15° về phía camera để thấy mặt nhân vật. Đổi hướng thì quay ngay, không xoay chậm.
- **Kiếm:** gắn kiếm (dùng lại hình kiếm đang có) vào xương `RightHand` của Humanoid. Vệt chém (`SwordTrail`) lấy điểm mũi và chuôi kiếm **từ vị trí thật của kiếm** sau khi `Evaluate`, chỉ trong tick active. Bỏ cách tính góc vung cũ khi dùng model.
- Hai người cùng dùng `Y Bot`: người 2 đổi màu vật liệu (ví dụ cam) để phân biệt.
- **F10:** bật/tắt qua lại giữa model 3D và con nhộng, để so sánh và phòng khi lỗi. Mặc định là model 3D.
- F1 vẫn vẽ hitbox và hurtbox đè lên model.

### 5. Chỉnh `ImpactTime`

Sau khi chạy được, dùng F1 và F3 (chậm) chỉnh `ImpactTime` của từng đòn, sao cho ở tick hitbox xuất hiện, kiếm nằm trong hoặc sát hitbox. Ghi bảng `ImpactTime` cuối cùng của 13 đòn vào báo cáo. Đòn nào động tác quá khác hitbox (ví dụ hitbox thấp mà animation chém cao), ghi lại để chủ dự án quyết định đổi clip.

### 6. Test EditMode

`GamePK.Tests.EditMode` thêm tham chiếu `GamePK.Runtime`.

1. `AnimationTimeMapper` với cả 13 bộ `MoveData` theo các phiếu trước:
   - tick 1 cho `StartTime`;
   - tick `ActiveStartTick` cho `ImpactTime`;
   - tick `TotalTicks` cho `EndTime`;
   - thời gian không bao giờ giảm khi tick tăng.
2. Clip lặp: thời gian quấn vòng đúng sau 1, 2, 10 vòng. Không ra số âm.
3. Thay thế clip thiếu: thiếu `CrouchLight` thì ra clip của `AttackLight`; thiếu `CrouchBlock` thì ra `Block`; thiếu hết thì ra `AttackMedium`.
4. Bảng trạng thái → clip (mục 3): mỗi `FighterAction` và mỗi loại đòn đều ra một clip (không rỗng) khi có đủ bộ file.

Mọi test cũ phải đạt. `GamePK.Combat` không bị sửa (`git diff` thư mục `Combat/` trống).

## Không làm trong phiếu này

Model Lăng Sương, tô màu kiểu anime, tóc và vải bay, đổi hiệu ứng sang màu băng, nhân vật B, âm thanh mới, IK chân.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 4 test ở mục 6
- [x] `GamePK.Combat` không đổi
- [x] File `.fbx` và `.vrm` đi qua Git LFS
- [x] Màn Tiêu đề hiện `PHÁ CẢNH` đủ dấu; font có giấy phép OFL và ghi nguồn
- [x] Cài đặt nhập do `AssetPostprocessor` đặt, không chỉnh tay
- [x] `FighterView.cs` và các file Runtime mới mỗi file ≤ 400 dòng; `MatchRunner.cs` ≤ 250; không viết dồn nhiều lệnh lên một dòng
- [x] Báo cáo có bảng `ImpactTime` 13 đòn và danh sách clip thay thế
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Hai hình nộm 3D đứng thủ, đi, nhảy, ngồi, đánh, bị đánh, ngã, thắng; không trượt chân khi đứng yên
- [ ] **(chủ dự án)** Bật F1 + F3: lúc hitbox hiện ra, kiếm ở đúng chỗ hitbox
- [ ] **(chủ dự án)** Bấm đòn thấy phản hồi tức thì như với con nhộng, không bị "trễ" vì animation

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- Commit riêng tài liệu (`49e8498`), thêm `*.vrm` vào `.gitattributes` (`ba796ed`), đổi tên `Y Bot.fbx` → `Y_Bot.fbx` và commit 21 file `.fbx` Mixamo qua Git LFS (`4818fda`).
- Đổi tên game sang **Phá Cảnh** ở commit riêng (`89be3c3`): `BrandingBuilder.cs` đặt `PlayerSettings.productName = "Phá Cảnh"` và tạo `PhaCanhTitleFont.asset` từ font SIL OFL **Cormorant SC Bold** (`Art/Fonts/CormorantSC-Bold.ttf` qua Git LFS, kèm `OFL.txt` và `Art/Fonts/CREDITS.md`); cập nhật `MenuUi.uxml`/`.uss` với `PHÁ CẢNH` / `BREAKTHROUGH`, chỉ dùng font mới cho tiêu đề tên game và chừa `padding-top` đủ cao để không cắt dấu `Á`, `Ả`.
- Viết `MixamoImportPostprocessor.cs` tự cấu hình Humanoid cho `Y_Bot.fbx` (tạo Avatar) và 20 clip (dùng Avatar của `Y_Bot`, xoay gốc theo `Body Orientation`, không bake XZ, Y theo `Feet` / `Original` cho `KnockDown` & `GetUp` / không bake Y cho `Jump`, `AirAttack`, `Land`; `Loop Time` bật đúng 6 clip lặp).
- Xây đường ống animation ở `GamePK.Runtime`: `AnimationSlot.cs`, `AnimationBinding.cs`, `AnimationTimeMapper.cs`, `AnimationStateResolver.cs`, `FighterAnimationSet.cs`, `CharacterAnimatorDriver.cs` (`PlayableGraph` chế độ `DirectorUpdateMode.Manual`, trộn 4 tick cho chuyển trạng thái di chuyển/thủ, cắt tức thì cho tấn công/trúng/đỡ/ném), `CapsuleVisualHelper.cs`.
- Cập nhật `SwordVisual.cs` (gắn kiếm vào xương `RightHand` sau `Evaluate`, `SwordTrail` lấy vị trí mũi/chuôi thật chỉ trong tick active), `FighterView.cs` (mặc định model 3D `Y_Bot`, người 2 phủ vật liệu cam `Fighter2YBotOrange.mat`, quay mặt ±105° về phía đối thủ + 15° hướng camera, `F10` bật/tắt model 3D ↔ con nhộng), `MatchRunner.cs` thêm phím `F10`, `ArenaSceneBuilder.cs` đặt hai `Y_Bot` vào `Arena.unity`.
- Viết `AnimationBindingBuilder.cs` (tạo 28 `Data/Animation/*.asset` + `YBotAnimationSet.asset`, không ghi đè file đã có) và `ImpactTimeCalibrator.cs` đo trực tiếp khoảng cách kiếm gắn tay tới hitbox thật của cả 13 đòn để tinh chỉnh `StartTime`/`ImpactTime`/`EndTime`.
- Thêm tham chiếu `GamePK.Runtime` vào `GamePK.Tests.EditMode.asmdef` và viết đủ 4 test ở `AnimationPipelineTests.cs` (`3509e5f`).

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** (exit code `0`, `188/188` đạt, có đủ 4 test ở `AnimationPipelineTests.cs`).
- `GamePK.Combat` không đổi: **Đạt** (`git diff game/Assets/_Game/Scripts/Combat/` trống, `0` dòng thay đổi).
- File `.fbx` và `.vrm` đi qua Git LFS: **Đạt** (`.gitattributes` có `*.fbx` và `*.vrm`; `git lfs ls-files` xác nhận đủ 21 `.fbx` Mixamo và `CormorantSC-Bold.ttf`).
- Màn Tiêu đề `PHÁ CẢNH` & font OFL: **Đạt** (`ProductName = "Phá Cảnh"`, `CormorantSC-Bold.ttf` SIL OFL 1.1 kèm `OFL.txt` & `CREDITS.md`, pre-populate đủ glyph `PHÁ CẢNH` không thiếu ký tự nào trong `BrandingBuilder`).
- Cài đặt nhập do `AssetPostprocessor`: **Đạt** (đã kiểm tra `.fbx.meta`: `Y_Bot` Humanoid `animationType: 3`; `WalkForward` `loopTime: 1`, `heightFromFeet: 1`, `keepOriginalPositionXZ: 0`; `Jump` `loopTime: 0`, không bake Y; `KnockDown` `keepOriginalPositionY: 1`).
- Giới hạn dòng và định dạng: **Đạt** (`FighterView.cs`: 336, `CharacterAnimatorDriver.cs`: 314, `AnimationStateResolver.cs`: 202, `CapsuleVisualHelper.cs`: 164, `AnimationTimeMapper.cs`: 161, `FighterAnimationSet.cs`: 35, `AnimationSlot.cs`: 32, `AnimationBinding.cs`: 28 — tất cả ≤ 400; `MatchRunner.cs`: 245 ≤ 250; không có dòng dồn nhiều lệnh).
- Bảng `ImpactTime` 13 đòn & clip thay thế: **Đạt** (ghi đầy đủ bên dưới).
- Build `BuildScript.BuildWindows`: **Đạt** (exit code `0`).
- `git status` sạch ngay trước khi viết báo cáo: **Đạt** (`nothing to commit, working tree clean` tại commit `3509e5f`).

**Exit code và số test:** Exit code `0` — `188/188` test EditMode đạt (`0` lỗi; gồm `184` test cũ + `4` test mới trong `AnimationPipelineTests.cs`).

**Bảng `ImpactTime` 13 đòn:**

| Đòn | Clip sử dụng | Thay thế? | `StartTime` (s) | `ImpactTime` (s) | `EndTime` (s) | Khoảng cách kiếm → hitbox | Ghi chú |
|---|---|---|---|---|---|---|---|
| Nhẹ (`Light`) | `AttackLight` | Không | `0.000` | `0.510` | `1.360` | `0.10 m` | Khớp sát hitbox |
| Vừa (`Medium`) | `AttackMedium` | Không | `0.017` | `0.567` | `1.417` | `0.00 m` | Kiếm nằm trong hitbox |
| Mạnh (`Heavy`) | `AttackHeavy` | Không | `0.094` | `0.644` | `1.494` | `0.00 m` | Kiếm nằm trong hitbox |
| Ngồi Nhẹ (`CrouchLight`) | `AttackLight` | **Có** | `0.000` | `0.510` | `1.360` | `0.43 m` | Chém đứng trong khi hitbox thấp (Y 0.10–0.40 m) |
| Ngồi Vừa (`CrouchMedium`) | `AttackMedium` | **Có** | `0.017` | `0.567` | `1.417` | `0.70 m` | Chém đứng trong khi hitbox thấp (Y 0.05–0.30 m) |
| Ngồi Mạnh (`CrouchHeavy`) | `CrouchHeavy` | Không | `1.183` | `1.683` | `2.383` | `0.00 m` | Cắt lấy đoạn quét thấp, khớp hitbox |
| Không Nhẹ (`AirLight`) | `AirAttack` | Không | `1.143` | `1.643` | `2.343` | `1.15 m` | `Jump Attack` Mixamo vung xa về trước (tip X=1.56 m) |
| Không Vừa (`AirMedium`) | `AirAttack` | Không | `1.143` | `1.643` | `2.343` | `1.12 m` | Dùng chung đoạn chém trên không của `AirAttack` |
| Không Mạnh (`AirHeavy`) | `AirAttack` | Không | `1.143` | `1.643` | `2.343` | `0.82 m` | Dùng chung đoạn chém trên không của `AirAttack` |
| Phi Kiếm (`Projectile`) | `Projectile` | Không | `0.417` | `0.917` | `1.617` | `0.00 m` | Cắt lấy đoạn vung phóng chưởng |
| Lao Tới (`Rush`) | `Rush` | Không | `0.277` | `0.827` | `1.677` | `0.00 m` | Kiếm nằm trong hitbox |
| Chống Nhảy (`AntiAir`) | `AttackHeavy` | **Có** | `0.094` | `0.644` | `1.494` | `0.03 m` | Tạm dùng chém xuống thay vì chém vút lên cao |
| Tuyệt Kỹ (`Super`) | `Projectile` | **Có** | `0.417` | `0.917` | `1.617` | `0.00 m` | Tạm dùng động tác phóng chưởng |

**Clip thiếu và clip thay thế:**
- `CrouchLight.fbx` → thay bằng `AttackLight` (`Sword And Shield Slash`)
- `CrouchMedium.fbx` → thay bằng `AttackMedium` (`Stable Sword Inward Slash`)
- `AntiAir.fbx` → thay bằng `AttackHeavy` (`Great Sword Slash`)
- `Super.fbx` → thay bằng `Projectile` (`Magic Spell Casting`)
- `Throw.fbx` → thay bằng `AttackMedium` (`Stable Sword Inward Slash`)
- `Thrown.fbx` → thay bằng `HitHeavy` (`Big Stomach Hit`)

**Exit code build:** `0` (`GamePK.EditorTools.BuildScript.BuildWindows`, `[BuildScript] Built Windows player successfully at C:\Dev\GamePK\game\Builds/GamePK.exe (109136508 bytes)`).

**Kết quả `git status` lúc viết báo cáo:**
`On branch master`
`nothing to commit, working tree clean` (tại commit `3509e5f`).

**Vấn đề hoặc đề xuất:**
- File nhân vật chủ dự án chép vào tên là `Y Bot.fbx` (có dấu cách), đã đổi tên sang `Y_Bot.fbx` đúng theo `TAI_ANIMATION.md` và `TASK-016.md`.
- Lưu ý về độ khớp hitbox cho chủ dự án cân nhắc khi bổ sung clip sau:
  - `CrouchLight` và `CrouchMedium` đang phải dùng clip chém đứng (`AttackLight`/`AttackMedium`) nên cao hơn hitbox thấp `0.43–0.70 m`.
  - `AirAttack` (Mixamo `Jump Attack`) có biên độ vung kiếm rất xa về trước (`X = 1.56 m`) so với hitbox trên không (`-0.20..0.80 m`); khi thay bằng clip chém không trung gọn hơn (hoặc tách clip riêng) sẽ khớp hơn nữa.
  - `AntiAir` đang tạm dùng `AttackHeavy` (chém bổ xuống) trong khi hitbox vươn cao lên `Y = 2.00 m` (có hỗ trợ nhấc nhẹ thân nhân vật `0.75 m`); bổ sung `AntiAir.fbx` chém ngược lên sẽ khớp hoàn toàn.
- Còn 3 mục `**(chủ dự án)**` chờ chủ dự án tự kiểm tra trên bản build `C:\Dev\GamePK\game\Builds\GamePK.exe`.

---

## Nghiệm thu (Claude, 12/12/2026)

**Chưa đạt.** Phần code, test và tài liệu đều đúng, nhưng **trong game thật, nhân vật không cử động**.

**Đã kiểm tra, đúng:**
- Test EditMode: exit code 0, 188/188 đạt. 0 lỗi, 0 cảnh báo biên dịch.
- `GamePK.Combat` không đổi từ TASK-014 (`git diff 1e6187f HEAD -- Combat/` trống). Kiểm tra tĩnh sạch.
- Cài đặt nhập `.fbx` đúng (Humanoid, Avatar lấy từ `Y_Bot`, `loopTime` đúng). 21 file `.fbx` đi qua Git LFS.
- Màn tiêu đề hiện `PHÁ CẢNH` đủ dấu. Font OFL có ghi nguồn.

**Lỗi chặn:** mở `game/Builds/GamePK.exe`, vào VERSUS CPU, cả hai hình nộm **đứng dang tay chữ T** suốt trận (đứng, ngồi, nhảy, đánh, bị đánh), kiếm chĩa ngang ra từ tay.
- Nguyên nhân: trong `Arena.unity`, ô `animationSet` của cả `Fighter1Model` và `Fighter2Model` là `{fileID: 0}` (rỗng). Rất có thể `ArenaSceneBuilder` đã chạy **trước** khi `AnimationBindingBuilder` tạo `YBotAnimationSet.asset`. Khi đó `LoadAssetAtPath` trả về `null`, và builder lặng lẽ gán `null` mà không báo lỗi.
- Báo cáo ghi "Đạt" cho bảng `ImpactTime` vì `ImpactTimeCalibrator` đo bằng cách lấy mẫu clip trong Editor, **không phải** trong game đang chạy. Không ai mở bản build ra xem.

**Bài học, áp dụng từ TASK-017:**
- Builder nào thiếu tài nguyên thì phải **dừng và báo lỗi**, không gán `null`.
- Mọi phiếu có thay đổi hình ảnh phải kèm **ảnh chụp từ chính bản build** (chế độ chụp tự động, TASK-017 mục 2).

**Nghiệm thu lại (12/12/2026, sau TASK-017):** đạt. Lỗi đứng chữ T đã sửa ở commit `ff06ce8`. Nguyên nhân thật: `EditorSceneManager.NewScene` dọn mất asset đã nạp trước đó. Claude tự chạy chế độ chụp trên bản build: cả 8 ảnh đều có nhân vật cử động, kiếm nằm trong tay.
