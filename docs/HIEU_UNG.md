# Hiệu ứng đánh (game feel)

Tài liệu thiết kế hiệu ứng của GamePK. Viết ngày 11/12/2026 từ 4 video của kênh TikTok @qutsune (EgorV):

| Video | Nội dung | Số bước |
|---|---|---|
| [Cú đấm](https://www.tiktok.com/@qutsune/video/7696222978748534036) | Làm cú đánh "đã tay" | 5 |
| [Vệt chém kiếm](https://www.tiktok.com/@qutsune/video/7697682742837792021) | Làm vệt chém kiếm | 5 |
| [Bắn súng](https://www.tiktok.com/@qutsune/video/7696993928742030644) | Làm phát bắn "có lực" | 7 |
| [Gai băng](https://www.tiktok.com/@qutsune/video/7698698404590898452) | Làm chiêu phép băng | 8 |

Cả 4 video đều làm trên **capsule**, giống hệt game mình đang có. Nghĩa là áp dụng được ngay, không cần đợi model nhân vật.

## 1. Nguyên tắc rút ra

1. **Trả lời ngay khung hình trúng.** Khung hình đánh trúng phải có ngay chớp sáng và âm thanh, không trễ một nhịp nào.
2. **Chồng nhiều lớp.** Một cú đánh "đã tay" gồm: chớp sáng, âm thanh, hạt bắn ra, văng lùi, rung màn hình kèm đứng hình, và nhân vật bị bẹp. Thiếu một lớp là thấy hụt.
3. **Đòn càng mạnh, mọi lớp càng to.** Người chơi đọc được độ mạnh của đòn mà không cần nhìn thanh máu.
4. **Người đánh cũng phải cảm thấy lực.** Video súng nói rõ: đẩy người bắn lùi và giật camera, để người chơi cũng thấy lực.
5. **Báo trước rồi mới bùng.** Video gai băng mở đầu bằng bước tụ lực. Trong game đối kháng, đây chính là các khung khởi động (startup): đối thủ phải nhìn thấy đòn sắp ra thì mới phản ứng được.
6. **Để lại dấu vết.** Vỏ đạn, vết nứt, sương lạnh còn đọng lại sau đòn làm trận đấu có "lịch sử".
7. **Âm thanh: vài mẫu xoay vòng.** Mỗi loại 2–3 mẫu, đổi cao độ nhẹ mỗi lần phát để không nghe lặp.

**Luật của dự án:** hiệu ứng chỉ là phần **hiển thị**. Logic trận đấu chỉ phát sự kiện ("ai trúng đòn gì, ở điểm nào"), phần hiển thị đọc sự kiện rồi vẽ. Hiệu ứng không được làm thay đổi kết quả trận đấu. Chỉ hai thứ thuộc về logic: đứng hình (hitstop) và đẩy lùi, đều đã có từ TASK-004.

## 2. Cú đánh: 5 bước (video 1) áp vào game

| Bước trong video | Game hiện có | Việc cần làm |
|---|---|---|
| 1. Chớp sáng | Có: người bị đánh chớp trắng | Thêm vòng sáng loé ra ở điểm trúng |
| 2. Âm thanh | Chưa | Tiếng vung đòn và tiếng trúng theo độ mạnh |
| 3. Hạt bắn ra | Chưa | Tia lửa bắn ra theo hướng đòn, ở điểm trúng |
| 4. Văng lùi | Có: đẩy lùi theo `Pushback` | Thêm bẹp và giãn (squash & stretch) |
| 5. Rung + đứng hình | Có đứng hình, chưa rung | Rung camera đúng trong lúc đứng hình |

## 3. Vệt chém kiếm: 5 bước (video 2)

1. **Theo mũi kiếm:** mỗi khung hình lưu vị trí mũi kiếm.
2. **Vẽ thành cung:** lưu thêm một điểm gần chuôi, để vệt có bề dày từ mũi xuống gần chuôi.
3. **Dựng lưới (mesh):** nối các cặp điểm (mũi, gần chuôi) của các khung hình gần nhất thành một dải tam giác. Texture sẽ đặt lên dải này.
4. **Đuôi mờ dần:** độ trong suốt bằng 0 ở đầu cũ nhất của dải, rõ dần về phía mũi kiếm hiện tại.
5. **Texture vệt chém và mặt nạ chạy:** lặp texture vệt chém dọc dải, rồi cho một mặt nạ (mask) trượt dọc theo nó. Làm bằng Shader Graph ở giai đoạn 3, khi đã có model.

**Khớp với khung đòn:**

| Giai đoạn đòn | Kiếm làm gì |
|---|---|
| Khởi động (startup) | Kéo kiếm ra sau: báo trước cho đối thủ |
| Active | Vung thật nhanh qua cả cung trong 3–4 tick; vệt chém xuất hiện |
| Hồi (recovery) | Kiếm theo đà rồi về tư thế thủ; vệt chém mờ hẳn |

Không dùng `TrailRenderer` của Unity: nó chỉ vẽ được một đường, không có bề dày từ mũi xuống chuôi như video. Phải tự dựng mesh.

## 4. Bắn súng: 7 bước (video 3), dùng cho chưởng và đạn sau này

1. **Phát bắn:** súng giật, nòng chớp lửa ngay trong khung hình bắn.
2. **Viên đạn:** toả nhẹ, có đuôi, có tia lửa.
3. **Trúng:** chớp sáng, bẹp, văng lùi. Thiếu bước này thì người chơi không biết mình đã bắn trúng.
4. **Giật lùi:** đẩy người bắn lùi lại và giật camera. Trong game mình, phần đẩy lùi người bắn sẽ nằm trong dữ liệu chiêu (logic).
5. **Vết và vỏ đạn:** để lại trên sàn đến hết hiệp.
6. **Âm thanh:** tiếng nổ, tiếng rít, tiếng trúng, tiếng leng keng; mỗi loại vài mẫu.
7. **Đòn kết liễu:** đứng hình, rồi hất văng người thua.

## 5. Gai băng: 8 bước (video 4), dùng cho chiêu phép thuật sau này

1. **Tụ lực:** hiệu ứng ở tay trong các khung khởi động.
2. **Một gai:** gai băng trồi lên.
3. **Nhiều gai:** thay vì một cột băng, cho nhiều gai trồi lên khỏi mặt đất **lần lượt** về phía đối thủ.
4. **Lớn dần:** gai càng gần đối thủ càng to.
5. **Toả ra:** thêm gai nhỏ hai bên, nghiêng ra ngoài.
6. **Nứt sàn:** sàn nứt quanh đối thủ, có đá vụn bắn lên.
7. **Cú kết:** cụm gai lớn bọc quanh đối thủ khi trúng.
8. **Vỡ tan, sương lạnh:** gai tan từ đỉnh xuống, để lại tuyết và sương.

**Khớp với khung đòn:** bước 1 là startup; bước 2–5 là active, hitbox chạy theo đường gai lan ra; bước 6–7 chỉ xuất hiện khi trúng; bước 8 là recovery.

## 6. Độ mạnh từng lớp

Đây là số khởi điểm. Chủ dự án chơi thử rồi chỉnh.

| Lớp | Nhẹ | Vừa | Mạnh | K.O. |
|---|---|---|---|---|
| Đứng hình (logic, tick) | 7 | 9 | 11 | 40 |
| Rung camera (biên độ) | 0,03 m | 0,06 m | 0,12 m | 0,25 m |
| Số tia lửa | 6 | 12 | 24 | 40 |
| Bẹp người bị đánh | 10% | 18% | 28% | 35% |
| Vòng sáng ở điểm trúng (đường kính) | 0,5 m | 0,8 m | 1,2 m | 1,8 m |
| Bề dày vệt chém | 100% | 130% | 170% | |

## 7. Âm thanh

Chưa có file âm thanh. Chỉ dùng nguồn có giấy phép rõ ràng, ví dụ gói CC0 của Kenney (kenney.nl: Impact Sounds, RPG Audio). Ghi nguồn và giấy phép vào `game/Assets/_Game/Art/Audio/CREDITS.md`.

## 8. Lộ trình

| Khi nào | Phần hiệu ứng |
|---|---|
| **TASK-005** (ngay sau TASK-004) | Gói cảm giác đánh 1 trên capsule: sự kiện, tia lửa, vòng sáng, rung camera, bẹp và giãn, kiếm que kèm vệt chém (bước 1–4), bụi khi nhảy và đáp, K.O. đứng hình rồi hất văng, âm thanh |
| Giai đoạn 3 | Vệt chém bước 5 (shader), hiệu ứng theo model thật |
| Khi làm chiêu đặc biệt | Chưởng và đạn theo mục 4, phép băng theo mục 5 |
