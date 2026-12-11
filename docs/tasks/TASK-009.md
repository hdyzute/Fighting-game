# TASK-009: Nối đòn thành combo

Giai đoạn 2 (phần 6/7). Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Trúng một đòn thì có thể **hủy** ngay sang đòn mạnh hơn: Nhẹ → Vừa → Mạnh. Ba đòn trúng liền mạch, đối thủ không kịp đỡ. Nhảy vào đánh sâu rồi chạm đất nối tiếp cũng thành combo. Từ đòn thứ 3, sát thương giảm dần để combo dài không quá mạnh. Màn hình hiện bộ đếm `3 HITS`.

Đây là phần làm game "đã tay" nhất của giai đoạn 2. Hết phiếu này và phiếu ném (TASK-010), chủ dự án chơi thử để quyết định lối đánh đã vui chưa.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-008.md`, `docs/tasks/TASK-009.md`.
2. Sửa dòng chú thích cũ ở đầu test 10 trong `CrouchAirAndKnockdownTests.cs` ("Y = 600" thành "Y = 900").

### 1. Hủy đòn (chain cancel)

**Luật:**

- Chỉ áp dụng cho **đòn đất** (đứng và ngồi). Đòn trên không không hủy được.
- Chỉ hủy **lên đòn mạnh hơn**:
  - Nhẹ (đứng hoặc ngồi) hủy sang Vừa hoặc Mạnh;
  - Vừa (đứng hoặc ngồi) hủy sang Mạnh;
  - Mạnh và Ngồi Mạnh không hủy được.
  - Đòn mới là đứng hay ngồi tùy có giữ xuống lúc bắt đầu hay không, như khi ra đòn thường. Ví dụ Nhẹ đứng → Ngồi Vừa → Ngồi Mạnh là hợp lệ.
- Chỉ hủy được khi đòn hiện tại **đã chạm** đối thủ, trúng hay bị đỡ đều tính. Đánh trượt thì không hủy được.
- **Cửa sổ hủy:** từ tick chạm đến hết `ChainCancelWindowTicks = 8` tick **sau khi hitstop của cú chạm đó kết thúc**. Hết cửa sổ thì đòn hiện tại chạy tiếp như thường.
- **Phím bấm được tính** nếu bấm trong khoảng từ 4 tick trước tick chạm trở đi, kể cả trong lúc hitstop, và chưa được dùng cho đòn nào (`LastConsumedAttackTick`). Ở đây không giới hạn bộ đệm 4 tick như khi ra đòn thường, để người chơi bấm trong lúc màn hình đang khựng vẫn ăn.
- Hủy thì đòn mới bắt đầu ngay tick đầu tiên đòn cũ được chạy tiếp: tick đầu sau hitstop nếu bấm trong hitstop, hoặc ngay tick bấm nếu bấm sau đó. Đòn cũ mất luôn, không còn hitbox.
- Bấm nhiều phím cùng lúc thì ưu tiên Mạnh > Vừa > Nhẹ như hiện nay.
- Ra đòn mới bằng cách hủy vẫn phát sự kiện `AttackStarted`.

### 2. Chỉnh đẩy lùi để combo với tới

Với đẩy lùi hiện tại, Vừa → Mạnh luôn trượt (đối thủ bị đẩy ra xa hơn tầm với của Mạnh). Giảm đẩy lùi **khi trúng** của 2 đòn đứng:

| Đòn | `Pushback` cũ | `Pushback` mới |
|---|---|---|
| Nhẹ | 400 | **250** |
| Vừa | 600 | **350** |

Không đổi `BlockPushback`. Đòn ngồi đã dùng số mới từ TASK-008.

- `MoveAssetBuilder` sửa 2 file `Light.asset`, `Medium.asset` **chỉ khi** giá trị hiện tại vẫn là số cũ (400 và 600). Chủ dự án đã tự chỉnh sang số khác thì giữ nguyên.
- Test cũ giữ nguyên số cũ: chúng kiểm tra cơ chế đẩy lùi, không phải asset. Test mới dùng số mới.

Kiểm tra bằng tay (Claude đã tính): đứng sát (cách 600), Nhẹ → Vừa trúng ở khoảng cách khoảng 775 (tầm Vừa dưới 1100), Vừa → Mạnh trúng ở khoảng 1125 (tầm Mạnh dưới 1250). Bắt đầu từ xa (cách 900) thì Mạnh cuối sẽ trượt: đúng ý, phải áp sát mới ăn đủ combo.

### 3. Combo, giảm sát thương, bộ đếm (`GamePK.Combat`)

**`FighterState` của người bị đánh** thêm `ComboCount` và `ComboDamage` (`internal set`):

- Bị trúng khi **đang** `Hitstun`, `AirHitstun` hoặc `KnockedDown` (không phải K.O.): `ComboCount + 1`.
- Bị trúng khi không ở các trạng thái đó: `ComboCount = 1`, `ComboDamage = 0`.
- Đỡ được đòn: `ComboCount = 0`, `ComboDamage = 0`.
- `ComboDamage` cộng dồn sát thương **sau khi giảm**.
- Hai trường giữ nguyên sau khi combo kết thúc, đến lần trúng hoặc đỡ kế tiếp. Giao diện tự biết combo đã hết vì người bị đánh không còn bị khựng.

**Giảm sát thương** theo thứ tự đòn trong combo (`n` = `ComboCount` sau khi cộng):

| `n` | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 trở lên |
|---|---|---|---|---|---|---|---|---|
| % sát thương | 100 | 100 | 80 | 70 | 60 | 50 | 40 | 30 |

- Công thức số nguyên: `n ≤ 2` thì 100, còn lại `max(30, 110 − 10n)`.
- Sát thương = `max(1, Damage × % / 100)`, chia lấy phần nguyên.
- Viết thành hàm riêng có test (ví dụ `ComboScaling.ScaleDamage(damage, n)`).
- K.O. xét theo máu sau khi trừ sát thương đã giảm.

### 4. Giao diện (`GamePK.Runtime`)

1. **Bộ đếm combo** (UI Toolkit, thêm vào `MatchHud`):
   - Hiện ở **phía người đánh**: combo của người 1 hiện dưới thanh máu bên trái, của người 2 bên phải.
   - Dòng to `3 HITS`, dòng nhỏ dưới là `1620 DMG`.
   - Hiện từ đòn thứ 2. Mỗi đòn trúng thì phóng to rồi nhỏ lại. Combo hết thì đứng 1 giây rồi mờ dần.
   - Chữ tiếng Anh không dấu như TASK-007.
2. **F6** đổi qua lại giữa luật `Versus` và `Training` rồi đấu lại từ đầu, để chủ dự án tập combo không bị đồng hồ hay số hiệp làm phiền. `DebugHud` (F4) hiện luật đang dùng.
3. Hiệu ứng, âm thanh khi trúng như cũ theo độ mạnh của từng đòn.

### 5. Test EditMode

Test tự tạo `MoveData` bằng code: đòn ngồi và trên không theo bảng TASK-008; Nhẹ, Vừa đứng dùng `Pushback` mới (250, 350); các số khác như cũ.

1. **Combo đứng:** cách nhau 600, Nhẹ → Vừa → Mạnh (bấm Vừa và Mạnh trong lúc hitstop). Cả 3 đòn trúng; `ComboCount` lần lượt 1, 2, 3; máu mất lần lượt 300, 600, 720; `ComboDamage = 1620`.
2. **Combo ngồi:** cách 600, Ngồi Nhẹ → Ngồi Vừa → Ngồi Mạnh. Cả 3 trúng, đối thủ ngã, `ComboDamage = 1520`.
3. Trộn: Nhẹ đứng → (giữ xuống) Ngồi Vừa là hợp lệ, trúng.
4. **Thời điểm:** bấm Vừa ở tick thứ 2 của hitstop sau khi Nhẹ trúng: Vừa bắt đầu đúng tick đầu tiên sau hitstop.
5. **Hết cửa sổ:** bấm Vừa ở tick thứ 9 sau khi hitstop của Nhẹ kết thúc: không hủy. Nhẹ chạy hết như thường.
6. **Đánh trượt:** Nhẹ trượt, bấm Vừa trong lúc Nhẹ đang hồi: không hủy.
7. **Không hủy xuống hoặc ngang:** Vừa trúng rồi bấm Nhẹ trong cửa sổ: không hủy. Mạnh trúng rồi bấm gì cũng không hủy. Không Nhẹ trúng (trên không) rồi bấm Vừa: không hủy.
8. **Chuỗi đỡ:** Nhẹ bị đỡ, hủy sang Vừa: Vừa chạm lúc đối thủ còn `Blockstun`, phát sự kiện `Blocked`, không mất máu; `ComboCount = 0`.
9. **Giảm sát thương:** `ScaleDamage(1000, n)` với `n` = 1 đến 9 cho 1000, 1000, 800, 700, 600, 500, 400, 300, 300. `ScaleDamage(1, 9) = 1`.
10. **Combo mới tính lại:** Nhẹ trúng, đợi đối thủ về `Standing`, Nhẹ trúng lần nữa: `ComboCount = 1`, mất đủ 300.
11. **Nhảy vào nối đòn:** Không Mạnh trúng khi người đánh ở Y ≤ 400, chạm đất, ra Ngồi Vừa sớm nhất có thể. Ngồi Vừa trúng lúc đối thủ còn `Hitstun`: `ComboCount = 2`, `ComboDamage = 1400`.
12. **K.O. bằng combo:** đối thủ còn 1000 máu, Nhẹ → Vừa → Mạnh: K.O. ở đòn thứ 3 (300 + 600 + 720 > 1000), có sự kiện `KO`.
13. Tất định: 3000 tick input ngẫu nhiên (seed 12345, có bấm hủy đòn) với `MatchRules.Versus`, chạy hai lần: trạng thái (kể cả `ComboCount`, `ComboDamage`) và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Ném (TASK-010); đòn đặc biệt và hủy sang đòn đặc biệt; tung đối thủ lên rồi đánh tiếp trên không; "counter hit"; bảng tập combo hay hình nộm tự đỡ.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 13 test ở mục 5
- [x] `Light.asset` `Pushback = 250`, `Medium.asset` `Pushback = 350`; các trường khác của 9 file đòn không đổi
- [x] `Match.cs` không quá 400 dòng; `MatchRunner.cs` không quá 250 dòng
- [x] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đứng sát, bấm J → K → L liên tục: trúng đủ 3 đòn, hiện `3 HITS`
- [ ] **(chủ dự án)** Nhảy vào đánh Mạnh sát người, chạm đất bấm xuống + K: thành combo 2 đòn
- [ ] **(chủ dự án)** Combo đủ đã tay, không quá dễ hay quá khó bấm

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- **Mục 0 (Chuẩn bị):**
  - Commit riêng các file tài liệu (`9a6d9c4`: `KE_HOACH.md`, `docs/tasks/TASK-008.md`, `docs/tasks/TASK-009.md`).
  - Sửa chú thích cũ `"Y = 600"` → `"Y = 900"` ở đầu Test 10 trong `CrouchAirAndKnockdownTests.cs`.
- **Mục 1, 3, 5 (`GamePK.Combat` & EditMode Tests, commit `316b2d5`):**
  - Thêm hằng số `CombatConfig.ChainCancelWindowTicks = 8`, lớp `ComboScaling` (`GetPercent`, `ScaleDamage`: `n <= 2` giữ 100%, từ đòn 3 là `max(30, 110 - 10n)`, sát thương `max(1, Damage * pct / 100)`).
  - Thêm `ComboCount`, `ComboDamage` (`internal set`), `LastContactTick`, `ChainCancelTicksRemaining` (`internal`) vào `FighterState`.
  - Cài đặt luật hủy đòn (chain cancel) trong `AttackSystem.TryChainCancel` & `HitResolver.MarkContactForChainCancel`: chỉ áp dụng cho đòn đất (đứng/ngồi), chỉ hủy lên đòn mạnh hơn (Nhẹ → Vừa/Mạnh, Vừa → Mạnh; đứng/ngồi tùy giữ xuống lúc hủy), chỉ khi đòn đã chạm (trúng hoặc bị đỡ), cửa sổ 8 tick sau khi hết hitstop, nhận phím bấm từ 4 tick trước tick chạm trở đi (kể cả trong hitstop) và chưa dùng bởi `LastConsumedAttackTick`, ưu tiên Mạnh > Vừa, phát `AttackStarted`.
  - Cập nhật `HitResolver.ApplyHit` / `ApplyBlock`: cộng dồn `ComboCount` khi bị trúng lúc đang `Hitstun`/`AirHitstun`/`KnockedDown` (không phải K.O.), reset `ComboCount = 1, ComboDamage = 0` khi mở combo mới, reset `0` khi đỡ, trừ máu theo sát thương đã giảm trước khi xét K.O.
  - Thêm đủ 13 test EditMode trong `game/Assets/_Game/Tests/EditMode/ComboAndChainCancelTests.cs`.
- **Mục 2 & 4 (`GamePK.EditorTools` / `GamePK.Runtime` / UI Toolkit, commit `343281b`):**
  - Cập nhật `MoveAssetBuilder` chỉ đổi `Pushback` của `Light.asset` (`400` → `250`) và `Medium.asset` (`600` → `350`) khi vẫn là giá trị cũ; chạy lần 2 bỏ qua cả 9 file (idempotent).
  - Thêm bộ đếm combo UI Toolkit vào `MatchHud.uxml`, `MatchHud.uss`, `MatchHud.cs`: hiện phía người đánh (`X HITS` to + `Y DMG` nhỏ dưới) từ đòn thứ 2, phóng to rồi nhỏ lại mỗi đòn trúng, combo hết đứng 1 giây rồi mờ dần (tiếng Anh không dấu).
  - Thêm phím **F6** trong `MatchRunner.cs` đổi qua lại giữa `MatchRules.Versus` và `MatchRules.Training` rồi đấu lại từ đầu; cập nhật `DebugHud.cs` (F4) hiển thị chế độ đang dùng (`Mode: Versus/Training`) và thông tin combo.

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** — exit code `0`, 109/109 test đạt (96 test cũ không đổi kết quả + 13 test mới ở mục 5).
- `Light.asset` & `Medium.asset` Pushback: **Đạt** — `git diff` xác nhận `Light.asset` `Pushback = 250`, `Medium.asset` `Pushback = 350`, mọi thông số khác của 9 file đòn không đổi.
- Độ dài file: **Đạt** — `Match.cs` dài **375 dòng** (≤ 400), `MatchRunner.cs` dài **239 dòng** (≤ 250).
- Các luật kỹ thuật cũ: **Đạt** — `Combat/` có `0` tham chiếu `UnityEngine`, `0` `float`/`double` ngoài `TickClock.cs`, `0` `public set` ở `MatchState`/`FighterState`; toàn dự án có `0` `UnityEngine.Input.` cũ, `0` `TrailRenderer`, `0` `Rigidbody`.
- Build `BuildScript.BuildWindows`: **Đạt** — exit code `0`.
- `git status` sạch ngay trước khi viết báo cáo: **Đạt**.
- 3 mục **(chủ dự án)**: chưa đánh dấu, chờ chủ dự án chơi thử.

**Exit code và số test:**
- `ArenaSceneBuilder.Build`: Exit code `0` (`0` `error CS`, `0` `warning CS`).
- EditMode Tests: Exit code `0` — **109/109 passed, 0 failed**.

**Exit code build:**
- `GamePK.EditorTools.BuildScript.BuildWindows`: Exit code `0` (`Build Finished, Result: Success.`, `106109724 bytes`, `C:\Dev\GamePK\game\Builds\GamePK.exe`).

**Kết quả `git status` lúc viết báo cáo:**
```
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- Không có vấn đề chặn nào; mọi bộ test (109/109) và bản build Windows `.exe` đã sẵn sàng cho chủ dự án chơi thử (bấm **F6** để chuyển sang chế độ `Training` tập combo không giới hạn thời gian).

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 3 mục chủ dự án chơi thử, bằng bản build lúc 18:09.

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 109/109 (96 cũ + 13 mới), 0 lỗi, 0 cảnh báo. Test cũ chỉ sửa đúng dòng chú thích được yêu cầu |
| `Pushback` Nhẹ 250, Vừa 350 | Đạt: chỉ 2 dòng `Pushback` đổi; `Knockdown: 0` được ghi thêm (giá trị mặc định, không đổi hành vi). Chỉ sửa khi giá trị còn là số cũ |
| Độ dài file | Đạt: `Match.cs` 375, `MatchRunner.cs` 241 |
| Luật kỹ thuật cũ | Đạt |
| Build | Đạt: dữ liệu build lúc 18:09 |
| `git status` sạch | Đạt |

**Đã đối chiếu code:**
- Cửa sổ hủy đòn chỉ đếm khi không còn hitstop, nên đúng là 8 tick sau hitstop.
- Phím tính từ 4 tick trước tick chạm. Chặn dùng lại phím bằng `LastConsumedAttackTick`.
- Chỉ hủy lên đòn mạnh hơn. Đòn trên không và đòn Mạnh không mở cửa sổ hủy.
- Cả trúng lẫn bị đỡ đều tính là "đã chạm", nên chuỗi đỡ vẫn hủy được.
- Giảm sát thương đúng công thức. Bộ đếm combo của người 1 đọc số liệu của người 2 (người bị đánh), đúng phía.

**Cần để ý:** `AttackSystem.cs` (405 dòng) và `HitResolver.cs` (464 dòng) đang lớn dần. Phần ném ở TASK-010 phải viết vào file riêng.
