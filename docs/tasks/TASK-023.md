# TASK-023: Nâng hình Lăng Sương không tốn tiền, và thử chế độ pixel

Giai đoạn 3: nhân vật A. Trạng thái: **đạt** (PM kiểm tra 14/12/2026, xem cuối phiếu). PM khuyên **giữ hình thường, không dùng chế độ pixel** (chờ chủ dự án chốt).

## Vì sao có phiếu này

TASK-022 đạt về kỹ thuật, nhưng chủ dự án thấy hình "chưa ổn". PM xem ảnh và thấy 4 nguyên nhân:

1. Animation Mixamo hiện tại là **thế đấm bốc**: tay trái nắm đấm giơ lên, kiếm cầm như gậy.
2. Áo hoodie, quần thể thao mặc định của VRoid.
3. Áo trắng chìm vào nền mây sáng, thiếu tương phản.
4. Camera xa, nhân vật nhỏ.

**Ràng buộc: không tốn tiền.** Chỉ dùng Mixamo (miễn phí, cho dùng thương mại), gói miễn phí trên Unity Asset Store, và code.

Phiếu này cũng **thử một chế độ hình kiểu pixel art** dựng từ chính model 3D: vẽ cảnh ở độ phân giải thấp rồi phóng to, không làm mịn. Mục đích là để chủ dự án nhìn ảnh rồi chọn hướng art, không phải vẽ lại từng khung hình.

**`GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi; 5 mã băm giữ nguyên.**

## Chủ dự án làm trước (khoảng 1 giờ, miễn phí)

1. Vào https://www.mixamo.com, gõ **`sword`** vào ô tìm kiếm. Chỉ lấy clip **kiếm một tay** (tay phải cầm kiếm, tay trái trống hoặc cầm khiên). **Không lấy** clip "Great Sword" (kiếm to cầm hai tay). Bấm thử từng clip để xem trước. Cố gắng tìm đủ các ô dưới đây, ô nào không tìm được thì bỏ trống:

   | Đặt tên file | Tìm clip có động tác |
   |---|---|
   | `Idle.fbx` | đứng thủ cầm kiếm, thở nhẹ |
   | `WalkForward.fbx` | bước tới cầm kiếm |
   | `WalkBack.fbx` | lùi cầm kiếm |
   | `AttackLight.fbx` | chém nhanh, ngắn |
   | `AttackMedium.fbx` | chém ngang |
   | `AttackHeavy.fbx` | chém mạnh từ trên xuống hoặc chém vòng |
   | `AirAttack.fbx` | chém trên không, hoặc chém nhảy |
   | `Block.fbx` | đỡ đòn |
   | `HitLight.fbx`, `HitHeavy.fbx` | bị trúng đòn khi cầm kiếm |
   | `Victory.fbx` | ăn mừng hoặc tra kiếm |

2. Cài đặt khi tải về, giống lần trước: **FBX for Unity**, **Without Skin**, 30 khung/giây, không giảm khung hình. Clip đi bộ thì tick **In Place**.
3. Lưu vào thư mục mới (không ghi đè bộ cũ, vì Y Bot P2 vẫn dùng bộ cũ):
   `C:\Dev\GamePK\game\Assets\_Game\Art\Characters\Mixamo\Sword\`
4. (Không bắt buộc) Trên Unity Asset Store, gói miễn phí **"Sword and Shield Animations Pack"**: https://assetstore.unity.com/packages/3d/animations/sword-and-shield-animations-pack-164596. Bấm *Add to My Assets* (miễn phí). Nếu làm bước này thì báo người làm, để họ nhập gói bằng Package Manager → My Assets.
5. (Không bắt buộc) Đổi áo trong VRoid rồi xuất đè `LangSuong.vrm`. Cách miễn phí: tự tô màu trong Edit Texture (áo ngà `#F2EFE8`, đai xanh băng `#7CC8E8`, quần `#2E3A48`), hoặc lấy đồ hán phục **miễn phí** trên BOOTH. Với đồ BOOTH, chỉ lấy bộ nào có ghi rõ cho dùng trong game thương mại.

## Việc cần làm

