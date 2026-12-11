# TASK-002: Đọc phím, đi bộ, quay mặt, không đi xuyên nhau

Giai đoạn 1 (phần 1/2). Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Hai người điều khiển hai khối đi qua đi lại, luôn quay mặt vào nhau, không đi xuyên nhau, không ra khỏi sàn. Camera đi theo.

Nhảy, ngồi và bộ đệm phím để TASK-003.

## Việc cần làm

### 0. Dọn phần còn lại của TASK-001 (mỗi mục một commit)

1. Commit 4 file Unity tự ghi còn sót: `Arena.unity`, `PC_RPAsset.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `GraphicsSettings.asset`.
2. Thêm dòng `* text=auto eol=lf` lên đầu `.gitattributes`, chạy `git add --renormalize .` rồi commit.
3. Sửa `ArenaSceneBuilder` để danh sách build chỉ còn `Arena.unity`. Xóa `Assets/Scenes/SampleScene.unity` cùng file `.meta` của nó.

### 1. Input (`GamePK.Combat`)

- `FrameInput` chứa một trường `Buttons` kiểu enum `[Flags] InputButtons : ushort` gồm: `Up, Down, Left, Right, Light, Medium, Heavy, Special, Super`.
- Hướng trong input là **tuyệt đối** (trái/phải màn hình). Logic tự đổi sang tiến/lùi theo hướng nhân vật đang quay mặt.
- Giữ cả Trái và Phải cùng lúc thì coi như không bấm hướng ngang.

### 2. Trạng thái (`GamePK.Combat`)

- `FighterState` là **struct**: `X`, `Y` (int), `FacingRight` (bool).
- `MatchState` có `Tick`, `P1`, `P2` (kiểu `FighterState`), thay cho `Player1X`, `Player2X`.
- Mọi `set` là `internal`; chỉ `Match` được đổi trạng thái. Thêm `[assembly: InternalsVisibleTo("GamePK.Tests.EditMode")]` để test đọc ghi được.
- `MatchState` có hàm `Clone()` trả về bản sao độc lập (cần cho replay và online sau này).

### 3. Luật di chuyển (`GamePK.Combat`)

Mọi con số để trong một class hằng số `MoveConfig`, không rải trong code.

| Thông số | Giá trị | Ghi chú |
|---|---|---|
| Đi tiến | 50 đơn vị/tick | 3 m/giây |
| Đi lùi | 40 đơn vị/tick | 2,4 m/giây |
| Bề rộng thân (pushbox) | 600 | Mỗi bên tâm 300 |
| Giới hạn tâm nhân vật | X từ -7500 đến 7500 | Sàn rộng 16 m |
| Khoảng cách tối đa giữa 2 tâm | 7000 | Đã xa tối đa thì không lùi thêm được |

Thứ tự xử lý trong mỗi tick, **luôn theo đúng thứ tự này**:

1. Đọc input, tính vận tốc từng người (tiến hay lùi tùy hướng quay mặt).
2. Cộng vận tốc vào X của cả hai.
3. Chặn khoảng cách tối đa: người nào đang lùi làm vượt 7000 thì bị kéo lại. Cả hai cùng lùi thì kéo mỗi người một nửa phần vượt.
4. Đẩy nhau: nếu hai thân chồng lên nhau thì đẩy ra, **mỗi người một nửa** phần chồng. Nếu một người đã sát mép sàn thì người kia nhận hết phần đẩy.

Khi chia đôi mà ra số lẻ, phần dư 1 đơn vị luôn tính cho người 1, để kết quả lúc nào cũng giống nhau.
5. Chặn trong giới hạn sàn.
6. Quay mặt: ai đứng bên trái thì quay sang phải. Hai X bằng nhau thì giữ hướng cũ.
7. Tăng `Tick`.

### 4. Đọc phím (`GamePK.Runtime`)

Class `PlayerInputReader` dùng Input System, không dùng `UnityEngine.Input`:

| | Người 1 | Người 2 |
|---|---|---|
| Hướng | W A S D | Phím mũi tên |
| Nhẹ / vừa / mạnh | J / K / L | 1 / 2 / 3 (hàng số) |
| Đặc biệt / tuyệt kỹ | U / I | 4 / 5 |
| Tay cầm | Tay cầm thứ 2 (nếu có) | Tay cầm thứ 1 (nếu có) |

Bàn phím và tay cầm của cùng một người được gộp lại (bấm bên nào cũng nhận). Tay cầm: cần trái hoặc D-pad là hướng, X / Y / RB / A / B là nhẹ / vừa / mạnh / đặc biệt / tuyệt kỹ. Chưa có nút nào dùng ngoài hướng, nhưng đọc đủ để phiếu sau dùng.

`MatchRunner` đọc input mỗi `Update` rồi đưa vào mọi tick chạy trong lần `Update` đó.

### 5. Hiển thị (`GamePK.Runtime`)

- Capsule đặt theo X của trạng thái như cũ.
- Camera: X bằng trung điểm hai nhân vật, giới hạn trong khoảng -2,5 m đến 2,5 m, di chuyển mượt (lerp), không giật.
- Chữ debug `OnGUI`: số tick, X và hướng của từng người, các nút đang bấm của từng người.

### 6. Test EditMode

Ít nhất các test sau, mỗi test một hàm:

1. Người 1 giữ hướng tiến 60 tick: X tăng đúng 3000.
2. Người 1 giữ hướng lùi 60 tick: X giảm đúng 2400.
3. Giữ Trái + Phải cùng lúc: không di chuyển.
4. Hai người cùng đi vào nhau 200 tick: khoảng cách giữa hai tâm không bao giờ nhỏ hơn 600.
5. Một người dồn người kia vào mép sàn: người bị dồn đứng ở 7500 (hoặc -7500), khoảng cách đúng 600, không ai vượt mép.
6. Hai người cùng lùi ra xa: khoảng cách không vượt 7000.
7. Đặt người 1 ở bên phải người 2 rồi chạy 1 tick: hai người đổi hướng quay mặt.
8. Khi người 1 quay sang trái, bấm Trái là tiến (tốc độ 50), bấm Phải là lùi (tốc độ 40).
9. Cùng một dãy input 300 tick chạy hai lần từ đầu: trạng thái cuối giống hệt nhau.
10. `Clone()` rồi chạy tiếp bản gốc: bản sao không bị đổi.

Không bỏ test cũ của TASK-001; sửa lại cho khớp `MatchState` mới.

## Không làm trong phiếu này

Nhảy, ngồi, bộ đệm phím, đòn đánh, đỡ đòn, animation, model, âm thanh, menu.

## Điều kiện đạt

- [x] 3 commit dọn dẹp ở mục 0 đã có
- [x] Danh sách build chỉ có `Arena.unity`
- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 10 test mới ở mục 6
- [x] Thư mục `Combat/` không có `using UnityEngine`, không có `float`, không có `double` ngoài `TickClock`
- [x] Không có `set` công khai trong `MatchState` và `FighterState`
- [x] Thư mục `Runtime/` không có `UnityEngine.Input.` (Input cũ)
- [x] `git status` sạch **ngay trước khi** viết báo cáo
- [ ] **(chủ dự án)** Bấm Play: hai người đi qua lại bằng bàn phím, đi lùi chậm hơn đi tới, không xuyên nhau, không ra khỏi sàn, camera đi theo không giật
- [ ] **(chủ dự án)** Hai người bấm cùng lúc nhiều phím không bị mất phím (nếu bị thì ghi lại tổ hợp phím)

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- **Mục 0 (3 commit dọn dẹp riêng):**
  1. `268d5e9`: Commit 4 file Unity tự ghi còn sót từ TASK-001 (`Arena.unity`, `PC_RPAsset.asset`, `UniversalRenderPipelineGlobalSettings.asset`, `GraphicsSettings.asset`).
  2. `a6f79c6`: Thêm `* text=auto eol=lf` lên đầu `.gitattributes` và chạy `git add --renormalize .`.
  3. `2e30dd1`: Sửa `ArenaSceneBuilder` để `EditorBuildSettings.scenes` chỉ giữ `Assets/_Game/Scenes/Arena.unity`, xóa `Assets/Scenes/SampleScene.unity` cùng `.meta` (và thư mục rỗng `Assets/Scenes` + `.meta`), chạy lại `ArenaSceneBuilder.Build` bằng dòng lệnh.
- **Mục 1–3 (`GamePK.Combat`, commit `3e9fa25`):**
  - Thêm `InputButtons` (`[Flags] ushort`: `Up, Down, Left, Right, Light, Medium, Heavy, Special, Super`) và cập nhật `FrameInput` (hướng tuyệt đối, giữ Trái + Phải cùng lúc trả về hướng ngang = 0).
  - Thêm `FighterState` (struct với `X`, `Y`, `FacingRight`, tất cả `internal set`), cập nhật `MatchState` (`Tick`, `P1`, `P2` dùng `internal set` và hàm `Clone()`), thêm `AssemblyInfo.cs` với `[assembly: InternalsVisibleTo("GamePK.Tests.EditMode")]`.
  - Thêm `MoveConfig` (tiến 50, lùi 40, pushbox 600, giới hạn sàn -7500..7500, khoảng cách tối đa 7000) và triển khai đúng 7 bước di chuyển trong `Match.Tick` (chia đôi số lẻ phần dư 1 đơn vị cho P1, xử lý mép sàn khi đẩy nhau, chặn khoảng cách tối đa, cập nhật hướng quay mặt).
- **Mục 4–5 (`GamePK.Runtime` & `GamePK.Editor`):**
  - Thêm `PlayerInputReader` dùng `UnityEngine.InputSystem` (`Keyboard`, `Gamepad`): P1 (WASD + JKL + UI + tay cầm thứ 2), P2 (Mũi tên + 12345 + tay cầm thứ 1), gộp bàn phím + tay cầm cùng người.
  - Cập nhật `MatchRunner`: đọc input mỗi `Update` và truyền vào mọi `Match.Tick`, cập nhật X của 2 capsule, camera lerp mượt theo trung điểm 2 nhân vật giới hạn `[-2.5, 2.5]` m, `OnGUI` hiển thị số tick, X, hướng và các nút đang bấm của từng người.
  - Cập nhật `ArenaSceneBuilder` nối `cameraTransform` vào `MatchRunner` và dựng lại `Arena.unity`.
- **Mục 6 (`GamePK.Tests.EditMode`):**
  - Cập nhật `MatchTests` cho khớp `MatchState` mới, giữ nguyên `TickClockTests`.
  - Thêm `MovementTests` với đủ 10 hàm test mới theo đúng 10 yêu cầu mục 6.

**Kết quả từng điều kiện đạt:**
- 3 commit dọn dẹp ở mục 0: **Đạt** (`268d5e9`, `a6f79c6`, `2e30dd1`).
- Danh sách build chỉ có `Arena.unity`: **Đạt** (`ProjectSettings/EditorBuildSettings.asset` chỉ có 1 mục `Assets/_Game/Scenes/Arena.unity`).
- Test EditMode: **Đạt** — exit code `0`, 17/17 test đạt (7 cũ + 10 mới ở mục 6), `Logs/test.log` và `Logs/editor.log` không có `error CS`.
- `Combat/` sạch quy tắc: **Đạt** — không có `using UnityEngine`, không có `float`, không có `double` ngoài `TickClock.cs`.
- Không có `set` công khai trong `MatchState` và `FighterState`: **Đạt** — mọi property đều `{ get; internal set; }`.
- `Runtime/` không có `UnityEngine.Input.`: **Đạt** — kiểm tra grep không có kết quả.
- `git status` sạch ngay trước khi viết báo cáo: **Đạt** (dán nguyên văn bên dưới).
- Hai mục **(chủ dự án)**: **Chưa kiểm tra** (dành cho chủ dự án chơi thử).

**Exit code và số test:**
- Dựng scene (`ArenaSceneBuilder.Build`): Exit code `0`, không có `error CS`.
- Chạy test EditMode: Exit code `0`, tổng `17` test (`17` passed, `0` failed, `0` skipped):
  - `MatchTests` (2): `MatchState_InitialValues_HasExpectedFighterPositionsAndZeroTick`, `Match_TickTenTimes_IncrementsTickToTen`.
  - `TickClockTests` (5): `Advance_OneSecondSplitAcrossSteps_Produces60TicksWithinTolerance(30/60/144)`, `Advance_TwoSecondsInSingleCall_ClampsTo5TicksAndDiscardsExcess`, `Advance_NonPositiveDelta_ReturnsZeroTicks`.
  - `MovementTests` (10):
    1. `P1_HoldForward60Ticks_IncreasesXBy3000`
    2. `P1_HoldBackward60Ticks_DecreasesXBy2400`
    3. `HoldLeftAndRightSimultaneously_DoesNotMove`
    4. `BothWalkTowardEachOther200Ticks_DistanceNeverBelow600`
    5. `PushOpponentIntoCorner_OpponentStopsAtStageEdgeAndDistanceIs600`
    6. `BothWalkBackward_DistanceNeverExceeds7000`
    7. `PlaceP1RightOfP2_AfterOneTick_BothSwapFacing`
    8. `WhenP1FacingLeft_LeftIsForward50AndRightIsBackward40`
    9. `SameInputSequence300TicksRunTwice_ProducesIdenticalFinalState`
    10. `Clone_ThenAdvanceOriginal_CloneRemainsUnchanged`

**Kết quả `git status` lúc viết báo cáo:**
```
On branch master
nothing to commit, working tree clean
```

**Vấn đề hoặc đề xuất:**
- Lần chạy `ArenaSceneBuilder.Build` đầu tiên báo lỗi `CS0019` ở `PlayerInputReader.cs` do so sánh `ReadOnlyArray<Gamepad>` (struct) với `null`; đã sửa và dựng lại với exit code `0`.
- Ngoài 4 file asset ở mục 0, còn có `KE_HOACH.md`, `docs/tasks/TASK-001.md`, `docs/tasks/TASK-002.md` (do Claude tạo/cập nhật khi nghiệm thu TASK-001 và ra phiếu TASK-002) đã được commit cùng commit `3e9fa25` để giữ `git status` sạch trước khi viết báo cáo.
- Đề xuất nhỏ (chưa tự làm): ở phiếu sau khi có animation/model hoặc khối có mặt trước, có thể thêm hiển thị hướng quay mặt trực quan lên capsule (ví dụ một thanh nhỏ đánh dấu mặt trước) để dễ nhìn hướng quay mặt hơn ngoài chữ `OnGUI`.

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 2 mục chủ dự án bấm Play kiểm tra.

Claude tự kiểm tra lại:

| Điều kiện | Kết quả |
|---|---|
| 3 commit dọn dẹp | Đạt (`268d5e9`, `a6f79c6`, `2e30dd1`) |
| Danh sách build chỉ có `Arena.unity` | Đạt, `SampleScene` đã xóa |
| Test EditMode | Đạt: exit code 0, 17/17, 0 lỗi, 0 cảnh báo biên dịch |
| `Combat/` không có UnityEngine, float, double (ngoài `TickClock`) | Đạt |
| Không có `set` công khai | Đạt |
| Không dùng Input cũ | Đạt |
| `git status` sạch | Đạt, khớp báo cáo |

**Code tốt:** `Match.Tick` theo đúng 7 bước và đúng thứ tự, chia số lẻ đúng luật, xử lý đẩy ở mép sàn đúng. Test có giá trị chính xác (3000, 2400, 1950/1990) chứ không chỉ kiểm tra "có di chuyển". Camera dùng lerp theo hàm mũ nên mượt ở mọi tốc độ khung hình.

**Ghi chú cho các phiếu sau (chưa phải lỗi):**
1. Hướng quay mặt đang đổi ngay khi hai người đổi bên. Khi có nhảy, người đang ở trên không phải giữ hướng đến lúc chạm đất (TASK-003).
2. Input chỉ đọc mỗi `Update` một lần. Đủ dùng hiện tại; khi có đòn đánh sẽ cần phát hiện "vừa bấm" trong logic (TASK-003 làm phần lịch sử phím).
3. Thứ tự tay cầm có thể đổi khi rút ra cắm lại. Để đến phiếu làm menu thì cho người chơi bấm nút để nhận tay cầm.
