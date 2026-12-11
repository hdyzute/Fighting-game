# TASK-003: Nhảy, ngồi, lịch sử phím

Giai đoạn 1 (phần 2/2). Trạng thái: **chờ làm**.

## Mục tiêu

Đấu sĩ nhảy thẳng, nhảy tới, nhảy lùi được, nhảy qua đầu đối thủ được, và ngồi được. Logic nhớ được phím vừa bấm trong vài tick gần nhất để giai đoạn 2 làm đòn đánh và combo.

Xong phiếu này là xong giai đoạn 1.

## Việc cần làm

### 0. Commit tài liệu

Commit riêng các file tài liệu Claude vừa sửa (`KE_HOACH.md`, `docs/tasks/TASK-002.md`, `docs/tasks/TASK-003.md`) trước khi sửa code.

### 1. Trạng thái đấu sĩ (`GamePK.Combat`)

Thêm vào `FighterState`:

- `Action`: enum `FighterAction` gồm `Standing`, `Crouching`, `JumpSquat`, `Airborne`, `Landing`.
- `ActionTick`: số tick đã ở trong `Action` hiện tại (đổi `Action` thì về 0).
- `VelX`, `VelY` (int, đơn vị/tick).

Mọi `set` vẫn là `internal`.

### 2. Thông số (thêm vào `MoveConfig`)

| Thông số | Giá trị | Ghi chú |
|---|---|---|
| `JumpSquatTicks` | 4 | Số tick ngồi lấy đà trước khi rời đất |
| `JumpVelocity` | 160 | Vận tốc Y lúc rời đất |
| `Gravity` | 8 | Mỗi tick trên không trừ vào vận tốc Y |
| `JumpForwardSpeed` | 45 | Vận tốc X khi nhảy tới |
| `JumpBackSpeed` | 40 | Vận tốc X khi nhảy lùi |
| `LandingTicks` | 3 | Số tick khựng sau khi chạm đất |
| `PushMaxHeight` | 800 | Chỉ đẩy nhau khi cả hai có Y nhỏ hơn số này |
| `InputHistoryLength` | 32 | Số tick lịch sử phím được nhớ |
| `InputBufferTicks` | 4 | Cửa sổ "vừa bấm" mặc định |

Với các số này, một cú nhảy ở trên không đúng **41 tick**, cao nhất **1680** (1,68 m). Nhảy tới đi được 1845, nhảy lùi 1640.

### 3. Luật

**Ưu tiên hướng:** giữ Lên + Xuống cùng lúc thì coi như không bấm cả hai, giống Trái + Phải.

**Mặt đất** (`Standing`, `Crouching`):

- Giữ Lên (kể cả chéo lên) → chuyển sang `JumpSquat`. Hướng nhảy (thẳng, tới, lùi) chốt theo hướng ngang **ở tick bấm Lên**, so với hướng đang quay mặt.
- Không giữ Lên mà giữ Xuống (kể cả chéo xuống) → `Crouching`. Khi ngồi không đi được.
- Không giữ Lên hay Xuống → `Standing`, đi bộ như TASK-002.

**`JumpSquat`:** đứng yên, X và Y không đổi. Hết 4 tick thì sang `Airborne` với `VelY = 160` và `VelX` theo hướng đã chốt.

**`Airborne`:** mỗi tick làm theo thứ tự `Y += VelY`, rồi `VelY -= Gravity`, rồi `X += VelX`. Không đổi hướng giữa không trung được. Khi `Y <= 0` thì đặt `Y = 0`, `VelX = VelY = 0`, sang `Landing`.

**`Landing`:** đứng yên 3 tick rồi về `Standing`. Nếu vẫn đang giữ Lên thì tick sau nhảy tiếp.

**Quay mặt:** chỉ đấu sĩ **không** ở `Airborne` mới đổi hướng quay mặt. Người đang nhảy giữ hướng đến khi chạm đất. Đây là thứ tạo ra đòn "đánh chéo đầu" (cross-up) sau này.

**Đẩy nhau:** chỉ xảy ra khi cả hai có Y < 800. Nhờ vậy nhảy qua đầu đối thủ được. Khoảng cách tối đa 7000 và giới hạn sàn vẫn áp dụng cả khi ở trên không.

**Đếm tick:** tick bấm Lên là tick `JumpSquat` thứ 1. Tick đầu tiên trên không là tick `Airborne` thứ 1 và đã di chuyển ngay trong tick đó. Tick chạm đất (Y về 0) là tick `Airborne` thứ 41; tick kế tiếp là tick `Landing` thứ 1.

**Thứ tự trong `Match.Tick`:** giữ khung 7 bước của TASK-002. Bước 1 và 2 giờ là "cập nhật `Action` và vận tốc theo input", rồi "di chuyển theo vận tốc". Các bước 3 đến 7 giữ nguyên.

