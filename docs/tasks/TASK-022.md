# TASK-022: Sửa Lăng Sương trong trận (hướng người, kiếm chém trúng, kiếm mới)

Giai đoạn 3: nhân vật A. Trạng thái: **chờ làm**. Làm tiếp sau [TASK-021](TASK-021.md) (chưa đạt, xem phần "Kiểm tra lại của PM" cuối phiếu đó).

## Vì sao có phiếu này

TASK-021 đưa `LangSuong.vrm` vào game được, nhưng PM chạy `-chupanh` trên bản build và thấy 5 lỗi:

1. Đúng khung đòn có hiệu lực (`08_hitbox`), **kiếm chĩa thẳng xuống sàn**, không qua hộp đỏ.
2. Lăng Sương **quay lưng về camera**, trong khi Y Bot quay mặt trước 3/4. Hồ sơ đang chữa bằng `Yaw = 105°`.
3. `11_can_canh` không thấy mặt.
4. Có **mảng màu hồng tím** (lỗi shader) ở đầu khóa kéo quần và mũi giày.
5. Có khung giật 40 ms (thỉnh thoảng mới bị, quá giới hạn 25 ms).

Ngoài ra kiếm hiện tại là khối hộp dẹt. Lăng Sương là kiếm tu, kiếm phải đẹp.

