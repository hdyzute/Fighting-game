# TASK-005: Cảm giác đánh, gói 1

Giai đoạn 2 (phần 2/5). Trạng thái: **chờ làm**.

## Mục tiêu

Đánh trúng phải thấy "đã tay" ngay trên capsule: tia lửa, vòng sáng, rung camera, bẹp người, kiếm vung có vệt chém, tiếng đánh. K.O. có đứng hình dài rồi hất văng người thua.

Thiết kế chi tiết và nguồn tham khảo: [docs/HIEU_UNG.md](../HIEU_UNG.md). Đọc file đó trước.

Giai đoạn 2 giờ có 5 phiếu: 004 đòn đứng (xong), **005 cảm giác đánh**, 006 đỡ đòn, 007 hiệp đấu, 008 đòn ngồi/nhảy và combo.

## Việc cần làm

### 0. Commit tài liệu

Commit riêng các file tài liệu Claude vừa sửa trước khi sửa code: `KE_HOACH.md`, `docs/HIEU_UNG.md`, `docs/tasks/TASK-004.md`, `docs/tasks/TASK-005.md`.

### 1. Sự kiện trận đấu (`GamePK.Combat`)

- `CombatEventType`: `AttackStarted`, `Hit`, `KO`, `JumpStarted`, `Landed`.
- `CombatEvent` (struct): `Type`, `Player` (người làm), `Target` (người bị đánh, nếu có), `Strength` (Nhẹ/Vừa/Mạnh, nếu có), `X`, `Y` (điểm xảy ra), `Tick`.
- `Match.Events`: danh sách chỉ đọc các sự kiện **của lần gọi `Tick` gần nhất**, xóa đầu mỗi lần gọi. **Không** nằm trong `MatchState` (đây là đầu ra cho phần hiển thị, không phải trạng thái).
- **Điểm trúng:** tâm phần giao nhau giữa hitbox và hurtbox (chia nguyên).
- Trong lúc đứng hình không phát sự kiện nào.
- `Landed`: phát khi chạm đất sau nhảy, sau `AirHitstun` và sau khi bị hất văng lúc K.O.

### 2. K.O. đứng hình rồi hất văng (`GamePK.Combat`)

Thêm vào `CombatConfig`:

| Hằng số | Giá trị |
|---|---|
| `KoHitstop` | 40 (thay cho hitstop của đòn ra K.O.) |
| `KoLaunchVelX` | 70 (ra xa người đánh) |
| `KoLaunchVelY` | 140 |

- Đòn ra K.O. → đứng hình 40 tick → người thua chuyển sang `KoLaunched`, bay theo vận tốc trên, rơi theo trọng lực, vẫn bị giới hạn sàn → chạm đất thì sang `KnockedDown` và nằm yên.
- Người thắng đứng yên, không nhận input (như cũ).
- **Sửa test K.O. cũ** (`KO_DefenderAt300HealthHitByLight...`): X của người **thắng** không đổi; X của người **thua** thay đổi vì bị hất văng. Đây là thay đổi thiết kế có chủ đích, không phải nới lỏng test.

### 3. Hiển thị (`GamePK.Runtime`)

`MatchRunner` đã dài, nên phần này đặt ở các component riêng, ví dụ `HitEffects`, `CameraShake`, `SwordVisual`, `SwordTrail`, `CombatAudio`. `MatchRunner` đọc `Match.Events` **sau mỗi lần gọi `Tick`** (một `Update` có thể chạy nhiều tick) rồi chuyển cho các component này.

Số cho từng độ mạnh lấy theo bảng mục 6 của `HIEU_UNG.md`, đặt trong **một** ScriptableObject `FeelSettings` (tạo bằng script Editor, đã có thì không ghi đè) để chủ dự án chỉnh trong Inspector.

1. **Tia lửa:** hạt bắn ra ở điểm trúng, toả hình nón khoảng 60° theo hướng đòn, sống 0,15–0,3 giây, màu trắng vàng, cộng sáng (additive). Số hạt theo độ mạnh.
2. **Vòng sáng:** một vòng tròn loé ra ở điểm trúng, to từ 0 đến đường kính theo độ mạnh trong khoảng 0,08 giây rồi mờ đi.
3. **Rung camera:** lệch ngẫu nhiên theo biên độ của độ mạnh, giảm dần về 0 trong đúng thời gian đứng hình. Rung bằng một offset riêng, không phá việc camera đi theo hai người. Phím **F2** bật/tắt rung (cho người dễ chóng mặt).
4. **Bẹp và giãn:** người bị đánh bẹp ngang theo % của độ mạnh trong lúc đứng hình, rồi bật về trong 0,1 giây. Người đánh giãn nhẹ về phía trước trong các tick active.
5. **Kiếm que:** mỗi capsule cầm một khối hộp mảnh dài khoảng 0,9 m ở ngang tay. Góc kiếm tính từ `Action`, `CurrentMove`, `ActionTick` của trạng thái (không dùng thời gian thực):
   - Startup: kéo kiếm ra sau (báo trước).
   - Active: vung qua cung khoảng 150°, chia đều cho các tick active.
   - Recovery: theo đà rồi về tư thế thủ.
   - Thay cho "tay đánh" của TASK-004. Khung F1 vẫn giữ nguyên.