### 4. Lịch sử phím (`GamePK.Combat`)

- `InputHistory`: bộ nhớ vòng 32 tick input gần nhất của **một** người chơi. `MatchState` giữ hai cái, ghi vào mỗi tick.
- Hàm `WasPressed(InputButtons button, int withinTicks)`: đúng nếu trong `withinTicks` tick gần nhất (tính cả tick hiện tại) có một tick mà nút được giữ, còn tick ngay trước đó thì chưa giữ.
  - Ví dụ: bấm Nhẹ ở tick 10 rồi giữ luôn. `WasPressed(Light, 4)` đúng ở tick 10, 11, 12, 13 và sai từ tick 14.
- `MatchState.Clone()` phải sao chép cả lịch sử, không dùng chung mảng.
- Phiếu này chưa dùng lịch sử cho việc gì, chỉ cần có và có test.

### 5. Hiển thị và công cụ thử (`GamePK.Runtime`)

- Capsule đặt theo cả X và Y.
- Khi `Crouching` hoặc `JumpSquat`: capsule thấp lại còn khoảng 1,1 m, chân vẫn chạm sàn.
- Chữ debug thêm `Action`, `ActionTick` và Y của từng người.
- Phím **F5**: đặt lại trận về vị trí ban đầu (tạo `Match` mới), để chủ dự án thử nhanh.

### 6. Test EditMode

Mỗi test một hàm, giá trị phải chính xác:

1. Giữ Lên từ đứng yên: sau 4 tick vẫn `JumpSquat`, Y = 0; tick thứ 5 là `Airborne`, Y = 160.
2. Nhảy thẳng: cao nhất đúng 1680, chạm đất sau đúng 41 tick trên không, X không đổi.
3. Nhảy tới: X tăng đúng 1845 từ lúc rời đất đến lúc chạm đất.
4. Nhảy lùi: X giảm đúng 1640.
5. Đổi hướng phím giữa không trung không làm `VelX` thay đổi.
6. Sau khi chạm đất: 3 tick `Landing` không đi được, tick sau đó đi được.
7. Giữ Lên liên tục: nhảy, chạm đất, khựng 3 tick, rồi nhảy lại.
8. Giữ Xuống: `Crouching`, giữ thêm Trái hoặc Phải cũng không di chuyển; thả Xuống thì về `Standing`.
9. Giữ Lên + Xuống cùng lúc: không nhảy, không ngồi.
10. Nhảy qua đầu: người 1 ở X = -1000, người 2 ở X = 0 đứng yên, người 1 nhảy tới. Kết quả: người 1 chạm đất ở X = 845, trên không vẫn quay phải, sau khi chạm đất quay trái; người 2 quay phải ngay khi người 1 sang bên phải.
11. Người 1 nhảy thẳng; người 2 đứng cách 600 và giữ tiến suốt lúc người 1 trên không. Kết quả: có ít nhất một tick khoảng cách nhỏ hơn 600 (người 2 đi vào dưới chân được); sau khi người 1 chạm đất, khoảng cách không còn tick nào nhỏ hơn 600 và cả hai vẫn trong sàn.
12. `WasPressed`: đúng ví dụ ở mục 4; giữ nút liên tục không tính là bấm lại.
13. `Clone()` rồi chạy tiếp bản gốc: lịch sử phím của bản sao không đổi.
14. Tất định: tạo dãy input 600 tick bằng `System.Random` với seed cố định 12345 (có cả nhảy, ngồi, đi), chạy hai lần từ đầu, so sánh toàn bộ trạng thái cuối (cả `Action`, `ActionTick`, `VelX`, `VelY`, Y) đều giống nhau.

Mọi test cũ phải tiếp tục đạt; sửa lại cho khớp nếu cần, nhưng không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Đòn đánh, đỡ đòn, chạy nhanh (dash), nhảy hai lần, animation, model, âm thanh, menu.

## Điều kiện đạt

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 14 test mới ở mục 6
- [ ] Các kiểm tra luật của TASK-002 vẫn đúng: `Combat/` không có UnityEngine, không có float/double ngoài `TickClock`, không có `set` công khai, `Runtime/` không dùng Input cũ
- [ ] `git status` sạch ngay trước khi viết báo cáo
- [ ] **(chủ dự án)** Bấm Play: nhảy thẳng, tới, lùi được; nhảy qua đầu đối thủ được và đối thủ quay mặt theo; ngồi được, ngồi thì không đi; F5 đặt lại trận
- [ ] **(chủ dự án)** Cảm giác nhảy: không quá "lơ lửng", không quá nhanh. Nếu thấy không ổn thì ghi lại để chỉnh số

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
