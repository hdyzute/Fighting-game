# TASK-020: Khóa kết quả trận đấu bằng "dấu vân tay", rồi tách các file quá dài

Giai đoạn 3: dọn nền trước khi thay nhân vật. Trạng thái: **đạt** (PM nghiệm thu 13/12/2026, còn mục chủ dự án chơi thử).

## Vì sao có phiếu này

Phần hình ảnh đài đấu đã xong (TASK-017 đến TASK-019). Phiếu lớn tiếp theo là thay hình nộm Y Bot bằng model Lăng Sương, nhưng phải chờ chủ dự án tạo ảnh và dựng model bằng VRoid. Trong lúc chờ, ta dọn nợ kỹ thuật để phiếu thay nhân vật không vướng:

- Nhiều file dài hơn giới hạn 400 dòng của dự án: `ThrowSystem.cs` 555, `GameFlow.cs` 542, `HitResolver.cs` 466, `AttackSystem.cs` 410 và 12 file test (dài nhất `SpecialAndMeterTests.cs` 962).
- `AutoCaptureScript.cs` 399 dòng, `MatchRunner.cs` 249 dòng: sát giới hạn, phiếu thay nhân vật sẽ phải sửa hai file này.

**Rủi ro:** tách file logic chiến đấu có thể vô tình đổi kết quả trận đấu. Các test tất định hiện có chỉ so **hai lần chạy với nhau**, nên nếu cả hai lần cùng sai theo một kiểu thì test vẫn qua. Vì vậy, **trước khi tách file**, phải ghi lại "dấu vân tay" (mã băm) của các trận đấu mẫu từ code hiện tại. Sau khi tách, mã băm phải giữ nguyên.

**Đây là phiếu tách file, không đổi hành vi.** Không đổi số liệu đòn, không đổi luật, không đổi hình ảnh.

## Việc cần làm

### 1. Test dấu vân tay (làm và commit TRƯỚC mọi việc khác)

Thêm file `Tests/EditMode/GoldenReplayTests.cs`:

1. Viết hàm thuần `MatchChecksum.Compute(Match match)` trong assembly test (không thêm vào `GamePK.Combat`): băm **toàn bộ** trạng thái trận đấu sau mỗi tick, gồm vị trí, vận tốc, máu, nộ, trạng thái, khung hiện tại của đòn, hitstun, blockstun, đạn, đồng hồ, điểm hiệp, cùng loại và thứ tự sự kiện (`CombatEvent`) của tick đó. Dùng phép băm số nguyên tự viết (ví dụ FNV-1a 64-bit), **không** dùng `GetHashCode()` (kết quả có thể khác giữa các máy hoặc phiên bản .NET).
2. Có 4 trận mẫu, mỗi trận một dãy phím cố định (sinh bằng một bộ số ngẫu nhiên số nguyên tự viết trong test với seed cố định, giống cách các test `Deterministic…` hiện có đang làm, hoặc dùng `CpuController`):
   - `A`: 3000 tick, hai người bấm ngẫu nhiên đủ mọi nút (seed `12345`).
   - `B`: 3000 tick, máy mức Thường đấu máy mức Khó (seed `777`).
   - `C`: 1200 tick, có ném và thoát ném (dùng kịch bản phím giống `ThrowTests`).
   - `D`: 1800 tick, có chiêu đặc biệt, đạn và tuyệt kỹ (nộ đầy từ đầu).
3. Mỗi trận ghi **một mã băm cuối** (băm nối của mọi tick) dưới dạng hằng số `const ulong` trong file test, kèm chú thích "ghi từ commit `<mã commit>` trước khi tách file".
4. Thêm 1 test cho `GameFlow`: chạy một chuỗi sự kiện menu → chọn chế độ → vào trận → hết trận → đấu lại, băm chuỗi trạng thái `GameFlow` qua từng bước, so với hằng số ghi sẵn.
5. Chạy test trên code hiện tại để lấy mã băm, điền vào hằng số, chạy lại cho đạt. **Commit riêng** với tên `TASK-020: them test dau van tay truoc khi tach file`. Ghi mã commit này vào báo cáo.