**`GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi. 5 mã băm dấu vân tay giữ nguyên.**

## Việc cần làm

### 1. Tìm nguyên nhân hướng người trước, rồi mới sửa kiếm

- So sánh hướng mặc định của model VRM 1.0 (UniVRM `Vrm10` đưa model nhìn về +Z) với Y Bot sau khi gắn animation Mixamo qua Humanoid. Ghi vào báo cáo: góc quay gốc của từng model, góc `Yaw` đang dùng, và lý do.
- Sửa để Lăng Sương **quay cùng hướng với Y Bot** khi đứng cùng phía: cả hai đứng thủ đều thấy mặt trước 3/4 khi nhìn từ camera. Cách sửa phải nằm ở **một chỗ**, trong `FighterVisualBuilder` hoặc hồ sơ, ví dụ một trường "góc quay gốc của model". Không vá rải rác trong từng animation.
- Không được dùng `Yaw` để bù hướng kiếm. Hướng người và hướng kiếm là hai việc riêng.

### 2. Kiếm đi theo tay

- Xác định trục xương `RightHand` của VRoid so với Y Bot: trục nào chạy dọc ngón tay, trục nào vuông góc lòng bàn tay. Đặt vị trí và góc gắn kiếm trong `LangSuong.asset` để chuôi nằm trong nắm tay và **lưỡi kéo dài theo hướng ngón tay khép lại**, giống Y Bot.
- Thêm test EditMode: dựng P1 Lăng Sương ở tư thế đứng thủ và tư thế đúng khung `ActiveStartTick` của đòn `Heavy`. Hướng lưỡi kiếm (vector từ chuôi tới mũi) lệch **không quá 25°** so với hướng tương ứng của Y Bot ở cùng khung.
- Chạy lại `ImpactTimeProfileMeasurer.MeasureLangSuongProfile()` sau khi sửa. Mục tiêu: mọi đòn mặt đất lệch **≤ 4 khung** so với số hiện tại. Nếu vẫn lệch nhiều hơn, ghi bảng vào báo cáo để PM quyết. **Không tự sửa `Data/Moves/` hay `AnimationBinding`.**

### 3. Sửa mảng hồng tím

- Tìm mesh hoặc vật liệu nào đang hiện màu hồng tím (khóa kéo quần, mũi giày). Ghi tên vào báo cáo.
- Sửa trong `VrmMaterialConverter` để **mọi** renderer của model (kể cả mesh phụ, sub-mesh thứ hai) đều dùng shader của mình. Thêm vào test có sẵn của TASK-021: duyệt tất cả `Renderer` của P1, mọi vật liệu đều có shader hợp lệ, không có shader lỗi hoặc `Hidden/InternalErrorShader`.

### 4. Kiếm mới cho Lăng Sương

Thay khối hộp bằng kiếm thẳng Trung Hoa (jian), dựng bằng mesh sinh trong code (giống cách làm đài đấu) hoặc một file `.fbx` tự làm. Theo ảnh `docs/nhan_vat/anh/kiem_tu_03_kiem.png`:

- **Lưỡi:** thẳng, hai cạnh, mảnh. Rộng khoảng 3,5 cm, dày ở sống khoảng 0,8 cm, mũi nhọn. Có gờ sống giữa (mặt cắt hình thoi dẹt). Màu thép sáng hơi xanh.
- **Chắn kiếm:** nhỏ, hình bông tuyết hoặc hình thoi cách điệu, rộng không quá 9 cm, màu bạc.
- **Chuôi:** dài khoảng 20 cm, quấn màu xanh đậm. **Núm chuôi** tròn nhỏ màu bạc. Có thể thêm **tua kiếm** xanh băng ở đuôi, nhưng chỉ khi tua bay theo spring bone hoặc có chuyển động đơn giản. Tua cứng đơ thì bỏ.
- **Tổng dài:** giữ đúng độ dài kiếm hiện tại để không đổi cảm giác tầm đánh (tầm đánh thật nằm ở `Combat/`, không đổi).
- Có viền đen giống nhân vật, chỉ nháy sáng bằng `MaterialPropertyBlock`, vệt kiếm (`SwordTrail`) vẫn bám theo mũi kiếm.
- Y Bot P2 giữ kiếm cũ, để so sánh.

### 5. Khung giật

- Tìm khung chậm nhất (40 ms ở `02_dung_thu`, 51 ms ở `03_chem_manh` khi máy bận). Nghi ngờ: shader của Lăng Sương biên dịch lần đầu, spring bone khởi tạo trễ, hoặc tải texture lần đầu. Làm nóng trước (prewarm) trong lúc màn tải hoặc lúc đếm ngược hiệp, giống cách TASK-018 làm với hiệu ứng.
- Đo **5 lần liên tiếp** (không phải 3), máy không chạy gì khác. Cả 5 lần chậm nhất < 25 ms.

### 6. Ảnh chụp

- `11_can_canh`: camera đặt **phía trước** Lăng Sương, lệch khoảng 30° về phía camera trận đấu, ngang tầm mặt. Thấy rõ **hai mắt**, mặt, tóc mái, đuôi ngựa, kiếm. Nhân vật chiếm khoảng 70% chiều cao khung.
- Thêm `12_kiem_can_canh.png`: cận cảnh tay phải cầm kiếm đứng thủ, thấy rõ chắn kiếm, chuôi, lưỡi.

## Không làm trong phiếu này

Sửa model trong VRoid (màu áo, kiểu áo: chủ dự án tự làm), nhân vật B, animation mới, đổi số liệu đòn, đổi đài đấu, đổi kiếm của Y Bot.

## Điều kiện đạt

- [ ] Báo cáo ghi rõ nguyên nhân quay lưng và cách sửa nằm ở chỗ nào
- [ ] Test EditMode: exit 0, tất cả đạt, có test hướng lưỡi kiếm (≤ 25°) và test "không vật liệu lỗi"; **5 mã băm không đổi**
- [ ] `GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi
- [ ] Bảng ImpactTime sau khi sửa: các đòn mặt đất lệch ≤ 4 khung, hoặc có bảng và giải thích cho đòn nào lệch hơn
- [ ] Chạy `-chupanh` trên **bản build cuối cùng**: exit 0, đủ 12 ảnh trong `docs/anh_chup/TASK-022/`, đã commit
- [ ] `02`, `08`, `10`: Lăng Sương quay mặt trước 3/4 giống Y Bot; trong `08`, **lưỡi kiếm đi qua hoặc chạm hộp đỏ**
- [ ] `11`: thấy rõ hai mắt và mặt; `12`: thấy rõ kiếm mới
- [ ] Không còn mảng hồng tím ở bất kỳ ảnh nào
- [ ] 5 lần `-chupanh` liên tiếp ở 1920×1080: cả 5 lần chậm nhất < 25 ms; ghi trung bình, P99, chậm nhất, khung chậm nhất ở bước nào
- [ ] Mọi file `.cs` ≤ 400 dòng; `MatchRunner.cs` ≤ 250
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo
- [ ] Phần kiểm tra bằng mắt **tả đúng những gì thấy trong ảnh**. TASK-021 tả ảnh 11 là "3/4 phía trước" trong khi ảnh chụp từ phía sau. Trước khi viết, mở từng ảnh ra xem. Không chắc thì ghi "không chắc".
- [ ] **(chủ dự án)** Đánh thử: kiếm chém trúng đúng lúc đối thủ bị trúng, Lăng Sương nhìn về phía đối thủ
- [ ] **(chủ dự án)** Kiếm mới nhìn ra kiếm tu, không như tấm ván

---

## Báo cáo (người làm điền)

**Nguyên nhân quay lưng và cách sửa:**

**Trục xương tay phải VRoid so với Y Bot; vị trí, góc gắn kiếm mới:**

**Bảng ImpactTime sau khi sửa:**

**Mesh/vật liệu bị hồng tím và cách sửa:**

**Kiếm mới (cách dựng, kích thước):**

**Khung giật: nguyên nhân, cách sửa; 5 lần đo (trung bình / P99 / chậm nhất / ở bước nào):**

**Exit code test, build, chụp ảnh; 5 mã băm:**

**Kiểm tra bằng mắt từng ảnh:**

**`git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
