# TASK-010: Ném

Giai đoạn 2 (phần 7/7, phiếu cuối). Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Hiện nay đối thủ chỉ cần giữ lùi (đúng tầm cao) là an toàn. **Ném** phá thế đó: ném không đỡ được. Người bị ném chỉ thoát được nếu bấm nút **gỡ ném** kịp lúc. Đánh hay ném là cái đoán cốt lõi của game đối kháng. Nhất là ngay lúc đối thủ vừa đứng dậy sau cú quét: họ phải đoán sẽ bị đánh hay bị ném.

Xong phiếu này là xong giai đoạn 2. Chủ dự án chơi thử kỹ để quyết định lối đánh đã vui chưa, rồi mới sang giai đoạn 3 làm nhân vật thật.

## Phím

- **Ném = bấm Nhẹ + Vừa cùng lúc**: người 1 `J + K`; người 2 `1 + 2` hoặc tay cầm `X + Y`.
- Giữ **lùi** lúc ném trúng thì **ném ra sau lưng** (hai người đổi bên).
- **Gỡ ném:** người bị ném cũng bấm Nhẹ + Vừa trong thời gian cho phép.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-009.md`, `docs/tasks/TASK-010.md`.
2. Toàn bộ logic ném viết trong file mới, ví dụ `ThrowSystem.cs`. `AttackSystem.cs` (405 dòng) và `HitResolver.cs` (464 dòng) chỉ thêm lời gọi, mỗi file không tăng quá 30 dòng. `Match.cs` vẫn không quá 400 dòng.

### 1. Thông số (`CombatConfig`)

| Hằng số | Giá trị | Ý nghĩa |
|---|---|---|
| `ThrowStartup` | 5 | Ném bắt được đối thủ ở tick 5 và 6 của động tác |
| `ThrowActive` | 2 | |
| `ThrowWhiffRecovery` | 25 | Ném hụt: tổng 4 + 2 + 25 = 31 tick, dễ bị phạt |
| `ThrowRange` | 850 | Khoảng cách tâm đến tâm tối đa để bắt được |
| `ThrowDamage` | 1200 | |
| `ThrowAnimTicks` | 30 | Thời gian hoạt cảnh ném, tính từ tick bắt được |
| `ThrowTechWindow` | 10 | Người bị ném bấm gỡ trong 10 tick đầu của hoạt cảnh |
| `ThrowLandDistance` | 1100 | Khoảng cách từ người ném đến chỗ người bị ném rơi xuống |
| `ThrowRecovery` | 30 | Người ném còn bận sau hoạt cảnh; người bị ném nằm `KnockdownTicks` (50), nên người ném lợi **+20** |
| `ThrowTechSeparation` | 1200 | Gỡ ném xong, hai người bị đẩy ra cách nhau ít nhất chừng này |
| `ThrowTechRecovery` | 18 | Cả hai cùng bận sau khi gỡ, không ai lợi |

### 2. Luật

**Ra ném:**
- Ra được từ `Standing` hoặc `Crouching` (giữ hướng nào cũng được).
- Xét ném **trước** đòn đánh thường. Nhẹ + Vừa bấm cùng tick thì ra ném, không ra đòn Vừa.
- **Nới 1 tick:** bấm nút này trước nút kia 1 tick vẫn tính. Tick trước đã ra Nhẹ (hoặc Vừa) và đòn đó **mới ở tick đầu tiên** thì đòn đó bị thay bằng ném.
- Phím dùng cho ném được đánh dấu đã dùng (`LastConsumedAttackTick`), không sinh thêm đòn khác.
- Ném **không** phải đích hủy đòn (không hủy Nhẹ sang ném).

**Bắt được khi**, ở tick 5 hoặc 6 của động tác:
- hai người cách nhau không quá `ThrowRange`, cả hai đang ở mặt đất (Y = 0);
- người bị ném ở một trong các trạng thái `Standing`, `Crouching`, `Attacking` (đòn đất), `JumpSquat`, `Landing`.

Đang `Hitstun`, `Blockstun`, `KnockedDown`, trên không hoặc đang trong hoạt cảnh ném khác thì **không** bị ném. Không bắt được thì ném hụt, chạy hết 31 tick.

**Đánh và ném cùng tick:** đòn đánh trúng người đang ném (người ném vẫn có hurtbox bình thường suốt động tác) thì đòn đánh thắng. Người ném bị khựng, ném mất. Cùng một tick có cả cú đánh trúng lẫn ném bắt được thì **đòn đánh thắng**.

**Hai người cùng ném bắt được nhau cùng tick:** tự động gỡ (xem dưới).

**Bắt được:**
- Cả hai vào hoạt cảnh ném `ThrowAnimTicks` tick: người ném ở `Throwing`, người bị ném ở `Thrown`. Không ai nhận input, trừ nút gỡ của người bị ném.
- Không có hurtbox, không đẩy nhau. Đồng hồ vẫn chạy.
- **Hướng ném** chốt ở tick bắt được: người ném giữ lùi thì ném ra sau, còn lại ném ra trước.
- Phát sự kiện `ThrowGrab`.

**Gỡ ném:**
- Trong `ThrowTechWindow` tick đầu của hoạt cảnh, người bị ném có lần bấm Nhẹ + Vừa (nới 1 tick như trên) thì gỡ được.
- Gỡ được: không mất máu. Hai người bị đẩy ra xa nhau, mỗi người một nửa, đến khi cách nhau ít nhất `ThrowTechSeparation` (vẫn chặn biên sàn). Cả hai bận `ThrowTechRecovery` tick rồi về `Standing`. Phát sự kiện `ThrowTech`.

**Hết hoạt cảnh mà không gỡ:**
- Người bị ném mất `ThrowDamage` (không giảm theo combo). `ComboCount = 1`, `ComboDamage = 1200`.
- Người bị ném rơi xuống cách người ném `ThrowLandDistance`, phía trước hoặc phía sau tùy hướng ném. Chặn biên sàn; nếu bị chặn sát người ném thì đẩy nhau như thường. Rồi vào `KnockedDown` `KnockdownTicks` tick.
- Ném ra sau: người ném quay mặt theo vị trí mới.
- Người ném bận `ThrowRecovery` tick rồi về `Standing`.
- Phát sự kiện `ThrowLand`, kèm độ mạnh `Heavy` cho rung màn hình và âm thanh.
- Hết máu thì K.O. như TASK-005 (đứng hình 40, hất văng, nằm), không dùng `KnockedDown` của ném.

### 3. Hình ảnh và âm thanh (con nhộng)

- **Bắt được:** người ném vươn tay hoặc chuôi kiếm ra trước. Người bị ném bị nhấc lên, vẽ một vòng cung, rồi rơi xuống đúng chỗ rơi ở tick cuối hoạt cảnh. Chỉ là hình vẽ: vị trí trong `GamePK.Combat` đổi một lần ở tick cuối, `FighterView` tự nội suy đường cung để vẽ.
- **Rơi xuống:** rung màn hình mức Mạnh, tiếng ngã đã có từ TASK-008.
- **Gỡ ném:** chớp trắng giữa hai người, tiếng kim loại ngắn. Hiện chữ `TECH` nhỏ dưới thanh máu của người gỡ khoảng 1 giây (UI Toolkit, tiếng Anh không dấu).
- F1 hiện vòng tầm ném (`ThrowRange`) quanh người đang ném.
- `DebugHud` (F4) thêm dòng: lần cuối ném trúng / gỡ / hụt.

### 4. Test EditMode

1. **Ném trúng:** cách 700, người 1 bấm Nhẹ + Vừa cùng tick, người 2 đứng yên. Bắt được ở tick 5. Hết 30 tick hoạt cảnh: người 2 mất 1200 máu, `KnockedDown`, đứng ở X = X người 1 + 1100 (theo hướng mặt). Người 1 bận thêm 30 tick, người 2 đứng dậy sau 50 tick: người 1 lợi đúng +20.
2. **Nới 1 tick:** Nhẹ ở tick t, Vừa ở tick t + 1: ra ném, không ra đòn Nhẹ. Vừa ở tick t + 2: đòn Nhẹ vẫn chạy, không ném.
3. **Ném hụt:** cách 900: không bắt được, người 1 bận đúng 31 tick. Đòn Nhẹ của người 2 trong lúc đó trúng người 1.
4. **Ném thắng đỡ:** người 2 giữ lùi (đứng) và giữ xuống-lùi (ngồi): đều bị ném.
5. **Không ném được** người đang `Hitstun`, `Blockstun`, `KnockedDown`, trên không: ném hụt.
6. **Gỡ ném:** người 2 bấm Nhẹ + Vừa ở tick thứ 5 của hoạt cảnh: không mất máu, có sự kiện `ThrowTech`, hai người cách nhau ít nhất 1200, cả hai bận đúng 18 tick.
7. **Gỡ muộn:** bấm ở tick thứ 11 của hoạt cảnh: không gỡ được, vẫn mất 1200.
8. **Hai người cùng ném cùng tick** khi ở trong tầm: tự gỡ, không ai mất máu.
9. **Đánh thắng ném:** người 2 ra Nhẹ sao cho trúng người 1 lúc người 1 đang ở tick 3 của động tác ném: người 1 bị khựng, không có `ThrowGrab`.
10. **Ném ra sau:** người 1 giữ lùi khi bắt được: hết hoạt cảnh, người 2 ở phía sau lưng người 1 cũ (đổi bên), người 1 quay mặt về phía người 2.
11. **Ném vào góc:** người 2 sát biên phải, người 1 ném ra trước về phía biên: người 2 bị chặn ở 7500, hai người không chồng lên nhau.
12. **K.O. bằng ném:** người 2 còn 1000 máu: có sự kiện `KO`, đi theo luồng K.O.
13. **Không ném trong `RoundEnd`, `Intro`:** bấm Nhẹ + Vừa không ra gì.
14. Tất định: 3000 tick input ngẫu nhiên (seed 12345, có bấm ném và gỡ) với `MatchRules.Versus`, chạy hai lần: trạng thái và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra. Nếu một test cũ bấm Nhẹ + Vừa cùng lúc và nay ra ném thay vì đòn Vừa, ghi rõ trong báo cáo: test nào, sửa gì.

## Không làm trong phiếu này

Ném trên không, ném đặc biệt (lệnh), "bảo vệ ném" sau khi đứng dậy, đòn đặc biệt, nhân vật thật.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 14 test ở mục 4
- [x] Logic ném ở file riêng. `AttackSystem.cs`, `HitResolver.cs` mỗi file tăng không quá 30 dòng. `Match.cs` ≤ 400, `MatchRunner.cs` ≤ 250
- [x] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đối thủ giữ lùi đỡ: J + K sát người là ném được
- [ ] **(chủ dự án)** Bị ném, bấm J + K (hoặc 1 + 2) kịp thì gỡ được, hiện `TECH`
- [ ] **(chủ dự án)** Sau cú quét, lúc đối thủ đứng dậy, phải đoán bị đánh hay bị ném

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- **Mục 0 (Chuẩn bị):**
  - Commit riêng các file tài liệu (`8a4833d`: `KE_HOACH.md`, `docs/tasks/TASK-009.md`, `docs/tasks/TASK-010.md`).
  - Viết toàn bộ logic ném trong file mới `game/Assets/_Game/Scripts/Combat/ThrowSystem.cs`; giữ `AttackSystem.cs` và `HitResolver.cs` tăng tối thiểu (+2 và +3 dòng).
- **Mục 1, 2, 4 (`GamePK.Combat` & EditMode Tests, commit `a332e02`):**
  - Thêm đủ các hằng số vào `CombatConfig`: `ThrowStartup = 5`, `ThrowActive = 2`, `ThrowWhiffRecovery = 25` (`ThrowTotalWhiffTicks = 31`), `ThrowRange = 850`, `ThrowDamage = 1200`, `ThrowAnimTicks = 30`, `ThrowTechWindow = 10`, `ThrowLandDistance = 1100`, `ThrowRecovery = 30`, `ThrowTechSeparation = 1200`, `ThrowTechRecovery = 18`.
  - Thêm các trạng thái mới vào `FighterAction` (`ThrowAttempt`, `Throwing`, `Thrown`, `ThrowRecovering`), các sự kiện mới vào `CombatEventType` (`ThrowGrab`, `ThrowTech`, `ThrowLand`), và các trường trạng thái ném (`internal set` / `internal`) vào `FighterState`.
  - Cài đặt đầy đủ luật trong `ThrowSystem.cs`:
    - Ra ném từ `Standing`/`Crouching` (xét trước đòn thường), hỗ trợ nới 1 tick (thay Nhẹ/Vừa trên đất ở tick 1 bằng ném, không cho phép thay đòn bắt đầu từ chain cancel), đánh dấu `LastConsumedAttackTick`.
    - Bắt ở tick 5–6 trong `ThrowRange = 850` (cả hai ở `Y = 0`), chỉ bắt các trạng thái hợp lệ (phá đỡ đứng/ngồi, không bắt `Hitstun`/`Blockstun`/`KnockedDown`/trên không/hoạt cảnh ném khác), ném hụt bận đúng 31 tick.
    - Đòn đánh thắng ném nếu cùng tick (`HitResolver` chạy trước `ThrowSystem`). Hai người cùng ném bắt nhau cùng tick tự động gỡ.
    - Hoạt cảnh ném 30 tick (không hurtbox, không pushbox, đồng hồ vẫn chạy), chốt hướng ném trước/sau theo nút lùi ở tick bắt, phát `ThrowGrab`.
    - Gỡ ném trong 10 tick đầu (hỗ trợ nới 1 tick): không mất máu, đẩy tách tối thiểu 1200 (có chặn biên), cả hai bận 18 tick, phát `ThrowTech`.
    - Hết 30 tick không gỡ: trừ 1200 máu (không giảm theo combo, `ComboCount = 1`, `ComboDamage = 1200`), đặt vị trí rơi cách 1100 (chặn biên + tách pushbox nếu sát góc), đổi mặt nếu ném ra sau, người bị ném vào `KnockedDown` 50 tick, người ném bận 30 tick (+20), phát `ThrowLand` (`Heavy`); hết máu đi theo luồng K.O. (hitstop 40, hất văng, nằm).
  - Thêm đủ 14 test EditMode trong `game/Assets/_Game/Tests/EditMode/ThrowTests.cs`.
- **Mục 3 (Hình ảnh, âm thanh, HUD & Debug, commit `9ad6e17`):**
  - `FighterView.cs` & `SwordVisual.cs`: người ném vươn tay/chuôi kiếm ra trước; người bị ném được nội suy theo đường cung nhấc lên rồi rơi đúng điểm rơi ở tick cuối (không đổi logic `Combat`).
  - `MatchRunner.cs`, `HitEffects.cs`, `CombatAudio.cs`: `ThrowLand` rung màn hình mức Mạnh + bụi rơi mạnh + tiếng ngã từ TASK-008; `ThrowTech` chớp sáng trắng + tia trắng giữa hai người + tiếng kim loại ngắn.
  - `MatchHud.uxml`, `MatchHud.uss`, `MatchHud.cs`: thêm chữ `TECH` dưới thanh máu của người gỡ (hiện ~1 giây, tiếng Anh không dấu).
  - `CombatVisualOverlay.cs` (F1): vẽ vòng tròn tầm ném `ThrowRange` (`0,85 m`) bằng mesh thủ công quanh người đang `ThrowAttempt`.
  - `DebugHud.cs` (F4): thêm dòng `Last Throw` ghi lần cuối ném trúng / gỡ / hụt.

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** — exit code `0`, 123/123 test đạt (109 test cũ + 14 test mới ở mục 4).
- Logic ném ở file riêng & giới hạn dòng: **Đạt** — toàn bộ logic ném nằm trong `ThrowSystem.cs`; `AttackSystem.cs` = **407 dòng** (tăng **+2** ≤ +30); `HitResolver.cs` = **467 dòng** (tăng **+3** ≤ +30); `Match.cs` = **394 dòng** (≤ 400); `MatchRunner.cs` = **243 dòng** (≤ 250).
- Các luật kỹ thuật cũ: **Đạt** — `Combat/` có `0` tham chiếu `UnityEngine`, `0` `float`/`double` ngoài `TickClock.cs`, `0` `public set` ở `MatchState`/`FighterState`; toàn dự án có `0` `UnityEngine.Input.` cũ, `0` `TrailRenderer`, `0` `Rigidbody`.
- Build `BuildScript.BuildWindows`: **Đạt** — exit code `0`.
- `git status` sạch ngay trước khi viết báo cáo: **Đạt**.
- 3 mục **(chủ dự án)**: chưa đánh dấu, chờ chủ dự án chơi thử.

**Exit code và số test:**
- `ArenaSceneBuilder.Build`: Exit code `0` (`0` `error CS`, `0` `warning CS`).
- EditMode Tests: Exit code `0` — **123/123 passed, 0 failed**.

**Exit code build:**
- `GamePK.EditorTools.BuildScript.BuildWindows`: Exit code `0` (`Build Finished, Result: Success.`, `106122164 bytes`, `C:\Dev\GamePK\game\Builds\GamePK.exe`).

**Test cũ phải đổi (nếu có):**
- Không có test cũ nào phải sửa (cả 109/109 test từ TASK-001..009 tiếp tục đạt nguyên vẹn).

**Kết quả `git status` lúc viết báo cáo:**
```
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- Hoàn thành trọn bộ 7 phiếu của Giai đoạn 2 (123/123 test đạt, không dùng thêm file âm thanh mới). Bản build Windows `.exe` đã sẵn sàng tại `C:\Dev\GamePK\game\Builds\GamePK.exe` để chủ dự án chơi thử đánh giá lối đánh trước khi sang Giai đoạn 3.

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 3 mục chủ dự án chơi thử, bằng bản build lúc 18:33.

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 123/123 (109 cũ + 14 mới), 0 lỗi, 0 cảnh báo. Không test cũ nào bị sửa |
| Logic ném ở file riêng | Đạt: `ThrowSystem.cs` 549 dòng. `AttackSystem.cs` +2 (407), `HitResolver.cs` +3 (467), `Match.cs` 394, `MatchRunner.cs` 243 |
| Luật kỹ thuật cũ | Đạt |
| Build | Đạt: dữ liệu build lúc 18:33 |
| `git status` sạch | Đạt |

**Đã đối chiếu code:**
- Xét ném **sau** khi xét trúng đòn. Người ném bị trúng thì không còn ở `ThrowAttempt`, nên đòn đánh thắng ném cùng tick. Có hitstop thì bỏ qua ném.
- Nới 1 tick chỉ thay đòn Nhẹ/Vừa ở tick đầu, ra từ phím thường. Đòn ra bằng hủy đòn (`StartedViaChainCancel`) không bị thay, đúng luật "ném không phải đích hủy đòn".
- Không bấm phím thì không tự ra ném: lần bấm không có trả về −1, không lớn hơn `LastConsumedAttackTick` ban đầu (−1).
- Gỡ ném chỉ trong 10 tick đầu, cần lần bấm sau tick bị bắt. Người đang ném hụt (`ThrowAttempt`) cũng ném được.

**Cần để ý:** `Match.cs` đã 394/400 dòng. Lần thêm logic sau phải tách tiếp, ví dụ phần cập nhật trạng thái từng người (`UpdateActionAndVelocity`) ra file riêng.

**Giai đoạn 2 xong** (TASK-004 đến 010).
