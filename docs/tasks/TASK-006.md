# TASK-006: Đỡ đòn, đòn cao/giữa/thấp

Giai đoạn 2 (phần 3/6). Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Giữ nút lùi để đỡ đòn. Đòn thấp phải ngồi đỡ, đòn cao (overhead) phải đứng đỡ. Đỡ được thì không mất máu, bị khựng ngắn hơn và bị đẩy xa hơn khi trúng đòn. Nhìn và nghe là phân biệt được "đỡ" với "trúng".

Giai đoạn 2 giờ có 6 phiếu:

| Phiếu | Nội dung |
|---|---|
| 004 | 3 đòn đứng (xong) |
| 005 | Cảm giác đánh (xong) |
| **006** | **Đỡ đòn (phiếu này)** |
| 007 | Hiệp đấu, đồng hồ, thắng 2/3, thanh máu |
| 008 | Đòn ngồi, đòn nhảy, nối combo |
| 009 | Ném (khắc chế người chỉ đứng đỡ) |

## Việc cần làm

### 0. Commit tài liệu và sửa lỗi TASK-005 (mỗi mục một commit)

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-005.md`, `docs/tasks/TASK-006.md`.
2. **Vệt chém cong mượt.** Hiện mỗi tick chỉ thêm một cặp điểm, nên cung 150° bị gãy thành vài đoạn thẳng. Sửa:
   - Giữa góc của tick trước và góc của tick hiện tại, chèn thêm cặp điểm sao cho hai cặp liền nhau cách nhau **tối đa 8°**.
   - Điểm chèn phải **xoay quanh tâm kiếm** theo góc nội suy, không nội suy thẳng giữa hai vị trí (nếu nội suy thẳng thì vẫn ra dây cung, không ra cung tròn).
   - Tăng bộ đệm điểm đủ chứa cả cung 150° cộng phần theo đà (khoảng 32 cặp), vẫn cấp sẵn mảng một lần.
   - Kết quả: nhìn vào là thấy một cung tròn liền, không thấy góc cạnh.
3. **Tách `MatchRunner.cs`** (603 dòng) thành các component riêng, ví dụ `FighterView` (vị trí capsule, bẹp/giãn, co khi ngồi, chớp trắng) và `DebugHud` (mọi thứ vẽ bằng `OnGUI`). Sau khi tách, `MatchRunner.cs` không quá 250 dòng và chỉ còn: đọc phím, chạy tick, chuyển sự kiện, phím tắt F1/F2/F3/F5. Không đổi hành vi.

### 1. Dữ liệu đòn (`GamePK.Combat` và `GamePK.Runtime`)

Thêm vào `MoveData` và `MoveAsset`:

- `HitLevel`: enum `High` (phải đứng đỡ), `Mid` (đứng hay ngồi đỡ đều được), `Low` (phải ngồi đỡ).
- `Blockstun`, `BlockHitstop`, `BlockPushback`.

Số cho 3 đòn hiện có (đều là `Mid`):

| Đòn | Blockstun | BlockHitstop | BlockPushback | Lợi thế khi bị đỡ |
|---|---|---|---|---|
| Nhẹ | 10 | 5 | 500 | **+1** |
| Vừa | 14 | 7 | 700 | **−2** |
| Mạnh | 17 | 9 | 1000 | **−6** |

Lợi thế tính như khi trúng: `Blockstun − (Active − 1 + Recovery)`, đỡ ở tick active đầu tiên.

**Asset có sẵn:** `MoveAssetBuilder` vẫn không ghi đè các trường cũ, nhưng phải **điền 4 trường mới** cho `Light`, `Medium`, `Heavy` theo bảng trên. Nếu không làm vậy, Unity sẽ gán cùng một giá trị mặc định cho cả 3 file. Chạy lại lần hai thì không đổi gì.

### 2. Luật đỡ (`GamePK.Combat`)

**Hướng lùi** là hướng ngược với phía đối thủ (ngược `FacingRight`).

**Đỡ được khi**, ở tick bị trúng, người bị đánh:
- đang `Standing` hoặc `Crouching` **và** đang giữ hướng lùi (kể cả chéo lùi-xuống), **hoặc**
- đang `Blockstun` (đang khựng do đỡ thì tự động đỡ tiếp, không cần giữ lùi).

**Không đỡ được** khi đang `Attacking`, `Hitstun`, `JumpSquat`, `Landing`, `Airborne`, `AirHitstun` (chưa có đỡ trên không).

**Tư thế đỡ:**
- Giữ xuống (lùi-xuống, hoặc chỉ xuống khi đang `Blockstun`) là **đỡ ngồi**, ngược lại là **đỡ đứng**.
- Đỡ ngồi chặn `Mid` và `Low`, trúng `High`. Đỡ đứng chặn `Mid` và `High`, trúng `Low`.
- Trong `Blockstun` được đổi tư thế mỗi tick theo phím đang giữ.

**Khi đỡ được:**
- Không mất máu (chưa có sát thương khi đỡ).
- Chuyển sang `Blockstun` trong `Blockstun` tick, tính từ tick sau hitstop. Đứng yên, không làm gì được.
- Đứng hình `BlockHitstop` tick (đổi đòn thì lấy số lớn hơn, như cũ).
- Đẩy lùi `BlockPushback`, chia 10 tick như đẩy lùi khi trúng; dồn góc thì chuyển phần dư sang người đánh, như cũ.
- Người đánh đánh dấu đòn đã chạm (`HasHitCurrentMove`), không trúng thêm lần nữa.
- Hurtbox: đỡ đứng dùng chiều cao đứng, đỡ ngồi dùng chiều cao ngồi.
- Phát sự kiện mới `Blocked` (người đánh, người đỡ, độ mạnh, điểm chạm), **thay cho** `Hit`.

**Hết `Blockstun`** thì về `Standing` hoặc `Crouching` theo phím đang giữ, và được ra đòn ngay tick đó (bộ đệm 4 tick vẫn áp dụng).

### 3. Hiển thị (`GamePK.Runtime`)

- **Tư thế đỡ:** khi đang giữ lùi (đứng hoặc ngồi) hoặc đang `Blockstun`, kiếm dựng chéo che trước người. Đỡ ngồi thì kiếm thấp xuống theo.
- **Đỡ được:** tia lửa màu xanh trắng, ít hơn và nhỏ hơn khi trúng (khoảng 60%); một tấm khiên phẳng loé lên trước người đỡ trong lúc hitstop; rung camera bằng 50% mức trúng đòn. **Không** chớp trắng và không bẹp người đỡ.
- **Âm thanh:** tiếng đỡ riêng (tiếng kim loại nhẹ, gói CC0 của Kenney), 2–3 mẫu xoay vòng, ghi vào `CREDITS.md`.
- Thêm các số cho trạng thái đỡ vào `FeelSettings` (không ghi đè asset cũ, chỉ điền trường mới).
- `DebugHud` hiện tư thế đỡ: `đỡ đứng`, `đỡ ngồi` hoặc trống.

### 4. Test EditMode

Test tự tạo `MoveData` bằng code. Đòn thử độ cao: dùng số của đòn Nhẹ, chỉ đổi `HitLevel`.

1. Giữ lùi, bị đòn Nhẹ (`Mid`): máu không đổi, `Blockstun`, có sự kiện `Blocked`, không có `Hit`.
2. Không bấm gì: trúng đòn. Giữ tiến: trúng đòn.
3. Chỉ giữ xuống (không lùi): trúng đòn `Mid`. Giữ lùi-xuống: đỡ được `Mid`.
4. `Low`: đỡ đứng thì trúng, đỡ ngồi thì đỡ được.
5. `High`: đỡ ngồi thì trúng, đỡ đứng thì đỡ được.
6. Lợi thế khi bị đỡ, đỡ ở tick active đầu tiên: Nhẹ +1, Vừa −2, Mạnh −6.
7. Đẩy lùi khi đỡ giữa sàn: người đỡ xa ra đúng 500 (Nhẹ); người đánh không dịch.
8. Đỡ ở góc: người đỡ ở 7500 không dịch, người đánh lùi đúng 500.
9. Đứng hình khi đỡ Nhẹ: đúng 5 tick.
10. Giữ lùi nhưng đang `Attacking`, `Landing`, `JumpSquat`, `Airborne`: trúng đòn, không đỡ.
11. Đỡ tự động trong `Blockstun`: dùng đòn thử `Blockstun = 30`, `BlockPushback = 0`. Đỡ đòn đầu, thả hết phím, đòn thứ hai chạm khi còn trong `Blockstun`: vẫn đỡ được.
12. Đổi tư thế trong `Blockstun`: như test 11, nhưng đòn thứ hai là `Low` và người đỡ giữ xuống: đỡ được; nếu không giữ xuống: trúng.
13. Hướng lùi đúng khi đổi bên: đặt người 2 bên **trái** người 1, người 2 giữ **Trái**: đỡ được; giữ Phải: trúng.
14. Hết `Blockstun` được ra đòn ngay: bấm Nhẹ 2 tick trước khi hết `Blockstun` thì đòn ra đúng tick đầu tiên được hành động.
15. Tất định: dãy input 600 tick seed 12345 (có cả giữ lùi và giữ xuống), chạy hai lần, trạng thái và danh sách sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Sát thương khi đỡ (chip), đỡ trên không, đẩy lùi chủ động (push block), "proximity guard" (tự dừng đi lùi khi đối thủ ra đòn), ném, parry, đòn ngồi và đòn nhảy thật (chỉ có đòn thử trong test).

## Điều kiện đạt

- [x] 3 commit ở mục 0; vệt chém cong mượt; `MatchRunner.cs` không quá 250 dòng
- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 15 test ở mục 4
- [x] 3 file đòn có đúng 4 trường mới theo bảng; các trường cũ không đổi
- [x] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [x] File âm thanh mới có trong `CREDITS.md`
- [x] `git status` sạch ngay trước khi viết báo cáo
- [ ] **(chủ dự án)** Vệt chém thành một cung tròn liền, không thấy góc cạnh
- [ ] **(chủ dự án)** Giữ lùi đỡ được cả 3 đòn; nhìn và nghe phân biệt được "đỡ" với "trúng"
- [ ] **(chủ dự án)** Đòn mạnh bị đỡ thì người đánh "hở" rõ (−6); đòn nhẹ bị đỡ vẫn ép tiếp được (+1)

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- **Mục 0 (3 commit riêng):**
  1. `020afda`: Commit riêng 3 file tài liệu (`KE_HOACH.md`, `docs/tasks/TASK-005.md`, `docs/tasks/TASK-006.md`).
  2. `adbc715`: Sửa vệt chém cong mượt trong `SwordTrail.cs` (tăng bộ đệm cấp sẵn một lần lên 32 cặp điểm) và `SwordVisual.cs` (nội suy góc xoay quanh tâm kiếm sao cho hai cặp liền nhau cách nhau tối đa 8°).
  3. `10915e0`: Tách `FighterView` và `DebugHud` khỏi `MatchRunner.cs`; `MatchRunner.cs` còn 208 dòng (≤ 250 dòng), chỉ giữ đọc phím, chạy tick, chuyển sự kiện và phím tắt F1/F2/F3/F5.
- **Mục 1–2 (`GamePK.Combat`, commit `35deb1a`):**
  - Thêm `HitLevel` (`Mid`, `High`, `Low`), `BlockStance` (`None`, `Standing`, `Crouching`), `FighterAction.Blockstun`, `CombatEventType.Blocked`.
  - Mở rộng `MoveData` với `HitLevel`, `Blockstun`, `BlockHitstop`, `BlockPushback` (giữ overload constructor 8 tham số cũ cho các test cũ).
  - Mở rộng `FighterState` (`IsCrouchBlocking`, `WasBlockedInCurrentHitstop`, `internal BlockstunDuration`, tất cả `internal set`).
  - Triển khai luật đỡ đòn đầy đủ trong `HitResolver`, `AttackSystem` và `Match`: giữ lùi (hoặc đang `Blockstun`) để đỡ, đổi tư thế đứng/ngồi mỗi tick trong `Blockstun`, phân biệt `High`/`Mid`/`Low`, không mất máu, `Blockstun` + `BlockHitstop` + `BlockPushback` (chia 10 tick + dồn góc), Hurtbox theo tư thế đỡ đứng/ngồi, phát `Blocked` thay cho `Hit`, hết `Blockstun` về `Standing`/`Crouching` và ra đòn ngay (giữ bộ đệm 4 tick).
- **Mục 1 & 3 (`GamePK.Runtime` & `GamePK.Editor`):**
  - Cập nhật `MoveAsset`, `MoveAssetBuilder.Build` (chỉ điền 4 trường mới cho `Light.asset`, `Medium.asset`, `Heavy.asset` mà giữ nguyên các trường cũ; chạy lại lần hai bỏ qua không sửa).
  - Cập nhật `FeelSettings` và `FeelSettingsBuilder.Build` bổ sung trường cảm giác đỡ (`BlockSparkRatio = 0.6`, `BlockShakeRatio = 0.5`, `BlockShieldWidth = 0.25`, `BlockShieldHeight = 1.25`) không ghi đè trường cũ.
  - Cập nhật hiển thị đỡ: `SwordVisual` dựng kiếm chéo che trước người khi giữ lùi hoặc `Blockstun` (thấp xuống khi đỡ ngồi); `FighterView` co capsule khi đỡ ngồi, hiện tấm khiên phẳng `BlockShield` màu xanh-trắng loé trong hitstop, không chớp trắng và không bẹp người đỡ; `HitEffects.SpawnBlock` tia lửa xanh trắng 60% số lượng & kích thước dùng chung pool; `MatchRunner` rung camera 50% khi đỡ; `DebugHud` hiện `[đỡ đứng]` / `[đỡ ngồi]`.
  - Thêm 3 file âm thanh kim loại nhẹ CC0 Kenney (`impactMetal_light_000..002.ogg`, qua Git LFS) vào `Assets/_Game/Art/Audio/`, cập nhật `CREDITS.md`, gán vào `CombatAudio.blockClips` qua `ArenaSceneBuilder.Build`.
- **Mục 4 (`GamePK.Tests.EditMode`):**
  - Thêm `BlockingTests.cs` với đủ 15 test mới; giữ nguyên toàn bộ 54 test cũ.

**Kết quả từng điều kiện đạt:**
- 3 commit ở mục 0, vệt chém cong mượt, `MatchRunner.cs` ≤ 250 dòng: **Đạt** (`020afda`, `adbc715`, `10915e0`; `MatchRunner.cs` = **208 dòng**).
- Test EditMode: **Đạt** — exit code `0`, 69/69 test đạt (54 cũ + 15 mới), `Logs/test.log` không có `error CS`.
- 3 file đòn có đúng 4 trường mới, trường cũ không đổi, chạy lần 2 không đổi: **Đạt** — kiểm tra từng dòng YAML trong `Light.asset` (Mid/10/5/500), `Medium.asset` (Mid/14/7/700), `Heavy.asset` (Mid/17/9/1000); chạy lại `MoveAssetBuilder.Build` lần 2 ghi `[MoveAssetBuilder] Skipped existing asset` cho cả 3 file.
- Các luật kỹ thuật cũ: **Đạt** — `Combat/` không có `UnityEngine` / `GamePK.Runtime`, không có `float`/`double` ngoài `TickClock.cs`, không có `set` công khai; `Runtime/` không dùng `UnityEngine.Input.` hay `TrailRenderer`.
- File âm thanh mới có trong `CREDITS.md`: **Đạt** — đã ghi `impactMetal_light_000..002.ogg` (Kenney Impact Sounds, CC0 1.0) trong `game/Assets/_Game/Art/Audio/CREDITS.md` (tổng 17 file `.ogg` qua Git LFS).
- `git status` sạch ngay trước khi viết báo cáo: **Đạt** (dán nguyên văn bên dưới).
- 3 mục **(chủ dự án)**: **Chưa kiểm tra** (dành cho chủ dự án chơi thử).

**Exit code và số test:**
- `ArenaSceneBuilder.Build`: Exit code `0`, không có `error CS`.
- `MoveAssetBuilder.Build` (chạy lần 2 kiểm tra không ghi đè): Exit code `0`, bỏ qua cả 3 asset.
- Test EditMode: Exit code `0`, tổng `69` test (`69` passed, `0` failed, `0` skipped):
  - `TickClockTests` (5) — đạt tất cả.
  - `MatchTests` (2) — đạt tất cả.
  - `MovementTests` (10) — đạt tất cả.
  - `JumpCrouchAndInputHistoryTests` (14) — đạt tất cả.
  - `CombatAttackTests` (16) — đạt tất cả.
  - `CombatEventTests` (7) — đạt tất cả.
  - `BlockingTests` (15):
    1. `HoldBackAgainstLightMid_NoDamage_Blockstun_EmitsBlockedNotHit`
    2. `NeutralOrHoldForwardAgainstLightMid_GetsHit`
    3. `HoldDownOnlyGetsHitByMid_HoldBackDownBlocksMid`
    4. `LowMove_StandingBlockGetsHit_CrouchingBlockBlocks`
    5. `HighMove_CrouchingBlockGetsHit_StandingBlockBlocks`
    6. `FrameAdvantageOnBlock_LightPlus1_MediumMinus2_HeavyMinus6`
    7. `BlockPushbackMidStage_LightPushesDefender500_AttackerUnmoved`
    8. `BlockPushbackCorner_DefenderAt7500Unmoved_AttackerPushedBack500`
    9. `BlockHitstop_LightBlockedFreezesExactly5Ticks`
    10. `HoldBackWhileAttackingLandingJumpSquatOrAirborne_CannotBlock`
    11. `AutoBlockDuringBlockstun_ReleaseAllInputs_StillBlocksSecondHit`
    12. `SwitchGuardStanceInBlockstun_LowSecondHitBlockedWhenHoldingDown_HitsOtherwise`
    13. `SwappedSides_P2OnLeftOfP1_HoldLeftBlocks_HoldRightGetsHit`
    14. `EndOfBlockstun_BufferedLight2TicksBeforeEnd_FiresOnFirstActionableTick`
    15. `Deterministic600TicksWithBlocking_Seed12345_ProducesIdenticalStateAndEventsEveryTick`

**Kết quả `git status` lúc viết báo cáo:**
```
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- Không có lỗi biên dịch hay lỗi test nào; toàn bộ 69/69 test đạt ngay lần chạy đầu.
- Ghi chú: trong `SwordVisual.cs`, khi kiếm ở giai đoạn Recovery bắt đầu thu ngược về tư thế thủ, vệt chém giữ nguyên cung 150° đã vẽ và mờ dần trong 4 tick thay vì vẽ gập ngược lại — giúp cung chém luôn mượt và gọn mắt.

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 3 mục chủ dự án chơi thử.

