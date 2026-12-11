# TASK-014: Đòn hở phải phạt được, máy biết đỡ chờ

Giai đoạn 3, vẫn trên con nhộng. Trạng thái: **đạt (chờ chủ dự án chơi thử)**.

## Mục tiêu

Sửa 2 lỗi thiết kế anti phát hiện ở TASK-013:

1. **Đòn hở mà không phạt được.** Mạnh (−6), Ngồi Mạnh (−8), Lao tới (−9) bị đỡ thì người đánh "hở", nhưng bị đẩy ra quá xa nên không đòn nào với tới. Kết quả là đánh bừa không bị trừng phạt. Luật cần có: **đòn hở từ −6 trở xuống, nếu bị đỡ ở cự ly sát, phải phạt được.** Ra đòn từ xa (đầu tầm với) thì an toàn hơn: đó là kỹ năng giữ khoảng cách.
2. **Máy không biết đỡ chờ.** Máy Khó phản ứng sau 9 tick, nên không bao giờ đỡ kịp đòn ra trong 4–7 tick. Người thật đỡ các đòn này bằng cách **giữ đỡ sẵn** khi đứng gần đối thủ. Máy cũng phải làm vậy.

Thêm: tách `CpuController.cs` (969 dòng).

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-013.md`, `docs/tasks/TASK-014.md`.
2. **Tách `CpuController.cs`** thành các file mỗi file không quá 400 dòng, ví dụ:
   - `CpuObserver` (quan sát đối thủ, đếm tick phản ứng);
   - `CpuNeutral` (đi lại, chọn kế hoạch khi chưa ai đánh);
   - `CpuOffense` (combo, phạt đòn);
   - `CpuController` (điều phối).

   Commit riêng việc tách, chạy test trước khi commit (163 test phải đạt nguyên).

### 1. Chỉnh đẩy lùi khi bị đỡ

| Đòn | Lợi thế khi bị đỡ | `BlockPushback` cũ | `BlockPushback` mới | Khoảng cách sau khi đỡ (đỡ ở cự ly sát 600) | Đòn phạt được |
|---|---|---|---|---|---|
| Mạnh | −6 | 1000 | **300** | 900 | Nhẹ (ra trong 4 tick, với tới dưới 950), Ngồi Nhẹ (4, dưới 1000) |
| Ngồi Mạnh | −8 | 1000 | **400** | 1000 | Ngồi Vừa (7, dưới 1200) |
| Lao tới | −9 | 800 | **300** | (đo trong test) | Ngồi Vừa (7, dưới 1200) |

- Các đòn khác giữ nguyên. Vừa (−2) và Ngồi Vừa (−3) không cần phạt được. Chống nhảy (−22) và Tuyệt kỹ (−21) đã phạt được bằng Lao tới.
- `Blockstun` và mọi trường khác giữ nguyên, nên lợi thế khi bị đỡ không đổi.
- `MoveAssetBuilder` chỉ sửa khi giá trị hiện tại vẫn là số cũ, như TASK-009.
- Test cũ tự dựng `MoveData` bằng code thì giữ nguyên số cũ. **Test 6 của TASK-013** (đang dùng `BlockPushback = 350` riêng) đổi sang số thật 400: nay số thật đã phạt được.

### 2. Máy đỡ chờ

Thêm vào `CpuProfile` (và 3 asset):

| Thông số | Dễ | Vừa | Khó |
|---|---|---|---|
| `GuardChance` (% chọn đỡ chờ mỗi lần lên kế hoạch khi đứng gần) | 15 | 40 | 65 |
| `GuardAfterBlockChance` (% tiếp tục đỡ sau khi hết `Blockstun`) | 20 | 50 | 80 |

**Luật đỡ chờ:**
- Khi đối thủ ở gần (dưới 1300) và máy không đang ra đòn, mỗi lần lên kế hoạch mới, máy rút số một lần theo `GuardChance`. Trúng thì **giữ xuống-lùi** trong 10–30 tick (rút ngẫu nhiên).
- Đỡ ngồi chặn được cả đòn `Mid` lẫn `Low`, nên đó là tư thế chờ mặc định. Nó thua đòn trên không (`High`) và ném. Đó là chỗ người chơi phải "đọc" máy.
- Trong lúc đỡ chờ:
  - thấy đối thủ nhảy về phía mình (sau `ReactionTicks`) thì đổi sang đứng đỡ, hoặc chống nhảy theo `AntiAirChance` như cũ;
  - thấy đối thủ ra đòn `High` (sau `ReactionTicks`) thì đổi sang đứng đỡ.
- Hết `Blockstun`: rút số một lần theo `GuardAfterBlockChance`. Trúng thì giữ đỡ thêm 12 tick, tư thế như lúc vừa đỡ.
- Hành vi cũ (đỡ khi thấy đòn, phạt, chống nhảy, combo) giữ nguyên.

### 3. Test EditMode

1. **Phạt Mạnh:** cách 600, người 1 ra Mạnh, người 2 giữ lùi đỡ. Đúng tick đầu người 2 tự do, người 2 bấm Ngồi Nhẹ: trúng **trước** tick người 1 tự do. Lợi thế khi bị đỡ vẫn −6.
2. **Phạt Ngồi Mạnh:** tương tự, người 2 phạt bằng Ngồi Vừa. Lợi thế vẫn −8.
3. **Phạt Lao tới:** người 1 ra Lao tới từ cách 1800 (lướt vào, bị đỡ), người 2 phạt bằng Ngồi Vừa: trúng trước khi người 1 tự do. Lặp lại khi bắt đầu từ cách 1500 và 2100: đều phạt được. Ghi khoảng cách đo được vào báo cáo.
4. **Đòn đánh từ đầu tầm vẫn an toàn:** người 1 ra Mạnh ở cách 1200 (gần hết tầm), bị đỡ. Người 2 phạt bằng Nhẹ hay Ngồi Nhẹ ở tick tự do đầu tiên: **trượt**.
5. **Đỡ chờ, mức Khó:** người 1 ra Ngồi Nhẹ cách quãng 100 lần ở cự ly 800 (đủ xa nhau để máy luôn tự do trước mỗi đòn). Máy Khó đỡ được ít nhất 50 lần, máy Vừa ít nhất 25 lần, máy Dễ không quá 30 lần.
6. **Đỡ chờ thua đòn trên không:** máy Khó đang đỡ chờ (dựng trạng thái), người 1 nhảy tới đánh Không Mạnh sâu, 50 lần. Máy đỡ được ít hơn hẳn test 5 tính theo tỉ lệ, nhưng **không** bằng 0 (nhờ đổi sang đứng đỡ khi kịp thấy cú nhảy). Ghi số đo vào báo cáo.
7. **Đỡ chờ thua ném:** máy Khó đang đỡ chờ, người 1 ném: bắt được (trừ khi máy gỡ).
8. **Tiếp tục đỡ sau `Blockstun`:** người 1 ra Nhẹ bị đỡ, rồi Nhẹ lần nữa ngay tick người 1 tự do, 100 lần. Máy Khó đỡ được đòn thứ hai ít nhất 60 lần.
9. **Không bị "kẹt" đỡ mãi:** người 1 đứng yên ở cự ly 1000 suốt 1200 tick. Máy Khó vẫn ra đòn và đánh trúng ít nhất một lần, như test 10 của TASK-013.
10. Test 4 của TASK-013 trả về đúng phiếu gốc nếu đạt: dùng **Ngồi Nhẹ**, máy Khó ≥ 65, máy Dễ ≤ 45. Nếu không đạt vì ngưỡng 65 quá cao với `GuardChance` 65%, giữ test ở Ngồi Mạnh như hiện tại và ghi rõ trong báo cáo; test 5 ở trên đã thay phần đó.
11. Tất định: như test 1 của TASK-013 (3000 tick, máy Vừa, seed 12345, có `Clone()` giữa trận).

Mọi test cũ khác phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Chỉnh sát thương, tốc độ đòn, đòn mới, nhân vật B, hình nhân vật thật.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ test ở mục 3
- [x] `Heavy.asset` `BlockPushback = 300`, `CrouchHeavy.asset` 400, `Rush.asset` 300; trường khác không đổi
- [x] Các file `Cpu*.cs` mỗi file không quá 400 dòng, không viết dồn nhiều lệnh lên một dòng
- [x] 3 asset `Data/Cpu/` có `GuardChance`, `GuardAfterBlockChance` đúng bảng
- [x] Các luật kỹ thuật cũ vẫn đúng
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đánh Mạnh sát người máy Khó mà bị đỡ: hay bị máy đánh trả
- [ ] **(chủ dự án)** Spam J vào máy Khó: máy hay đỡ được. Nhưng nhảy vào hoặc ném thì vẫn ăn

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- Commit riêng cập nhật tài liệu `KE_HOACH.md`, `docs/tasks/TASK-013.md`, `docs/tasks/TASK-014.md` (`778086c`).
- Tách `CpuController.cs` (969 dòng) thành các file nhỏ dưới 400 dòng (`CpuController.cs`, `CpuObserver.cs`, `CpuDefense.cs`, `CpuOffense.cs`, `CpuNeutral.cs`, `CpuRng.cs`, `CpuProfile.cs`, `CpuDifficulty.cs`), chạy đủ 163/163 test EditMode đạt trước khi commit riêng (`b80c3e9`).
- Cập nhật `MoveAssetBuilder.cs` để migrate `BlockPushback` chỉ khi vẫn là giá trị cũ (`Heavy.asset`: `1000 -> 300`, `CrouchHeavy.asset`: `1000 -> 400`, `Rush.asset`: `800 -> 300`), giữ nguyên mọi trường khác và đòn khác. Đổi Test 6 của `CpuControllerTests.cs` từ `350` sang số thật `400`.
- Bổ sung `GuardChance` (Dễ 15 / Vừa 40 / Khó 65) và `GuardAfterBlockChance` (Dễ 20 / Vừa 50 / Khó 80) vào `CpuProfile.cs`, `CpuProfileAsset.cs`, `CpuProfileBuilder.cs` và migrate 3 asset `CpuEasy.asset`, `CpuNormal.asset`, `CpuHard.asset`.
- Cài đặt luật đỡ chờ trong `CpuNeutral.cs`, `CpuDefense.cs`, `CpuObserver.cs`, `CpuController.cs`: ở cự ly `< 1300` rút theo `GuardChance` để giữ ngồi-đỡ `10..30` tick; đổi sang đứng đỡ khi thấy đối thủ nhảy về phía mình hoặc ra đòn `High` sau `ReactionTicks` (và vẫn chống nhảy theo `AntiAirChance`); hết `Blockstun` rút theo `GuardAfterBlockChance` để giữ đỡ thêm `12` tick cùng tư thế vừa đỡ.
- Thêm bộ test EditMode mới `PunishAndGuardWaitTests.cs` (10 test tương ứng mục 3 test 1–9 và 11) và cập nhật Test 4 của `CpuControllerTests.cs` theo mục 3 test 10 (`ec849a4`).

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** (exit code `0`, `173/173` đạt, đủ 11 yêu cầu ở mục 3).
- `Heavy.asset` / `CrouchHeavy.asset` / `Rush.asset`: **Đạt** (`Heavy.asset`: `Blockstun: 17`, `BlockPushback: 300`; `CrouchHeavy.asset`: `Blockstun: 18`, `BlockPushback: 400`; `Rush.asset`: `Blockstun: 16`, `BlockPushback: 300`; các trường và đòn khác không đổi).
- Giới hạn dòng và định dạng `Cpu*.cs`: **Đạt** (`CpuObserver.cs`: 338, `CpuController.cs`: 282, `CpuOffense.cs`: 220, `CpuNeutral.cs`: 203, `CpuDefense.cs`: 160, `CpuProfileBuilder.cs`: 99, `CpuProfile.cs`: 91, `CpuRng.cs`: 45, `CpuProfileAsset.cs`: 35, `CpuOpponentMode.cs`: 10, `CpuDifficulty.cs`: 9 — tất cả ≤ 400 dòng, không có dòng dồn nhiều lệnh).
- 3 asset `Data/Cpu/`: **Đạt** (`CpuEasy.asset`: `15/20`, `CpuNormal.asset`: `40/50`, `CpuHard.asset`: `65/80`).
- Các luật kỹ thuật cũ: **Đạt** (`Match.cs` 199 dòng, `FighterUpdate.cs` 251 dòng, `MatchRunner.cs` 248 dòng; `Combat/` không có `UnityEngine`, không `float`/`double` ngoài `TickClock.cs`, không `System.Random`, không `public set` trên state; không dùng `UnityEngine.Input.`/`TrailRenderer`/`Rigidbody`).
- Build `BuildScript.BuildWindows`: **Đạt** (exit code `0`, tạo mới `GamePK.Combat.dll` & `GamePK.Runtime.dll` trong `game/Builds/GamePK_Data/Managed/`).
- `git status` sạch trước khi viết báo cáo: **Đạt** (`nothing to commit, working tree clean` tại commit `ec849a4`).

**Exit code và số test:** Exit code `0` — `173/173` test EditMode đạt (`0` lỗi; gồm `163` test cũ + `10` test mới trong `PunishAndGuardWaitTests.cs`).

**Khoảng cách đo được ở test 3, số đo ở test 6:**
- Test 3 (Phạt Lao tới bằng Ngồi Vừa):
  - Bắt đầu từ `1500` → khoảng cách sau đỡ = `810`, phạt trúng trước khi P1 tự do (`True`).
  - Bắt đầu từ `1800` → khoảng cách sau đỡ = `810`, phạt trúng trước khi P1 tự do (`True`).
  - Bắt đầu từ `2100` → khoảng cách sau đỡ = `900`, phạt trúng trước khi P1 tự do (`True`).
- Test 6 (Đỡ chờ của máy Khó vs Không Mạnh sâu, 50 lượt): `blocked = 9/50` (`18%`), `antiAired = 41/50` (`82%`), `hit = 0/50` (`0%`); thấp hơn hẳn tỉ lệ đỡ chờ ở Test 5 (Khó = `73/100` = `73%`, Vừa = `42/100`, Dễ = `16/100`), và `> 0` nhờ đổi sang đứng đỡ khi kịp thấy cú nhảy. (Test 8: máy Khó đỡ được đòn Nhẹ thứ 2 sau `Blockstun` `93/100` lượt.)

**Test 10: dùng Ngồi Nhẹ hay giữ Ngồi Mạnh:** Đã trả Test 4 của `CpuControllerTests.cs` về **Ngồi Nhẹ** đúng phiếu gốc (`Blocking_100SpacedCrouchLights_HardBlocksAtLeast65_EasyBlocksAtMost45`), kết quả đạt với `baseSeed` gốc (`3001u`/`4001u`): **Khó = `65/100` (≥ 65), Dễ = `12/100` (≤ 45)**. Lưu ý `65/100` nằm sát ngưỡng biên vì giá trị kỳ vọng của `GuardChance = 65%` đúng bằng `65`, nhưng hoàn toàn tất định theo seed cố định của test.

**Exit code build:** `0` (`GamePK.EditorTools.BuildScript.BuildWindows`, `[BuildScript] Built Windows player successfully at C:\Dev\GamePK\game\Builds/GamePK.exe (106240112 bytes)`).

**Kết quả `git status` lúc viết báo cáo:**
`On branch master`
`nothing to commit, working tree clean` (tại commit `ec849a4`).

**Vấn đề hoặc đề xuất:** Không có lỗi chặn. Còn 2 mục `**(chủ dự án)**` chờ chủ dự án tự kiểm tra trên bản build `C:\Dev\GamePK\game\Builds\GamePK.exe` vừa xuất.

---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt.** Còn 2 mục chủ dự án chơi thử, bằng bản build lúc 20:51.

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 173/173, 0 lỗi, 0 cảnh báo |
| `BlockPushback` | Đạt: Mạnh 300, Ngồi Mạnh 400, Lao tới 300. Các dòng thêm trong `Heavy.asset`, `CrouchHeavy.asset` chỉ là trường mới ghi ra với giá trị mặc định 0, không đổi hành vi |
| Tách file máy | Đạt: 8 file, lớn nhất `CpuObserver.cs` 338 dòng, không có dòng viết dồn |
| 3 asset `Data/Cpu/` | Đạt: `GuardChance` 15/40/65, `GuardAfterBlockChance` 20/50/80 |
| Luật kỹ thuật cũ | Đạt |
| Build | Đạt: dữ liệu build lúc 20:51 |
| `git status` sạch | Đạt |

**Hai test cũ bị đổi, đúng như phiếu yêu cầu:**
- Test 4 của TASK-013 trả về Ngồi Nhẹ, ngưỡng gốc ≥ 65 / ≤ 45.
- Test 6 của TASK-013 dùng số thật 400.

**Số đo Claude đọc lại từ kết quả test** (khớp báo cáo):
- Lao tới bị đỡ: cách 810–900, đều bị Ngồi Vừa phạt.
- Đỡ chờ Ngồi Nhẹ: Khó 73, Vừa 42, Dễ 16 trên 100.
- TASK-013 test 4: Khó 65, Dễ 12.
- Giữ đỡ sau `Blockstun`: Khó 93/100.

**Theo dõi khi chơi thử:** test 6 cho thấy máy Khó **chưa lần nào bị nhảy vào đánh trúng**: 41/50 bị chống nhảy, 9/50 bị đỡ. Lý do: luật "thấy nhảy thì đổi sang đứng đỡ" không có bước rút số ngẫu nhiên, và cú nhảy dài 41 tick nên máy luôn kịp thấy. Điều kiện chơi thử "nhảy vào thì vẫn ăn" đúng với máy Dễ và Vừa, không đúng với máy Khó. Nếu chủ dự án thấy máy Khó quá khó chịu, sửa bằng cách cho việc đổi sang đứng đỡ cũng theo `BlockChance`.
