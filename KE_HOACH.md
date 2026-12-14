# Kế hoạch game đối kháng Phá Cảnh

Trạng thái: **đã chốt Unity 2.5D** (11/12/2026). Giai đoạn 1 xong (TASK-001 đến 003 đạt). **Giai đoạn 2 xong về code** (TASK-004 đến 010 đạt, hiệu ứng theo [docs/HIEU_UNG.md](docs/HIEU_UNG.md)). TASK-011 phòng tập, 012 chiêu đặc biệt và thanh nộ, 013 đấu với máy, 014 đòn hở phạt được và máy đỡ chờ đạt. TASK-015 menu, 016 đường ống nhân vật 3D, 017 đài đấu hoàng hôn và chế độ chụp ảnh đạt. **Đã chốt chủ đề tu tiên và tên game Phá Cảnh** (mục 7). TASK-018 nháy sáng giữ màu cel-shaded, camera tuyệt kỹ, cổng bài lâu và lan can Trung Hoa đạt. TASK-019 núi đá dựng đứng và khung hình ổn định đạt: **xong phần hình ảnh đài đấu**. TASK-020 test dấu vân tay và tách file đạt. TASK-021 đưa Lăng Sương (VRoid, VRM 1.0) vào game: đường ống chạy được nhưng chưa đạt (kiếm chĩa xuống sàn, quay lưng camera). TASK-022 (hướng người, kiếm chém trúng, kiếm jian, khóa 60 fps) đạt. TASK-023 (animation Great Sword cho Lăng Sương, kiếm chỉ, viền sáng, camera gần, thử `-pixel`) đạt; PM khuyên không dùng chế độ pixel. Việc hiện tại: [TASK-024](docs/tasks/TASK-024.md) thay ma-nơ-canh P2 bằng nhân vật B thể tu dựng bằng VRoid (chủ dự án xuất `TheTu.vrm` trước), dùng lại bộ Mixamo đấm bốc. Ràng buộc: không chi tiền. Song song: chủ dự án tạo ảnh Lăng Sương theo [docs/nhan_vat/KIEM_TU.md](docs/nhan_vat/KIEM_TU.md). Ảnh chụp từ bản build: `docs/anh_chup/`. Bản chơi thử: `game/Builds/GamePK.exe`.

## 1. Game sẽ làm gì

Game đối kháng 2.5D (nhân vật 3D, đánh trên mặt phẳng ngang), cảm giác giống Street Fighter 6, điều khiển đơn giản như 2XKO.

**Bản đầu tiên (MVP) chỉ gồm:**

- Đấu 1 vs 1: hai người chung bàn phím, hoặc đấu với máy
- 2 nhân vật, 1 sàn đấu
- Thanh máu, thanh nộ, đồng hồ, đấu 3 hiệp thắng 2
- Chạy trên Windows

**Chưa làm ở bản đầu:** đánh online, đổi người 2 vs 2, cốt truyện, nhiều nhân vật. Online cần kỹ thuật rollback netcode, khó nhất cả dự án, làm sớm dễ bỏ cuộc giữa chừng.

## 2. Công nghệ

| Hạng mục | Chọn | Lý do |
|---|---|---|
| Engine | Unity 6 (máy đã có 6000.6.10f1) | Đã cài sẵn, làm 2.5D tốt, Claude có sẵn skill Unity để kiểm tra |
| Ngôn ngữ | C# | Mặc định của Unity |
| Nhân vật | Model 3D + animation Mixamo + shader hoạt hình | Mọi khung hình đồng nhất. Ảnh 2D do AI vẽ từng khung rất dễ lệch mặt, lệch trang phục |
| Ảnh concept | Gemini | Thiết kế nhân vật, UI, chân dung |
| Model 3D | Meshy hoặc Tripo (từ ảnh concept) | Làm ở giai đoạn 3, trước đó dùng khối hộp và nhân vật mẫu |
| Quản lý mã | Git | Antigravity làm hỏng thì quay lại được |

**Thư mục dự án:** `C:\Dev\GamePK` (dự án Unity ở thư mục con `game`). Để ngoài OneDrive vì OneDrive đồng bộ thư mục `Library` của Unity gây khóa file và lỗi.

## 3. Lối chơi

**Nút bấm**

| Hành động | Người 1 (bàn phím) | Người 2 (tay cầm) |
|---|---|---|
| Di chuyển, nhảy, ngồi | W A S D | Cần trái hoặc D-pad |
| Đánh nhẹ / vừa / mạnh | J / K / L | X / Y / RB (kiểu Xbox) |
| Chiêu đặc biệt | U | A |
| Tuyệt kỹ (đầy nộ) | I | B |

Đỡ đòn: giữ nút lùi.

Người 2 mặc định dùng tay cầm. Hai người chung một bàn phím hay bị **kẹt phím** (bấm nhiều phím cùng lúc thì bàn phím bỏ bớt), và laptop thường không có Numpad. Vẫn có bộ phím dự phòng cho người 2 khi không có tay cầm: mũi tên + `1 2 3 4 5` hàng số. Tay cầm cũng dùng được cho người 1.

**Chiêu đặc biệt = 1 nút + hướng**, không cần xoay cần:

