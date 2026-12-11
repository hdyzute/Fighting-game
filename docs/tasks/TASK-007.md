# TASK-007: Hiệp đấu, đồng hồ, giao diện trận đấu

Giai đoạn 2 (phần 4/6). Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Một trận đấu thật: "ROUND 1" → "FIGHT!" → đánh có đồng hồ 99 giây → K.O. hoặc hết giờ → sang hiệp sau → ai thắng 2 hiệp trước là thắng trận → bấm nút để đấu lại. Có thanh máu, đồng hồ, dấu hiệp thắng đẹp và rõ, thay cho chữ `OnGUI` tạm thời.

## Việc cần làm

### 0. Commit tài liệu

Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-006.md`, `docs/tasks/TASK-007.md`.

### 1. Luật trận (`GamePK.Combat`)

**`MatchRules`** (class C# thuần, chỉ đọc) truyền vào constructor của `Match`:

| Trường | `MatchRules.Versus` | `MatchRules.Training` |
|---|---|---|
| `RoundsToWin` | 2 | 1 |
| `RoundTimeTicks` | 5940 (99 giây) | 0 = không giới hạn |
| `IntroTicks` | 90 | 0 |
| `RoundEndTicks` | 120 | 0 = dừng hẳn, như hiện nay |
| `RematchDelayTicks` | 60 | 0 |

`new Match()` và `new Match(p1Moves, p2Moves)` dùng **`Training`**, để mọi test cũ chạy y nguyên. Game thật (`MatchRunner`) dùng **`Versus`**.

**Trạng thái mới trong `MatchState`:**

- `Phase`: `Intro`, `Fighting`, `RoundEnd`, `MatchEnd`.
- `RoundNumber` (bắt đầu từ 1), `P1RoundWins`, `P2RoundWins`, `TimerTicks`, `PhaseTick` (số tick đã ở trong `Phase` hiện tại).
- **Đổi tên** `IsOver` → `IsRoundOver`, `Winner` → `RoundWinner`. Thêm `MatchWinner` (người thắng cả trận). Sửa các test cũ theo tên mới. Đây là đổi tên có chủ đích, không phải nới lỏng test.
- `Clone()` sao chép đủ các trường mới.

**Luật từng giai đoạn:**

- **`Intro`:** hai người đứng yên ở vị trí ban đầu, không nhận input (lịch sử phím vẫn ghi). Sau đúng `IntroTicks` lần gọi `Tick` thì sang `Fighting`; lần gọi kế tiếp đã xử lý input.
- **`Fighting`:** như hiện nay. `TimerTicks` giảm 1 mỗi tick, **không** giảm trong hitstop. Về 0 thì phát `TimeOver` và sang `RoundEnd`.
- **Hết giờ:** ai nhiều máu hơn thắng hiệp. Bằng máu thì **hòa**: cả hai cùng được cộng 1 hiệp thắng.
- **K.O.:** như TASK-005 (đứng hình 40, hất văng, nằm xuống). Người thắng hiệp được cộng 1. Hai người cùng K.O. thì cả hai được cộng 1.
- **`RoundEnd`:** không nhận input. Đếm `RoundEndTicks` tính từ lúc người thua chạm đất (`KnockedDown`), hoặc ngay lúc hết giờ. Hết thời gian chờ:
  - nếu chưa ai đủ `RoundsToWin` thì sang hiệp mới: `RoundNumber + 1`, đặt lại vị trí, máu, hướng, `Action`, hitstop, đẩy lùi, đồng hồ, rồi vào `Intro`. **Giữ** số hiệp thắng và lịch sử phím;
  - nếu có người đủ thì sang `MatchEnd`.
- **Cả hai cùng đủ số hiệp thắng một lúc:** trận hòa (`MatchWinner` rỗng).
- **`MatchEnd`:** không nhận input. Sau `RematchDelayTicks`, người chơi nào **vừa bấm** Nhẹ, Vừa hoặc Mạnh (`WasPressed`) thì đấu lại từ đầu: hiệp 1, 0–0, vào `Intro`.
- **`Training`:** không có `Intro`, đồng hồ không chạy, K.O. thì dừng hẳn như hiện nay.

**Sự kiện mới:** `RoundStart` (kèm số hiệp, phát khi vào `Intro`), `Fight` (khi vào `Fighting`), `TimeOver`, `RoundWon` (người thắng hiệp; hòa thì `Player = 0`), `MatchWon` (người thắng trận; hòa thì `Player = 0`).

### 2. Giao diện trận đấu (`GamePK.Runtime`)

Dùng **UI Toolkit** (`UIDocument` + file `.uxml` và `.uss`). `PanelSettings` tạo bằng script Editor; `ArenaSceneBuilder` gắn vào scene. Không sửa tay file `.asset` hay `.unity`. File `.uxml` và `.uss` là file chữ nên được viết trực tiếp.

1. **Thanh máu** trên cùng: người 1 bên trái, người 2 bên phải, đối xứng qua đồng hồ.
   - Thanh rút về phía **mép ngoài** màn hình (phần gần đồng hồ mất trước), như Street Fighter.
   - **Vệt sát thương:** phần máu vừa mất hiện màu trắng/đỏ, đứng yên khoảng 0,5 giây rồi co dần về mức máu hiện tại.
   - Dưới 25% máu thì thanh nhấp nháy đỏ.
2. **Đồng hồ** ở giữa, số to, hiện số giây làm tròn lên. Dưới 10 giây thì đổi màu đỏ. Chế độ `Training` hiện `∞`.
3. **Dấu hiệp thắng:** 2 chấm dưới mỗi thanh máu, sáng lên khi thắng hiệp.
4. **Nhãn** `P1`, `P2` cạnh thanh máu.
5. **Chữ thông báo giữa màn hình** (to, có hiệu ứng phóng to rồi nhỏ lại):
   - `ROUND 1` / `ROUND 2` / `FINAL ROUND` khi vào `Intro`, rồi `FIGHT!` khi vào `Fighting`.
   - `K.O.`, `DOUBLE K.O.` hoặc `TIME`.
   - `PLAYER 1 WINS`, `PLAYER 2 WINS` hoặc `DRAW` khi hết trận, kèm dòng nhỏ `Press J or 1 to rematch`.
   - **Chỉ dùng chữ tiếng Anh không dấu:** font mặc định của UI Toolkit có thể thiếu chữ tiếng Việt có dấu. Font tiếng Việt để đến lúc làm giao diện thật.
6. **Bỏ** thanh máu và chữ K.O. bằng `OnGUI`. `DebugHud` vẫn giữ nhưng **tắt mặc định**, bật bằng **F4**.
7. **F5** đặt lại cả trận về hiệp 1.
8. **Âm thanh thông báo:** nếu gói *Voiceover Pack* (CC0) của Kenney có câu phù hợp ("round", "fight", "you win"…) thì dùng và ghi vào `CREDITS.md`. Không có thì bỏ qua, ghi vào báo cáo.

### 3. Test EditMode

Dùng `MatchRules.Versus`, trừ khi ghi khác.

1. Bắt đầu: `Phase = Intro`, `RoundNumber = 1`, có sự kiện `RoundStart`. Giữ tiến suốt 90 tick đầu thì X không đổi. Sau đúng 90 lần gọi `Tick` thì `Phase = Fighting` (có sự kiện `Fight`), lần gọi thứ 91 đã di chuyển.
2. Đồng hồ: bắt đầu 5940, giảm đúng 1 mỗi tick `Fighting`, không giảm trong 7 tick hitstop của một đòn Nhẹ trúng.
3. Hết giờ, người 1 nhiều máu hơn: sự kiện `TimeOver`, `RoundWon` cho người 1, `P1RoundWins = 1`. (Có thể dựng trạng thái `TimerTicks` nhỏ qua `internal set` để test nhanh.)
4. Hết giờ, bằng máu: cả hai được cộng 1.
5. K.O. ở hiệp 1: người thắng được cộng 1; sau khi người thua chạm đất đúng 120 tick thì sang hiệp 2, vào `Intro`: vị trí (−2000, 2000), máu 10000, `TimerTicks = 5940`, số hiệp thắng giữ nguyên.
6. Thắng 2 hiệp: `Phase = MatchEnd`, `MatchWinner` đúng, có sự kiện `MatchWon`.
7. Đấu lại: trong `MatchEnd` bấm Nhẹ trước 60 tick thì không có gì; sau 60 tick bấm thì về hiệp 1, 0–0, `Intro`.
8. Cùng K.O. (đổi đòn hạ nhau): cả hai được cộng 1.
9. Cả hai cùng lên 2 hiệp thắng một lúc: `MatchEnd`, `MatchWinner` rỗng.
10. Trong `RoundEnd` và `MatchEnd`, giữ phím đi thì người thắng không di chuyển.
11. `Training`: không có `Intro`, đồng hồ không đổi sau 1000 tick, K.O. thì dừng hẳn (test K.O. cũ vẫn đúng với tên mới).
12. `Clone()` giữa hiệp 2 rồi chạy tiếp bản gốc: bản sao giữ nguyên `Phase`, `RoundNumber`, số hiệp thắng, `TimerTicks`.
13. Tất định: 3000 tick input ngẫu nhiên seed 12345 với `Versus`, chạy hai lần: trạng thái (kể cả giai đoạn, hiệp, đồng hồ) và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Màn hình tiêu đề, menu, chọn nhân vật, tên nhân vật, chân dung, font tiếng Việt, "PERFECT", tạm dừng (pause), đòn ngồi/nhảy, ném.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 13 test ở mục 3
- [x] Giao diện dùng UI Toolkit; không còn thanh máu hay chữ K.O. bằng `OnGUI`; `DebugHud` tắt mặc định, F4 bật
- [x] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`, `MatchRunner.cs` không quá 250 dòng)
- [x] File âm thanh mới (nếu có) ghi trong `CREDITS.md`
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Chơi trọn một trận 2/3 hiệp từ "ROUND 1" đến "PLAYER X WINS", rồi đấu lại được
- [ ] **(chủ dự án)** Thanh máu có vệt sát thương co dần; đồng hồ đỏ dưới 10 giây; dấu hiệp thắng sáng đúng
- [ ] **(chủ dự án)** Để hết giờ một hiệp: hiện "TIME", người nhiều máu hơn thắng

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- Commit riêng các file tài liệu Claude cập nhật (`af5cecd`: `KE_HOACH.md`, `docs/tasks/TASK-006.md`, `docs/tasks/TASK-007.md`).
- **Luật trận (`GamePK.Combat`, commit `a8851d6`):**
  - Thêm `MatchRules` (`Versus`: 2 hiệp thắng, 5940 tick, Intro 90, RoundEnd 120, RematchDelay 60; `Training`: 1/0/0/0/0) và `MatchPhase` (`Intro`, `Fighting`, `RoundEnd`, `MatchEnd`).
  - Cập nhật `MatchState`: thêm `Phase`, `RoundNumber`, `P1RoundWins`, `P2RoundWins`, `TimerTicks`, `PhaseTick`, `MatchWinner`; đổi tên `IsOver` → `IsRoundOver`, `Winner` → `RoundWinner`; cập nhật `Clone()` và sửa các test cũ (`CombatAttackTests`, `BlockingTests`) theo tên mới.
  - Thêm 5 sự kiện mới vào `CombatEventType` (`RoundStart`, `Fight`, `TimeOver`, `RoundWon`, `MatchWon`) và trường `RoundNumber` vào `CombatEvent`.
  - Cập nhật `Match` hỗ trợ đầy đủ vòng đời `Intro` → `Fighting` (đồng hồ không giảm trong hitstop) → `RoundEnd` (K.O. / Double K.O. / TimeOver, chờ 120 tick sau khi người thua chạm đất hoặc ngay lúc hết giờ, sang hiệp mới giữ số hiệp thắng và lịch sử phím) → `MatchEnd` (chờ 60 tick rồi nhận phím Nhẹ/Vừa/Mạnh `WasPressed` để đấu lại hiệp 1, 0–0, `Intro`). Constructor mặc định `new Match()` và `new Match(p1, p2)` vẫn dùng `MatchRules.Training`.
  - Thêm 13 test EditMode trong `game/Assets/_Game/Tests/EditMode/RoundAndMatchRulesTests.cs` phủ đủ 13 mục yêu cầu.
