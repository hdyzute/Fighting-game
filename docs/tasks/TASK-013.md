# TASK-013: Đấu với máy

Giai đoạn 3, vẫn trên con nhộng. Trạng thái: **chờ làm**.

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

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 12 test ở mục 4
- [ ] `CpuController` ở `GamePK.Combat`, không `UnityEngine`, không số thực, không `System.Random`, không đọc phím đối thủ
- [ ] Giới hạn dòng ở mục 0, không viết dồn nhiều lệnh lên một dòng
- [ ] Các luật kỹ thuật cũ vẫn đúng (`set` công khai, Input cũ, không `TrailRenderer`)
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Mở game là đánh với `CPU NORMAL` được ngay; F9 đổi mức
- [ ] **(chủ dự án)** `CPU EASY` thắng dễ. `CPU HARD` phải cố mới thắng
- [ ] **(chủ dự án)** Máy không "ăn gian": không đỡ được mọi thứ, không chống nhảy mọi lần

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Exit code build:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