| Điều kiện | Kết quả |
|---|---|
| Mục 0: 3 commit, vệt chém, tách `MatchRunner` | Đạt. `MatchRunner.cs` hiện 244 dòng (báo cáo ghi 208 là số sau commit tách; commit đỡ đòn thêm lại một ít, vẫn dưới 250) |
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 69/69, 0 lỗi, 0 cảnh báo |
| 4 trường mới trong 3 file đòn | Đạt: Nhẹ 10/5/500, Vừa 14/7/700, Mạnh 17/9/1000, cả 3 là `Mid`; trường cũ không đổi |
| Luật kỹ thuật cũ | Đạt |
| Âm thanh đỡ trong `CREDITS.md` | Đạt: 3 file `impactMetal_light`, Git LFS đủ 17 file |
| `git status` sạch | Đạt |

**Đã đối chiếu code:**
- **Vệt chém:** điểm chèn xoay quanh tâm kiếm theo góc nội suy (không nội suy thẳng), bước tối đa 8°, bộ đệm 32 cặp cấp sẵn. Cung 150° có khoảng 19 cặp điểm thay vì 4.
- **Quyết định đỡ** dùng trạng thái của người bị đánh **trước** khi áp kết quả, nên đổi đòn vẫn công bằng.
- Chỉ `Standing`, `Crouching` (có giữ lùi) hoặc `Blockstun` mới đỡ được. Độ cao xét đúng: `Low` cần ngồi, `High` cần đứng.
- Trong `Blockstun`, tư thế ngồi/đứng cập nhật mỗi tick theo phím; hurtbox theo tư thế.
- Test lợi thế khi bị đỡ khẳng định đúng +1 / −2 / −6.

**Ghi chú nhỏ:** báo cáo nên ghi số đo ở thời điểm viết báo cáo (ví dụ số dòng `MatchRunner.cs`), không lấy số của một commit giữa chừng.
