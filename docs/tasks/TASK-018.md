# TASK-018: Sửa nháy sáng và camera tuyệt kỹ, đổi đài đấu sang chất Trung Hoa

Giai đoạn 3: hình ảnh. Trạng thái: **chờ làm**.

## Vì sao có phiếu này

TASK-017 đạt, nhưng Claude xem ảnh chụp và thấy 2 lỗi cùng vài chỗ chưa đúng chất tu tiên (xem phần Nghiệm thu của [TASK-017](TASK-017.md)). Ảnh để so sánh nằm ở `docs/anh_chup/TASK-017/`.

**`GamePK.Combat` và `GamePK.Flow` không đổi gì.** Không đổi kích thước sàn đấu, số liệu đòn đánh, hay cách camera bám theo khi đánh thường (TASK-017 đã đúng).

## Việc cần làm

### 1. Nháy sáng không được làm mất màu cel-shaded

Hiện tại, khi trúng đòn hoặc dùng tuyệt kỹ, nhân vật đổi sang màu be mặc định của Y Bot và mất viền đen.

- **Không bao giờ thay vật liệu** của nhân vật để tạo hiệu ứng. Thêm vào `CelCharacter.shader` các thuộc tính `_FlashColor` và `_FlashAmount` (0 → 1), rồi đặt chúng bằng `MaterialPropertyBlock`, không tạo vật liệu mới mỗi khung.
- Tìm hết mọi chỗ trong `Runtime/` đang đổi `material`, `sharedMaterial(s)` của nhân vật (nháy trúng đòn, nháy tuyệt kỹ, chuyển con nhộng ↔ model) và chuyển sang cách trên. Liệt kê những chỗ đã sửa trong báo cáo.
- Viền đen luôn giữ nguyên trong mọi hiệu ứng.

### 2. Camera lúc tuyệt kỹ

Khi màn hình dừng để dùng tuyệt kỹ, camera được phép đẩy lại gần người dùng tuyệt kỹ, nhưng:
- **toàn thân** người đó (từ đỉnh đầu, hoặc mũi kiếm nếu giơ cao, tới bàn chân) nằm trong khung, dư ít nhất 5% mỗi cạnh;
- **không có phần nào nằm dưới HUD** (thanh nộ ở đáy, thanh máu ở đỉnh);
- vẫn thấy được đối thủ, ít nhất một phần;
- hết dừng màn hình thì quay về vị trí bám bình thường trong khoảng 10–15 tick, mượt.

Vị trí camera lúc này tính bằng hàm thuần, có test (mục 6).

### 3. Đài đấu đúng chất Trung Hoa

| Phần | Hiện tại | Đổi thành |
|---|---|---|
| Cổng | Torii Nhật (hai xà ngang thẳng) | **Cổng bài lâu** (牌楼) 3 gian: 4 cột đỏ sẫm, mỗi gian có mái ngói xanh đen riêng, gian giữa cao hơn; **góc mái cong vểnh lên**; hoành phi vàng viền đỏ ở giữa, để trống không chữ |
| Đèn hai bên | Đèn đá kiểu Nhật (tōrō) | Hai **cột trụ đá trắng** cao, đầu cột chạm mây cuộn, hoặc đỉnh đồng hình đỉnh lư hương. Không dùng hình đèn đá Nhật |
| Lan can sau đài | Các khối vuông rời | **Lan can đá trắng** kiểu Trung Hoa: trụ ngắn có đầu tròn, giữa các trụ là tấm chắn thấp liền nhau |
| Trời | Toàn cam | Chia rõ: **đỉnh xanh tím đậm**, giữa cam hồng, sát chân trời vàng nhạt (đúng 3 màu ở TASK-017). Thêm vài dải mây mỏng nằm ngang, bắt màu nắng |
| Núi | Đồi tròn thoai thoải | **Núi đá dựng đứng** kiểu Hoàng Sơn, Trương Gia Giới: đỉnh nhọn và cao, có ngọn nhô lên khỏi biển mây. Lớp gần đậm và rõ, lớp xa nhạt dần. Có một hai cây tùng nhỏ ở lớp gần (hình bóng là đủ) |
| Biển mây | Gần như không thấy | Thấy rõ một **dải mây sáng** giữa mép đài và chân núi, phủ chân các ngọn núi. Mây trôi chậm |
| Sàn | Vạch đậm, dày, như bàn cờ | Vạch mảnh và nhạt hơn. Phiến đá to nhỏ khác nhau, có màu loang nhẹ. Giữa sàn là một vòng **bát quái** mờ (8 quẻ quanh vòng tròn), không làm rối mắt khi đánh |