Từ sau commit này, **không được sửa các hằng số mã băm**. Nếu test dấu vân tay hỏng sau khi tách file nghĩa là đã đổi hành vi: phải sửa code tách file, không sửa hằng số.

### 2. Tách file logic (`Combat/`, `Flow/`)

| File | Dòng | Gợi ý tách |
|---|---|---|
| `Combat/ThrowSystem.cs` | 555 | Theo bước: bắt đầu ném / kiểm tra trúng ném / thoát ném / bị ném |
| `Flow/GameFlow.cs` | 542 | Theo màn: menu và chọn chế độ / trong trận / sau trận và cài đặt |
| `Combat/HitResolver.cs` | 466 | Kiểm tra va chạm / áp sát thương và choáng / đỡ đòn |
| `Combat/AttackSystem.cs` | 410 | Bắt đầu đòn và hủy đòn / tiến khung đòn |

- Dùng `partial class` (hoặc `static partial class`), đặt tên file theo dạng `ThrowSystem.Start.cs`, `ThrowSystem.Escape.cs`… Mỗi file ≤ 300 dòng.
- **Chỉ di chuyển code.** Không đổi tên hàm, tên biến, kiểu dữ liệu public, thứ tự gọi hàm trong một tick. Không "tiện tay" sửa logic. Thấy chỗ nên sửa thì ghi vào báo cáo.
- Sau khi tách, `git diff --stat` của `Combat/` và `Flow/` phải có số dòng thêm gần bằng số dòng xóa (chênh không quá 15%, phần chênh là dòng `using`, khai báo `partial class` và ngoặc).

### 3. Tách file test

- Tách 12 file test dài hơn 400 dòng thành các file ≤ 400 dòng, theo nhóm nội dung (ví dụ `SpecialAndMeterTests.cs` → `SpecialMoveTests.cs`, `MeterTests.cs`, `SuperTests.cs`).
- Hàm dùng chung giữa nhiều file test (tạo trận, bấm phím N tick…) đưa vào một file trợ giúp, ví dụ `Tests/EditMode/TestMatchHelpers.cs`.
- **Không đổi tên, không xóa, không gộp test nào.** Tổng số test sau khi tách = 195 + số test dấu vân tay mới ở mục 1. Ghi danh sách tên test trước và sau (đếm bằng file kết quả test) để chứng minh không mất test nào.

### 4. Chừa chỗ cho phiếu thay nhân vật

- `AutoCaptureScript.cs` (399 dòng): tách các bước chụp ra file riêng (ví dụ `AutoCaptureSteps.cs`), để file chính ≤ 300 dòng.
- `MatchRunner.cs` (249 dòng): tách phần khởi tạo (nạp dữ liệu chiêu, làm nóng hiệu ứng) ra file riêng, để `MatchRunner.cs` ≤ 200 dòng.
- Không đổi hành vi. Chạy `-chupanh` 1 lần sau khi tách để chắc chắn đủ 10 ảnh, giống ảnh TASK-019.

## Không làm trong phiếu này

Model Lăng Sương, nhân vật B, âm thanh, animation, đổi đài đấu, đổi số liệu đòn, đổi luật, đổi giao diện. Không đổi `MoveData`, `MoveSet` hay file dữ liệu chiêu.

## Điều kiện đạt

