# TASK-006: Đỡ đòn, đòn cao/giữa/thấp

Giai đoạn 2 (phần 3/6). Trạng thái: **chờ làm**.

## Mục tiêu

Giữ nút lùi để đỡ đòn. Đòn thấp phải ngồi đỡ, đòn cao (overhead) phải đứng đỡ. Đỡ được thì không mất máu, bị khựng ngắn hơn và bị đẩy xa hơn khi trúng đòn. Nhìn và nghe là phân biệt được "đỡ" với "trúng".

Giai đoạn 2 giờ có 6 phiếu:

| Phiếu | Nội dung |
|---|---|
| 004 | 3 đòn đứng (xong) |
| 005 | Cảm giác đánh (xong) |
| **006** | **Đỡ đòn (phiếu này)** |
| 007 | Hiệp đấu, đồng hồ, thắng 2/3, thanh máu |
| 008 | Đòn ngồi, đòn nhảy, nối combo |
| 009 | Ném (khắc chế người chỉ đứng đỡ) |

## Việc cần làm

### 0. Commit tài liệu và sửa lỗi TASK-005 (mỗi mục một commit)

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-005.md`, `docs/tasks/TASK-006.md`.
2. **Vệt chém cong mượt.** Hiện mỗi tick chỉ thêm một cặp điểm, nên cung 150° bị gãy thành vài đoạn thẳng. Sửa:
   - Giữa góc của tick trước và góc của tick hiện tại, chèn thêm cặp điểm sao cho hai cặp liền nhau cách nhau **tối đa 8°**.
   - Điểm chèn phải **xoay quanh tâm kiếm** theo góc nội suy, không nội suy thẳng giữa hai vị trí (nếu nội suy thẳng thì vẫn ra dây cung, không ra cung tròn).
   - Tăng bộ đệm điểm đủ chứa cả cung 150° cộng phần theo đà (khoảng 32 cặp), vẫn cấp sẵn mảng một lần.
   - Kết quả: nhìn vào là thấy một cung tròn liền, không thấy góc cạnh.
3. **Tách `MatchRunner.cs`** (603 dòng) thành các component riêng, ví dụ `FighterView` (vị trí capsule, bẹp/giãn, co khi ngồi, chớp trắng) và `DebugHud` (mọi thứ vẽ bằng `OnGUI`). Sau khi tách, `MatchRunner.cs` không quá 250 dòng và chỉ còn: đọc phím, chạy tick, chuyển sự kiện, phím tắt F1/F2/F3/F5. Không đổi hành vi.

### 1. Dữ liệu đòn (`GamePK.Combat` và `GamePK.Runtime`)

Thêm vào `MoveData` và `MoveAsset`:

- `HitLevel`: enum `High` (phải đứng đỡ), `Mid` (đứng hay ngồi đỡ đều được), `Low` (phải ngồi đỡ).
- `Blockstun`, `BlockHitstop`, `BlockPushback`.

Số cho 3 đòn hiện có (đều là `Mid`):

| Đòn | Blockstun | BlockHitstop | BlockPushback | Lợi thế khi bị đỡ |
|---|---|---|---|---|
| Nhẹ | 10 | 5 | 500 | **+1** |
| Vừa | 14 | 7 | 700 | **−2** |
| Mạnh | 17 | 9 | 1000 | **−6** |

Lợi thế tính như khi trúng: `Blockstun − (Active − 1 + Recovery)`, đỡ ở tick active đầu tiên.

**Asset có sẵn:** `MoveAssetBuilder` vẫn không ghi đè các trường cũ, nhưng phải **điền 4 trường mới** cho `Light`, `Medium`, `Heavy` theo bảng trên. Nếu không làm vậy, Unity sẽ gán cùng một giá trị mặc định cho cả 3 file. Chạy lại lần hai thì không đổi gì.

### 2. Luật đỡ (`GamePK.Combat`)

**Hướng lùi** là hướng ngược với phía đối thủ (ngược `FacingRight`).

**Đỡ được khi**, ở tick bị trúng, người bị đánh:
- đang `Standing` hoặc `Crouching` **và** đang giữ hướng lùi (kể cả chéo lùi-xuống), **hoặc**
- đang `Blockstun` (đang khựng do đỡ thì tự động đỡ tiếp, không cần giữ lùi).

**Không đỡ được** khi đang `Attacking`, `Hitstun`, `JumpSquat`, `Landing`, `Airborne`, `AirHitstun` (chưa có đỡ trên không).

**Tư thế đỡ:**
- Giữ xuống (lùi-xuống, hoặc chỉ xuống khi đang `Blockstun`) là **đỡ ngồi**, ngược lại là **đỡ đứng**.
- Đỡ ngồi chặn `Mid` và `Low`, trúng `High`. Đỡ đứng chặn `Mid` và `High`, trúng `Low`.
- Trong `Blockstun` được đổi tư thế mỗi tick theo phím đang giữ.

**Khi đỡ được:**
- Không mất máu (chưa có sát thương khi đỡ).
- Chuyển sang `Blockstun` trong `Blockstun` tick, tính từ tick sau hitstop. Đứng yên, không làm gì được.
- Đứng hình `BlockHitstop` tick (đổi đòn thì lấy số lớn hơn, như cũ).
- Đẩy lùi `BlockPushback`, chia 10 tick như đẩy lùi khi trúng; dồn góc thì chuyển phần dư sang người đánh, như cũ.
- Người đánh đánh dấu đòn đã chạm (`HasHitCurrentMove`), không trúng thêm lần nữa.
- Hurtbox: đỡ đứng dùng chiều cao đứng, đỡ ngồi dùng chiều cao ngồi.
- Phát sự kiện mới `Blocked` (người đánh, người đỡ, độ mạnh, điểm chạm), **thay cho** `Hit`.

**Hết `Blockstun`** thì về `Standing` hoặc `Crouching` theo phím đang giữ, và được ra đòn ngay tick đó (bộ đệm 4 tick vẫn áp dụng).

### 3. Hiển thị (`GamePK.Runtime`)

- **Tư thế đỡ:** khi đang giữ lùi (đứng hoặc ngồi) hoặc đang `Blockstun`, kiếm dựng chéo che trước người. Đỡ ngồi thì kiếm thấp xuống theo.
- **Đỡ được:** tia lửa màu xanh trắng, ít hơn và nhỏ hơn khi trúng (khoảng 60%); một tấm khiên phẳng loé lên trước người đỡ trong lúc hitstop; rung camera bằng 50% mức trúng đòn. **Không** chớp trắng và không bẹp người đỡ.
- **Âm thanh:** tiếng đỡ riêng (tiếng kim loại nhẹ, gói CC0 của Kenney), 2–3 mẫu xoay vòng, ghi vào `CREDITS.md`.
- Thêm các số cho trạng thái đỡ vào `FeelSettings` (không ghi đè asset cũ, chỉ điền trường mới).
- `DebugHud` hiện tư thế đỡ: `đỡ đứng`, `đỡ ngồi` hoặc trống.

### 4. Test EditMode

Test tự tạo `MoveData` bằng code. Đòn thử độ cao: dùng số của đòn Nhẹ, chỉ đổi `HitLevel`.

1. Giữ lùi, bị đòn Nhẹ (`Mid`): máu không đổi, `Blockstun`, có sự kiện `Blocked`, không có `Hit`.
2. Không bấm gì: trúng đòn. Giữ tiến: trúng đòn.
3. Chỉ giữ xuống (không lùi): trúng đòn `Mid`. Giữ lùi-xuống: đỡ được `Mid`.
4. `Low`: đỡ đứng thì trúng, đỡ ngồi thì đỡ được.
5. `High`: đỡ ngồi thì trúng, đỡ đứng thì đỡ được.
6. Lợi thế khi bị đỡ, đỡ ở tick active đầu tiên: Nhẹ +1, Vừa −2, Mạnh −6.
7. Đẩy lùi khi đỡ giữa sàn: người đỡ xa ra đúng 500 (Nhẹ); người đánh không dịch.
8. Đỡ ở góc: người đỡ ở 7500 không dịch, người đánh lùi đúng 500.
9. Đứng hình khi đỡ Nhẹ: đúng 5 tick.
10. Giữ lùi nhưng đang `Attacking`, `Landing`, `JumpSquat`, `Airborne`: trúng đòn, không đỡ.
11. Đỡ tự động trong `Blockstun`: dùng đòn thử `Blockstun = 30`, `BlockPushback = 0`. Đỡ đòn đầu, thả hết phím, đòn thứ hai chạm khi còn trong `Blockstun`: vẫn đỡ được.
12. Đổi tư thế trong `Blockstun`: như test 11, nhưng đòn thứ hai là `Low` và người đỡ giữ xuống: đỡ được; nếu không giữ xuống: trúng.
13. Hướng lùi đúng khi đổi bên: đặt người 2 bên **trái** người 1, người 2 giữ **Trái**: đỡ được; giữ Phải: trúng.
14. Hết `Blockstun` được ra đòn ngay: bấm Nhẹ 2 tick trước khi hết `Blockstun` thì đòn ra đúng tick đầu tiên được hành động.
15. Tất định: dãy input 600 tick seed 12345 (có cả giữ lùi và giữ xuống), chạy hai lần, trạng thái và danh sách sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Sát thương khi đỡ (chip), đỡ trên không, đẩy lùi chủ động (push block), "proximity guard" (tự dừng đi lùi khi đối thủ ra đòn), ném, parry, đòn ngồi và đòn nhảy thật (chỉ có đòn thử trong test).

## Điều kiện đạt

- [ ] 3 commit ở mục 0; vệt chém cong mượt; `MatchRunner.cs` không quá 250 dòng
- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 15 test ở mục 4
- [ ] 3 file đòn có đúng 4 trường mới theo bảng; các trường cũ không đổi
- [ ] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [ ] File âm thanh mới có trong `CREDITS.md`
- [ ] `git status` sạch ngay trước khi viết báo cáo
- [ ] **(chủ dự án)** Vệt chém thành một cung tròn liền, không thấy góc cạnh
- [ ] **(chủ dự án)** Giữ lùi đỡ được cả 3 đòn; nhìn và nghe phân biệt được "đỡ" với "trúng"
- [ ] **(chủ dự án)** Đòn mạnh bị đỡ thì người đánh "hở" rõ (−6); đòn nhẹ bị đỡ vẫn ép tiếp được (+1)

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
