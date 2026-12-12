# TASK-015: Màn hình tiêu đề, menu, tạm dừng, kết quả

Giai đoạn 4 (thành game), phần không phụ thuộc chủ đề nhân vật. Trạng thái: **đạt** (Claude nghiệm thu 12/12/2026).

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

- [x] Test EditMode: exit code 0, tất cả đạt, có đủ 11 test ở mục 5
- [x] `GamePK.Flow` không tham chiếu `UnityEngine`, không dùng số thực
- [x] `GamePK.Combat` không bị sửa (`git diff` thư mục `Combat/` trống)
- [x] `MatchRunner.cs` ≤ 250 dòng; các luật kỹ thuật cũ vẫn đúng
- [x] Build `BuildScript.BuildWindows` ra game mở lên ở màn Tiêu đề: ghi exit code
- [x] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Mở game, chỉ dùng tay cầm (hoặc chỉ bàn phím), không dùng phím F: vào đấu máy Khó, tạm dừng, đấu lại, về menu, đổi âm lượng, thoát game
- [ ] **(chủ dự án)** Màn Điều khiển đủ để một người lạ biết cách chơi

---

## Báo cáo (Antigravity điền)

**Đã làm:**
- Commit riêng cập nhật tài liệu `KE_HOACH.md`, `docs/tasks/TASK-014.md`, `docs/tasks/TASK-015.md` (`24f0531`).
- Tạo assembly mới `GamePK.Flow` (`noEngineReferences: true`, thuần C# không số thực): `FlowEnums.cs`, `GameSettingsData.cs`, `ISettingsStorage.cs`, `FlowTypes.cs`, `GameFlow.cs` quản lý đủ 9 màn hình (`Title`, `MainMenu`, `CpuSelect`, `Playing`, `Pause`, `Results`, `Controls`, `Settings`, `QuitConfirm`), lưu màn hình trước để `Back` đúng chỗ, và báo `ShouldTickMatch`.
- Cập nhật `GamePK.Runtime.asmdef`, `GamePK.Editor.asmdef`, `GamePK.Tests.EditMode.asmdef` tham chiếu `GamePK.Flow`.
- Thêm lớp Runtime: `MenuInputReader.cs` (bàn phím P1/P2 + mọi tay cầm, lặp hướng sau 0,4 giây mỗi 0,1 giây), `PlayerPrefsSettingsStorage.cs`, `GameSession.cs`, `MenuAudioPlayer.cs`, `ControlsViewBuilder.cs`, `MenuController.cs`, `ArenaMenuOverlay.cs`.
- Nối âm lượng SFX/Voice (`CombatAudio.SetVolumes`), bật/tắt rung màn hình (`CameraShake.SetEnabled`), chọn mức máy từ menu (`MatchOpponentManager.SetMode`), đồng bộ F6/F9 với `GameFlow`, ngừng gọi `Match.Tick` khi Tạm dừng / Kết quả và tắt phụ đề cũ ở `MatchHud` lúc `MatchWon`. Giữ `MatchRunner.cs` gọn ở `244` dòng.
- Dựng giao diện UI Toolkit (`MenuUi.uxml`/`.uss`, `ArenaOverlay.uxml`/`.uss`), hiệu ứng mờ chuyển màn 0,2 giây, thêm 3 âm thanh Kenney *UI Audio* (CC0: `rollover2.wav`, `click1.wav`, `switch10.wav`) và cập nhật `game/Assets/_Game/Art/Audio/CREDITS.md`.
- Viết `MenuSceneBuilder.cs`, cập nhật `ArenaSceneBuilder.cs` và `BuildScript.cs` dựng cả `Menu.unity` (scene 0) và `Arena.unity` (scene 1), đồng bộ `EditorBuildSettings.asset`.
- Viết đủ 11 test EditMode trong `GameFlowTests.cs` (`39208c9`).

**Kết quả từng điều kiện đạt:**
- Test EditMode: **Đạt** (exit code `0`, `184/184` đạt, có đủ 11 test `GameFlowTests`).
- `GamePK.Flow` thuần C#: **Đạt** (`noEngineReferences: true`, `0` tham chiếu `UnityEngine`, `0` từ khóa `float`/`double`/`decimal`).
- `GamePK.Combat` không bị sửa: **Đạt** (`git diff game/Assets/_Game/Scripts/Combat/` trống, `0` dòng thay đổi).
- `MatchRunner.cs` ≤ 250 dòng và luật kỹ thuật cũ: **Đạt** (`MatchRunner.cs`: `244` dòng; `Match.cs`: `199` dòng; `FighterUpdate.cs`: `251` dòng; không dùng `UnityEngine.Input.`/`TrailRenderer`/`Rigidbody`; không viết dồn nhiều lệnh lên một dòng).
- Build `BuildScript.BuildWindows` mở ở màn Tiêu đề: **Đạt** (exit code `0`, `EditorBuildSettings.asset` và `BuildScript` đặt `Menu.unity` là scene 0 và `Arena.unity` là scene 1).
- `git status` sạch ngay trước khi viết báo cáo: **Đạt** (`nothing to commit, working tree clean` tại commit `39208c9`).

**Exit code và số test:** Exit code `0` — `184/184` test EditMode đạt (`0` lỗi; gồm `173` test cũ + `11` test mới trong `GameFlowTests.cs`).

**Exit code build:** `0` (`GamePK.EditorTools.BuildScript.BuildWindows`, `[BuildScript] Built Windows player successfully at C:\Dev\GamePK\game\Builds/GamePK.exe (106368177 bytes)`, `GamePK.Flow.dll` & `GamePK.Runtime.dll` mới biên dịch).

**Kết quả `git status` lúc viết báo cáo:**
`On branch master`
`nothing to commit, working tree clean` (tại commit `39208c9`).

**Vấn đề hoặc đề xuất:** Không có lỗi chặn. Còn 2 mục `**(chủ dự án)**` chờ chủ dự án tự kiểm tra trên bản build `C:\Dev\GamePK\game\Builds\GamePK.exe` vừa xuất.

---

## Nghiệm thu (Claude, 12/12/2026)

**Đạt.** Claude nghiệm thu cùng lúc với TASK-016, đo trên commit `a51f854`:
- Chạy lại toàn bộ test EditMode: exit code 0, 188/188 đạt (trong đó có 11 test `GameFlowTests` của phiếu này), 0 lỗi, 0 cảnh báo biên dịch.
- `GamePK.Combat` và `GamePK.Flow` không dùng `UnityEngine`, `float`, `double` hay `System.Random`.
- Mở bản build bằng tay: màn tiêu đề → Enter → menu chính 6 mục → VERSUS CPU → chọn độ khó → vào trận. Esc mở menu tạm dừng. Mọi thứ đúng phiếu.
- Menu đang dùng chữ trắng trên khung tối, chưa có hình nền. Phần trang trí menu để sau, khi có ảnh nhân vật.
