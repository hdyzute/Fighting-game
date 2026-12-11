# TASK-015: Màn hình tiêu đề, menu, tạm dừng, kết quả

Giai đoạn 4 (thành game), phần không phụ thuộc chủ đề nhân vật. Trạng thái: **chờ làm**.

## Mục tiêu

Hiện mở game là vào thẳng trận, mọi thứ chỉnh bằng phím F. Phiếu này làm phần "vỏ" của một game thật, để người lạ mở lên dùng được mà không cần hướng dẫn ([KE_HOACH.md](../../KE_HOACH.md) giai đoạn 4):

**Tiêu đề → Menu chính → chọn chế độ → Trận đấu → Tạm dừng / Kết quả → về Menu.**

Tên game và chủ đề nhân vật **chưa chốt**: dùng chữ tạm `GAME PK`, giao diện chỉ chữ và khối màu đơn giản, dễ thay sau.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-014.md`, `docs/tasks/TASK-015.md`.
2. **Logic luồng màn hình** viết trong assembly mới `GamePK.Flow` (`noEngineReferences: true`, như `GamePK.Combat`). `GamePK.Runtime` và `GamePK.Tests.EditMode` tham chiếu nó. Nhờ vậy test được mà không cần mở Unity.
3. `MatchRunner.cs` vẫn ≤ 250 dòng. Phần tạm dừng và kết quả viết ở component riêng.

### 1. Luồng màn hình (`GamePK.Flow`)

`GameFlow`: máy trạng thái C# thuần. Nhận lệnh `Up`, `Down`, `Left`, `Right`, `Confirm`, `Back`, `Pause` và báo màn hình hiện tại, mục đang chọn, việc cần làm (bắt đầu trận với luật gì, đối thủ gì; thoát game…).

| Màn hình | Mục | Ghi chú |
|---|---|---|
| **Tiêu đề** | — | Chữ `GAME PK` to, dòng nhấp nháy `PRESS ANY BUTTON`. Bấm phím bất kỳ thì sang Menu chính |
| **Menu chính** | `VERSUS CPU`, `VERSUS PLAYER`, `TRAINING`, `CONTROLS`, `SETTINGS`, `QUIT` | Lên/xuống chọn, xoay vòng ở hai đầu. `Back` về Tiêu đề |
| **Chọn mức máy** | `EASY`, `NORMAL`, `HARD` | Mặc định đang chọn `NORMAL`. Chọn xong thì vào trận `Versus` với máy mức đó |
| **Trận đấu** | — | `VERSUS PLAYER`: người 2 là người. `TRAINING`: luật `Training` với hình nộm |
| **Tạm dừng** | `RESUME`, `RESTART`, `CONTROLS`, `MAIN MENU` | `Pause` (Esc hoặc nút Start) mở ra và đóng lại. `Back` cũng là `RESUME` |
| **Kết quả** | `REMATCH`, `MAIN MENU` | Hiện khi trận sang `MatchEnd`: `PLAYER 1 WINS` / `PLAYER 2 WINS` / `DRAW`, tỉ số hiệp. Chế độ `VERSUS CPU` thì ghi `YOU WIN` / `YOU LOSE` |
| **Điều khiển** | — | Bảng phím (mục 3). `Back` về màn trước đó (Menu chính hoặc Tạm dừng) |
| **Cài đặt** | Âm lượng tổng, hiệu ứng, giọng đọc (0–10); Rung màn hình (bật/tắt); Toàn màn hình (bật/tắt) | Trái/phải đổi giá trị. `Back` về Menu chính và lưu |
| **Thoát** | — | Hỏi `QUIT GAME?` `YES` / `NO`. Mặc định chọn `NO` |

- `GameFlow` lưu màn hình trước đó để `Back` đúng chỗ.
- **Không đụng `GamePK.Combat`.** Lúc tạm dừng, `MatchRunner` ngừng gọi `Match.Tick`. Khi trận sang `MatchEnd`, `MatchRunner` cũng ngừng gọi `Tick` và hiện màn Kết quả. Như vậy nút J dùng để chọn trong menu không lọt vào luật "bấm để đấu lại" của `Combat`. `REMATCH` gọi đặt lại trận như F5.
- Cài đặt lưu bằng `PlayerPrefs` ở `GamePK.Runtime`, qua một interface để `GamePK.Flow` test được bằng bản giả.

### 2. Điều khiển menu (`GamePK.Runtime`)

- **Bàn phím:** W/S hoặc ↑/↓ để chọn, A/D hoặc ←/→ để đổi giá trị. Xác nhận: J hoặc Enter. Quay lại: K hoặc Backspace. Tạm dừng: Esc.
- **Tay cầm:** D-pad hoặc cần trái; A xác nhận, B quay lại, Start tạm dừng.
- Cả người 1 lẫn người 2 đều điều khiển được menu.
- Giữ hướng thì tự nhảy mục sau 0,4 giây, rồi cứ 0,1 giây một mục.
- Chuột: không bắt buộc.

### 3. Giao diện (UI Toolkit)

- Một scene mới `Menu.unity` do script Editor dựng (như `ArenaSceneBuilder`), là scene đầu tiên trong build; `Arena.unity` là scene thứ hai. `BuildScript` build cả hai.
- Màn Tạm dừng và Kết quả là lớp phủ trong `Arena.unity`, nền tối mờ, trận phía sau đứng yên.
- Mục đang chọn: chữ to hơn, màu nổi, có dấu `>` phía trước.
- Chuyển màn: mờ dần 0,2 giây.
- Âm thanh menu (di chuyển, chọn, quay lại) từ gói Kenney *UI Audio* (CC0), ghi `CREDITS.md`.
- Màn **Điều khiển** liệt kê đủ:
  - phím người 1, người 2 (bàn phím) và tay cầm cho: đi, nhảy, ngồi, Nhẹ / Vừa / Mạnh, Đặc biệt, Tuyệt kỹ, Ném, Đỡ;
  - lệnh chiêu: `U`, `→ + U`, `↓ + U`, `I`;
  - dòng nhỏ "Phím gỡ lỗi: F1–F9" và mô tả ngắn từng phím.
- Chữ tiếng Anh không dấu như trước. Riêng màn Điều khiển được viết tên chiêu bằng tiếng Anh (`Fireball`, `Rush`, `Anti-air`, `Super`).

### 4. Phím F

Giữ nguyên F1–F9 trong trận để gỡ lỗi. F6 (đổi `Versus`/`Training`) và F9 (đổi đối thủ) vẫn hoạt động; màn Kết quả và nhãn đối thủ phải đúng theo lựa chọn mới.

### 5. Test EditMode (cho `GameFlow`)

1. Tiêu đề: `Confirm` hay bất kỳ lệnh nào thì sang Menu chính, mục đang chọn là `VERSUS CPU`.
2. Menu chính: `Down` 6 lần thì quay về `VERSUS CPU` (xoay vòng). `Up` từ `VERSUS CPU` thì sang `QUIT`.
3. `VERSUS CPU` → Chọn mức máy (đang chọn `NORMAL`) → `Down`, `Confirm`: báo bắt đầu trận `Versus` với máy `HARD`.
4. `Back` ở Chọn mức máy thì về Menu chính, mục đang chọn vẫn là `VERSUS CPU`.
5. `VERSUS PLAYER`: báo bắt đầu trận `Versus`, người 2 là người. `TRAINING`: báo bắt đầu trận `Training`.
6. Trong trận: `Pause` mở Tạm dừng; `Pause` lần nữa hoặc `Back` thì đóng. `RESTART` báo đặt lại trận. `MAIN MENU` về Menu chính.
7. Tạm dừng → `CONTROLS` → `Back` thì về Tạm dừng (không về Menu chính).
8. Trận báo kết thúc (người 1 thắng, chế độ `VERSUS CPU`): màn Kết quả, chữ `YOU WIN`. `REMATCH` báo đặt lại trận. `MAIN MENU` về Menu chính.
9. Cài đặt: âm lượng không xuống dưới 0, không vượt 10. `Back` thì lưu qua interface; mở lại game (`GameFlow` mới với cùng bản lưu giả) thì giá trị còn nguyên.
10. Thoát: `QUIT` → hỏi, mặc định `NO`. `Confirm` thì không thoát, quay về Menu chính. Chọn `YES` thì báo thoát game.
11. Trong lúc Tạm dừng hay Kết quả, `GameFlow` báo trận **không được chạy tick**.

Mọi test cũ (173) phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Chọn nhân vật (mới có 1 nhân vật), tên game thật, logo, nhạc nền, đổi phím, chế độ cốt truyện, online.

## Điều kiện đạt

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 11 test ở mục 5
- [ ] `GamePK.Flow` không tham chiếu `UnityEngine`, không dùng số thực
- [ ] `GamePK.Combat` không bị sửa (`git diff` thư mục `Combat/` trống)
- [ ] `MatchRunner.cs` ≤ 250 dòng; các luật kỹ thuật cũ vẫn đúng
- [ ] Build `BuildScript.BuildWindows` ra game mở lên ở màn Tiêu đề: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Mở game, chỉ dùng tay cầm (hoặc chỉ bàn phím), không dùng phím F: vào đấu máy Khó, tạm dừng, đấu lại, về menu, đổi âm lượng, thoát game
- [ ] **(chủ dự án)** Màn Điều khiển đủ để một người lạ biết cách chơi

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Exit code build:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
