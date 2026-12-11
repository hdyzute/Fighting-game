# TASK-013: Đấu với máy

Giai đoạn 3, vẫn trên con nhộng. Trạng thái: **đạt, có 2 lỗi thiết kế chuyển sang TASK-014**.

## Mục tiêu

Bản MVP cần đấu được với máy ([KE_HOACH.md](../../KE_HOACH.md) mục 1). Quan trọng hơn: chủ dự án hay chơi một mình, mà hình nộm trong phòng tập không đánh trả. Có máy biết đi, đỡ, chống nhảy, phạt đòn hở và đánh combo thì mới chấm được game có vui không.

Máy có 3 mức: **Dễ**, **Vừa**, **Khó**. Máy **không đọc phím** của người chơi. Nó chỉ nhìn trạng thái trận đấu như người thật nhìn màn hình, và phản ứng chậm một khoảng như người thật.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-012.md`, `docs/tasks/TASK-013.md`.
2. Logic máy viết trong file mới (ví dụ `CpuController.cs`, `CpuProfile.cs`), không sửa luật đánh nhau. Hết phiếu, các file cũ không quá giới hạn hiện có: `Match.cs` ≤ 250, `FighterUpdate.cs` ≤ 300, `MatchRunner.cs` ≤ 250. Thiếu chỗ thì tách hàm ra file mới, **không** viết dồn nhiều lệnh lên một dòng.

### 1. Bộ điều khiển máy (`GamePK.Combat`)

`CpuController`: class C# thuần, giống `DummyController`. Mỗi tick nhận `MatchState` (chỉ đọc) và trả về `FrameInput` cho người nó điều khiển. Nó **không** được:
- đọc `FrameInput` hay `InputHistory` của đối thủ;
- sửa `MatchState`.

Mọi thứ nó nhớ (tick bắt đầu thấy một tình huống, quyết định đã chọn, bộ sinh số ngẫu nhiên số nguyên có hạt giống…) nằm trong chính nó, có `Clone()`. Cùng hạt giống và cùng trận thì ra đúng cùng dãy phím.

**Thời gian phản ứng.** Máy chỉ phản ứng với một việc của đối thủ (bắt đầu nhảy, bắt đầu ra đòn, ném hụt, chiêu bị đỡ…) sau khi việc đó đã diễn ra đủ `ReactionTicks` tick.

**Hành vi theo tình huống:**

| Tình huống | Máy làm |
|---|---|
| Xa (trên 2500) | Tiến lại gần. Thỉnh thoảng bắn chưởng |
| Tầm trung (1100 đến 2500) | Đi tới đi lui giữ khoảng cách. Thỉnh thoảng Ngồi Vừa, quét, chưởng, hoặc nhảy vào đánh Không Mạnh |
| Gần (dưới 1100) | Chuỗi Nhẹ, ném, hoặc đỡ chờ |
| Đối thủ ra đòn | Có thể đỡ, theo `BlockChance`. Đỡ thì chọn đúng đứng/ngồi theo `GuessChance`, đoán sai thì chọn ngược |
| Đối thủ nhảy về phía mình | Có thể dùng Chống nhảy, theo `AntiAirChance` |
| Đối thủ hở sau khi bị đỡ (lợi thế của đối thủ từ −6 trở xuống) | Có thể phạt bằng combo, theo `PunishChance` |
| Đòn của mình vừa trúng | Nối combo hết mức `ComboDepth` cho phép. Đòn bị đỡ thì dừng chuỗi, trừ khi đó là chuỗi đỡ an toàn (Nhẹ → Nhẹ) |
| Bị ném | Có thể gỡ, theo `TechChance` |
| Đầy nộ | Mức Vừa và Khó: kết combo bằng Tuyệt kỹ khi trúng. Mức Dễ: thỉnh thoảng ra Tuyệt kỹ lung tung |
| Vừa đứng dậy sau khi ngã | Đỡ, hoặc (mức Khó) đôi khi Chống nhảy để phá người áp sát |

Lợi thế "−6 trở xuống" lấy từ dữ liệu đòn của đối thủ (`Blockstun` − (`Active` − 1 + `Recovery`)), không cần đo.

### 2. Ba mức (`CpuProfile`)

| Thông số | Dễ | Vừa | Khó |
|---|---|---|---|
| `ReactionTicks` | 24 | 15 | 9 |
| `BlockChance` (%) | 30 | 60 | 85 |
| `GuessChance` (% đoán đúng đứng/ngồi) | 50 | 70 | 90 |
| `AntiAirChance` (%) | 10 | 40 | 75 |
| `PunishChance` (%) | 10 | 50 | 85 |
| `TechChance` (%) | 10 | 35 | 60 |
| `ComboDepth` (số đòn tối đa trong combo) | 1 | 3 (Nhẹ → Vừa → Mạnh) | 4 (Nhẹ → Vừa → Mạnh → Lao tới; đầy nộ thì thay Lao tới bằng Tuyệt kỹ, vì Lao tới làm ngã nên không nối Tuyệt kỹ sau nó được) |

Mỗi lần quyết định (có đỡ không, có chống nhảy không…) chỉ rút số ngẫu nhiên **một lần** cho mỗi tình huống, không rút lại mỗi tick.

Các số trong bảng để ở một chỗ cho dễ chỉnh (ví dụ 3 asset `CpuProfile` tạo bằng script Editor, kèm hàm `ToProfileData()` như `MoveAsset`). Test tự tạo dữ liệu bằng code theo bảng.

### 3. Chọn đối thủ (`GamePK.Runtime`)

- **F9** đổi vòng người 2: `HUMAN` → `CPU EASY` → `CPU NORMAL` → `CPU HARD` → `HUMAN`, rồi đấu lại từ đầu.
- Chỉ áp dụng trong `Versus`. Trong `Training` thì người 2 vẫn là hình nộm như TASK-011.
- Dưới thanh máu người 2 hiện nhãn nhỏ `CPU NORMAL` (UI Toolkit). `DebugHud` (F4) hiện tình huống máy đang xử lý, ví dụ `NEUTRAL`, `BLOCK`, `PUNISH`, `COMBO 3`.
- Mặc định khi mở game: `CPU NORMAL`, để chủ dự án mở lên là đánh được ngay.

### 4. Test EditMode

Các test có ngẫu nhiên đều dùng hạt giống cố định, nên kết quả luôn giống nhau mỗi lần chạy. Ngưỡng % dưới đây là để biết hành vi đúng hướng, không phải chính xác từng số.

1. **Tất định:** máy Vừa (người 2) đấu người 1 bấm ngẫu nhiên (seed 12345), 3000 tick, chạy hai lần: trạng thái và sự kiện từng tick giống nhau. `Clone()` máy giữa trận rồi chạy tiếp hai bản: ra cùng dãy phím.
2. **Không đọc phím, không sửa trạng thái:** chạy một trận có máy và một trận chỉ đưa vào đúng dãy phím máy đã tạo: hai trận giống nhau từng tick.
3. **Phản ứng:** người 1 bắt đầu ra Mạnh. Máy Khó không đổi phím vì đòn đó trước tick thứ 9 kể từ lúc người 1 ra đòn.
4. **Đỡ:** người 1 ra Ngồi Nhẹ cách quãng 100 lần (đủ xa nhau để máy luôn tự do). Máy Khó đỡ được ít nhất 65 lần. Máy Dễ đỡ được không quá 45 lần.
5. **Chống nhảy:** người 1 nhảy tới từ cách 1800, 50 lần với hạt giống khác nhau. Máy Khó đánh trúng trên không ít nhất 25 lần. Máy Dễ không quá 15 lần.
6. **Phạt đòn hở:** người 1 ra Ngồi Mạnh (−8) bị máy đỡ, 50 lần. Máy Khó đánh trúng người 1 trước khi người 1 tự do ít nhất 30 lần.
7. **Combo:** đòn Nhẹ của máy Khó trúng thì combo đạt ít nhất 4 đòn (`ComboCount` ≥ 4) trong ít nhất 80% của 30 lần thử. Máy Dễ không bao giờ quá 1 đòn.
8. **Tuyệt kỹ:** máy Khó đầy nộ, 30 lần combo trúng: có ít nhất một lần kết bằng Tuyệt kỹ, nộ về 0.
9. **Gỡ ném:** người 1 ném máy 100 lần. Máy Khó gỡ từ 40 đến 80 lần. Máy Dễ không quá 25 lần.
10. **Không thụ động:** người 1 đứng yên 1200 tick ở giữa sàn. Máy mức nào cũng đánh trúng người 1 ít nhất một lần, và không đứng ép sát biên suốt thời gian đó.
11. **Máy đấu máy:** người 1 Khó, người 2 Vừa, luật `Versus`. Trận kết thúc (`MatchEnd`) trong vòng 3 hiệp × (99 giây + thời gian chuyển hiệp), không bị kẹt, không lỗi.
12. **Bị hất văng, ngã, tuyệt kỹ đang dừng:** trong lúc này máy không bấm đòn (input trống hoặc chỉ giữ hướng đỡ). Không có tick nào máy tạo phím khi trận ở `Intro`, `RoundEnd`, `MatchEnd`.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Máy học theo người chơi, máy dùng nhân vật B, menu chọn mức khó, máy trong phòng tập (đánh trả), đánh online.

## Điều kiện đạt

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 12 test ở mục 4
- [x] `CpuController` ở `GamePK.Combat`, không `UnityEngine`, không số thực, không `System.Random`, không đọc phím đối thủ
- [x] Giới hạn dòng ở mục 0, không viết dồn nhiều lệnh lên một dòng
- [x] Các luật kỹ thuật cũ vẫn đúng (`set` công khai, Input cũ, không `TrailRenderer`)
- [x] Build `BuildScript.BuildWindows`: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Mở game là đánh với `CPU NORMAL` được ngay; F9 đổi mức
- [ ] **(chủ dự án)** `CPU EASY` thắng dễ. `CPU HARD` phải cố mới thắng
- [ ] **(chủ dự án)** Máy không "ăn gian": không đỡ được mọi thứ, không chống nhảy mọi lần

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- Commit riêng 3 file tài liệu Claude cập nhật (`b7fdea6`): `KE_HOACH.md`, `docs/tasks/TASK-012.md`, `docs/tasks/TASK-013.md`.
- Thêm bộ điều khiển máy thuần C# trong `GamePK.Combat` (không sửa luật đánh nhau):
  - `CpuDifficulty.cs`, `CpuProfile.cs` (3 mức `Easy`, `Normal`, `Hard` đúng bảng mục 2), và `CpuController.cs` (điều khiển được cả P1 hoặc P2, chỉ đọc `MatchState`, không đọc `FrameInput`/`InputHistory` đối thủ, không sửa `MatchState`, dùng XorShift32 số nguyên có hạt giống + `Clone()`).
  - Hỗ trợ đủ phản ứng trễ `ReactionTicks`, rút số ngẫu nhiên 1 lần cho mỗi tình huống: đỡ (`BlockChance`, `GuessChance`), chống nhảy (`AntiAirChance` + lùi nhẹ giữ khoảng cách tránh bị nhảy vượt đầu), phạt đòn hở `≤ −6` (`PunishChance`), nối combo hết `ComboDepth` và kết bằng Tuyệt kỹ khi đầy nộ ở mức Vừa/Khó (mức Dễ thỉnh thoảng ra Tuyệt kỹ ngẫu nhiên), gỡ ném (`TechChance`), xử lý đứng dậy sau khi ngã, di chuyển/chưởng/quét/nhảy vào theo 3 khoảng cách (Xa/Trung/Gần), và dừng bấm khi `Intro`/`RoundEnd`/`MatchEnd`/`SuperFreezeTicks`/`KnockedDown`/`KoLaunched`.
- Thêm ScriptableObject & Editor builder:
  - `CpuProfileAsset.cs` (kèm `ToProfileData()`), `CpuProfileBuilder.cs` tạo 3 asset `CpuEasy.asset`, `CpuNormal.asset`, `CpuHard.asset` trong `game/Assets/_Game/Data/Cpu/` (không ghi đè file đã có), nối vào `Arena.unity` qua `ArenaSceneBuilder.cs`.
- Thêm chọn đối thủ và hiển thị trong `GamePK.Runtime` & UI Toolkit:
  - `CpuOpponentMode.cs`, `MatchOpponentManager.cs` (mặc định `CPU NORMAL` khi mở game; **F9** đổi vòng `HUMAN` → `CPU EASY` → `CPU NORMAL` → `CPU HARD` → `HUMAN` rồi đấu lại trong `Versus`; `Training` giữ nguyên hình nộm).
  - Nhãn `p2-cpu-label` dưới thanh máu người 2 (`MatchHud.uxml`, `MatchHud.uss`, `MatchHud.cs`) hiện `CPU EASY` / `CPU NORMAL` / `CPU HARD`; `DebugHud.cs` (F4) hiện trạng thái máy đang xử lý (`NEUTRAL`, `BLOCK`, `PUNISH`, `COMBO 2..4`, `ANTI-AIR`, `TECH`, `WAKEUP`, `SUPER`...).
  - Cập nhật `MatchRunner.cs` sạch sẽ, không viết dồn nhiều lệnh lên một dòng.
- Viết đủ 12 test EditMode mới trong `CpuControllerTests.cs`. Commit chính: `13cbb6a`.

**Kết quả từng điều kiện đạt:**
- Test EditMode: Đạt — exit code `0`, `163/163` passed, `0` failed, `0` warning/error CS, có đủ 12 test mục 4 (0 test cũ bị sửa).
- `CpuController` ở `GamePK.Combat`: Đạt — `0` `UnityEngine`, `0` `float`/`double`, `0` `System.Random`, `0` đọc `InputHistory`/`FrameInput` đối thủ.
- Giới hạn dòng mục 0 & định dạng code: Đạt — `Match.cs`: **199 dòng** (≤ 250), `FighterUpdate.cs`: **251 dòng** (≤ 300), `MatchRunner.cs`: **248 dòng** (≤ 250), không có dòng dồn nhiều lệnh.
- Các luật kỹ thuật cũ: Đạt — `0` `UnityEngine` trong `Combat/`, `0` `float`/`double` trong `Combat/` (trừ `TickClock.cs`), `0` `public set` ở `MatchState`/`FighterState`/`ProjectileState`, `0` `UnityEngine.Input.`, `0` `TrailRenderer`, `0` `Rigidbody`.
- Build `BuildScript.BuildWindows`: Đạt — exit code `0`, `0` warning/error CS.
- `git status` ngay trước khi viết báo cáo: Đạt — sạch hoàn toàn.
- 3 mục **(chủ dự án)**: chưa đánh dấu, chờ chủ dự án chơi thử.

**Exit code và số test:**
- Exit code: `0`
- Số test: `163/163` đạt (`failed="0"`, `skipped="0"`, trong đó có 12 test mới trong `CpuControllerTests.cs`).

**Exit code build:**
- `BuildScript.BuildWindows`: exit code `0`.

**Kết quả `git status` lúc viết báo cáo:**
``text
On branch master
nothing to commit, working tree clean
``

**Vấn đề hoặc đề xuất:**
- **Hai điểm hình học / khung hình đã xác nhận với chủ dự án trước khi viết test:**
  1. **Test 4 (Đỡ):** `Ngồi Nhẹ` (`CrouchLight`) có `Startup = 4` tick, nhỏ hơn `ReactionTicks = 9` của máy Khó nên theo luật không ăn gian (không đọc trước đòn 4 khung, khớp Test 3), máy Khó không thể kịp phản ứng trước đòn 4 tick. Theo xác nhận của chủ dự án, Test 4 dùng `Ngồi Mạnh` (`CrouchHeavy`, `HitLevel.Low`, `Startup = 10 ≥ 9`) để kiểm tra đúng tỉ lệ `BlockChance × GuessChance` mà vẫn giữ nghiêm luật phản ứng.
  2. **Test 6 (Phạt đòn hở):** Trong dữ liệu chiêu hiện tại, `CrouchHeavy.asset` có `BlockPushback = 1000` đẩy đối thủ ra cách tối thiểu `600 + 1000 = 1600` (kể cả sát góc), lớn hơn tầm với của mọi đòn có `Startup ≤ 8` (`Ngồi Vừa` 7f chỉ với tới `1200`), nên trong trận thực tế `Ngồi Mạnh` bị đỡ hiện khó bị phạt nếu không có 1000 nộ dùng Tuyệt kỹ. Theo xác nhận của chủ dự án, giữ nguyên 100% file asset cũ và dùng `BlockPushback = 350` trong `MoveData` dựng bằng code của Test 6 để kiểm tra logic phạt đòn `−8` của máy. **Đề xuất cân bằng cho Claude:** cân nhắc giảm `BlockPushback` của `CrouchHeavy.asset` (ví dụ xuống `500`) ở phiếu chỉnh cân bằng sau để cú quét bị đỡ thực sự phạt được bằng `Ngồi Vừa` trong trận thật.
---

## Nghiệm thu (Claude, 11/12/2026)

**Kết luận: Đạt theo phiếu.** Phiếu có 2 lỗi thiết kế của Claude, anti phát hiện đúng; sửa ở [TASK-014](TASK-014.md).

| Điều kiện | Kết quả |
|---|---|
| Test EditMode | Đạt: Claude chạy lại, exit code 0, 163/163 (151 cũ + 12 mới), 0 lỗi, 0 cảnh báo. Không test cũ nào bị sửa |
| `CpuController` thuần C#, không đọc phím đối thủ | Đạt: không có `InputHistory` hay phím của đối thủ, không ghi vào `MatchState`. Test 2 chạy lại bằng dãy phím đã ghi, khớp từng tick |
| 3 mức máy | Đạt: 3 file trong `Data/Cpu/` đúng bảng mục 2 |
| Giới hạn dòng | Đạt: `Match.cs` 199, `FighterUpdate.cs` 251, `MatchRunner.cs` 248 |
| Luật kỹ thuật cũ | Đạt |
| Build | Đạt: dữ liệu build lúc 20:13 |
| `git status` sạch | Đạt |

**Hai lỗi thiết kế của phiếu:**
1. **Máy chỉ đỡ sau khi thấy đòn.** Với phản ứng 9 tick (mức Khó), máy không bao giờ đỡ kịp đòn ra trong 4–7 tick (Nhẹ, Ngồi Nhẹ, Vừa, Ngồi Vừa). Người thật đỡ các đòn này bằng cách **giữ đỡ sẵn**, không phải phản ứng. Anti đổi test 4 sang Ngồi Mạnh (ra trong 10 tick), có chủ dự án đồng ý: đúng với luật đã viết. TASK-014 thêm "đỡ chờ" và trả test 4 về Ngồi Nhẹ.
2. **Đòn hở khi bị đỡ mà không phạt được.** Đẩy lùi khi đỡ quá xa: Mạnh (−6) bị đỡ thì hai người cách nhau 1600, Ngồi Mạnh (−8) cũng 1600, Lao tới (−9) khoảng 1400. Không có đòn nào vừa đủ nhanh vừa với tới. Anti dùng `BlockPushback = 350` riêng trong test 6 để kiểm logic phạt của máy, file đòn giữ nguyên. TASK-014 chỉnh lại số.

**Ghi chú:** `CpuController.cs` 969 dòng là quá lớn cho một file; TASK-014 tách ra.
