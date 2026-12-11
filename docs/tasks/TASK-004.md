# TASK-004: Ba đòn đứng, trúng đòn, máu, KO

Giai đoạn 2 (phần 1/4). Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Hai người đánh nhau được bằng 3 đòn đứng (nhẹ, vừa, mạnh). Trúng đòn thì mất máu, bị khựng, bị đẩy lùi, có cảm giác "nặng tay" nhờ hitstop. Hết máu là K.O. Bấm F1 thấy hitbox để chỉnh đòn.

Giai đoạn 2 chia 4 phiếu:

| Phiếu | Nội dung |
|---|---|
| **TASK-004** | 3 đòn đứng, hitbox, trúng đòn, máu, KO (phiếu này) |
| TASK-005 | Đỡ đòn (đứng, ngồi), đòn thấp phải đỡ ngồi |
| TASK-006 | Hiệp đấu, đồng hồ, thắng 2/3 hiệp, thanh máu |
| TASK-007 | Đòn khi ngồi và khi nhảy, nối đòn thành combo |

## Việc cần làm

### 0. Commit tài liệu, tách file

Commit riêng các file tài liệu Claude vừa sửa (`KE_HOACH.md`, `docs/tasks/TASK-003.md`, `docs/tasks/TASK-004.md`) trước khi sửa code.

Phần đánh nhau **không** viết thêm vào `Match.cs`. Tạo file riêng trong `Combat/`, ví dụ `AttackSystem.cs` (bắt đầu và tiến trình đòn), `HitResolver.cs` (dò trúng và áp kết quả), `Box.cs` (hình chữ nhật và phép giao nhau). `Match.Tick` chỉ gọi các phần này theo thứ tự.

### 1. Dữ liệu đòn

