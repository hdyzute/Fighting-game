# Chơi thử giai đoạn 2

Dành cho chủ dự án. Mục đích: quyết định lối đánh trên con nhộng **đã vui chưa**, trước khi tốn công làm nhân vật thật (giai đoạn 3). Làm hình đẹp trên một lối đánh chán thì không cứu được game.

Mở `C:\Dev\GamePK\game\Builds\GamePK.exe`. Phần B cần bản build có phòng tập (sau TASK-011). Phần A chơi được ngay với hai người, hoặc một mình điều khiển cả hai bên.

## Phím

| | Người 1 | Người 2 (bàn phím) | Người 2 (tay cầm) |
|---|---|---|---|
| Đi, nhảy, ngồi | W A S D | Mũi tên | Cần trái |
| Nhẹ / Vừa / Mạnh | J / K / L | 1 / 2 / 3 | X / Y / RB |
| Ném | J + K | 1 + 2 | X + Y |
| Đỡ | Giữ lùi (ngồi đỡ: xuống-lùi) | | |

F1 hộp va chạm · F2 rung màn hình · F3 chậm · F4 số liệu · F5 đấu lại · F6 phòng tập / đấu thật · F7 chế độ hình nộm · F8 hình nộm gỡ ném

## A. Đấu thật (2 người, hoặc một mình điều khiển cả hai bên)

Đánh trọn 3 trận, rồi đánh dấu từng mục:

- [ ] 1. **Đánh có lực.** Trúng đòn Mạnh thấy "nặng tay": màn hình khựng, rung, có tiếng.
- [ ] 2. **Đỡ có ý nghĩa.** Đòn ngồi phải ngồi đỡ, đòn trên không phải đứng đỡ. Có lúc đoán sai và bị trúng.
- [ ] 3. **Ném phá thủ.** Đối thủ đỡ mãi thì ném được. Bị ném thì đôi khi gỡ kịp.
- [ ] 4. **Đánh hay ném.** Sau cú quét, lúc đối thủ đứng dậy, có thấy hồi hộp vì phải đoán không?
- [ ] 5. **Combo.** J → K → L sát người trúng đủ, hiện `3 HITS`. Có thấy muốn tập cho thuần tay không?
- [ ] 6. **Nhịp trận.** 99 giây có quá dài hay quá ngắn? Có trận nào hết giờ không?
- [ ] 7. **Không lỗi lạ.** Không đi xuyên người, không kẹt giữa không trung, không đứng im mãi.

## B. Phòng tập (sau TASK-011)

F6 vào phòng tập, F7 chọn chế độ hình nộm:

- [ ] 8. `BLOCK AFTER HIT` (đỡ sau đòn đầu): J → K → L sát người vẫn trúng hết, vì đang bị khựng thì không đỡ được. Đánh J, chờ một chút rồi K thì K bị đỡ. (`BLOCK ALL` đỡ luôn cả đòn đầu.)
- [ ] 9. Xem số lợi thế: đòn nào bị đỡ mà số đỏ nhiều (−6, −8) thì ăn đòn trả có hợp lý không?
- [ ] 10. `RANDOM BLOCK` + `TECH ON`: đánh trộn đòn thấp, đòn cao, ném. Có thấy "phải nghĩ" không?

## Gửi lại cho Claude

Chép mẫu này, điền rồi gửi:

```text
Chơi thử giai đoạn 2:
- Điểm vui (1-10):
- Mục đạt: (ví dụ 1, 2, 5, 7)
- Mục chưa đạt và vì sao:
- Thích nhất:
- Khó chịu nhất:
- Đòn nào quá mạnh / quá yếu:
- Lỗi gặp (làm gì thì bị):
```

Claude sẽ dựa vào đó để ra phiếu chỉnh lối đánh, hoặc chuyển sang giai đoạn 3.
