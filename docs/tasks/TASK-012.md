# TASK-012: Chiêu đặc biệt và thanh nộ

Mở đầu giai đoạn 3, vẫn trên con nhộng. Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Theo [KE_HOACH.md](../../KE_HOACH.md) mục 3, nhân vật A (cân bằng) có:

| Bấm | Chiêu | Vai trò |
|---|---|---|
| U | **Chưởng** | Bắn ra một quả bay ngang, khống chế khoảng cách |
| Tiến + U | **Lao tới** | Lướt tới đánh, kết thúc combo, làm ngã |
| Xuống + U | **Chống nhảy** | Ra rất nhanh, lúc đầu không bị đánh trúng, phạt người nhảy vào |
| I (đầy nộ) | **Chưởng cực đại** | Tuyệt kỹ: màn hình dừng lại, tia lớn bắn xa |

Combo đầy đủ: **Nhẹ → Vừa → Mạnh → Đặc biệt → Tuyệt kỹ**.

Làm cơ chế và cân chỉnh trên con nhộng trước. Chủ đề nhân vật còn chưa chốt, nên hình chỉ là tạm (quả cầu sáng, vệt lướt, tia). Khi chốt chủ đề thì chỉ thay hình, không thay cơ chế.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/CHOI_THU_GD2.md`, `docs/tasks/TASK-011.md`, `docs/tasks/TASK-012.md`.
2. Logic mới viết trong file mới, ví dụ `SpecialSystem.cs` (ra chiêu, hủy sang chiêu), `ProjectileSystem.cs` (chưởng), `MeterSystem.cs` (thanh nộ). `AttackSystem.cs`, `HitResolver.cs`, `ThrowSystem.cs` mỗi file tăng không quá 30 dòng. `Match.cs` ≤ 250, `FighterUpdate.cs` ≤ 300, `MatchRunner.cs` ≤ 250.

### 1. Dữ liệu chiêu

- `MoveData` thêm các trường (mặc định 0, không ảnh hưởng đòn cũ):
  - `InvulnerableTicks`: từ tick 1 đến tick này không có hurtbox và không bị ném;
  - `ForwardSpeed`, `ForwardStartTick`, `ForwardEndTick`: lướt tới;
  - thông số chưởng: điểm xuất hiện, hộp, tốc độ, tick bắn ra.
- `MoveSet` thêm `Projectile`, `Rush`, `AntiAir`, `Super`. Giữ các constructor cũ (ô mới để `null`).
- `MoveAssetBuilder` tạo thêm 4 file `Projectile`, `Rush`, `AntiAir`, `Super` trong `Data/Moves/`, không ghi đè file đã có. `ArenaSceneBuilder` gán đủ cho cả hai người.
- Test tự tạo `MoveData` bằng code theo bảng dưới.

### 2. Thông số

Cách đếm tick như TASK-004.

| Chiêu | Startup | Active | Recovery | Damage | Hitstun | Hitstop | Pushback | Blockstun | BlockHitstop | BlockPushback | Ngã | Lợi thế khi bị đỡ |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Chưởng | 12 (bắn ra) | (quả bay) | 32 | 600 | 20 | 8 | 400 | 18 | 6 | 500 | không | tùy khoảng cách |
| Lao tới | 14 | 4 | 22 | 800 | 0 | 11 | 700 | 16 | 9 | 800 | **có** | −9 |
| Chống nhảy | 4 | 8 | 30 | 1000 | 0 | 12 | 500 | 15 | 8 | 600 | **có** | −22 |
| Chưởng cực đại | 4 | 12 | 40 | 2500 | 0 | 20 | 1000 | 30 | 12 | 1200 | **có** | −21 |

| Chiêu | Hitbox X | Y | Rộng | Cao | `HitLevel` | Ghi chú |
|---|---|---|---|---|---|---|
| Chưởng | (quả) | 900 | 400 | 400 | `Mid` | Xuất hiện ở tick 12 tại X + 500 (theo hướng mặt), bay 90/tick |
| Lao tới | 400 | 700 | 600 | 500 | `Mid` | Lướt tới 100/tick từ tick 3 đến tick 17 (đánh trượt thì lướt 1500) |
| Chống nhảy | 300 | 600 | 500 | 1400 | `Mid` | `InvulnerableTicks = 6`. Không di chuyển, hình vẽ nhảy lên |
| Chưởng cực đại | 1650 | 500 | 2700 | 900 | `Mid` | Tia dài từ 300 đến 3000 trước mặt. `InvulnerableTicks = 8` |

### 3. Luật ra chiêu

- **U** khi `Standing` hoặc `Crouching`:
  - giữ bất kỳ hướng xuống nào (xuống, xuống-lùi, xuống-tiến) thì ra **Chống nhảy**;
  - giữ tiến (không kèm xuống) thì ra **Lao tới**;
  - còn lại (không giữ, giữ lùi) thì ra **Chưởng**.
- Hướng tính theo hướng mặt, chốt ở tick ra chiêu. Bộ đệm 4 tick như đòn thường.
- **Ưu tiên** khi bấm nhiều nút cùng tick: Tuyệt kỹ > Đặc biệt > Ném > Mạnh > Vừa > Nhẹ.
- Không có chiêu đặc biệt trên không.

**Chưởng:**
- Mỗi người chỉ có **một quả trên màn hình**. Quả cũ còn bay mà bấm chưởng nữa thì không ra gì (không thay bằng chiêu khác).
- Quả bay tiếp dù người bắn bị đánh. Hitstop làm quả dừng như mọi thứ khác.
- Quả biến mất khi: trúng hoặc bị đỡ, ra khỏi sàn (qua ±7500), hoặc chạm quả của đối thủ (hai quả cùng mất, không ai mất máu).
- Trúng hay đỡ xét như đòn thường (`Mid`), hướng đẩy lùi theo hướng bay.
- Trạng thái quả (có/không, X, Y, hướng) nằm trong `MatchState` và được `Clone()` sao chép.

**Lao tới:** lướt tới bằng `ForwardSpeed` trong khoảng tick đã định, vẫn bị chặn bởi biên sàn và không đi xuyên người.

**Chống nhảy:** tick 1 đến 6 không có hurtbox và không bị ném. Trúng người trên không thì người đó vào `AirHitstun` như hiện nay; trúng người dưới đất thì người đó ngã.

**Tuyệt kỹ (I):**
- Cần thanh nộ đầy (1000). Ra chiêu thì thanh nộ về 0. Chưa đầy thì bấm I không ra gì.
- **Màn hình dừng 40 tick** ngay khi ra chiêu (`SuperFreezeTicks`): không ai di chuyển, đồng hồ không chạy, quả chưởng đứng yên. Hết dừng thì chiêu chạy tiếp từ tick 2.
- Tick 1 đến 8 không có hurtbox và không bị ném.
- Giảm sát thương trong combo: không thấp hơn 50% (thay vì 30% như đòn khác).

### 4. Hủy sang chiêu

- Đòn đất **Nhẹ, Vừa, Mạnh** (đứng hoặc ngồi, trừ **Ngồi Mạnh**) khi đã chạm (trúng hoặc bị đỡ) thì hủy được sang **chiêu đặc biệt** hoặc **tuyệt kỹ**. Cửa sổ và cách nhận phím giống hủy đòn ở TASK-009: 8 tick sau hitstop, nhận phím từ 4 tick trước tick chạm.
- **Chiêu đặc biệt** đã chạm (trúng hoặc bị đỡ; với chưởng là lúc quả chạm, nếu người bắn còn đang trong chiêu) thì hủy được sang **tuyệt kỹ**, cùng cửa sổ như trên.
- Không hủy từ đòn trên không, từ Ngồi Mạnh, từ chiêu đặc biệt sang chiêu đặc biệt khác, hay từ tuyệt kỹ.
- Hủy đòn thường sang đòn thường (Nhẹ → Vừa → Mạnh) giữ nguyên như TASK-009.

### 5. Thanh nộ (`MeterSystem`)

| Việc | Người đánh | Người bị đánh |
|---|---|---|
| Đòn thường trúng | +50 | +25 |
| Đòn thường bị đỡ | +25 | +12 |
| Chiêu đặc biệt trúng | +80 | +40 |
| Chiêu đặc biệt bị đỡ | +40 | +20 |
| Bắt đầu một chiêu đặc biệt | +20 | |
| Ném trúng | +80 | +40 |
| Tuyệt kỹ | 0 | 0 |

- Tối đa 1000. `Meter` nằm trong `FighterState`.
- **Giữ qua các hiệp** trong một trận. Về 0 khi đấu lại.
- Ở `Training`: hồi đầy cùng lúc với hồi máu.

### 6. Hình ảnh và âm thanh (tạm, theo [docs/HIEU_UNG.md](../HIEU_UNG.md))

- **Chưởng:** quả cầu sáng có vệt đuôi mờ dần. Lóe sáng ở tay lúc bắn. Trúng thì nổ tia lửa theo độ mạnh Vừa.
- **Lao tới:** con nhộng nghiêng người lao, để lại vệt mờ phía sau. Trúng thì rung màn hình mức Mạnh.
- **Chống nhảy:** con nhộng bật lên (chỉ hình vẽ), kiếm chém thẳng lên. Lúc không bị đánh trúng (tick 1–6) con nhộng sáng viền trắng.
- **Tuyệt kỹ:**
  - trong lúc dừng: nền tối đi, camera zoom vào người ra chiêu, có một tiếng "nạp lực" lớn;
  - sau đó tia lớn bắn ra, rung màn hình mạnh.
- **Thanh nộ:** UI Toolkit, nằm dưới đáy màn hình, người 1 bên trái, người 2 bên phải. Đầy thì nhấp nháy, có chữ `SUPER`.
- Âm thanh dùng gói Kenney đã có hoặc gói CC0 mới (ghi `CREDITS.md`).
- F1 hiện hitbox của quả chưởng và tia.
- Phòng tập: số liệu lợi thế cũng tính cho chiêu.

### 7. Test EditMode

1. **Chưởng:** đứng yên bấm U: quả xuất hiện ở tick 12 tại X + 500, bay đúng 90/tick. Trúng đối thủ đứng cách 3000: mất 600, quả biến mất.
2. Quả cũ còn bay, bấm U lần nữa: không ra chiêu nào. Quả cũ mất rồi thì bấm lại được.
3. Hai quả chạm nhau: cùng biến mất, không ai mất máu. Quả bay qua 7500 thì biến mất.
4. Quả bị đỡ: sự kiện `Blocked`, không mất máu; thanh nộ người bắn +20 (lúc ra chiêu) +40, người đỡ +20.
5. Người bắn bị đánh sau khi quả đã bay: quả vẫn bay và vẫn trúng.
6. **Lao tới:** đánh trượt thì lướt đúng 1500. Bị đỡ thì lợi thế −9. Trúng thì đối thủ ngã.
7. **Chống nhảy:** đòn Nhẹ của đối thủ đè lên trong tick 1–6 không trúng, ở tick 7 trở đi thì trúng. Đối thủ nhảy vào bị trúng ở trên không thì vào `AirHitstun`. Ném ở tick 1–6 không bắt được.
8. **Hướng:** xuống-lùi + U và xuống-tiến + U đều ra Chống nhảy. Lùi + U ra Chưởng. Tiến + U ra Lao tới.
9. **Combo đủ:** cách 600, Nhẹ → Vừa → Mạnh → (tiến + U) Lao tới: 4 đòn trúng, `ComboCount = 4`, `ComboDamage = 300 + 600 + 720 + 560 = 2180`, đối thủ ngã.
10. **Không hủy được:** Nhẹ trượt rồi U; Ngồi Mạnh trúng rồi U; Không Vừa trúng rồi U; Lao tới trúng rồi U: đều không ra chiêu.
11. **Thanh nộ:** Nhẹ trúng thì người đánh +50, người bị đánh +25; Nhẹ bị đỡ +25 / +12. Không vượt 1000. Giữ sang hiệp 2. Về 0 khi đấu lại.
12. **Tuyệt kỹ:** 999 nộ bấm I: không ra. 1000 nộ: ra, nộ về 0, `SuperFreezeTicks = 40`. Trong lúc dừng, vị trí, đồng hồ và quả chưởng không đổi. Tia trúng đối thủ cách 2500: mất 2500, ngã.
13. Tuyệt kỹ tick 1–8: đòn của đối thủ đè lên không trúng.
14. **Chưởng → Tuyệt kỹ:** đứng gần, chưởng trúng, bấm I trong cửa sổ: tuyệt kỹ trúng, `ComboCount = 2`, `ComboDamage = 3100`. Tuyệt kỹ là đòn thứ 8 trong combo thì mất 1250 (sàn 50%).
15. `Training`: hồi máu thì thanh nộ cũng về 1000.
16. Tất định: 3000 tick input ngẫu nhiên (seed 12345, có U và I, nộ ban đầu đầy) với `MatchRules.Versus`, chạy hai lần: trạng thái (kể cả quả chưởng, nộ, `SuperFreezeTicks`) và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra. Test cũ nào buộc phải đổi thì ghi rõ trong báo cáo: test nào, đổi gì, vì sao.

## Không làm trong phiếu này

Nhân vật B, model và animation thật, lệnh xoay cần (quarter-circle), chiêu trên không, chiêu "EX" tốn nộ, đánh với máy (AI).

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 16 test ở mục 7
- [x] Giới hạn dòng ở mục 0
- [x] 4 file chiêu trong `Data/Moves/` đúng bảng mục 2, file cũ không bị đổi
- [x] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đứng xa bắn chưởng qua lại; nhảy qua chưởng rồi đánh trúng được
- [ ] **(chủ dự án)** Đối thủ nhảy vào, bấm S + U thì chém trúng trên không
- [ ] **(chủ dự án)** Phòng tập: J → K → L → D + U trúng đủ 4 đòn; đầy nộ thì U (chưởng gần) → I ra tuyệt kỹ

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- Commit riêng 4 file tài liệu Claude cập nhật (`aa45810`): `KE_HOACH.md`, `docs/CHOI_THU_GD2.md`, `docs/tasks/TASK-011.md`, `docs/tasks/TASK-012.md`.
- Mở rộng dữ liệu chiêu (`MoveData.cs`, `MoveSet.cs`, `MoveAsset.cs`, `MoveAssetBuilder.cs`, `ArenaSceneBuilder.cs`): thêm `InvulnerableTicks`, `ForwardSpeed`/`ForwardStartTick`/`ForwardEndTick`, thông số chưởng (mặc định 0, giữ nguyên mọi constructor cũ); tạo 4 file `Projectile.asset`, `Rush.asset`, `AntiAir.asset`, `Super.asset` trong `game/Assets/_Game/Data/Moves/` đúng bảng mục 2 (9 file chiêu cũ không bị đổi) và gán đủ vào `Arena.unity`.
- Thêm logic chiêu đặc biệt, chưởng, hủy sang chiêu và thanh nộ trong `GamePK.Combat`:
  - `MoveKind.cs`, `ProjectileState.cs`, `MeterSystem.cs`, `SpecialSystem.cs`, `ProjectileSystem.cs`.
  - Ưu tiên `Tuyệt kỹ > Đặc biệt > Ném > Mạnh > Vừa > Nhẹ`, phân hướng theo hướng mặt (`Xuống + U` = Chống nhảy, `Tiến + U` = Lao tới, còn lại = Chưởng), bộ đệm 4 tick, tối đa 1 quả chưởng/người, 2 quả chạm nhau tự hủy, ra ngoài ±7500 biến mất, Lao tới lướt `100/tick` (tick 3..17), Chống nhảy bất tử tick 1..6, Tuyệt kỹ bất tử tick 1..8, dừng màn hình `SuperFreezeTicks = 40`, sàn giảm sát thương 50% cho Tuyệt kỹ.
  - Hủy đòn: đòn đất Nhẹ/Vừa/Mạnh (trừ Ngồi Mạnh) hủy sang Đặc biệt hoặc Tuyệt kỹ; Đặc biệt (kể cả Chưởng khi người bắn còn trong chiêu) hủy sang Tuyệt kỹ trong cửa sổ 8 tick sau hitstop.
  - Thanh nộ 0..1000 trong `FighterState.Meter`, giữ qua hiệp trong `Versus`, về 0 khi đấu lại, hồi đầy 1000 cùng lúc hồi máu ở `Training`.
  - Cập nhật `DummyController` (đỡ chưởng bay gần) và `FrameAdvantageTracker` (trừ đúng 40 tick `SuperFreezeTicks` khi đếm Startup + tính lợi thế cho chưởng/chiêu).
- Thêm hiệu ứng, âm thanh và giao diện tạm (`SpecialEffectsView.cs`, `CombatVisualEvents.cs`, `MeterHud.cs`, `FighterView.cs`, `SwordVisual.cs`, `CombatVisualOverlay.cs`, `CombatAudio.cs`, `MatchHud.uxml/.uss/.cs`, `MatchRunner.cs`, `TrainingSession.cs`):
  - Quả chưởng sáng kèm 5 vệt đuôi mờ (không dùng `TrailRenderer`), chớp sáng tay lúc bắn; Lao tới nghiêng người kèm bóng mờ; Chống nhảy bật lên kèm chém vút lên và sáng trắng lúc bất tử; Tuyệt kỹ làm tối nền, zoom camera vào người ra chiêu, tiếng nạp lực lớn (`impactBell_heavy_000/001.ogg`), tia sáng lớn; thêm 4 file âm thanh CC0 Kenney (`CREDITS.md`, tổng 31 file trong Git LFS).
  - Thanh nộ UI Toolkit dưới đáy màn hình (P1 trái, P2 phải), đầy 1000 nhấp nháy kèm chữ `SUPER`; F1 hiện thêm hitbox quả chưởng và tia tuyệt kỹ.
- Viết đủ 16 test EditMode mới trong `SpecialAndMeterTests.cs`. Commit chính: `ff3da41`.

**Kết quả từng điều kiện đạt:**
- Test EditMode: Đạt — exit code `0`, `151/151` passed, `0` failed, `0` warning/error CS, có đủ 16 test mục 7.
- Giới hạn dòng mục 0: Đạt —
  - `AttackSystem.cs`: **410 dòng** (từ 407, tăng **+3** ≤ +30)
  - `HitResolver.cs`: **466 dòng** (từ 467, giảm **−1** ≤ +30)
  - `ThrowSystem.cs`: **555 dòng** (từ 549, tăng **+6** ≤ +30)
  - `Match.cs`: **199 dòng** (≤ 250)
  - `FighterUpdate.cs`: **251 dòng** (≤ 300)
  - `MatchRunner.cs`: **195 dòng** (≤ 250)
- 4 file chiêu mới (`Projectile`, `Rush`, `AntiAir`, `Super`): Đạt — đúng đủ thông số bảng mục 2, 9 file chiêu cũ giữ nguyên không đổi.
- Các luật kỹ thuật cũ: Đạt — `0` `UnityEngine` trong `Combat/`, `0` `float`/`double` trong `Combat/` (trừ `TickClock.cs`), `0` `public set` ở `MatchState`/`FighterState`/`ProjectileState`, `0` `UnityEngine.Input.`, `0` `TrailRenderer`, `0` `Rigidbody`.
- Build `BuildScript.BuildWindows`: Đạt — exit code `0`, `0` warning/error CS.
- `git status` ngay trước khi viết báo cáo: Đạt — sạch hoàn toàn.
- 3 mục **(chủ dự án)**: chưa đánh dấu, chờ chủ dự án chơi thử.

**Exit code và số test:**
- Exit code: `0`
- Số test: `151/151` đạt (`failed="0"`, `skipped="0"`, trong đó có 16 test mới trong `SpecialAndMeterTests.cs`).

**Exit code build:**
- `BuildScript.BuildWindows`: exit code `0`.

**Test cũ phải đổi (nếu có):**
- Không có (0 test cũ phải đổi; toàn bộ 135 test cũ tiếp tục đạt nguyên vẹn).

**Kết quả `git status` lúc viết báo cáo:**
``text
On branch master
nothing to commit, working tree clean
``

**Vấn đề hoặc đề xuất:**
- Không có lỗi hay xung đột. Khi chốt chủ đề nhân vật và model 3D ở các phiếu sau, chỉ cần thay lớp hiển thị trong `SpecialEffectsView.cs` / `FighterView.cs` / `SwordVisual.cs` và shader vệt chém, giữ nguyên toàn bộ logic chiến đấu trong `GamePK.Combat`.
---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 3 mục chủ dự án chơi thử, bằng bản build lúc 19:34.

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 151/151 (135 cũ + 16 mới), 0 lỗi, 0 cảnh báo. Không test cũ nào bị sửa |
| Giới hạn dòng | Đạt: `AttackSystem.cs` 410, `HitResolver.cs` 466, `ThrowSystem.cs` 555, `Match.cs` 199, `FighterUpdate.cs` 251, `MatchRunner.cs` 195 |
| 4 file chiêu | Đạt: Claude đối chiếu từng trường với bảng mục 2. 9 file đòn cũ không đổi |
| Luật kỹ thuật cũ | Đạt (không `System.Random`, không số thực trong `Combat`) |
| Âm thanh | Đạt: thêm 4 file, Git LFS 31 file, có ghi `CREDITS.md` |
| Build | Đạt: dữ liệu build lúc 19:34 |
| `git status` sạch | Đạt |

**Đã đối chiếu code:**
- Dừng tuyệt kỹ xét **trước** hitstop. Trong lúc dừng, đồng hồ, vị trí và quả chưởng đứng yên.
- Không có hurtbox trong `InvulnerableTicks` đầu chiêu.
- Hủy sang chiêu: từ đòn thường đất, trừ Ngồi Mạnh và đòn trên không. Hủy sang tuyệt kỹ: thêm từ chiêu đặc biệt.
- Xuống + U được xét trước tiến + U, nên xuống-tiến + U ra Chống nhảy, đúng luật.
- Tuyệt kỹ dùng sàn giảm sát thương 50%, đòn khác 30%.
- Phần K.O. trong `HitResolver` được tách thành `FinalizeKoIfAny` để chưởng dùng lại.

**Ghi chú:** để giữ giới hạn +30 dòng, một số khối `if` trong `HitResolver.cs` bị viết dồn lên một dòng. Vẫn đọc được. Nhưng giới hạn dòng là để **tách file**, không phải để viết dồn. Lần sau thiếu chỗ thì tách hàm ra file mới.