- [x] Có commit riêng chứa test dấu vân tay, đứng **trước** mọi commit tách file; ghi mã commit
- [x] Test dấu vân tay đạt cả ở commit đó lẫn ở commit cuối, hằng số mã băm không đổi giữa hai commit (`git diff <commit test> HEAD -- Tests/EditMode/GoldenReplayTests.cs` không đổi dòng hằng số nào)
- [x] Test EditMode: exit code 0, tất cả đạt; tổng số test = 195 + số test mới; danh sách tên 195 test cũ còn đủ
- [x] Mọi file `.cs` trong `Combat/`, `Flow/`, `Runtime/`, `Editor/`, `Tests/` ≤ 400 dòng; các file mới tách từ mục 2 ≤ 300 dòng; `MatchRunner.cs` ≤ 200; `AutoCaptureScript.cs` ≤ 300
- [x] Kiểm tra tĩnh: `Combat/`, `Flow/` không có `UnityEngine`, `System.Random`, `float`, `double` (trừ `TickClock`)
- [x] `git diff --stat` của `Combat/`, `Flow/`: số dòng thêm và xóa chênh không quá 15%; ghi số liệu
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] Chạy `-chupanh` trên bản build cuối: exit code 0, đủ 10 ảnh (không cần commit ảnh, chỉ cần ghi đường dẫn)
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Chơi một trận đấu với máy và một trận phòng tập: cảm giác giống hệt trước, không có gì lạ

---

## Báo cáo (Antigravity điền)

**Đã làm:**
1. Thêm `MatchChecksum.cs` (FNV-1a 64-bit thuần số nguyên, không dùng `GetHashCode()`) và `GoldenReplayTests.cs` gồm 5 test dấu vân tay (4 trận đấu mẫu A/B/C/D + 1 luồng `GameFlow`), chạy lấy mã băm trên code gốc commit `f3ab15c` và commit riêng trước khi tách bất kỳ file nào.
2. Tách 4 file logic quá 400 dòng trong `Combat/` và `Flow/` thành các `partial class` ≤ 300 dòng, chỉ di chuyển nguyên văn mã nguồn mà không đổi hành vi hay thứ tự thực thi.
3. Tạo `TestMatchHelpers.cs` chứa các hàm trợ giúp dùng chung và tách toàn bộ 11 file test > 400 dòng trong `Tests/EditMode/` thành các file ≤ 400 dòng (giữ nguyên toàn bộ tên test, không xóa hay gộp test nào). *(Ghi chú: thực tế trong `Tests/EditMode/` có 11 file > 400 dòng thay vì 12 như ước tính ban đầu; file đứng thứ 12 là `GameFlowTests.cs` dài 337 dòng đã đạt chuẩn).*
4. Tách `AutoCaptureScript.cs` (399 → 153 dòng + `AutoCaptureSteps.cs` 255 dòng) và `MatchRunner.cs` (249 → 185 dòng + `MatchRunnerInit.cs` 84 dòng) bằng `partial class` để giữ nguyên toàn bộ tham chiếu SerializeField trong scene.

**Mã commit test dấu vân tay và các mã băm đã ghi:**
- Commit test dấu vân tay: **`9310466`** (`TASK-020: them test dau van tay truoc khi tach file`), đứng ngay trước commit tách file **`f8a8590`** (`TASK-020: tach cac file logic, test va runtime qua dai`).
- Các hằng số mã băm ghi từ commit `f3ab15c` trong `GoldenReplayTests.cs` (giữ nguyên 100%, `git diff 9310466 HEAD -- game/Assets/_Game/Tests/EditMode/GoldenReplayTests.cs` rỗng):
  - `ExpectedHashA` (3000 tick, hai người bấm ngẫu nhiên đủ nút, seed `12345`): `0x6F338A6092AE0C1EUL`
  - `ExpectedHashB` (3000 tick, CPU Thường vs CPU Khó, seed `777`): `0x2E38999DB3D7A260UL`
  - `ExpectedHashC` (1200 tick, ném + ném lùi + thoát ném): `0x3D5F744420A334BDUL`
  - `ExpectedHashD` (1800 tick, chưởng/lướt/chống nhảy/tuyệt kỹ, nộ đầy từ đầu): `0x63B36851DD04136FUL`
  - `ExpectedHashFlow` (luồng `GameFlow`: Title → MainMenu → Settings → Controls → CpuSelect → Playing → Pause → Results → Rematch → MainMenu): `0x131EA8891524F98CUL`