**Trong `GamePK.Combat`** (C# thuần):

- `MoveData`: `Startup`, `Active`, `Recovery`, `Damage`, `Hitstun`, `Hitstop`, `Pushback`, `Hitbox` (kiểu `Box`).
- `MoveSet`: `Light`, `Medium`, `Heavy` (mỗi cái là một `MoveData`, có thể null).
- `Match` nhận `MoveSet` cho mỗi người qua constructor. Giữ `new Match()` không tham số với bộ đòn rỗng (không đánh được), để test cũ chạy y nguyên.

**Trong `GamePK.Runtime`:**

- `MoveAsset : ScriptableObject` có đủ các trường như trên, cùng hàm `ToMoveData()`.
- Script Editor `MoveAssetBuilder.Build` tạo `Assets/_Game/Data/Moves/Light.asset`, `Medium.asset`, `Heavy.asset` theo bảng dưới. **Đã có file thì không ghi đè**, để chủ dự án chỉnh trong Inspector không bị mất.
- `ArenaSceneBuilder` gán 3 asset này vào `MatchRunner`. Cả hai người dùng chung bộ đòn.

**Test không dùng asset.** Test tự tạo `MoveData` bằng code với đúng các số trong bảng, để chỉnh asset sau này không làm hỏng test.

### 2. Thông số đòn

Đếm tick theo kiểu Street Fighter: `Startup = 4` nghĩa là hitbox xuất hiện **ở tick thứ 4** của đòn. Hitbox có ở tick `Startup` đến `Startup + Active - 1`, sau đó là `Recovery` tick hồi. Tổng thời gian đòn = `Startup - 1 + Active + Recovery`.

| Đòn | Phím P1 | Startup | Active | Recovery | Tổng | Damage | Hitstun | Hitstop | Pushback |
|---|---|---|---|---|---|---|---|---|---|
| Nhẹ | J | 4 | 3 | 7 | 13 | 300 | 13 | 7 | 400 |
| Vừa | K | 7 | 3 | 14 | 23 | 600 | 21 | 9 | 600 |
| Mạnh | L | 11 | 4 | 20 | 34 | 900 | 25 | 11 | 900 |

Với các số này, trúng ở tick active đầu tiên thì người đánh được lợi **+4** (nhẹ), **+5** (vừa), **+2** (mạnh).

**Hitbox** (đơn vị như vị trí; `X` là tâm hộp tính từ tâm người đánh về phía trước, `Y` là đáy hộp):

| Đòn | X | Y | Rộng | Cao | Với tới (tâm đến tâm) |
|---|---|---|---|---|---|
| Nhẹ | 350 | 1000 | 500 | 300 | dưới 950 |
| Vừa | 450 | 800 | 600 | 400 | dưới 1100 |
| Mạnh | 550 | 900 | 700 | 400 | dưới 1250 |

Quay mặt sang trái thì lật hộp theo trục X.

### 3. Hằng số chung (`CombatConfig`)

| Hằng số | Giá trị |
|---|---|
| `MaxHealth` | 10000 |
| Hurtbox rộng | 700 (tâm ở X của đấu sĩ) |
| Hurtbox cao khi đứng, đi, đánh, bị đánh trên đất, `Landing` | 0 đến 1800 |
| Hurtbox cao khi ngồi, lấy đà nhảy | 0 đến 1100 |
| Hurtbox khi trên không | Y đến Y + 1500 |
| `PushbackTicks` | 10 |
| `AirHitVelX` | 30 (bay ra xa người đánh) |

Hai hộp giao nhau khi phần chồng lên có độ dài **lớn hơn 0** theo cả hai trục. Chạm mép thôi thì không tính.

### 4. Luật

**Ra đòn:**
- Chỉ ra đòn khi đang `Standing` (kể cả đang đi). Không ra đòn khi ngồi, lấy đà nhảy, trên không, đang khựng, đang đánh, đang bị đánh.
- Dùng `WasPressed(nút, 4)` để ra đòn, nhờ vậy bấm sớm tối đa 3 tick trước khi được hành động vẫn ra đòn (bộ đệm phím).
- **Mỗi lần bấm chỉ ra một đòn.** Lưu tick của lần bấm đã dùng; lần bấm đó không được dùng lại.
- Bấm nhiều nút cùng lúc: Mạnh thắng Vừa, Vừa thắng Nhẹ.
- Giữ Lên và bấm đòn cùng tick thì ra đòn, không nhảy.
- Đang đánh thì đứng yên, không đổi hướng quay mặt.

**Trúng đòn:**
- Mỗi đòn chỉ trúng **một lần**, dù hitbox còn ở nhiều tick.
- Cả hai đánh trúng nhau cùng một tick thì **cả hai đều trúng** (đổi đòn). Dò trúng cho cả hai trước, rồi mới áp kết quả.
- Người bị đánh trên mặt đất: mất máu, chuyển sang `Hitstun` trong `Hitstun` tick (tính từ tick ngay sau hitstop), không làm gì được.
- Người bị đánh trên không: mất máu, chuyển sang `AirHitstun`, `VelX = 30` ra xa người đánh, `VelY = 0`, rơi theo trọng lực. Chạm đất thì sang `Landing` như thường.
- **Hitstop:** khi trúng, cả trận đứng hình `Hitstop` tick (đổi đòn thì lấy số lớn hơn). Trong lúc đứng hình, `Tick` vẫn tăng và lịch sử phím vẫn ghi, nhưng không gì khác thay đổi. Không tính vào `Hitstun`.
- **Đẩy lùi:** người bị đánh dịch ra xa đúng `Pushback` đơn vị, chia đều trong 10 tick đầu của hitstun (chia nguyên, phần dư cộng vào tick đầu). Nếu người bị đánh đã sát mép sàn, phần không đẩy được sẽ đẩy **người đánh** lùi lại (luật dồn góc của Street Fighter).

**K.O.:**
- Máu về 0 thì giữ ở 0, trận kết thúc (`MatchState.IsOver`, `Winner`). Đổi đòn mà cả hai cùng về 0 thì hòa (`Winner` rỗng).
- Sau K.O., `Match.Tick` chỉ tăng `Tick`, không xử lý input nữa.

**Thứ tự trong `Match.Tick`:**

1. Ghi lịch sử phím.
2. Đang hitstop: giảm bộ đếm, tăng `Tick`, dừng.
3. Trận đã kết thúc: tăng `Tick`, dừng.
4. Cập nhật `Action` (bắt đầu đòn, tiến trình đòn, hitstun, các hành động của giai đoạn 1).
5. Di chuyển (vận tốc, đẩy lùi).
6. Khoảng cách tối đa, đẩy nhau, giới hạn sàn (kể cả chuyển phần đẩy lùi sang người đánh ở góc).
7. Dò trúng và áp kết quả.
8. Kiểm tra K.O.
9. Quay mặt: chỉ khi `Standing`, `Crouching`, `JumpSquat`, `Landing`.
10. Tăng `Tick`.

### 5. Hiển thị (`GamePK.Runtime`)

- **Tay đánh:** khi đang ra đòn, hiện một khối hộp nhỏ chìa ra từ capsule theo vị trí hitbox. Màu xám khi khởi động, đỏ khi active, xám tối khi hồi.
- **Trúng đòn:** capsule người bị đánh chuyển trắng trong lúc hitstop.
- **F1:** bật/tắt khung hitbox (đỏ), hurtbox (xanh lá), pushbox (vàng). Vẽ được trong **Game view**, không dùng Gizmos. Ví dụ dùng các Quad mỏng với material Unlit trong suốt.
- **Máu:** hai thanh máu đơn giản bằng `OnGUI` ở trên cùng, trái là người 1, phải là người 2, có số.
- **K.O.:** chữ "K.O." to giữa màn hình, kèm "F5 để chơi lại".
- Chữ debug thêm: máu, bộ đếm hitstop.

### 6. Test EditMode

Mỗi test một hàm, giá trị chính xác:

1. Đòn nhẹ đánh vào khoảng không: hitbox có ở tick 4, 5, 6; về `Standing` sau đúng 13 tick.
2. Tầm đòn nhẹ: khoảng cách 949 thì trúng, 950 thì trượt.
3. Sát thương: nhẹ còn 9700, vừa còn 9400, mạnh còn 9100.
4. Mỗi đòn chỉ trúng một lần dù đối thủ đứng trong hitbox suốt các tick active.
5. Hitstop: sau khi đòn nhẹ trúng, 7 tick tiếp theo X, `Action`, `ActionTick` của cả hai không đổi, `Tick` vẫn tăng.
6. Lợi thế khi trúng ở tick active đầu tiên: nhẹ +4, vừa +5, mạnh +2 (người bị đánh hành động được muộn hơn người đánh đúng số tick đó).
7. Đẩy lùi giữa sàn: sau đòn nhẹ, người bị đánh xa ra đúng 400, người đánh không dịch.
8. Dồn góc: người bị đánh đứng ở 7500. Sau đòn nhẹ, người bị đánh vẫn ở 7500, người đánh lùi đúng 400.
9. Bộ đệm: bấm Vừa khi đang hồi đòn Nhẹ, cách tick được hành động 3 tick thì Vừa ra ngay tick đó; cách 4 tick thì không ra.
10. Bấm Nhẹ một lần rồi giữ 60 tick: chỉ ra đúng 1 đòn.
11. Bấm Nhẹ và Mạnh cùng tick: ra Mạnh.
12. Đổi đòn: hai người cách 700 cùng bấm Nhẹ cùng tick, cả hai còn 9700.
13. Không ra đòn khi ngồi, khi trên không, khi đang bị đánh. Bấm Nhẹ ở tick đầu hitstun thì hết hitstun cũng không ra đòn.
14. K.O.: người 2 còn 300 máu, trúng đòn nhẹ thì máu 0, `IsOver` đúng, `Winner` là người 1; sau đó 60 tick giữ phím đi mà X không đổi.
15. Đánh người đang nhảy bằng đòn mạnh: người bị đánh sang `AirHitstun`, mất 900 máu, rơi xuống, cuối cùng `Y = 0` và qua `Landing`.
16. Tất định: dãy input 600 tick seed 12345 có cả nút đánh, chạy hai lần, toàn bộ trạng thái cuối giống nhau, kể cả máu.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Đỡ đòn, đòn thấp/cao, đòn khi ngồi, đòn khi nhảy, nối đòn (cancel), counter hit, ném, chiêu đặc biệt, tuyệt kỹ, hiệp đấu, đồng hồ, âm thanh, animation, model.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 16 test mới ở mục 6
- [x] Phần đánh nhau nằm ở file riêng, không viết thêm vào `Match.cs`
- [x] Ba file `Light.asset`, `Medium.asset`, `Heavy.asset` có đúng số trong bảng; chạy lại `MoveAssetBuilder.Build` không ghi đè
- [x] Các luật kỹ thuật cũ vẫn đúng: `Combat/` không có UnityEngine, không có float/double ngoài `TickClock`, không có `set` công khai, `Runtime/` không dùng Input cũ
- [x] `git status` sạch ngay trước khi viết báo cáo
- [ ] **(chủ dự án)** Bấm Play: ra được 3 đòn, thấy tay đánh; trúng thì có khựng, chớp trắng, bị đẩy lùi, mất máu; F1 hiện khung; đánh hết máu thì hiện K.O., F5 chơi lại
- [ ] **(chủ dự án)** Cảm giác: đòn nào quá nhanh, quá chậm, quá xa, quá gần thì ghi lại để chỉnh số

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- **Mục 0 (`1a42422`):** Commit riêng 3 file tài liệu (`KE_HOACH.md`, `docs/tasks/TASK-003.md`, `docs/tasks/TASK-004.md`) trước khi sửa code.
- **Mục 1–4 (`GamePK.Combat`, commit `c0fcb9f`):**
  - Tách riêng phần chiến đấu khỏi `Match.cs` thành các file: `Box.cs` (hình chữ nhật số nguyên, lật theo hướng quay mặt, giao nhau chặt `> 0`), `CombatConfig.cs`, `MoveData.cs`, `MoveSet.cs`, `AttackPhase.cs`, `MatchWinner.cs`, `AttackSystem.cs` (khởi tạo/tiến trình đòn, bộ đệm 4 tick chống dùng lại lần bấm, hitstun, đẩy lùi chia 10 tick + chuyển phần dư khi dồn góc), `HitResolver.cs` (hurtbox/pushbox/hitbox, dò trúng cả hai trước khi áp kết quả hỗ trợ đổi đòn, hitstop lấy max khi đổi đòn, `AirHitstun`, kiểm tra K.O.).
  - Mở rộng `FighterAction` (`Attacking`, `Hitstun`, `AirHitstun`), `FighterState` (`Health`, `CurrentMove`, `HasHitCurrentMove`, `WasHitInCurrentHitstop`, các trường đẩy lùi/hitstun/bộ đệm nội bộ — tất cả `internal set`), `MatchState` (`HitstopTicks`, `IsOver`, `Winner`, `Clone()`).
  - `Match` nhận `MoveSet` cho 2 đấu sĩ qua constructor và giữ `new Match()` dùng `MoveSet.Empty` để toàn bộ test cũ giữ nguyên hành vi; `Match.Tick` chỉ điều phối đúng thứ tự 10 bước.
- **Mục 1 & 5 (`GamePK.Runtime` & `GamePK.Editor`):**
  - Thêm `MoveAsset : ScriptableObject` với `ToMoveData()`.
  - Thêm `GamePK.EditorTools.MoveAssetBuilder.Build` tạo `Assets/_Game/Data/Moves/Light.asset`, `Medium.asset`, `Heavy.asset` đúng thông số bảng, bỏ qua không ghi đè nếu đã tồn tại; cập nhật `ArenaSceneBuilder` gán cả 3 asset vào `MatchRunner` trong `Arena.unity`.
  - Thêm `CombatVisualOverlay` và cập nhật `MatchRunner`: tay đánh theo hitbox (xám khởi động / đỏ active / xám tối hồi), chớp trắng capsule người bị đánh trong lúc hitstop, phím **F1** bật/tắt khung Hitbox (đỏ) / Hurtbox (xanh lá) / Pushbox (vàng) bằng Quad Unlit trong suốt ngay trong Game view, thanh máu 2 bên bằng `OnGUI`, chữ **K.O.** + "F5 để chơi lại" giữa màn hình, bổ sung máu và bộ đếm hitstop vào chữ debug.
- **Mục 6 (`GamePK.Tests.EditMode`):**
  - Thêm `CombatAttackTests.cs` với đủ 16 test mới tạo `MoveData` bằng code (không phụ thuộc asset); giữ nguyên toàn bộ 31 test cũ.

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** — exit code `0`, 47/47 test đạt (31 cũ + 16 mới), `Logs/test.log` không có `error CS`.
- Tách file phần đánh nhau khỏi `Match.cs`: **Đạt** — toàn bộ logic hộp, đòn đánh, hitstun, đẩy lùi, dò trúng và K.O. nằm trong `Box.cs`, `CombatConfig.cs`, `MoveData.cs`, `MoveSet.cs`, `AttackSystem.cs`, `HitResolver.cs`.
- 3 file `Light.asset`, `Medium.asset`, `Heavy.asset` và không ghi đè: **Đạt** — kiểm tra từng trường trong cả 3 file YAML khớp bảng; chạy `MoveAssetBuilder.Build` lần 2 (qua `ArenaSceneBuilder.Build`) ghi `[MoveAssetBuilder] Skipped existing asset` cho cả 3 file và `LastWriteTime` không đổi.
- Các luật kỹ thuật cũ: **Đạt** — `Combat/` không có `UnityEngine`, không có `float`, không có `double` ngoài `TickClock.cs`, không có `set` công khai; `Runtime/` không dùng `UnityEngine.Input.`.
- `git status` sạch ngay trước khi viết báo cáo: **Đạt** (dán nguyên văn bên dưới).
- Hai mục **(chủ dự án)**: **Chưa kiểm tra** (dành cho chủ dự án chơi thử).

**Exit code và số test:**
- `MoveAssetBuilder.Build`: Exit code `0`, không có `error CS`.
- `ArenaSceneBuilder.Build`: Exit code `0`, không có `error CS`.
- Test EditMode: Exit code `0`, tổng `47` test (`47` passed, `0` failed, `0` skipped):
  - `TickClockTests` (5) — đạt tất cả.
  - `MatchTests` (2) — đạt tất cả.
  - `MovementTests` (10) — đạt tất cả.
  - `JumpCrouchAndInputHistoryTests` (14) — đạt tất cả.
  - `CombatAttackTests` (16):
    1. `LightAttackWhiff_HitboxActiveOnTicks4To6_ReturnsToStandingAfter13Ticks`
    2. `LightAttackRange_HitsAt949_MissesAt950`
    3. `Damage_LightLeaves9700_MediumLeaves9400_HeavyLeaves9100`
    4. `SingleMove_HitsOnlyOnceAcrossAllActiveTicks`
    5. `Hitstop_AfterLightHits_Next7TicksFreezeStateWhileTickIncrements`
    6. `FrameAdvantage_OnFirstActiveHit_LightPlus4_MediumPlus5_HeavyPlus2`
    7. `PushbackMidStage_AfterLightHit_DefenderMovesBack400_AttackerUnmoved`
    8. `PushbackCorner_DefenderAt7500_StaysAt7500_AttackerPushedBack400`
    9. `InputBuffer_Medium3TicksBeforeActionableFiresImmediately_4TicksBeforeDoesNot`
    10. `HoldLight60Ticks_ExecutesExactlyOneAttack`
    11. `PressLightAndHeavySameTick_ExecutesHeavy`
    12. `TradeHits_BothAt700PressLightSameTick_BothDropTo9700`
    13. `CannotAttackWhileCrouchingAirborneOrHitstun_AndEarlyHitstunPressDoesNotFireAfter`
    14. `KO_DefenderAt300HealthHitByLight_SetsIsOverWinnerP1AndFreezes60Ticks`
    15. `AntiAirHeavyHit_SetsAirHitstunDeals900AndLandsIntoLanding`
    16. `Deterministic600TicksWithAttacks_Seed12345_ProducesIdenticalFullStateIncludingHealth`

**Kết quả `git status` lúc viết báo cáo:**
```
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- Không có lỗi biên dịch hay lỗi test nào; toàn bộ 47/47 test đạt ngay lần chạy đầu.
- Ghi chú: khung debug F1 dùng shader `Sprites/Default` (Unlit hỗ trợ alpha, có sẵn trong `AlwaysIncludedShaders`) để đảm bảo hoạt động ổn định cả trong Game view của Editor lẫn bản build `.exe`.

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 2 mục chủ dự án bấm Play kiểm tra.

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 47/47, 0 lỗi, 0 cảnh báo biên dịch |
| Tách file khỏi `Match.cs` | Đạt: `AttackSystem`, `HitResolver`, `Box`, `MoveData`, `CombatConfig` riêng; `Match.Tick` chỉ điều phối 10 bước |
| 3 file `.asset` đúng bảng | Đạt: Claude đọc từng trường của `Light`, `Medium`, `Heavy`, khớp 100% |
| Luật kỹ thuật cũ | Đạt |
| `git status` sạch | Đạt, khớp báo cáo |

**Đã đối chiếu code với phiếu:**
- Đếm tick kiểu Street Fighter đúng (`ActiveStartTick = Startup`, `TotalTicks = Startup - 1 + Active + Recovery`).
- Mỗi lần bấm chỉ ra một đòn nhờ `LastConsumedAttackTick`.
- Dò trúng cả hai trước rồi mới áp, nên đổi đòn đúng.
- Hướng văng tính theo vị trí **trước** khi áp đòn.
- Đẩy lùi chia 10 tick, phần dư vào tick đầu; phần bị mép sàn chặn chuyển sang người đánh.
- `MoveData` chỉ đọc nên `Clone()` dùng chung tham chiếu vẫn an toàn.
- Test lợi thế khung đo đúng: hai bên cách 700, trúng ở tick active đầu tiên, so tick về `Standing` của hai người.

**Ghi chú cho phiếu sau (chưa phải lỗi):**
1. Cả 3 đòn đứng đều trúng người đang ngồi (đáy hitbox 800–1000 thấp hơn đỉnh hurtbox ngồi 1100). Tạm chấp nhận; phiếu đỡ đòn sẽ định rõ đòn cao, giữa, thấp.
2. Vừa thả Xuống thì phải chờ 1 tick mới ra được đòn (từ `Crouching` sang `Standing` chưa kiểm tra đòn). Sửa khi làm đòn ngồi.
3. Nhẹ không nối được vào Nhẹ vì đẩy lùi 400 đưa đối thủ ra ngoài tầm. Đây là điều tốt: chưa có combo vô hạn. Khi làm combo (TASK-008) phải kiểm tra lại.
4. `MatchRunner.cs` đã 360 dòng. TASK-005 yêu cầu hiệu ứng nằm trong component riêng.