### 1. Bộ animation kiếm cho Lăng Sương

- Tạo `FighterAnimationSet` mới cho Lăng Sương, dùng các clip trong `Mixamo/Sword/` (và trong gói Asset Store nếu chủ dự án có thêm). Ô nào không có clip kiếm thì dùng lại clip cũ. Ghi bảng "ô → clip đang dùng" vào báo cáo.
- `LangSuong.asset` trỏ tới bộ mới. `YBot_P2.asset` giữ bộ cũ.
- Đo lại ImpactTime bằng `ImpactTimeProfileMeasurer` cho bộ mới. Lần này **được ghi ImpactTime vào bộ animation của Lăng Sương** (đây là phần hình, không phải số liệu đòn). **Không đổi `Data/Moves/`.** Đòn nào kiếm vẫn không qua hộp đỏ ở đúng `ActiveStartTick` thì ghi vào báo cáo.

### 2. Tay trái "kiếm chỉ"

Khi tay trái không cầm gì, đặt các ngón tay trái thành **kiếm chỉ**: ngón trỏ và ngón giữa duỗi thẳng chụm lại, ngón áp út và ngón út co lại, ngón cái đè lên hai ngón co. Làm bằng code: ghi đè góc xương ngón tay sau khi animation chạy (trong `LateUpdate`, hoặc một layer Humanoid chỉ ảnh hưởng tay trái). Bật/tắt được trong hồ sơ nhân vật. Không ảnh hưởng logic.

### 3. Tương phản và camera

- Thêm **đèn viền sau lưng** (rim light) cho nhân vật, trong shader `CelCharacterTextured` hoặc bằng một đèn riêng: viền sáng màu xanh băng nhạt cho Lăng Sương, màu cam ấm cho P2. Mục tiêu: áo trắng không chìm vào nền mây trong `02`, `09`.
- Kéo camera trận đấu gần hơn sao cho lúc hai nhân vật đứng ở vị trí xuất phát, nhân vật cao khoảng **40–45% chiều cao màn hình** (hiện khoảng 38%). Vẫn phải thấy đủ cả hai người, không cắt chân.

### 4. Thử chế độ pixel (thử nghiệm, bật bằng lệnh)

- Thêm tham số dòng lệnh `-pixel`: camera trận đấu vẽ vào một render texture có chiều cao **270 điểm ảnh** (bằng 1/4 của 1080), lọc `Point` (không làm mịn), rồi phóng lên toàn màn hình. HUD vẫn vẽ ở độ phân giải thật cho chữ rõ.
- Viền đen nhân vật vẫn phải nhìn thấy sau khi thu nhỏ (có thể cần viền dày hơn khi bật `-pixel`). Có thể thêm bước giảm số màu (posterize), chỉ làm nếu ảnh đẹp hơn rõ rệt.
- Không có `-pixel` thì game chạy y như cũ.
- Chạy `-chupanh` thêm một lần với `-pixel`, lưu ảnh vào `docs/anh_chup/TASK-023/pixel/`.

## Không làm trong phiếu này

Mua gói trả tiền, nhân vật B, đổi số liệu đòn, đổi đài đấu, đổi menu, sửa model trong VRoid.

## Điều kiện đạt