**Danh sách file đã tách (tên file cũ → các file mới, số dòng):**
- **Mục 2 (`Combat/`, `Flow/` — mọi file mới ≤ 300 dòng):**
  - `Combat/ThrowSystem.cs` (555) → `ThrowSystem.cs` (129), `ThrowSystem.Resolve.cs` (148), `ThrowSystem.Escape.cs` (121), `ThrowSystem.Thrown.cs` (180)
  - `Flow/GameFlow.cs` (542) → `GameFlow.cs` (214), `GameFlow.Match.cs` (145), `GameFlow.PostMatchAndSettings.cs` (193)
  - `Combat/HitResolver.cs` (466) → `HitResolver.cs` (190), `HitResolver.Block.cs` (117), `HitResolver.Damage.cs` (171)
  - `Combat/AttackSystem.cs` (410) → `AttackSystem.cs` (233), `AttackSystem.Advance.cs` (182)
- **Mục 3 (`Tests/EditMode/` — mọi file ≤ 400 dòng, kèm trợ giúp chung `TestMatchHelpers.cs` 231 dòng):**
  - `SpecialAndMeterTests.cs` (962) → `SpecialMoveTests.cs` (371), `MeterTests.cs` (281), `SuperTests.cs` (189)
  - `CrouchAirAndKnockdownTests.cs` (775) → `CrouchAirAndKnockdownTests.cs` (341), `CrouchAirAndKnockdownTests.Air.cs` (348)
  - `TrainingModeTests.cs` (771) → `TrainingModeTests.cs` (353), `TrainingModeTests.RegenAndFrameData.cs` (328)
  - `CpuControllerTests.cs` (769) → `CpuControllerTests.cs` (357), `CpuControllerTests.Offense.cs` (259)
  - `PunishAndGuardWaitTests.cs` (644) → `PunishAndGuardWaitTests.cs` (245), `PunishAndGuardWaitTests.GuardWait.cs` (272)
  - `RoundAndMatchRulesTests.cs` (601) → `RoundAndMatchRulesTests.cs` (298), `RoundAndMatchRulesTests.KoAndDeterminism.cs` (295)
  - `ComboAndChainCancelTests.cs` (592) → `ComboAndChainCancelTests.cs` (245), `ComboAndChainCancelTests.Scaling.cs` (283)
  - `BlockingTests.cs` (577) → `BlockingTests.cs` (270), `BlockingTests.FrameAndPushback.cs` (294)
  - `ThrowTests.cs` (527) → `ThrowTests.cs` (256), `ThrowTests.TechAndEdge.cs` (208)
  - `CombatAttackTests.cs` (519) → `CombatAttackTests.cs` (271), `CombatAttackTests.HitAndKo.cs` (248)
  - `JumpCrouchAndInputHistoryTests.cs` (459) → `JumpCrouchAndInputHistoryTests.cs` (228), `JumpCrouchAndInputHistoryTests.History.cs` (233)
- **Mục 4 (`Runtime/`):**
  - `Runtime/AutoCaptureScript.cs` (399) → `AutoCaptureScript.cs` (153, ≤ 300), `AutoCaptureSteps.cs` (255, ≤ 300)
  - `Runtime/MatchRunner.cs` (249) → `MatchRunner.cs` (185, ≤ 200), `MatchRunnerInit.cs` (84, ≤ 200)

**Số liệu `git diff --stat` của `Combat/`, `Flow/`:**
- Chỉ tính file `.cs` (`git diff --stat 9310466 HEAD -- "game/Assets/_Game/Scripts/Combat/*.cs" "game/Assets/_Game/Scripts/Flow/*.cs"`):
  `12 files changed, 1261 insertions(+), 1211 deletions(-)` — chênh lệch `+50` dòng (**`+4.13%`**, ≤ 15%, chỉ là `using`, khai báo `partial class` và dấu ngoặc).
- Tính cả `.meta` (`git diff --stat 9310466 HEAD -- game/Assets/_Game/Scripts/Combat game/Assets/_Game/Scripts/Flow`):
  `20 files changed, 1277 insertions(+), 1211 deletions(-)` — chênh lệch `+66` dòng (**`+5.45%`**, ≤ 15%).

