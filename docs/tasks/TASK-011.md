# TASK-011: Phòng tập

Giữa giai đoạn 2 và 3. Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Giai đoạn 2 chỉ đạt khi chủ dự án **chơi thử và thấy vui**. Chơi một mình thì người 2 đứng im, không thử được đỡ, gỡ ném hay combo thật. Phiếu này làm **phòng tập** như Street Fighter:

- **Hình nộm** (người 2 do máy điều khiển) biết đứng, ngồi, nhảy và đỡ theo chế độ chọn được; biết gỡ ném.
- **Hồi máu** sau mỗi combo.
- **Số liệu** trên màn hình: lợi thế khung hình của lần chạm vừa rồi, và dãy phím vừa bấm.

Phòng tập cũng sẽ dùng suốt giai đoạn 3 để chỉnh chiêu của nhân vật thật.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-010.md`, `docs/tasks/TASK-011.md`, `docs/CHOI_THU_GD2.md`.
2. **Tách `Match.cs`** (394 dòng, sát giới hạn): đưa phần cập nhật từng người (`UpdateActionAndVelocity`, `UpdateGroundedAction`, `IntegrateMovement` và hàm phụ của chúng) sang file riêng, ví dụ `FighterUpdate.cs`. Hết phiếu, `Match.cs` không quá 250 dòng. Commit riêng việc tách, chạy test trước khi commit.

### 1. Hình nộm (`GamePK.Combat`)

`DummyController`: class C# thuần, mỗi tick nhận `MatchState` (và luật, chế độ) rồi trả về `FrameInput` cho người 2. Nhờ vậy test được và vẫn tất định. Chỉ hoạt động khi luật là `Training`.

**Chế độ (`DummyMode`):**

| Chế độ | Hình nộm làm gì |
|---|---|
| `Off` | Người 2 do người chơi điều khiển như cũ |
| `Stand` | Không bấm gì (mặc định khi vào `Training`) |
| `Crouch` | Giữ xuống |
| `Jump` | Giữ lên (nhảy liên tục) |
| `StandBlock` | Giữ lùi |
| `CrouchBlock` | Giữ xuống-lùi |
| `BlockAll` | Đỡ đúng mọi đòn (xem dưới) |
| `BlockAfterFirstHit` | Đứng yên đến khi bị trúng một đòn, rồi đỡ như `BlockAll`. Về trạng thái tự do đủ 60 tick liền mà không bị chạm thì lại đứng yên |
| `RandomBlock` | Mỗi đòn của người 1, có 50% đỡ như `BlockAll`, 50% đứng yên |

**`BlockAll`:**
- Chỉ giữ hướng đỡ khi người 1 đang ra đòn (`Attacking`) hoặc mình đang `Blockstun`. Lúc khác không bấm gì, để hình nộm không tự đi lùi.
- Hướng lùi tính theo vị trí X của người 1, như luật cross-up của TASK-008.
- Đòn `Low` thì đỡ ngồi. Đòn `High` thì đỡ đứng. Đòn `Mid` thì đỡ đứng.
- Đang bị khựng (`Hitstun`) thì không đỡ được: combo thật vẫn trúng hết. Đây chính là cách kiểm tra một chuỗi đòn có phải combo thật không.

**`RandomBlock`:** quyết định một lần lúc người 1 bắt đầu mỗi đòn. Dùng bộ sinh số ngẫu nhiên số nguyên có hạt giống lưu trong trạng thái (không dùng `System.Random` hay `UnityEngine.Random`), để `Clone()` và chạy lại cho cùng kết quả.

**Gỡ ném (`DummyTech`):** `Off` hoặc `On`. `On` thì bị bắt ném là bấm Nhẹ + Vừa ở tick thứ 3 của hoạt cảnh.

Trạng thái của hình nộm (chế độ, đếm 60 tick, hạt giống ngẫu nhiên…) phải nằm trong `MatchState` hoặc class được `Clone()` sao chép, để kiểm tra tất định.

### 2. Hồi máu (chỉ `Training`)

Khi cả hai đã tự do (không `Hitstun`, `Blockstun`, `KnockedDown`, `Thrown`, `Throwing`) đủ 60 tick liền thì máu cả hai về `MaxHealth`. K.O. trong `Training` thì sau khi người thua nằm xuống 60 tick, đấu lại từ đầu với đủ máu, thay vì dừng hẳn. Luật `Versus` không đổi gì.

### 3. Số liệu khung hình (`GamePK.Combat`, chỉ đọc trạng thái)

`FrameAdvantageTracker`: class C# thuần, mỗi tick đọc `MatchState` và sự kiện, ghi lại lần chạm gần nhất:

- **Startup:** số tick từ `AttackStarted` đến `Hit` hoặc `Blocked` của đòn đó.
- **Lợi thế:** khi cả hai cùng tự do lại, lợi thế = tick người bị đánh tự do − tick người đánh tự do (dương là người đánh lợi).
- Kèm loại chạm: `HIT`, `BLOCK`, `THROW`.

Class này **không** được sửa `MatchState`. Nó chỉ quan sát, giống giao diện.

### 4. Giao diện phòng tập (`GamePK.Runtime`, UI Toolkit)

Chỉ hiện khi luật là `Training`:

1. **Bảng nhỏ góc trên trái:** `DUMMY: BLOCK ALL`, `TECH: OFF`, và dòng phím tắt `F6 Mode  F7 Dummy  F8 Tech  F5 Reset`.
2. **Số liệu:** `Startup 4  |  +4 on HIT` (hoặc `-2 on BLOCK`). Số dương màu xanh, âm màu đỏ, 0 màu trắng.
3. **Dãy phím người 1:** 12 lần đổi phím gần nhất, mỗi dòng gồm hướng (mũi tên hoặc số kiểu bàn phím số, 5 là đứng yên) và nút (`L M H`). Hiện dọc bên trái màn hình, dòng mới nhất ở trên.
4. Chữ tiếng Anh không dấu như các phiếu trước.

**Phím:** F7 đổi vòng các chế độ hình nộm, F8 bật/tắt gỡ ném. Bấm F6 vào `Training` thì hình nộm ở `Stand`.

### 5. Test EditMode

1. `Stand`: 300 tick không bấm gì, X không đổi. `Crouch`: hurtbox cao 1100. `Jump`: nhảy liên tục như test giữ lên của TASK-003.
2. `StandBlock`: đỡ được Nhẹ đứng. `CrouchBlock`: đỡ được Ngồi Nhẹ, bị trúng Không Vừa.
3. `BlockAll`: đỡ đúng Ngồi Nhẹ (đỡ ngồi), Không Vừa (đỡ đứng), Vừa đứng. Khi người 1 không ra đòn trong 120 tick, X của hình nộm không đổi.
4. `BlockAll` đỡ được cross-up Không Vừa (dựng như test 10 của TASK-008).
5. `BlockAll` với combo Nhẹ → Vừa → Mạnh (cách 600): cả 3 đòn trúng. Còn Nhẹ, đợi người 1 tự do, rồi Vừa: Vừa bị đỡ.
6. `BlockAfterFirstHit`: Nhẹ đầu tiên trúng; Vừa ra sau khi cả hai tự do thì bị đỡ; đứng yên 60 tick không chạm thì Nhẹ tiếp theo lại trúng.
7. `RandomBlock`: 100 đòn Nhẹ cách quãng, số lần đỡ trong khoảng 30 đến 70. Chạy lại cùng hạt giống ra đúng cùng dãy đỡ/không đỡ.
8. `DummyTech = On`: bị ném thì gỡ, có sự kiện `ThrowTech`. `Off`: bị ném mất 1200.
9. **Hồi máu:** `Training`, Nhẹ trúng, 60 tick sau khi cả hai tự do thì máu về 10000; ở tick thứ 59 vẫn chưa hồi. `Versus`: không hồi.
10. **K.O. trong `Training`:** sau khi người thua nằm 60 tick thì đấu lại, đủ máu, vị trí ban đầu.
11. `FrameAdvantageTracker`: Nhẹ đứng trúng ra `Startup 4`, `+4`, `HIT`; Vừa đứng bị đỡ ra `Startup 7`, `-2`, `BLOCK`; Ngồi Mạnh bị đỡ ra `-8`; ném trúng ra `+20`, `THROW`. Tracker không đổi `MatchState` (so trạng thái có và không có tracker: giống nhau).
12. Tất định: 3000 tick, người 1 bấm ngẫu nhiên (seed 12345), người 2 là hình nộm `RandomBlock` với `DummyTech = On`, chạy hai lần: trạng thái và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Hình nộm đánh trả, ghi lại rồi phát lại động tác, menu tạm dừng, đấu với máy thật (AI), nhân vật thật.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 12 test ở mục 5
- [x] `Match.cs` không quá 250 dòng; `MatchRunner.cs` không quá 250 dòng
- [x] `DummyController` và `FrameAdvantageTracker` ở `GamePK.Combat`, không dùng số thực hay `UnityEngine`
- [x] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** F6 vào phòng tập, F7 chọn `BLOCK AFTER HIT`: đánh Nhẹ → Vừa → Mạnh sát người vẫn trúng hết; đánh Nhẹ, chờ, rồi Vừa thì bị đỡ
- [ ] **(chủ dự án)** Số liệu lợi thế hiện đúng sau mỗi lần chạm
- [ ] **(chủ dự án)** Làm hết danh sách trong `docs/CHOI_THU_GD2.md`

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- Commit riêng 4 file tài liệu Claude cập nhật (`cdf0d98`): `KE_HOACH.md`, `docs/tasks/TASK-010.md`, `docs/tasks/TASK-011.md`, `docs/CHOI_THU_GD2.md`.
- Tách cập nhật từng nhân vật (`UpdateActionAndVelocity`, `UpdateGroundedAction`, `IntegrateMovement`) từ `Match.cs` sang `FighterUpdate.cs`, kiểm tra 123/123 test EditMode đạt rồi commit riêng (`0b8c53a`).
- Thêm hình nộm thuần C# trong `GamePK.Combat` (`DummyMode.cs`, `DummyTech.cs`, `DummyController.cs`): hỗ trợ đủ 9 chế độ (`Off`, `Stand`, `Crouch`, `Jump`, `StandBlock`, `CrouchBlock`, `BlockAll`, `BlockAfterFirstHit`, `RandomBlock`), đỡ đúng High/Mid/Low và cross-up, bộ sinh ngẫu nhiên số nguyên XorShift32 lưu trạng thái + `Clone()`, gỡ ném `DummyTech` ở tick thứ 3 hoạt cảnh ném.
- Thêm hồi máu và tự đấu lại sau K.O. trong chế độ `Training` (`CombatConfig.cs`, `MatchRules.cs`, `MatchState.cs`, `RoundFlow.cs`, `Match.cs`): hồi về `10000` sau đúng 60 tick liên tiếp cả hai tự do (không `Hitstun`, `AirHitstun`, `Blockstun`, `KnockedDown`, `Thrown`, `Throwing`, `KoLaunched`); K.O. trong `Training` nằm 60 tick sau khi chạm đất rồi tự đấu lại đủ máu, vị trí ban đầu; `Versus` giữ nguyên.
- Thêm `FrameAdvantageTracker.cs` trong `GamePK.Combat`: chỉ đọc `MatchState` và `CombatEvent`, ghi nhận `Startup`, lợi thế khung hình và loại chạm (`HIT`, `BLOCK`, `THROW`).
- Thêm giao diện phòng tập bằng UI Toolkit (`MatchHud.uxml`, `MatchHud.uss`, `TrainingHud.cs`, `TrainingSession.cs`, `MatchHud.cs`, `MatchRunner.cs`, `DebugHud.cs`): chỉ hiện ở `Training`, gồm bảng góc trên trái (`DUMMY`, `TECH`, dòng phím tắt `F6 Mode  F7 Dummy  F8 Tech  F5 Reset`), thanh số liệu `Startup X  |  +/-Y on HIT/BLOCK/THROW` đổi màu xanh/đỏ/trắng, và dãy 12 lần đổi phím gần nhất của P1 (số bàn phím số `1-9` + `L M H`, mới nhất ở trên). Phím `F6` vào `Training` đặt hình nộm về `Stand`, `F7` đổi vòng chế độ hình nộm, `F8` bật/tắt gỡ ném.
- Viết đủ 12 test EditMode mới trong `TrainingModeTests.cs` và cập nhật Test 11 trong `RoundAndMatchRulesTests.cs` (theo quyết định của chủ dự án) để khớp luật K.O. hồi sinh 60 tick của `Training`. Commit chính: `3ad0854`.

**Kết quả từng điều kiện đạt:**
- Test EditMode: Đạt — exit code `0`, `135/135` passed, `0` failed, `0` warning CS, đủ 12 test mục 5.
- Độ dài file: Đạt — `Match.cs`: **175 dòng** (≤ 250), `MatchRunner.cs`: **247 dòng** (≤ 250).
- `DummyController` và `FrameAdvantageTracker` trong `GamePK.Combat`: Đạt — không tham chiếu `UnityEngine`, không dùng `float`/`double`, không dùng `System.Random`.
- Luật kỹ thuật cũ: Đạt — kiểm tra tĩnh trong `Combat/`: `0` `UnityEngine`, `0` `float`/`double` (trừ `TickClock.cs`), `0` `public set` ở `MatchState`/`FighterState`; toàn bộ `Scripts/`: `0` `UnityEngine.Input.`, `0` `TrailRenderer`, `0` `Rigidbody` (các kết quả `Collider` chỉ là `Destroy` collider mặc định trên primitive).
- Build `BuildScript.BuildWindows`: Đạt — exit code `0`, `0` warning/error CS, cập nhật `Builds/GamePK_Data/Managed/GamePK.Combat.dll` & `GamePK.Runtime.dll`.
- `git status` trước khi viết báo cáo: Đạt — sạch hoàn toàn.
- 3 mục **(chủ dự án)**: chưa đánh dấu, chờ chủ dự án chơi thử.

**Exit code và số test:**
- Exit code: `0`
- Số test: `135/135` đạt (`failed="0"`, `skipped="0"`, trong đó có 12 test mới trong `TrainingModeTests.cs`).

**Exit code build:**
- `BuildScript.BuildWindows`: exit code `0`.

**Kết quả `git status` lúc viết báo cáo:**
```text
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- **Làm rõ đã được chủ dự án xác nhận:**
  1. `BlockAll` đỡ mọi đòn ngay từ đòn đầu (khớp Test 3 & Test 4), nên nếu đứng tự do đánh `Nhẹ → Vừa → Mạnh` thì đòn `Nhẹ` đầu đã bị đỡ; để kiểm tra combo thật từ trạng thái tự do trong phòng tập cần dùng `BLOCK AFTER HIT` (`BlockAfterFirstHit`). Trong Test 5 đã dựng theo xác nhận của chủ dự án (cho đòn 1 trúng rồi bật `BlockAll` để kiểm tra luật "đang `Hitstun` không đỡ được"). Đề xuất Claude xem xét cập nhật chữ `BLOCK ALL` thành `BLOCK AFTER HIT` ở mục 8 của `docs/CHOI_THU_GD2.md` và dòng điều kiện chơi thử trong `TASK-011.md` nếu muốn khớp đúng tên chế độ khi chủ dự án thử combo từ trung lập.
  2. Test 11 cũ của `RoundAndMatchRulesTests.cs` (`KOStopsPermanently`) khẳng định K.O. trong `MatchRules.Training` dừng hẳn 300 tick, mâu thuẫn với luật mới của TASK-011 (tự đấu lại sau 60 tick nằm đất); đã cập nhật Test 11 theo xác nhận của chủ dự án.

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 3 mục chủ dự án chơi thử, bằng bản build lúc 19:06.

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 135/135, 0 lỗi, 0 cảnh báo |
| Độ dài file | Đạt: `Match.cs` 175 (tách `FighterUpdate.cs` 234), `MatchRunner.cs` 247 |
| `DummyController`, `FrameAdvantageTracker` thuần C# | Đạt: không `UnityEngine`, không số thực, không `System.Random` (dùng XorShift32 số nguyên, có `Clone()`) |
| Luật kỹ thuật cũ | Đạt |
| Build | Đạt: dữ liệu build lúc 19:06 |
| `git status` sạch | Đạt |

