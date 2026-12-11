# TASK-011: Phòng tập

Giữa giai đoạn 2 và 3. Trạng thái: **chờ làm**.

## Mục tiêu

Giai đoạn 2 chỉ đạt khi chủ dự án **chơi thử và thấy vui**. Chơi một mình thì người 2 đứng im, không thử được đỡ, gỡ ném hay combo thật. Phiếu này làm **phòng tập** như Street Fighter:

- **Hình nộm** (người 2 do máy điều khiển) biết đứng, ngồi, nhảy và đỡ theo chế độ chọn được; biết gỡ ném.
- **Hồi máu** sau mỗi combo.
- **Số liệu** trên màn hình: lợi thế khung hình của lần chạm vừa rồi, và dãy phím vừa bấm.

Phòng tập cũng sẽ dùng suốt giai đoạn 3 để chỉnh chiêu của nhân vật thật.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-010.md`, `docs/tasks/TASK-011.md`, `docs/CHOI_THU_GD2.md`.
2. **Tách `Match.cs`** (394 dòng, sát giới hạn): đưa phần cập nhật từng người (`UpdateActionAndVelocity`, `UpdateGroundedAction`, `IntegrateMovement` và hàm phụ của chúng) sang file riêng, ví dụ `FighterUpdate.cs`. Hết phiếu, `Match.cs` không quá 250 dòng. Commit riêng việc tách, chạy test trước khi commit.

### 1. Hình nộm (`GamePK.Combat`)

`DummyController`: class C# thuần, mỗi tick nhận `MatchState` (và luật, chế độ) rồi trả về `FrameInput` cho người 2. Nhờ vậy test được và vẫn tất định. Chỉ hoạt động khi luật là `Training`.

**Chế độ (`DummyMode`):**

| Chế độ | Hình nộm làm gì |
|---|---|
| `Off` | Người 2 do người chơi điều khiển như cũ |
| `Stand` | Không bấm gì (mặc định khi vào `Training`) |
| `Crouch` | Giữ xuống |
| `Jump` | Giữ lên (nhảy liên tục) |
| `StandBlock` | Giữ lùi |
| `CrouchBlock` | Giữ xuống-lùi |
| `BlockAll` | Đỡ đúng mọi đòn (xem dưới) |
| `BlockAfterFirstHit` | Đứng yên đến khi bị trúng một đòn, rồi đỡ như `BlockAll`. Về trạng thái tự do đủ 60 tick liền mà không bị chạm thì lại đứng yên |
| `RandomBlock` | Mỗi đòn của người 1, có 50% đỡ như `BlockAll`, 50% đứng yên |

**`BlockAll`:**
- Chỉ giữ hướng đỡ khi người 1 đang ra đòn (`Attacking`) hoặc mình đang `Blockstun`. Lúc khác không bấm gì, để hình nộm không tự đi lùi.
- Hướng lùi tính theo vị trí X của người 1, như luật cross-up của TASK-008.
- Đòn `Low` thì đỡ ngồi. Đòn `High` thì đỡ đứng. Đòn `Mid` thì đỡ đứng.
- Đang bị khựng (`Hitstun`) thì không đỡ được: combo thật vẫn trúng hết. Đây chính là cách kiểm tra một chuỗi đòn có phải combo thật không.

**`RandomBlock`:** quyết định một lần lúc người 1 bắt đầu mỗi đòn. Dùng bộ sinh số ngẫu nhiên số nguyên có hạt giống lưu trong trạng thái (không dùng `System.Random` hay `UnityEngine.Random`), để `Clone()` và chạy lại cho cùng kết quả.

**Gỡ ném (`DummyTech`):** `Off` hoặc `On`. `On` thì bị bắt ném là bấm Nhẹ + Vừa ở tick thứ 3 của hoạt cảnh.

Trạng thái của hình nộm (chế độ, đếm 60 tick, hạt giống ngẫu nhiên…) phải nằm trong `MatchState` hoặc class được `Clone()` sao chép, để kiểm tra tất định.

### 2. Hồi máu (chỉ `Training`)

Khi cả hai đã tự do (không `Hitstun`, `Blockstun`, `KnockedDown`, `Thrown`, `Throwing`) đủ 60 tick liền thì máu cả hai về `MaxHealth`. K.O. trong `Training` thì sau khi người thua nằm xuống 60 tick, đấu lại từ đầu với đủ máu, thay vì dừng hẳn. Luật `Versus` không đổi gì.

### 3. Số liệu khung hình (`GamePK.Combat`, chỉ đọc trạng thái)

`FrameAdvantageTracker`: class C# thuần, mỗi tick đọc `MatchState` và sự kiện, ghi lại lần chạm gần nhất:

- **Startup:** số tick từ `AttackStarted` đến `Hit` hoặc `Blocked` của đòn đó.
- **Lợi thế:** khi cả hai cùng tự do lại, lợi thế = tick người bị đánh tự do − tick người đánh tự do (dương là người đánh lợi).
- Kèm loại chạm: `HIT`, `BLOCK`, `THROW`.

Class này **không** được sửa `MatchState`. Nó chỉ quan sát, giống giao diện.

### 4. Giao diện phòng tập (`GamePK.Runtime`, UI Toolkit)

Chỉ hiện khi luật là `Training`:

1. **Bảng nhỏ góc trên trái:** `DUMMY: BLOCK ALL`, `TECH: OFF`, và dòng phím tắt `F6 Mode  F7 Dummy  F8 Tech  F5 Reset`.
2. **Số liệu:** `Startup 4  |  +4 on HIT` (hoặc `-2 on BLOCK`). Số dương màu xanh, âm màu đỏ, 0 màu trắng.
3. **Dãy phím người 1:** 12 lần đổi phím gần nhất, mỗi dòng gồm hướng (mũi tên hoặc số kiểu bàn phím số, 5 là đứng yên) và nút (`L M H`). Hiện dọc bên trái màn hình, dòng mới nhất ở trên.
4. Chữ tiếng Anh không dấu như các phiếu trước.

**Phím:** F7 đổi vòng các chế độ hình nộm, F8 bật/tắt gỡ ném. Bấm F6 vào `Training` thì hình nộm ở `Stand`.

### 5. Test EditMode

1. `Stand`: 300 tick không bấm gì, X không đổi. `Crouch`: hurtbox cao 1100. `Jump`: nhảy liên tục như test giữ lên của TASK-003.
2. `StandBlock`: đỡ được Nhẹ đứng. `CrouchBlock`: đỡ được Ngồi Nhẹ, bị trúng Không Vừa.
3. `BlockAll`: đỡ đúng Ngồi Nhẹ (đỡ ngồi), Không Vừa (đỡ đứng), Vừa đứng. Khi người 1 không ra đòn trong 120 tick, X của hình nộm không đổi.
4. `BlockAll` đỡ được cross-up Không Vừa (dựng như test 10 của TASK-008).
5. `BlockAll` với combo Nhẹ → Vừa → Mạnh (cách 600): cả 3 đòn trúng. Còn Nhẹ, đợi người 1 tự do, rồi Vừa: Vừa bị đỡ.
6. `BlockAfterFirstHit`: Nhẹ đầu tiên trúng; Vừa ra sau khi cả hai tự do thì bị đỡ; đứng yên 60 tick không chạm thì Nhẹ tiếp theo lại trúng.
7. `RandomBlock`: 100 đòn Nhẹ cách quãng, số lần đỡ trong khoảng 30 đến 70. Chạy lại cùng hạt giống ra đúng cùng dãy đỡ/không đỡ.
8. `DummyTech = On`: bị ném thì gỡ, có sự kiện `ThrowTech`. `Off`: bị ném mất 1200.
9. **Hồi máu:** `Training`, Nhẹ trúng, 60 tick sau khi cả hai tự do thì máu về 10000; ở tick thứ 59 vẫn chưa hồi. `Versus`: không hồi.
10. **K.O. trong `Training`:** sau khi người thua nằm 60 tick thì đấu lại, đủ máu, vị trí ban đầu.
11. `FrameAdvantageTracker`: Nhẹ đứng trúng ra `Startup 4`, `+4`, `HIT`; Vừa đứng bị đỡ ra `Startup 7`, `-2`, `BLOCK`; Ngồi Mạnh bị đỡ ra `-8`; ném trúng ra `+20`, `THROW`. Tracker không đổi `MatchState` (so trạng thái có và không có tracker: giống nhau).
12. Tất định: 3000 tick, người 1 bấm ngẫu nhiên (seed 12345), người 2 là hình nộm `RandomBlock` với `DummyTech = On`, chạy hai lần: trạng thái và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra.

## Không làm trong phiếu này

Hình nộm đánh trả, ghi lại rồi phát lại động tác, menu tạm dừng, đấu với máy thật (AI), nhân vật thật.

## Điều kiện đạt

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 12 test ở mục 5
- [ ] `Match.cs` không quá 250 dòng; `MatchRunner.cs` không quá 250 dòng
- [ ] `DummyController` và `FrameAdvantageTracker` ở `GamePK.Combat`, không dùng số thực hay `UnityEngine`
- [ ] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** F6 vào phòng tập, F7 chọn `BLOCK ALL`: đánh Nhẹ → Vừa → Mạnh sát người vẫn trúng hết, đánh lẻ thì bị đỡ
- [ ] **(chủ dự án)** Số liệu lợi thế hiện đúng sau mỗi lần chạm
- [ ] **(chủ dự án)** Làm hết danh sách trong `docs/CHOI_THU_GD2.md`

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Exit code build:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