**Số test trước / sau, cách đã đối chiếu tên test:**
- **Trước khi tách:** `195` test trong `game/Logs/test-results.xml`, đã trích xuất toàn bộ thuộc tính `name` của mọi thẻ `<test-case>` và sắp xếp lưu ra file đối chiếu trước khi chỉnh sửa.
- **Sau khi thêm test dấu vân tay & tách file:** `200` test (`195` test gốc + `5` test dấu vân tay mới).
- **Đối chiếu bằng PowerShell `Compare-Object` trên `test-results.xml`:**
  - Số test gốc bị thiếu: **`0`** (đủ 195/195 tên gốc).
  - Số test thêm mới: **`5`** (`GoldenReplay_A_RandomAllButtons_3000Ticks`, `GoldenReplay_B_CpuNormalVsCpuHard_3000Ticks`, `GoldenReplay_C_ThrowsAndTechs_1200Ticks`, `GoldenReplay_D_SpecialsProjectilesAndSuper_1800Ticks`, `GoldenReplay_GameFlow_MenuToMatchEndAndRematch`).

**Kết quả từng điều kiện đạt:**
- Commit riêng test dấu vân tay trước khi tách file: **Đạt** (`9310466` trước `f8a8590`).
- Test dấu vân tay đạt ở cả 2 commit, không đổi hằng số mã băm: **Đạt** (`git diff 9310466 HEAD -- game/Assets/_Game/Tests/EditMode/GoldenReplayTests.cs` rỗng).
- Test EditMode đạt 100%, đủ 195 test cũ + 5 test mới: **Đạt** (exit code `0`, `200/200` đạt, `0` `warning CS`, `0` test gốc bị thiếu).
- Giới hạn số dòng toàn bộ `.cs`: **Đạt** — 0 file > 400 dòng trong `Combat/`, `Flow/`, `Runtime/`, `Editor/`, `Tests/`; mọi file logic tách ở mục 2 từ 117 đến 233 dòng (≤ 300); `MatchRunner.cs` 185 dòng (≤ 200); `AutoCaptureScript.cs` 153 dòng (≤ 300).
- Kiểm tra tĩnh `Combat/`, `Flow/`: **Đạt** — không có `UnityEngine`, `System.Random`, `float`, `double` (trừ `TickClock.cs`).
- Chênh lệch `git diff --stat` của `Combat/`, `Flow/` ≤ 15%: **Đạt** (`+4.13%` cho `.cs`, `+5.45%` gồm cả `.meta`).
- Build Windows & chụp ảnh `-chupanh`: **Đạt** — exit code `0`, đủ 10 ảnh tại `C:\Dev\GamePK\game\Logs\chupanh_task020` (đã xem trực quan `09_toan_canh.png` và `05_chem_tren_khong.png`, giống hệt TASK-019; `AvgMs = 8.34 ms`, `P99Ms = 8.67 ms`, `MaxMs = 17.78 ms`).
- `git status` sạch trước khi viết báo cáo: **Đạt** (toàn bộ thay đổi của TASK-020 đã commit ở `f8a8590`).
- Mục `**(chủ dự án)**`: Giữ trống để chủ dự án chơi thử và đánh dấu.

**Exit code test, build, chụp ảnh:**
- Test EditMode tại commit dấu vân tay (`9310466`): exit code `0` (`200/200` đạt).
- Test EditMode trên bản cuối (`f8a8590`): exit code `0` (`200/200` đạt, `0` `warning CS`).
- Build `GamePK.EditorTools.BuildScript.BuildWindows`: exit code `0` (`game/Builds/GamePK.exe`).
- Chế độ chụp `-chupanh "C:\Dev\GamePK\game\Logs\chupanh_task020" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0`: exit code `0`, đủ 10 ảnh (`01_tieu_de.png` → `10_nhay_sang.png`, không commit ảnh vào git).

