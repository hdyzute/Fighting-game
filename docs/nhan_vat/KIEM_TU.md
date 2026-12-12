# Nhân vật A: Kiếm tu

Hồ sơ thiết kế, dùng chung cho chủ dự án, Claude và anti. Mọi thứ ở đây là **đề xuất**: chủ dự án đổi gì thì sửa file này trước, rồi mới làm hình.

## 1. Tóm tắt

| | |
|---|---|
| Tên tạm | **Lăng Sương** (vượt qua sương giá) |
| Giới tính | Nữ. Đứng cạnh thể tu nam to khỏe thì hình dáng hai người khác hẳn nhau |
| Môn phái | Kiếm tu băng hệ: kiếm khí lạnh, sạch, chính xác |
| Lối đánh | Cân bằng, giữ khoảng cách bằng phi kiếm, chém trả người nhảy vào |
| Tính cách | Điềm tĩnh, ít động tác thừa, ra đòn gọn và dứt khoát |
| Đối lập với B | B (thể tu) nóng, đỏ cam, áp sát, tay không. A lạnh, trắng xanh, giữ cự ly, cầm kiếm |

## 2. Hình dáng (nhìn bóng đen là phải nhận ra)

- **Tóc:** buộc đuôi ngựa cao, dài đến thắt lưng. Thêm một **dải lụa xanh băng** dài buộc tóc, bay theo chuyển động: dấu hiệu nhận ra nhân vật từ xa.
- **Áo:** áo bào trắng ngà, **bó phần thân**, cổ áo chéo kiểu giao lĩnh. Tay áo dài vừa đến cổ tay, **không rộng thùng thình**, để không che kiếm khi chém.
- **Thân dưới:** vạt áo xẻ hai bên từ hông, dài đến đầu gối (bay khi xoay người, không vướng khi đá). Quần bó màu xanh xám, ủng mềm cao cổ.
- **Thắt lưng:** đai vải xanh băng, treo **vỏ kiếm bên hông trái**.
- **Kiếm:** trường kiếm thẳng hai lưỡi (kiểu kiếm Trung Hoa), lưỡi bạc ánh xanh, chuôi trắng có tua xanh. Dài khoảng 1 mét.
- **Tỉ lệ:** kiểu anime, cao khoảng 7 đầu, đứng vững. Không quá mảnh, vì nhân vật còn phải nhỏ trên màn hình.

**Tránh** (để animation và hiệu ứng vải không quá khó): áo choàng dài chạm đất, tay áo rộng che bàn tay, nhiều lớp khăn choàng, trang sức lủng lẳng.

## 3. Màu

| Vai trò | Màu | Tỉ lệ |
|---|---|---|
| Chủ đạo | Trắng ngà `#F2EFE8` | ~60% |
| Phụ | Xanh băng `#7CC8E8` | ~25% |
| Viền, quần, ủng | Xanh xám đậm `#2E3A48` | ~10% |
| Điểm nhấn (chuôi kiếm, hoa văn) | Bạc `#C9D3DC` | ~5% |

Hiệu ứng kiếm khí: trắng ở lõi, xanh băng ở rìa, mờ dần ra đuôi (theo [docs/HIEU_UNG.md](../HIEU_UNG.md)).

## 4. Chiêu thức nhìn như thế nào

| Bấm | Chiêu | Hình ảnh |
|---|---|---|
| J / K / L | Nhẹ / Vừa / Mạnh | Đâm thẳng nhanh / chém ngang / chém bổ từ trên xuống |
| S + J / K / L | Ngồi Nhẹ / Vừa / Mạnh | Đâm thấp / chém sát đất / xoay người quét kiếm một vòng (làm ngã) |
| Trên không J / K / L | Nhẹ / Vừa / Mạnh | Đâm chéo xuống / chém vòng ra sau (cross-up) / bổ mạnh xuống |
| U | **Phi Kiếm** | Một thanh kiếm khí xanh tách khỏi lưỡi kiếm, bay thẳng tới |
| → + U | **Ngự Kiếm Lướt** | Cúi người lướt tới, kiếm đưa ngang, để lại vệt băng trên sàn |
| ↓ + U | **Hàn Nguyệt Trảm** | Chém vút từ dưới lên, vẽ một vầng trăng khuyết băng, nhân vật bật lên khỏi mặt đất |
| I | **Vạn Kiếm Quy Tông** | Màn hình tối, nhân vật dựng kiếm trước mặt, sau lưng hiện ra hàng chục thanh kiếm khí rồi cùng lao tới thành một dòng |
| J + K | Ném | Túm cổ áo, xoay người, đánh chưởng vào ngực đẩy văng ra |