- **Giao diện trận đấu UI Toolkit & âm thanh (`GamePK.Runtime` / `GamePK.EditorTools`, commit `20d3724`):**
  - Tạo `MatchHud.uxml`, `MatchHud.uss`, `MatchHudTheme.tss`, `MatchHud.cs` và tạo `MatchHudPanelSettings.asset` + gắn `UIDocument` vào `Arena.unity` bằng `ArenaSceneBuilder.Build` (exit code 0, không có cảnh báo biên dịch).
  - Thanh máu đối xứng qua đồng hồ, rút về phía mép ngoài màn hình, có vệt sát thương trắng/đỏ giữ 0,5 giây rồi co dần, nhấp nháy đỏ khi dưới 25% máu; nhãn `P1`/`P2` cạnh thanh máu; 2 chấm dấu hiệp thắng dưới mỗi thanh máu; đồng hồ làm tròn lên (đỏ dưới 10 giây, `∞` ở `Training`); thông báo giữa màn hình phóng to rồi nhỏ lại (`ROUND 1`/`ROUND 2`/`FINAL ROUND`, `FIGHT!`, `K.O.`/`DOUBLE K.O.`/`TIME`, `PLAYER 1 WINS`/`PLAYER 2 WINS`/`DRAW` kèm `Press J or 1 to rematch`, chỉ dùng tiếng Anh không dấu).
  - Xóa thanh máu và chữ K.O. khỏi `DebugHud.cs`; `DebugHud` tắt mặc định, bật/tắt bằng **F4**; **F5** đặt lại cả trận về hiệp 1; `MatchRunner` dùng `MatchRules.Versus`.
  - Tích hợp 7 file âm thanh thông báo CC0 từ gói *Voiceover Pack: Fighter* của Kenney (`round_1.ogg`, `round_2.ogg`, `final_round.ogg`, `fight.ogg`, `time.ogg`, `winner.ogg`, `tie.ogg`) qua Git LFS (tổng 24 file `.ogg` trong LFS), gắn vào `CombatAudio` (kênh `AudioSource` riêng không bị biến pitch) và ghi đầy đủ vào `game/Assets/_Game/Art/Audio/CREDITS.md`.

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** — exit code `0`, 82/82 test đạt (69 test cũ + 13 test mới trong `RoundAndMatchRulesTests.cs`).
- Giao diện UI Toolkit & `DebugHud`: **Đạt** — `Arena.unity` dùng `UIDocument` + `MatchHudPanelSettings.asset` + `MatchHud.uxml` + `MatchHud.uss`; `DebugHud.cs` không còn vẽ thanh máu hay K.O. (`0` tham chiếu `DrawHealth`/`DrawKo`/`K.O.`), mặc định `_visible = false`, F4 bật/tắt.
- Các luật kỹ thuật cũ: **Đạt** — `Combat/` có `0` tham chiếu `UnityEngine`, `0` `float`/`double` ngoài `TickClock.cs`, `0` `public set` ở `MatchState`/`FighterState`; toàn dự án có `0` `UnityEngine.Input.` cũ, `0` `TrailRenderer`, `0` `Rigidbody`; `MatchRunner.cs` dài **237 dòng** (<= 250 dòng).
- File âm thanh mới ghi trong `CREDITS.md`: **Đạt** — 7 file từ Kenney *Voiceover Pack: Fighter* (CC0 1.0) đã ghi đầy đủ nguồn, giấy phép và danh sách file trong `game/Assets/_Game/Art/Audio/CREDITS.md`.
- `git status` sạch ngay trước khi viết báo cáo: **Đạt**.
- 3 mục **(chủ dự án)**: chưa đánh dấu, chờ chủ dự án chơi thử.

