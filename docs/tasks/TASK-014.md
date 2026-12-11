# TASK-014: Đòn hở phải phạt được, máy biết đỡ chờ

Giai đoạn 3, vẫn trên con nhộng. Trạng thái: **chờ làm**.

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

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ test ở mục 3
- [ ] `Heavy.asset` `BlockPushback = 300`, `CrouchHeavy.asset` 400, `Rush.asset` 300; trường khác không đổi
- [ ] Các file `Cpu*.cs` mỗi file không quá 400 dòng, không viết dồn nhiều lệnh lên một dòng
- [ ] 3 asset `Data/Cpu/` có `GuardChance`, `GuardAfterBlockChance` đúng bảng
- [ ] Các luật kỹ thuật cũ vẫn đúng
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đánh Mạnh sát người máy Khó mà bị đỡ: hay bị máy đánh trả
- [ ] **(chủ dự án)** Spam J vào máy Khó: máy hay đỡ được. Nhưng nhảy vào hoặc ném thì vẫn ăn

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Khoảng cách đo được ở test 3, số đo ở test 6:**

**Test 10: dùng Ngồi Nhẹ hay giữ Ngồi Mạnh:**

**Exit code build:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