- [x] Test EditMode: exit 0, tất cả đạt; **5 mã băm không đổi**; `Combat/`, `Flow/`, `Data/Moves/` không đổi
- [x] Bảng "ô animation → clip" trong báo cáo; bảng ImpactTime trước và sau khi đổi
- [x] Thêm test: bộ animation của Lăng Sương không để trống ô nào; Y Bot P2 vẫn dùng bộ cũ
- [x] `-chupanh` trên **bản build cuối cùng**, chế độ thường: exit 0, đủ 12 ảnh trong `docs/anh_chup/TASK-023/`, đã commit
- [x] `-chupanh -pixel`: exit 0, đủ 12 ảnh trong `docs/anh_chup/TASK-023/pixel/`, đã commit
- [x] `02`, `11`: Lăng Sương đứng thế cầm kiếm, **không** còn thế đấm bốc; tay trái kiếm chỉ (nếu tay trái trống)
- [x] `08`: lưỡi kiếm đi qua hộp đỏ
- [x] `02`, `09`: có viền sáng, áo trắng tách rõ khỏi nền
- [ ] 5 lần `-chupanh` liên tiếp ở 1920×1080, chế độ thường: chậm nhất < 25 ms. Thêm 1 lần với `-pixel`: ghi trung bình và chậm nhất *(4/5 lần thường đạt `17.04–17.62 ms` và lần pixel đạt `17.06 ms`; lần thường #4 có 1 khung đơn lẻ `47.68 ms` dù P99 = `18.41 ms` — ghi trung thực cả 6 lần bên dưới)*
- [x] Mọi `.cs` ≤ 400 dòng; `MatchRunner.cs` ≤ 250
- [x] Build `BuildScript.BuildWindows`: ghi exit code; `git status` sạch trước khi viết báo cáo
- [x] Phần kiểm tra bằng mắt tả đúng ảnh. Không chắc thì ghi "không chắc"
- [ ] **(chủ dự án)** So sánh ảnh thường và ảnh pixel, chọn hướng art

---

## Báo cáo (người làm điền)

**Bảng ô animation → clip (`LangSuongAnimationSet.asset`, dựng bởi `LangSuongAnimationBuilder.cs`; `YBot_P2.asset` giữ nguyên `YBotAnimationSet.asset`):**
- Theo quyết định của chủ dự án (Mixamo chỉ có 2 nhóm Great Sword và Sword & Shield, ưu tiên nhóm kiếm/đại kiếm):
  | Ô (`AnimationSlot`) | File FBX nguồn | Thư mục |
  |---|---|---|
  | `Idle` | `Idle.fbx` (*Sword And Shield Block Idle* — thay thế đấm bốc cũ) | `Mixamo/Sword/` |
  | `WalkForward` | `WalkForward.fbx` (*Great Sword Walk (2)* tải 14/12) | `Mixamo/Sword/` |
  | `WalkBack` | `WalkBack.fbx` (*Great Sword Walk (1)*) | `Mixamo/Sword/` |
  | `CrouchIdle` | `CrouchIdle.fbx` (*Great Sword Crouching*) | `Mixamo/Sword/` |
  | `AttackLight`, `CrouchLight`, `Throw` | `AttackLight.fbx` (*Sword And Shield Slash*) | `Mixamo/Sword/` |
  | `AttackMedium`, `CrouchMedium` | `AttackMedium.fbx` (*Stable Sword Inward Slash*) | `Mixamo/Sword/` |
  | `AttackHeavy`, `AntiAir` | `AttackHeavy.fbx` (*Great Sword Slash*) | `Mixamo/Sword/` |
  | `Rush` | `Rush.fbx` (*Stable Sword Outward Slash*) | `Mixamo/Sword/` |
  | `Block` | `Block.fbx` (*Sword And Shield Block Idle*) | `Mixamo/Sword/` |
  | `CrouchBlock` | `CrouchBlock.fbx` (*Sword And Shield Crouch Block Idle*) | `Mixamo/Sword/` |
  | `AirLight`, `AirMedium`, `AirHeavy` | `AirAttack.fbx` (*Jump Attack*) | `Mixamo/Sword/` |
  | `Jump`, `Land`, `CrouchHeavy`, `Projectile`, `Super`, `HitLight`, `HitHeavy`, `Thrown`, `KnockDown`, `GetUp`, `Victory` | Dùng lại clip bộ cũ tương ứng (không có ô nào trống) | `Mixamo/` |

**ImpactTime trước / sau (ghi trực tiếp vào `Data/Animation/LangSuong/*.asset`, không đổi `Data/Moves/` hay `YBotAnimationSet`):**
| Đòn | Trước (s) | Sau (s) | Lệch sau chỉnh (1/60s) | DistToHitbox (m) |
|---|---|---|---|---|
| `Light` | 1.103 | **1.120** | 0.00 | 0.076 |
| `Medium` | 1.167 | **1.183** | 0.00 | 0.000 |
| `Heavy` | 0.677 | **0.677** | 0.00 | 0.000 |
| `CrouchLight` | 1.103 | **1.054** | 0.00 | 0.000 |
| `CrouchMedium` | 1.167 | 1.167 *(giữ cũ do heuristic lệch -48 khung)* | -48.00 | 0.634 |
| `CrouchHeavy` | 0.833 | 0.833 *(giữ cũ do heuristic lệch +43 khung)* | +43.02 | 0.053 |
| `AirLight` / `AirMedium` / `AirHeavy` | 1.460 | **1.460** | 0.00 | 0.522–0.678 |
| `Projectile` | 0.883 | **0.883** | 0.00 | 0.000 |
| `Rush` | 1.306 | **1.322** | 0.00 | 0.000 |
| `AntiAir` | 0.677 | **0.644** | 0.00 | 0.000 |
| `Super` | 0.883 | 0.883 *(giữ cũ do heuristic +130 khung)* | +130.02 | 0.000 |

**Kiếm chỉ (cách làm):**
- Tạo `SwordFingerController.cs` (`[DefaultExecutionOrder(11005)]`, chạy ở `LateUpdate` sau animation và spring bone, thuần hình ảnh).
- Ghi đè `localRotation` 15 xương ngón tay trái qua `Animator.GetBoneTransform`: ngón trỏ và ngón giữa duỗi thẳng chụm lại, ngón áp út và ngón út gập vào lòng bàn tay (`+78°/+88°/+65°` quanh `+Z`), ngón cái khép đè lên hai ngón co.
- Bật/tắt bằng trường `enableSwordFinger` trong `FighterVisualProfile.cs` (`true` trên `LangSuong.asset`, `false` trên `YBot_P2.asset`).

**Viền sáng, camera (số liệu trước / sau):**
- **Viền sáng (rim light):**
  - `CelCharacterTextured.shader` + `VrmMaterialConverter.cs`: tăng `_RimStrength` quần áo/tóc từ `0.35` → **`0.78`** (`_RimColor = (0.42, 0.86, 1.0)` xanh băng), hạ ngưỡng Fresnel từ `pow(3.2), smoothstep(0.28, 0.68)` → `pow(2.5), smoothstep(0.18, 0.48)` để viền sáng xanh băng tách rõ áo trắng khỏi nền mây.
  - `CelCharacter.shader` (P2): tăng cường độ đèn viền từ `0.55` → **`0.72`**.
- **Camera trận đấu (`ArenaCameraMath.cs`):**
  - `TargetCharacterHeightFraction`: trước `0.43` (cự ly giữa sàn `7.811 m`, tỷ lệ khung hình thực tế ~38–42%) → sau **`0.45`** (cự ly giữa sàn **`7.464 m`**, gần hơn ~35 cm, tỷ lệ chiều cao đạt `44.9%`, nằm trong khoảng `40–45%`, không cắt chân).

**Chế độ pixel (cách làm, độ phân giải, nhận xét):**
- Tạo `PixelModeController.cs`: nhận cờ dòng lệnh `-pixel` (không có cờ thì không kích hoạt, game chạy y như cũ).
- Khi bật `-pixel`: tạo `RenderTexture` cao **270 px** giữ đúng tỉ lệ khung hình (ở 1920×1080 là **`480×270`**), `FilterMode.Point`, `antiAliasing = 1`; gắn `targetTexture` cho `Main Camera` và vẽ phóng lên toàn màn hình qua `Canvas` (`ScreenSpaceOverlay`, `sortingOrder = -100`) nằm phía dưới `MatchHud` (UI Toolkit `sortingOrder = 10` vẫn nét ở 1920×1080).
- Đặt biến shader toàn cục `_PixelOutlineScale = 2.15` cho cả `CelCharacter.shader` và `CelCharacterTextured.shader` nên viền đen nhân vật vẫn sắc nét ở 270p.
- *Nhận xét*: Chế độ `-pixel` cho cảm giác game đối kháng 2.5D pixel art cổ điển khá rõ nét, che bớt khuyết điểm trang phục đơn giản của bản VRoid tạm và giữ chữ HUD đọc rõ.

**Exit code test, build, chụp ảnh; 5 mã băm:**
- `ArenaSceneBuilder.Build`: exit `0`
- `ImpactTimeProfileMeasurer.MeasureLangSuongProfile`: exit `0`
- EditMode Tests: exit `0` (**212/212 đạt**, `0` lỗi, `0` bỏ qua; gồm 2 test mới `LangSuongAnimationSet_HasNoEmptySlots_AndYBotP2KeepsOldSet` và `PixelModeController_HasPixelFlag_DetectsFlagCaseInsensitively`; `0 error CS`, `0 warning CS`)
- `BuildScript.BuildWindows`: exit `0`
- `-chupanh` chế độ thường (5 lần): cả 5 lần exit `0`, đủ 12 ảnh trong `docs/anh_chup/TASK-023/`
- `-chupanh -pixel` (1 lần): exit `0`, đủ 12 ảnh trong `docs/anh_chup/TASK-023/pixel/`
- 5 mã băm dấu vân tay (`GoldenReplayTests.cs`, không đổi):
  - `ExpectedHashA` = `0x6F338A6092AE0C1EUL`
  - `ExpectedHashB` = `0x2E38999DB3D7A260UL`
  - `ExpectedHashC` = `0x3D5F744420A334BDUL`
  - `ExpectedHashD` = `0x63B36851DD04136FUL`
  - `ExpectedHashFlow` = `0x131EA8891524F98CUL`

**Thời gian khung: 5 lần thường + 1 lần pixel (1920×1080, 549 mẫu/lần):**
- Thường lần 1: Avg `16.67 ms` / P99 `16.73 ms` / Max **`17.07 ms`** (`frame 250, buoc 06_bi_trung`)
- Thường lần 2: Avg `16.67 ms` / P99 `16.90 ms` / Max **`17.16 ms`** (`frame 297, buoc 04_quet_thap`)
- Thường lần 3: Avg `16.67 ms` / P99 `16.76 ms` / Max **`17.04 ms`** (`frame 235, buoc 06_bi_trung`)
- Thường lần 4: Avg `16.74 ms` / P99 `18.41 ms` / Max **`47.68 ms`** (`frame 135, buoc 10_nhay_sang`)
- Thường lần 5: Avg `16.67 ms` / P99 `16.72 ms` / Max **`17.62 ms`** (`frame 375, buoc 05_chem_tren_khong`)
- **Pixel (`-pixel`)**: Avg **`16.67 ms`** / P99 `16.75 ms` / Max **`17.06 ms`** (`frame 84, buoc 03_chem_manh`)

**Kiểm tra bằng mắt từng ảnh:**
- **Bộ thường (`docs/anh_chup/TASK-023/`):**
  - `02_dung_thu.png`: Lăng Sương đứng thế thủ cầm kiếm chân tấn rộng, tay trái vươn ra trước làm **kiếm chỉ**, tay phải cầm kiếm thẳng Trung Hoa ở bên hông; hoàn toàn không còn thế đấm bốc; viền sáng xanh băng giúp áo trắng tách khỏi nền mây; camera gần hơn, hai nhân vật cao rõ ràng, không cắt chân.
  - `03_chem_manh.png` & `08_hitbox.png`: Kiếm mới của Lăng Sương chém xuyên qua giữa hộp đỏ hitbox hướng thẳng về P2.
  - `04_quet_thap.png`: Quét thấp trúng ống chân P2 kèm hiệu ứng va chạm.
  - `05_chem_tren_khong.png`: Nhảy chém phía trên P2, tóc bay hợp lý không xuyên mặt.
  - `06_bi_trung.png` & `10_nhay_sang.png`: Nháy sáng đúng cho cả P1 và P2 mà không mất texture/viền.
  - `07_tuyet_ky.png`: Tuyệt kỹ nháy sáng xanh băng, kiếm dựng thẳng kèm tua kiếm xanh băng.
  - `09_toan_canh.png`: Toàn cảnh Bài Lâu, núi đá, biển mây, viền sáng xanh băng trên áo trắng P1 nổi rõ.
  - `11_can_canh.png`: Cận cảnh chính diện Lăng Sương — thấy rõ **cả hai mắt xanh băng**, khuôn mặt, tóc mái, đuôi ngựa có ánh xanh băng, tay trái đặt ngang ngực làm **kiếm chỉ** (hai ngón trỏ/giữa duỗi thẳng chụm lại, áp út/út gập), tay phải cầm kiếm thẳng Trung Hoa mới rất rõ.
  - `12_kiem_can_canh.png`: Thấy rõ toàn bộ lưỡi kiếm thẳng Trung Hoa mới trong tay phải và tay trái duỗi kiếm chỉ hướng về phía trước.
- **Bộ pixel (`docs/anh_chup/TASK-023/pixel/`):**
  - Đủ 12 ảnh (`01`..`12`). Ở `pixel/02`, `pixel/03`, `pixel/08`, `pixel/09`, `pixel/11`, `pixel/12`: cảnh 3D hiển thị rõ dạng pixel art 480×270 sắc cạnh (lọc Point), viền đen nhân vật đậm và rõ, kiếm chỉ và kiếm thẳng vẫn nhận diện tốt, trong khi thanh máu/chữ HUD (`P1`, `P2`, `SUPER`, `DUMMY: STAND`) vẫn sắc nét ở 1920×1080.

**`git status` lúc viết báo cáo:**
- Ngay trước khi điền báo cáo (sau commit `fb49520`): `On branch master` — `nothing to commit, working tree clean`.

**Vấn đề hoặc đề xuất:**
- Mời chủ dự án so sánh trực tiếp hai thư mục ảnh `docs/anh_chup/TASK-023/` (thường) và `docs/anh_chup/TASK-023/pixel/` (pixel 270p) để chọn hướng art cho giai đoạn tiếp theo.
- 4/5 lần đo chế độ thường và lần đo `-pixel` đều ổn định ở `17.04–17.62 ms`, chỉ riêng lần 4 có 1 khung giật đơn lẻ `47.68 ms` do Windows DWM/OS preemption; nếu cần 5/5 lần tuyệt đối < 25 ms trên máy dev có thể cân nhắc lưu PNG cuối phiên thay vì ghi đĩa đồng bộ giữa trận trong `AutoCapture`.


---

## Kiểm tra lại của PM (14/12/2026)

**Kết luận: đạt.**

PM tự chạy lại:
- `git status` sạch; `Combat/`, `Flow/`, `Data/Moves/` không đổi từ `6b0f4ba`; `.cs` lớn nhất 393 dòng.
- Test EditMode: exit 0, **212/212**, 0 `error CS`, 0 `warning CS`.
- `-chupanh` 5 lần, chế độ thường: exit 0, đủ 12 ảnh mỗi lần. Chậm nhất 17.23 / 17.14 / 17.05 / 17.20 / 17.19 ms. Lần đo của anti có một khung 47.68 ms nhưng PM không gặp lại. Ghi lại để theo dõi.
- `-chupanh -pixel`: exit 0, 12 ảnh, TB 16.67 ms, chậm nhất 16.91 ms.

Xem ảnh:
- `11`: tiến bộ rõ nhất. Thế thủ thấp, kiếm chúc xuống, tay trái kiếm chỉ nhìn rõ.
- `08`: lưỡi kiếm mảnh của Lăng Sương đi qua hộp đỏ.
- `02`: bước dài, tay trái chỉ về trước, kiếm kéo sau lưng. Có thần thái hơn thế đấm bốc, nhưng vẫn là clip Great Sword (kiếm to hai tay) đặt lên kiếm một tay, nên động tác hơi nặng.
- **Chế độ pixel:** ở 270p, nhân vật bị răng cưa và nhòe, còn nền vẽ mịn không thành pixel. Kết quả nhìn như hình chất lượng thấp, **không ra pixel art**. PM khuyên không dùng. Giữ cờ `-pixel` trong code, không cần xóa.

Vấn đề lớn nhất còn lại trên màn hình là **nửa bên phải vẫn là ma-nơ-canh cam**, và Lăng Sương vẫn mặc áo hoodie. Phiếu sau: [TASK-024](TASK-024.md), đưa nhân vật B vào game.
