# TASK-002: Đọc phím, đi bộ, quay mặt, không đi xuyên nhau

Giai đoạn 1 (phần 1/2). Trạng thái: **chờ làm**.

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

- [ ] 3 commit dọn dẹp ở mục 0 đã có
- [ ] Danh sách build chỉ có `Arena.unity`
- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 10 test mới ở mục 6
- [ ] Thư mục `Combat/` không có `using UnityEngine`, không có `float`, không có `double` ngoài `TickClock`
- [ ] Không có `set` công khai trong `MatchState` và `FighterState`
- [ ] Thư mục `Runtime/` không có `UnityEngine.Input.` (Input cũ)
- [ ] `git status` sạch **ngay trước khi** viết báo cáo
- [ ] **(chủ dự án)** Bấm Play: hai người đi qua lại bằng bàn phím, đi lùi chậm hơn đi tới, không xuyên nhau, không ra khỏi sàn, camera đi theo không giật
- [ ] **(chủ dự án)** Hai người bấm cùng lúc nhiều phím không bị mất phím (nếu bị thì ghi lại tổ hợp phím)

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