**Hai test bị đổi, cả hai do phiếu của Claude mâu thuẫn, không phải nới lỏng:**
- **Test 11 của TASK-007** khẳng định "K.O. trong `Training` thì dừng hẳn", trái với luật mới ở mục 2 của phiếu này. Anti đổi sang khẳng định luật mới, với kiểm tra chặt hơn: đúng tick 60, đủ máu, đúng vị trí.
- **Test 5 của phiếu này** đòi `BlockAll` để combo trúng cả 3 đòn. Nhưng `BlockAll` thì đỡ luôn đòn đầu. Anti cho đòn đầu trúng ở chế độ `Stand` rồi mới bật `BlockAll`. Cách này kiểm đúng ý: đang bị khựng thì không đỡ được.
- Đã sửa mục 8 trong `docs/CHOI_THU_GD2.md` và điều kiện chơi thử ở trên: dùng `BLOCK AFTER HIT` để thử combo.

**Đã đối chiếu code:**
- `BlockAll` chỉ giữ hướng đỡ khi người 1 đang ra đòn hoặc mình đang `Blockstun`. Đòn `Low` thì đỡ ngồi.
- `RandomBlock` quyết định một lần cho mỗi đòn mới.
- Hồi máu cần cả hai tự do đủ 60 tick liền.