**Exit code và số test:**
- `ArenaSceneBuilder.Build`: Exit code `0` (`0` `error CS`, `0` `warning CS`).
- EditMode Tests: Exit code `0` — **82/82 passed, 0 failed**.

**Kết quả `git status` lúc viết báo cáo:**
```
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- Phát hiện và đã sửa ngay trong quá trình test lỗi thứ tự kiểm tra `if (State.Phase == MatchPhase.RoundEnd || State.IsRoundOver)` đứng trước `MatchPhase.MatchEnd` trong `Match.Tick` (vì `IsRoundOver` vẫn `true` khi sang `MatchEnd`), giúp Test 7 (rematch) đạt 100%.
- Đề xuất build lại file `Builds/GamePK.exe` để chủ dự án chơi thử trọn bộ TASK-006 + TASK-007 (chưa tự build vì không nằm trong "Việc cần làm").

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 3 mục chủ dự án chơi thử.

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 82/82 (69 cũ + 13 mới), 0 lỗi, 0 cảnh báo |
| UI Toolkit, bỏ `OnGUI`, F4 bật `DebugHud` | Đạt: chỉ còn `DebugHud` dùng `OnGUI`, tắt mặc định |
| Luật kỹ thuật cũ | Đạt; `MatchRunner.cs` 237 dòng |
| Âm thanh mới trong `CREDITS.md` | Đạt: 7 câu từ Kenney *Voiceover Pack: Fighter* (CC0), Git LFS 24 file |
| `git status` sạch | Đạt |

**Đã đối chiếu code:**
- `new Match()` mặc định dùng `Training`, nên 69 test cũ chỉ phải đổi tên trường, không phải đổi giá trị.
- Đồng hồ không giảm trong hitstop, vì nhánh hitstop thoát trước khi xét giai đoạn.
- `RoundEnd` đợi người thua chạm đất rồi mới đếm 120 tick.
- Bấm tấn công trong `Intro` không bị "nhớ" sang `Fighting`.
- Thanh máu rút về mép ngoài (P2 dùng `row-reverse`). Đồng hồ làm tròn lên, đỏ từ 9 giây. `FINAL ROUND` hiện khi tỉ số 1–1.
- Anti tự phát hiện và sửa lỗi thứ tự kiểm tra `RoundEnd`/`MatchEnd` (làm hỏng đấu lại) nhờ test 7. Tốt.

**Chuyển sang TASK-008:**
1. `Match.cs` đã lên 760 dòng: tách phần luật hiệp ra file riêng.
2. Lỗi cũ từ TASK-005, nay rộng hơn: hết hiệp khi một người đang nhảy hoặc đang ra đòn thì người đó đứng hình giữa không trung suốt `RoundEnd`.
3. Chưa có lệnh build `GamePK.exe`: thêm script build để mỗi phiếu đều có bản chơi thử mới.
