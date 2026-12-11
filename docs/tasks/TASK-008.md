# TASK-008: Đòn ngồi, đòn trên không, quét ngã

Giai đoạn 2 (phần 5/7). Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Mỗi người có 9 đòn thay vì 3:

- **Ba đòn ngồi** đánh thấp: người đứng đỡ sẽ bị trúng.
- **Ba đòn trên không** đánh cao: người ngồi đỡ sẽ bị trúng.
- **Đòn ngồi Mạnh là đòn quét**: trúng thì đối thủ ngã.

Kết quả: đỡ không còn là "giữ lùi là xong", người đỡ phải đoán đứng hay ngồi. Nhảy qua đầu đối thủ rồi đánh từ phía sau (cross-up) cũng làm họ phải đoán hướng đỡ.

Giai đoạn 2 nay chia 7 phiếu: 004 đòn đứng, 005 cảm giác đánh, 006 đỡ đòn, 007 hiệp đấu, **008 đòn ngồi và trên không** (phiếu này), 009 nối đòn thành combo, 010 ném.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-007.md`, `docs/tasks/TASK-008.md`.
2. **Tách `Match.cs`** (đang 760 dòng): đưa luật hiệp (`InitializeRound`, `TickIntro`, `TickFighting` phần đồng hồ, `FinishRound`, `TickRoundEnd`, `TickMatchEnd`) sang file riêng, ví dụ `RoundFlow.cs`. Đòn ngồi và đòn trên không viết trong `AttackSystem.cs` hoặc file mới, **không** viết thêm vào `Match.cs`. Hết phiếu, `Match.cs` không quá 400 dòng. Commit riêng việc tách, chạy test trước khi commit.
3. **Script build:** thêm `GamePK.EditorTools.BuildScript.BuildWindows`, build scene `Arena` ra `game/Builds/GamePK.exe` (Windows 64-bit). Từ phiếu này, cuối mỗi phiếu chạy lệnh build và ghi exit code vào báo cáo để chủ dự án có bản chơi thử mới. Thư mục `game/Builds/` đã nằm trong `.gitignore`.

### 1. Sửa lỗi cũ: đứng hình giữa không trung khi hết hiệp

Hiện nay trong `RoundEnd`, chỉ người bị K.O. còn chuyển động. Người còn lại đang nhảy thì treo giữa không trung, đang ra đòn thì đứng im giữa đòn.

**Luật mới:** trong `RoundEnd` và `MatchEnd`, người không bị K.O. vẫn chạy như bình thường **với input coi như trống**:

- đang trên không thì rơi xuống, chạm đất, `Landing`, rồi `Standing`;
- đang ra đòn, bị khựng hoặc đang đỡ thì chạy hết rồi về `Standing`;
- **không** xét trúng đòn (hitbox còn lại không gây sát thương, không phát sự kiện `Hit` hay `Blocked`);
- vẫn chặn biên sàn và chặn hai người chồng lên nhau như bình thường.

### 2. Bộ đòn 9 ô

- `MoveSet` có thêm `CrouchLight`, `CrouchMedium`, `CrouchHeavy`, `AirLight`, `AirMedium`, `AirHeavy`. **Giữ** constructor 3 tham số cũ (6 ô mới để `null`), để test cũ chạy y nguyên.
- Ô `null` nghĩa là không ra đòn. Không được lấy đòn đứng thay vào ô trống.
- `MoveData` thêm `Knockdown` (`bool`, mặc định `false`). `Hitbox.Y` được phép âm, dùng cho đòn trên không đánh xuống dưới chân.
- `MoveAssetBuilder` tạo thêm 6 file trong `Data/Moves/`: `CrouchLight`, `CrouchMedium`, `CrouchHeavy`, `AirLight`, `AirMedium`, `AirHeavy`. **Đã có file thì không ghi đè.** `ArenaSceneBuilder` gán đủ 9 file cho cả hai người.
- Test vẫn tự tạo `MoveData` bằng code theo bảng dưới, không đọc asset.

### 3. Thông số

Cách đếm tick như TASK-004. Lợi thế = `Hitstun` (hoặc `Blockstun`) − (`Active` − 1 + `Recovery`), tính khi trúng ở tick active đầu tiên.

**Đòn ngồi** (`HitLevel = Low`):

| Đòn | Startup | Active | Recovery | Damage | Hitstun | Hitstop | Pushback | Blockstun | BlockHitstop | BlockPushback | Lợi thế khi trúng / khi bị đỡ |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Ngồi Nhẹ | 4 | 2 | 8 | 250 | 13 | 7 | 250 | 10 | 5 | 450 | +4 / +1 |
| Ngồi Vừa | 7 | 3 | 15 | 550 | 20 | 9 | 350 | 14 | 7 | 650 | +3 / −3 |
| Ngồi Mạnh (quét) | 10 | 3 | 24 | 900 | (ngã) | 11 | 600 | 18 | 9 | 1000 | ngã / −8 |

| Đòn | Hitbox X | Y | Rộng | Cao |
|---|---|---|---|---|
| Ngồi Nhẹ | 400 | 100 | 500 | 300 |
| Ngồi Vừa | 500 | 50 | 700 | 250 |
| Ngồi Mạnh | 550 | 0 | 800 | 250 |

Ngồi Mạnh có `Knockdown = true`, `Hitstun` để 0.

**Đòn trên không** (`HitLevel = High`; `Y` tính từ chân người đánh, âm là thấp hơn chân):

| Đòn | Startup | Active | Recovery | Damage | Hitstun | Hitstop | Pushback | Blockstun | BlockHitstop | BlockPushback |
|---|---|---|---|---|---|---|---|---|---|---|
| Không Nhẹ | 4 | 6 | 8 | 300 | 14 | 7 | 300 | 12 | 5 | 400 |
| Không Vừa | 6 | 5 | 12 | 550 | 18 | 9 | 350 | 15 | 7 | 500 |
| Không Mạnh | 9 | 5 | 14 | 850 | 21 | 11 | 400 | 18 | 9 | 600 |

| Đòn | Hitbox X | Y | Rộng | Cao |
|---|---|---|---|---|
| Không Nhẹ | 300 | −100 | 500 | 400 |
| Không Vừa | 150 | −300 | 700 | 450 |
| Không Mạnh | 450 | −350 | 700 | 500 |

Không Vừa có hitbox chìa ra sau lưng một chút, nên nó là đòn **cross-up** (nhảy qua đầu rồi đánh trúng từ phía sau).

**Hằng số mới** trong `CombatConfig`: `KnockdownTicks = 50`.

### 4. Luật

**Đòn ngồi:**
- Ra được từ `Standing` hoặc `Crouching` khi đang giữ bất kỳ hướng xuống nào (xuống, xuống-lùi, xuống-tiến). Không giữ xuống thì ra đòn đứng.
- Ra **ngay tick bấm**: đang đứng mà giữ xuống và bấm cùng tick thì ra đòn ngồi luôn, không phải ngồi trước 1 tick. Lỗi trễ 1 tick ghi ở TASK-004 được sửa luôn.
- Trong lúc ra đòn ngồi, hurtbox cao 1100 như khi ngồi.
- Hết đòn mà vẫn giữ xuống thì về `Crouching`, không thì về `Standing`.

**Đòn trên không:**
- Ra được khi đang `Airborne` (cả lúc bay lên lẫn rơi xuống). Không ra được trong `JumpSquat`, `AirHitstun` hay `KoLaunched`.
- **Mỗi cú nhảy chỉ một đòn.** Đòn đã hết mà vẫn còn trên không thì không bấm được đòn thứ hai.
- Ra đòn **không làm đổi đường bay**: vận tốc ngang và dọc chạy y như khi nhảy không đánh.
- Hurtbox trên không như cũ (`Y` đến `Y + 1500`).
- **Chạm đất khi đòn chưa hết:** đòn mất ngay ở tick chạm đất (không còn hitbox ở tick đó), rồi vào `Landing` 3 tick như cú nhảy thường.
- Trúng đối thủ đang đứng hoặc ngồi thì họ bị `Hitstun` trên đất như đòn đứng. Trúng đối thủ đang trên không thì họ bị `AirHitstun` như hiện nay.

**Hướng đỡ theo vị trí người đánh (cross-up):**
- Hướng lùi để đỡ = hướng **ra xa người đánh**, tính theo vị trí X của hai người ở tick đó, **không** theo hướng quay mặt của người đỡ.
- Hai người cùng X thì dùng hướng quay mặt như cũ.
- Với đòn đất bình thường, kết quả không đổi so với TASK-006.

**Bị ngã (`Knockdown`):**
- Trúng đòn có `Knockdown = true` (đỡ thì không tính) thì người bị đánh mất máu, rồi vào `KnockedDown` trong `KnockdownTicks`, đếm sau hitstop.
- Trong lúc nằm: **không có hurtbox** (không ai đánh trúng được), không nhận input, vẫn bị đẩy lùi theo `Pushback`.
- Hết thời gian thì đứng dậy về `Standing`, quay mặt về phía đối thủ, và ngay tick đó đã đi, đỡ hay đánh được (có tính bộ đệm phím).
- Trúng đòn quét lúc đang bị khựng (`Hitstun`) cũng ngã.
- K.O. vẫn như TASK-005: nằm luôn, không đứng dậy.

**Bị đánh trên không (`AirHitstun`): không có hurtbox.** Bị đánh khi đang nhảy thì rơi xuống mà không bị đánh thêm cho đến khi chạm đất. Việc này chặn chuyện tung đối thủ lên rồi đánh mãi không cho rơi. Nối đòn trên không để sau.

### 5. Hình ảnh (con nhộng, chưa phải nhân vật thật)

- **Đòn ngồi:** con nhộng ngồi thấp; kiếm đâm hoặc chém sát đất (Ngồi Mạnh quét một vòng cung thấp ngang mặt sàn). Vệt chém như cũ.
- **Đòn trên không:** kiếm chém chéo xuống dưới, phía trước. Không Vừa chém vòng ra cả sau lưng.
- **Ngã:** dùng lại dáng nằm khi K.O., rồi đứng dậy. Không làm chậm thời gian, không dùng chữ K.O.
- Hiệu ứng trúng, đỡ, rung màn hình và âm thanh dùng lại theo độ mạnh Nhẹ/Vừa/Mạnh. Thêm một tiếng "ngã xuống đất" từ gói Kenney đã có (ghi vào `CREDITS.md` nếu là file mới).
- F1 hiện đủ hitbox của đòn mới.

### 6. Test EditMode

1. **Đòn ngồi ra ngay:** đang đứng, giữ xuống và bấm Nhẹ cùng tick: Ngồi Nhẹ bắt đầu ngay tick đó. Giữ xuống-tiến cũng vậy. Suốt đòn, hurtbox cao 1100.
2. Ô đòn ngồi để `null` (bộ 3 đòn cũ): giữ xuống và bấm Nhẹ thì không ra đòn nào.
3. Đòn ngồi là `Low`: giữ lùi đứng thì bị trúng, giữ xuống-lùi thì đỡ được.
4. Lợi thế: khi bị đỡ, Ngồi Nhẹ +1, Ngồi Vừa −3, Ngồi Mạnh −8; khi trúng, Ngồi Nhẹ +4, Ngồi Vừa +3.
5. **Quét ngã:** Ngồi Mạnh trúng thì đối thủ vào `KnockedDown` và mất 900 máu. Trong lúc nằm, một đòn Nhẹ có hitbox đè lên chỗ nằm không trúng. Đứng dậy đúng 50 tick sau hitstop, quay mặt về đối thủ, và giữ lùi ngay tick đứng dậy thì đỡ được.
6. **Đòn trên không:** nhảy rồi bấm Nhẹ thì ra Không Nhẹ. Sau khi đòn hết, vẫn trên không, bấm Nhẹ lần nữa thì không ra.
7. Nhảy thẳng và bấm Mạnh ở tick thứ 5 trên không: chạm đất đúng tick như nhảy không đánh (41 tick trên không), X không đổi.
8. **Chạm đất giữa đòn:** bấm Không Mạnh lúc sắp chạm đất: tick chạm đất không còn hitbox, `Landing` đúng 3 tick, rồi đi được.
9. Đòn trên không là `High`: giữ xuống-lùi thì bị trúng, giữ lùi đứng thì đỡ được.
10. **Cross-up:** người 2 đứng ở X = 0, quay mặt sang trái. Người 1 ở trên không tại X = +300, Y = 600, vẫn quay mặt sang phải, đang ở tick active đầu tiên của Không Vừa (dựng trạng thái qua `internal set`). Người 2 giữ trái (ra xa người đánh) thì đỡ được; giữ phải thì bị trúng.
11. **Không đánh thêm khi đang bị đánh trên không:** người 1 nhảy, người 2 dùng Mạnh đứng đánh trúng. Trong lúc người 1 rơi, đòn Nhẹ của người 2 chồng lên không trúng. Sau khi người 1 chạm đất thì đánh trúng lại bình thường.
12. **Hết hiệp khi đang trên không:** người 1 K.O. người 2 bằng Không Mạnh. Người 1 vẫn rơi, chạm đất, về `Standing` trước khi hết `RoundEnd`. Giữ phím đi suốt `RoundEnd` cũng không đi được.
13. **Hết giờ khi đang nhảy** (dựng `TimerTicks` nhỏ): người đang nhảy rơi xuống chạm đất. Đòn đang ra dở chạy hết mà không gây trúng, dù hitbox đè lên đối thủ.
14. Tất định: 3000 tick input ngẫu nhiên (seed 12345, có đủ 9 đòn) với `MatchRules.Versus`, chạy hai lần: trạng thái và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra. Nếu một test cũ buộc phải đổi vì luật mới (ví dụ hướng đỡ theo vị trí), ghi rõ trong báo cáo: test nào, đổi gì, vì sao.

## Không làm trong phiếu này

Nối đòn (combo) và hủy đòn, giảm sát thương trong combo, bộ đếm combo (TASK-009); ném (TASK-010); đòn đặc biệt; đòn khi chạy; chọn nhân vật.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 14 test ở mục 6
- [x] `Match.cs` không quá 400 dòng; `MatchRunner.cs` không quá 250 dòng
- [x] 9 file đòn trong `Data/Moves/` đúng bảng ở mục 3, file cũ không bị ghi đè
- [x] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [x] `BuildScript.BuildWindows` chạy được: ghi exit code và đường dẫn file `.exe`
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đối thủ đứng giữ lùi: đòn ngồi trúng. Đối thủ ngồi giữ lùi: đòn trên không trúng
- [ ] **(chủ dự án)** Quét ngã: đối thủ nằm rồi đứng dậy, trong lúc nằm không đánh trúng được
- [ ] **(chủ dự án)** Nhảy qua đầu đối thủ đang đỡ rồi đánh Không Vừa: phải giữ hướng ngược lại mới đỡ được

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- **Mục 0 (Chuẩn bị):**
  - Commit riêng tài liệu (`1119cc5`: `KE_HOACH.md`, `docs/tasks/TASK-007.md`, `docs/tasks/TASK-008.md`).
  - Tách `RoundFlow.cs` và `StageBounds.cs` khỏi `Match.cs`, chạy test 82/82 đạt (exit code 0) rồi commit riêng (`653b6d0`).
  - Thêm `GamePK.EditorTools.BuildScript.BuildWindows` (`BuildScript.cs`) build scene `Arena` ra `game/Builds/GamePK.exe` (Windows 64-bit).
- **Mục 1–4 (`GamePK.Combat`, commit `172eae6`):**
  - Sửa lỗi đứng hình giữa không trung khi hết hiệp: trong `RoundEnd` và `MatchEnd`, người không bị K.O. vẫn chạy mô phỏng với input trống (rơi, chạm đất, `Landing`, hoàn tất đòn/stun rồi về `Standing`), giữ biên sàn & pushbox, **không** xét trúng đòn (`Hit`/`Blocked`). Không xóa `VelX`/`VelY` khi `TimeOver` để người đang nhảy tiếp tục quỹ đạo rơi tự nhiên.
  - Mở rộng `MoveSet` lên 9 ô (`CrouchLight/Medium/Heavy`, `AirLight/Medium/Heavy`, giữ nguyên constructor 3 tham số với 6 ô mới = `null`, không fallback sang đòn đứng); thêm `MoveData.Knockdown`, `CombatConfig.KnockdownTicks = 50`, `AttackStance` (`Standing`, `Crouching`, `Airborne`), `FighterState.CurrentAttackStance`, `HasUsedAirAttack`, `KnockdownDuration`.
  - Đòn ngồi: ra ngay ở tick bấm từ `Standing` hoặc `Crouching` khi giữ bất kỳ hướng xuống nào (sửa lỗi trễ 1 tick), hurtbox cao 1100 suốt đòn, hết đòn giữ xuống về `Crouching` còn lại về `Standing`.
  - Đòn trên không: ra được trong `Airborne` (tối đa 1 đòn/cú nhảy), không đổi `VelX`/`VelY`, hurtbox cao 1500, chạm đất giữa đòn hủy hitbox ngay và vào `Landing` 3 tick.
  - Cross-up: hướng lùi để đỡ trong `HitResolver` tính theo vị trí X của hai người (ra xa người đánh; cùng X dùng hướng quay mặt).
  - Quét ngã (`Knockdown`): trừ máu rồi vào `KnockedDown` đúng 50 tick sau hitstop, không có hurtbox (`GetHurtbox` trả về `null`), vẫn nhận `Pushback`, hết 50 tick đứng dậy về `Standing` quay mặt về phía đối thủ và đi/đỡ/đánh được ngay tick đứng dậy. K.O. vẫn nằm hẳn.
  - `AirHitstun` cũng trả về `null` hurtbox để không đánh thêm được khi đối thủ đang rơi.
  - Thêm 14 test EditMode trong `game/Assets/_Game/Tests/EditMode/CrouchAirAndKnockdownTests.cs`.
- **Mục 2, 3, 5 (`GamePK.Runtime` / `GamePK.EditorTools` / `Data` / `Art`, commit `6e68892`):**
  - Cập nhật `MoveAsset`, `MoveAssetBuilder` (tạo thêm 6 file `CrouchLight`, `CrouchMedium`, `CrouchHeavy`, `AirLight`, `AirMedium`, `AirHeavy` đúng bảng mục 3; chạy lần 2 bỏ qua cả 9 file không ghi đè), `MatchRunner`, `ArenaSceneBuilder` (gán đủ 9 file chiêu cho cả hai người).
  - Cập nhật `FighterView` (con nhộng ngồi thấp khi ra đòn ngồi, hướng thủ theo vị trí đối thủ), `SwordVisual` (cung chém sát đất cho đòn ngồi / quét Ngồi Mạnh; chém chéo xuống cho đòn trên không; cung chém vòng sau lưng cho Không Vừa cross-up), `CombatVisualOverlay` (hiện đủ hitbox mới, ẩn hurtbox khi `KnockedDown`/`AirHitstun`), `DebugHud`.
  - Thêm 3 file tiếng ngã xuống đất từ gói Kenney *Impact Sounds* CC0 (`impactSoft_heavy_000..002.ogg`, Git LFS, tổng 27 file `.ogg`), gắn vào `CombatAudio.knockdownClips` và ghi trong `game/Assets/_Game/Art/Audio/CREDITS.md`.

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** — exit code `0`, 96/96 test đạt (82 test cũ + 14 test mới ở mục 6).
- Độ dài file: **Đạt** — `Match.cs` dài **370 dòng** (≤ 400), `MatchRunner.cs` dài **241 dòng** (≤ 250).
- 9 file đòn trong `Data/Moves/`: **Đạt** — đủ 9 file đúng từng thông số bảng mục 3; 3 file cũ `Light.asset`, `Medium.asset`, `Heavy.asset` không bị sửa/ghi đè (xác nhận qua log `Skipped existing asset` và `git status`).
- Luật kỹ thuật cũ: **Đạt** — `Combat/` có `0` tham chiếu `UnityEngine`, `0` `float`/`double` ngoài `TickClock.cs`, `0` `public set` ở `MatchState`/`FighterState`; toàn dự án có `0` `UnityEngine.Input.` cũ, `0` `TrailRenderer`, `0` `Rigidbody`.
- `BuildScript.BuildWindows`: **Đạt** — exit code `0`, xuất thành công ra `C:\Dev\GamePK\game\Builds\GamePK.exe`.
- `git status` sạch ngay trước khi viết báo cáo: **Đạt**.
- 3 mục **(chủ dự án)**: chưa đánh dấu, chờ chủ dự án chơi thử.

**Exit code và số test:**
- `ArenaSceneBuilder.Build`: Exit code `0` (`0` `error CS`, `0` `warning CS`).
- EditMode Tests: Exit code `0` — **96/96 passed, 0 failed**.

**Exit code build, đường dẫn `.exe`:**
- `GamePK.EditorTools.BuildScript.BuildWindows`: Exit code `0` (`Build Finished, Result: Success.`, `106099708 bytes`).
- Đường dẫn `.exe`: `C:\Dev\GamePK\game\Builds\GamePK.exe`.

**Test cũ phải đổi (nếu có):**
- Không có test cũ nào phải sửa (cả 82/82 test từ TASK-001..007 tiếp tục đạt nguyên vẹn).

**Kết quả `git status` lúc viết báo cáo:**
```
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- **Mâu thuẫn số học ở Test 10 (Cross-up, đã hỏi và được chủ dự án chốt):** theo `MoveConfig.PushMaxHeight = 800` và `PushboxWidth = 600`, khi P1 ở `Y = 600` (< 800) và `X = +300` so với P2 ở `X = 0`, pushbox đẩy hai người tách ra khoảng cách `>= 600` trước khi xét trúng đòn; trong khi `AirMedium` (`Hitbox X = 150, Width = 700`) chìa ra sau lưng `200` đơn vị (`200 + 350 hurtbox = 550 < 600`), nên ở `Y < 800` luôn bị đẩy ra ngoài tầm đánh. Theo xác nhận của chủ dự án, Test 10 đặt `Y = 900` (cao hơn `PushMaxHeight = 800`) để giữ nguyên bảng thông số `AirMedium` (`X = 150`) và luật pushbox cũ.
- Ghi chú gameplay thực tế cho chủ dự án & Claude: vì `AirMedium` chỉ cross-up trúng khi `Y >= 800` (tầm rơi trên cao), nếu khi chơi thử thấy cửa sổ cross-up hơi hẹp/cao thì có thể cân nhắc chỉnh `AirMedium.asset` `HitboxX` xuống khoảng `50`–`100` (hoặc giảm `PushMaxHeight`) ở phiếu cân bằng sau.

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 3 mục chủ dự án chơi thử, bằng bản build mới `game/Builds/GamePK.exe` (dữ liệu build lúc 17:57).

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 96/96 (82 cũ + 14 mới), 0 lỗi, 0 cảnh báo. Không test cũ nào bị sửa |
| Độ dài file | Đạt: `Match.cs` 370, `MatchRunner.cs` 241. Đã tách `RoundFlow.cs` (313) và `StageBounds.cs` (160) |
| 9 file đòn | Đạt: Claude đối chiếu từng trường của 6 file mới với bảng mục 3. 3 file cũ không bị đổi |
| Luật kỹ thuật cũ | Đạt |
| Script build | Đạt: `BuildScript.BuildWindows`, có cả mục menu `GamePK/Build Windows 64-bit` |
| `git status` sạch | Đạt. Lúc kiểm có lần báo `ProjectSettings.asset` đổi, nhưng nội dung không đổi (file chỉ bị ghi lại); chạy lại `git status` thì sạch |

**Đã đối chiếu code:**
- Ô đòn `null` thì bỏ qua, không lấy đòn đứng thay vào.
- Đòn trên không giữ nguyên vận tốc. Chạm đất thì xóa đòn và cho phép đánh lại ở cú nhảy sau.
- Hướng đỡ tính theo vị trí X của người đánh, trùng X thì theo hướng quay mặt.
- `KnockedDown`, `AirHitstun`, `KoLaunched` không có hurtbox.
- Bị quét lúc đang trên không thì vào `AirHitstun` và rơi bình thường, không nằm lơ lửng giữa không trung.

**Về test 10 (cross-up):** phiếu ghi Y = 600 là **lỗi của phiếu**. Ở độ cao đó cả hai người dưới 800 nên bị đẩy tách nhau trước khi xét trúng. Anti đổi sang Y = 900 là đúng. Còn sót một dòng chú thích cũ ghi "Y = 600" ở đầu test 10; sửa ở phiếu sau.
