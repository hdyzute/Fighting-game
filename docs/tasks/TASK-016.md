# TASK-016: Đường ống nhân vật 3D (hình nộm Y Bot)

Giai đoạn 3: nhân vật A. Trạng thái: **chờ làm**.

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

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 4 test ở mục 6
- [ ] `GamePK.Combat` không đổi
- [ ] File `.fbx` và `.vrm` đi qua Git LFS
- [ ] Màn Tiêu đề hiện `PHÁ CẢNH` đủ dấu; font có giấy phép OFL và ghi nguồn
- [ ] Cài đặt nhập do `AssetPostprocessor` đặt, không chỉnh tay
- [ ] `FighterView.cs` và các file Runtime mới mỗi file ≤ 400 dòng; `MatchRunner.cs` ≤ 250; không viết dồn nhiều lệnh lên một dòng
- [ ] Báo cáo có bảng `ImpactTime` 13 đòn và danh sách clip thay thế
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Hai hình nộm 3D đứng thủ, đi, nhảy, ngồi, đánh, bị đánh, ngã, thắng; không trượt chân khi đứng yên
- [ ] **(chủ dự án)** Bật F1 + F3: lúc hitbox hiện ra, kiếm ở đúng chỗ hitbox
- [ ] **(chủ dự án)** Bấm đòn thấy phản hồi tức thì như với con nhộng, không bị "trễ" vì animation

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Bảng `ImpactTime` 13 đòn:**

**Clip thiếu và clip thay thế:**

**Exit code build:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