## 5. Tạo ảnh tham khảo bằng Gemini

Pinterest ít ảnh toàn thân có màu, nên ta tự tạo ảnh. Dán từng câu lệnh dưới đây vào Gemini (giữ nguyên tiếng Anh, vì Gemini hiểu chính xác hơn). Mỗi câu tạo 2–4 lần, chọn ảnh đẹp nhất. Lưu ảnh vào `C:\Dev\GamePK\docs\nhan_vat\anh\`, đặt tên `kiem_tu_01.png`, `kiem_tu_02.png`…

**Câu 1: bảng nhân vật toàn thân 3 góc** (quan trọng nhất, dùng để dựng 3D)

```text
Character turnaround sheet of the same young female sword cultivator, three full-body views side by side: front view, side view, back view. Standing in a relaxed A-pose, arms slightly away from the body, feet visible. Full body from the top of the head to the boots, nothing cropped. Anime cel-shaded 3D game character style, clean flat colors, soft shading, like a modern anime fighting game. High ponytail reaching the waist, tied with a long ice-blue silk ribbon. Ivory-white fitted cultivator robe with a crossed collar, sleeves ending at the wrists, not wide. Robe split at both hips into knee-length panels, slim blue-gray trousers, soft tall boots. Ice-blue cloth belt with a sword scabbard on the left hip. Color palette: ivory white, ice blue, dark blue-gray, silver accents. Calm, focused expression. Plain light gray background, even lighting, no text, no watermark, full color, not a sketch, not black and white.
```

**Câu 2: thanh kiếm**

```text
Game weapon design sheet of a straight double-edged Chinese jian sword, shown horizontally, full length visible, plus a close-up of the hilt. Silver blade with a faint ice-blue glow along the edge, white wrapped grip, silver guard shaped like a snowflake, long ice-blue tassel hanging from the pommel. Matching white and silver scabbard below it. Anime cel-shaded game asset style, clean flat colors, plain light gray background, no text, full color.
```

**Câu 3: tư thế chiến đấu** (để thấy tính cách, sau dùng làm ảnh bìa)

```text
Full-body action pose of a young female sword cultivator in an anime fighting game, side-on fighting stance, sword held forward and low, other hand raised in a sword-finger gesture, high ponytail and long ice-blue ribbon flowing behind her. Ivory-white fitted robe with knee-length split panels, blue-gray trousers, tall boots. Thin trails of ice-blue sword energy curling around the blade. Anime cel-shaded 3D game style, dynamic but readable silhouette, whole body in frame from head to boots, plain dark blue-gray background, no text, full color.
```

**Câu 4: khuôn mặt** (khi dựng mặt trong VRoid)

```text
Character expression sheet of the same young female sword cultivator, head and shoulders, four expressions: calm, focused battle cry, hurt, smiling slightly. High ponytail with ice-blue ribbon, sharp but kind eyes with light blue irises, ivory-white crossed-collar robe. Anime cel-shaded game style, clean flat colors, plain light gray background, no text, full color.
```

**Nếu ảnh ra chưa đúng**, thêm vào cuối câu lệnh:
- bị cắt chân: `The entire body must fit inside the image with empty space above the head and below the feet.`
- ra ảnh vẽ tay hay đen trắng: `Rendered like a finished 3D anime game model, not an illustration sketch.`
- áo quá cầu kỳ: `Simple clothing with few layers and no long cape.`

Ảnh tạo bằng AI chỉ dùng **làm tham khảo** để dựng mô hình 3D, không đưa thẳng vào game.

## 6. Từ ảnh đến nhân vật trong game

| Bước | Ai làm | Việc |
|---|---|---|
| 1 | Chủ dự án | Tạo ảnh theo mục 5, chọn bộ ưng ý |
| 2 | Chủ dự án | Tải animation theo [TAI_ANIMATION.md](TAI_ANIMATION.md) |
| 3 | Anti | [TASK-016](../tasks/TASK-016.md): đường ống nhân vật 3D, dùng hình nộm Y Bot để khớp animation với khung đòn |
| 4 | Chủ dự án | Dựng Lăng Sương trong **VRoid Studio** (miễn phí, chuyên tạo nhân vật anime 3D, có sẵn tóc và vải bay). Claude sẽ viết hướng dẫn từng bước khi tới bước này |
| 5 | Anti | Phiếu sau TASK-017: thay Y Bot bằng Lăng Sương, tô màu kiểu anime, tóc và dải lụa bay, hiệu ứng băng |