| Bấm | Nhân vật A (cân bằng) | Nhân vật B (áp sát) |
|---|---|---|
| U | Bắn chưởng | Lướt tới đấm |
| Tiến + U | Đá xoáy lao tới | Chụp quăng |
| Xuống + U | Đấm móc chống nhảy | Né phản đòn |
| I | Chưởng cực đại | Liên hoàn quyền |

**Combo:** Nhẹ → Vừa → Mạnh → Đặc biệt → Tuyệt kỹ.

## 4. Quy tắc kỹ thuật

Bản đầy đủ nằm trong [AGENTS.md](AGENTS.md), Antigravity bắt buộc theo. Ý chính:

1. Logic chiến đấu chạy cố định 60 khung/giây, chỉ dùng số nguyên, tách hẳn khỏi Unity. Nhờ vậy kết quả giống hệt nhau trên mọi máy, sau này làm online và replay không phải viết lại.
2. Không dùng vật lý Unity cho đòn đánh. Tự tính hitbox và hurtbox.
3. Thông số chiêu nằm trong file dữ liệu. Chỉnh cân bằng không phải sửa code.
4. Tách phần đọc phím khỏi logic, để AI máy và online sau này dùng chung.
5. Có chế độ bật/tắt hiển thị hitbox (phím F1), làm từ giai đoạn 2.
6. Logic chiến đấu phải có test tự động.

## 5. Lộ trình

Thời gian là ước lượng khi làm bán thời gian, và hơi lạc quan: giai đoạn 3 (model + animation khớp khung đòn) thường kéo dài gấp đôi dự tính. Animation Mixamo ít động tác võ thuật đẹp, có thể phải chỉnh tay hoặc mua gói animation.

| Giai đoạn | Nội dung | Đạt khi | Thời gian |
|---|---|---|---|
| 0. Nền móng | Tạo dự án, Git, cấu trúc thư mục, file luật cho Antigravity | Bấm Play không lỗi, có commit đầu | 1–2 ngày |
| 1. Di chuyển | 2 khối hộp đi, nhảy, ngồi, quay mặt vào nhau, bộ đệm phím | Hai người điều khiển mượt, không đi xuyên nhau | 1 tuần |
| 2. Đánh nhau | 3 đòn thường, đỡ, trúng đòn, máu, hiệp đấu, KO | Chơi trọn 1 trận bằng khối hộp **và thấy vui** | 2 tuần |
| 3. Nhân vật A | Model, animation, 3 chiêu, tuyệt kỹ, combo | Đủ bộ chiêu, hình khớp hitbox | 2–3 tuần |
| 4. Thành game | Nhân vật B, sàn đấu, menu, chọn nhân vật, âm thanh, hiệu ứng, đấu máy | Người lạ chơi được mà không cần hướng dẫn | 3 tuần |
| 5. Hoàn thiện | Cân bằng, sửa lỗi, đóng gói | Có file `.exe` gửi bạn bè chơi | 1 tuần |
| Sau này | 2 vs 2 đổi người, thêm nhân vật, online | | |

Nguyên tắc quan trọng nhất: **không làm hình đẹp trước khi giai đoạn 2 chơi vui.**

## 6. Cách phối hợp

| Vai | Việc |
|---|---|
| Bạn | Quyết định, chơi thử, chuyển việc giữa Claude và Antigravity |
| Claude (quản lý dự án) | Đề xuất ý tưởng, viết phiếu nhiệm vụ, kiểm tra code và game, quyết định đạt/chưa đạt |
| Antigravity | Viết code, làm hình, làm chiêu theo phiếu |

Vòng làm việc:

1. Claude viết phiếu `docs/tasks/TASK-xxx.md` (mục tiêu, phạm vi, điều kiện đạt).
2. Bạn bảo Antigravity: "Đọc AGENTS.md và docs/tasks/TASK-xxx.md rồi làm".
3. Antigravity làm xong, ghi báo cáo vào cuối phiếu.
4. Bạn bảo Claude: "Kiểm tra TASK-xxx".
5. Claude đọc code, chạy test. Đạt thì ra phiếu mới, chưa đạt thì ghi danh sách cần sửa.

Mỗi lần chỉ giao **một phiếu nhỏ**. Giao cả giai đoạn một lúc thì AI hay làm ẩu và khó kiểm tra.

## 7. Đã chốt (11/12/2026)

1. **Chủ đề: tu tiên.** Nhân vật A: **kiếm tu** (Lăng Sương, băng hệ, cân bằng), hồ sơ ở [docs/nhan_vat/KIEM_TU.md](docs/nhan_vat/KIEM_TU.md). Nhân vật B: **thể tu** (áp sát, tay không, đỏ cam), hồ sơ viết sau. Về sau có thể thêm phù tu, trận pháp sư.
2. **Phong cách hình:** anime tô màu phẳng (cel-shaded). Nhân vật dựng bằng VRoid Studio, animation từ Mixamo.
3. **Tên game: Phá Cảnh** (chốt 12/12/2026). Nghĩa đôi: tu tiên "phá cảnh giới" (đột phá), đối kháng "phá thế đỡ". Tên tiếng Anh: *Breakthrough*. Tên file chạy vẫn là `GamePK.exe`, thư mục dự án vẫn là `GamePK`.