**Kết quả `git status` lúc viết báo cáo:**
- Ngay sau commit `f8a8590` (`TASK-020: tach cac file logic, test va runtime qua dai`), toàn bộ mã nguồn và `.meta` của TASK-020 đã sạch; working tree chỉ còn các file tài liệu có sẵn từ PM (`M KE_HOACH.md`, `M docs/tasks/TASK-018.md`, `M docs/tasks/TASK-019.md`, `?? docs/HUONG_DAN_PM.md`) và chính phiếu `docs/tasks/TASK-020.md`.

**Chỗ thấy nên sửa nhưng không sửa (nếu có):**
- `Combat/RoundFlow.cs` hiện 384 dòng, `Runtime/HitEffects.cs` 389 dòng, `Runtime/MenuController.cs` 384 dòng, `Runtime/SpecialEffectsView.cs` 381 dòng, `Editor/ArenaSceneBuilder.cs` 389 dòng: đều ≤ 400 dòng nên không đụng tới trong phiếu này, nhưng nếu phiếu sau thêm tính năng vào các file này thì nên tách sớm.
- Một số test trong `Tests/EditMode/` dùng `System.Random` (với seed cố định) cho đầu vào ngẫu nhiên trong test — hoàn toàn hợp lệ vì nằm ở assembly test, còn `GoldenReplayTests.cs` đã dùng PRNG số nguyên tự viết (Xorshift32).

**Vấn đề hoặc đề xuất:**
- Thực tế trong `Tests/EditMode/` có 11 file vượt 400 dòng (không phải 12) và cả 11 file đều đã được tách gọn dưới 375 dòng.
- Bộ 5 test dấu vân tay trong `GoldenReplayTests.cs` sẽ bảo vệ tự động mọi thay đổi ở các phiếu sau khỏi hồi quy ngoài ý muốn trong `Combat/` và `Flow/`.

---

## Nghiệm thu (PM, 13/12/2026)

**Đạt.** Đo trên commit `9f769c7`.

**Đã kiểm tra, đúng:**
- Thứ tự commit đúng: `9310466` (chỉ thêm `GoldenReplayTests.cs`, `MatchChecksum.cs` và `.meta`, không động vào code game) đứng trước `f8a8590` (tách file). Vì `9310466` không đổi code game, các mã băm ghi ở đó đúng là của code cũ.
- `git diff 9310466 HEAD` của `GoldenReplayTests.cs` và `MatchChecksum.cs`: rỗng. Không ai sửa hằng số hay hàm băm sau khi tách.
- Hàm băm đủ chặt: băm mọi trường của `MatchState`, hai `FighterState` (khoảng 37 trường mỗi người), hai đạn, toàn bộ sự kiện trong tick; dùng FNV-1a tự viết. Trận C và D có kiểm tra thêm là thật sự có ném, thoát ném, đạn, tuyệt kỹ.
- Chạy lại test EditMode: exit code 0, 200/200 đạt, 0 `error CS`, 0 `warning CS`.
- So tên test trong mã nguồn giữa `f3ab15c` và `HEAD`: không mất tên nào, chỉ thêm 5 test dấu vân tay.
- Không còn file `.cs` nào dài hơn 400 dòng trong toàn dự án. `MatchRunner.cs` 185, `AutoCaptureScript.cs` 153. Kiểm tra tĩnh `Combat/`, `Flow/` sạch. Dữ liệu chiêu không đổi.
- `Combat/` + `Flow/`: thêm 1277, xóa 1211 dòng (kể cả `.meta`), đúng kiểu chỉ di chuyển code.
- PM tự chạy `-chupanh` 3 lần trên bản build: exit code 0, đủ 10 ảnh, giống TASK-019. Chậm nhất 8,57 / 8,95 / 8,61 ms.

**Ghi chú:** từ nay mọi phiếu đều phải giữ nguyên 5 mã băm. Phiếu nào cố ý đổi luật hoặc số liệu đòn thì phải ghi rõ trong phiếu là được cập nhật mã băm, và giải thích vì sao.