- Vẫn dựng bằng code và shader, không tải tài nguyên ngoài.
- Khi camera bám sang ngang, các lớp núi trôi chậm hơn lớp gần (thị sai), để có chiều sâu.
- Mỗi hình dựng không nên trông như ghép khối vuông: dùng hình trụ, vát cạnh, mái cong (tạo lưới bằng code).

### 4. Ảnh chụp sạch hơn

- Trong chế độ `-chupanh`, ẩn bảng phòng tập (`DUMMY: STAND…`, lịch sử phím, `Startup`) ở mọi ảnh **trừ** `08_hitbox.png`. Thanh máu và thanh nộ vẫn giữ.
- Thêm ảnh `09_toan_canh.png`: camera ở vị trí bám bình thường, hai người đứng cách nhau xa nhất, để xem cả đài đấu.
- Thêm ảnh `10_nhay_sang.png`: P2 đúng tick nháy sáng mạnh nhất khi trúng đòn Mạnh (để kiểm tra mục 1).

### 5. Dọn nợ kỹ thuật

- Tách `MatchHud.cs` (553 dòng) và `HitEffects.cs` (607 dòng) thành các file ≤ 400 dòng, không đổi hành vi.
- Khung chậm nhất trong lần chụp của anti là 50,6 ms, lúc hiệu ứng va chạm chạy lần đầu. Khởi động sẵn shader và hiệu ứng khi vào trận, để khung chậm nhất dưới 25 ms.

### 6. Test EditMode

1. Camera lúc tuyệt kỹ (hàm thuần): người dùng tuyệt kỹ đứng ở giữa sàn, sát mép trái, sát mép phải, và đang trên không. Ở cả 4 trường hợp, hộp bao toàn thân nằm trong khung chừa phần dư, và không chạm vùng HUD.
2. Camera quay về vị trí bám bình thường sau tối đa 15 tick kể từ khi hết dừng màn hình.

Mọi test cũ phải đạt.

## Không làm trong phiếu này

Model Lăng Sương, nhân vật B, âm thanh, đổi menu (trừ khi chữ khó đọc), thay animation.

## Điều kiện đạt

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ test ở mục 6
- [ ] `GamePK.Combat`, `GamePK.Flow` không đổi
- [ ] Không còn chỗ nào trong `Runtime/` thay vật liệu nhân vật để làm hiệu ứng
- [ ] Chạy `-chupanh` trên **bản build cuối cùng**: exit code 0, đủ 10 ảnh trong `docs/anh_chup/TASK-018/`, đã commit
- [ ] `04`, `05`, `07`, `10`: nhân vật vẫn giữ màu cel-shaded và viền đen
- [ ] `07`: người dùng tuyệt kỹ nằm trọn trong khung, không bị HUD che
- [ ] `09`: thấy rõ cổng bài lâu, lan can đá, núi dựng đứng nhô khỏi biển mây, trời có đủ 3 màu
- [ ] Thời gian mỗi khung ở 1920×1080: ghi trung bình và chậm nhất; chậm nhất < 25 ms
- [ ] Mọi file ≤ 400 dòng (kể cả `MatchHud`, `HitEffects`); `MatchRunner.cs` ≤ 250; không viết dồn nhiều lệnh lên một dòng
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đài đấu nhìn ra chất tu tiên Trung Hoa, không còn giống Nhật Bản
- [ ] **(chủ dự án)** Trúng đòn và dùng tuyệt kỹ: nhân vật nháy sáng nhưng không đổi màu, không mất viền

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Những chỗ từng thay vật liệu và cách đã sửa:**

**Exit code chế độ chụp, danh sách ảnh:**

**Thời gian mỗi khung (trung bình / chậm nhất):**

**Exit code build:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