6. **Vệt chém:** làm đúng bước 1–4 của video kiếm (mục 3 trong `HIEU_UNG.md`):
   - Mỗi khung hình lưu cặp điểm (mũi kiếm, điểm cách chuôi 25% chiều dài).
   - Tự dựng `Mesh` dải tam giác từ 8 cặp điểm gần nhất. Không dùng `TrailRenderer`.
   - Độ trong suốt 0 ở đầu cũ nhất, 0,9 ở mũi.
   - Chỉ hiện trong các tick active và 4 tick sau đó.
   - Màu theo người chơi: người 1 xanh, người 2 đỏ. Bề dày theo độ mạnh.
7. **Bụi:** một đám bụi nhỏ ở chân khi `JumpStarted` và `Landed`; đám to hơn khi người thua K.O. chạm đất.
8. **K.O. chậm:** sau khi đứng hình K.O. xong, cho logic chạy chậm ×0,3 trong 1 giây thời gian thực (nhân `dt` trước khi đưa vào `TickClock`), rồi về bình thường. Rung camera mức K.O.
9. **Âm thanh:** `CombatAudio` phát tiếng vung đòn khi `AttackStarted`, tiếng trúng theo độ mạnh khi `Hit`, tiếng K.O.
   - Mỗi loại 2–3 mẫu xoay vòng, cao độ ngẫu nhiên 0,95–1,05.
   - Dùng gói CC0 của Kenney (kenney.nl). Ghi nguồn, giấy phép vào `Art/Audio/CREDITS.md`. Không dùng âm thanh không rõ giấy phép.
   - Chưa gán file thì im lặng, không báo lỗi.
10. **F3:** bật/tắt chạy chậm ×0,25 để xem kỹ hiệu ứng.
11. Mọi hiệu ứng tạo nhiều lần (tia lửa, vòng sáng, bụi) phải dùng lại đối tượng (pool), không `Instantiate`/`Destroy` mỗi cú đánh.

### 4. Test EditMode

1. Đòn nhẹ trúng: đúng 1 sự kiện `Hit` ở tick trúng, `Strength` là Nhẹ, điểm trúng đúng tâm phần giao nhau (tự tính trong test).
2. Đổi đòn: 2 sự kiện `Hit` trong cùng một tick.
3. Trong 7 tick đứng hình sau đó: không có sự kiện nào.
4. `AttackStarted` có ở tick đầu của đòn, không có ở các tick sau.
5. `JumpStarted` và `Landed` của một lần nhảy, mỗi cái đúng 1 lần.
6. K.O.: có sự kiện `KO`; đứng hình đúng 40 tick; sau đó người thua có Y > 0 và X dịch ra xa người thắng; cuối cùng chạm đất, `KnockedDown`, có sự kiện `Landed`.
7. Test K.O. cũ đã sửa theo mục 2.
8. Tất định: dãy input 600 tick seed 12345, chạy hai lần, **danh sách sự kiện** của từng tick cũng giống nhau.

## Không làm trong phiếu này

Shader vệt chém có mặt nạ (bước 5), model, animation, đỡ đòn, hiệp đấu, chiêu đặc biệt, hiệu ứng súng và phép băng.

## Điều kiện đạt

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ test ở mục 4
- [ ] Hiệu ứng không làm thay đổi logic: không file nào trong `Combat/` tham chiếu phần hiển thị
- [ ] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ)
- [ ] File âm thanh có nguồn và giấy phép trong `CREDITS.md`
- [ ] `git status` sạch ngay trước khi viết báo cáo
- [ ] **(chủ dự án)** Mở video cú đấm và video kiếm cạnh game. Cú trúng của mình có đủ 5 lớp: chớp, tiếng, tia lửa, văng lùi, rung + đứng hình
- [ ] **(chủ dự án)** Nhìn vào là phân biệt được đòn nhẹ, vừa, mạnh mà không cần xem thanh máu
- [ ] **(chủ dự án)** Kiếm vung có vệt chém mờ dần ở đuôi; thấy được kiếm kéo ra sau trước khi chém
- [ ] **(chủ dự án)** K.O.: đứng hình, chậm lại, người thua bị hất văng
- [ ] **(chủ dự án)** Không bị chóng mặt hay rối mắt; F2 tắt được rung

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
