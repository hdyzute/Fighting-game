# TASK-017: Sửa nhân vật đứng chữ T, chụp ảnh tự động, dựng đài đấu

Giai đoạn 3: hình ảnh. Trạng thái: **chờ làm**.

## Vì sao có phiếu này

Chủ dự án mở bản build TASK-016 và thấy **game rất xấu**. Claude mở lại và thấy 3 nguyên nhân:

1. **Lỗi:** hai hình nộm đứng dang tay chữ T suốt trận. Ô `animationSet` trong `Arena.unity` đang rỗng (xem phần Nghiệm thu của TASK-016).
2. **Sàn đấu là phòng thử trống:** bầu trời mặc định của Unity, một mặt phẳng xám, một đèn trắng, không có cảnh vật.
3. **Camera ở quá xa:** nhân vật chỉ cao khoảng 1/4 màn hình, nằm giữa một khoảng xám lớn.

Hình nộm Y Bot là hình tạm, chờ Lăng Sương thay vào sau. Phiếu này sửa 3 điều trên. Phải sửa được cả 3 thì lần sau thay nhân vật thật vào mới đẹp.

**`GamePK.Combat` và `GamePK.Flow` không đổi gì.** Không đổi số liệu đòn đánh, khoảng cách hay kích thước sàn đấu (`StageBounds`).

## Việc cần làm

### 1. Sửa lỗi đứng chữ T

1. `ArenaSceneBuilder` phải gọi `AnimationBindingBuilder` **trước** khi đặt nhân vật. Nếu `YBotAnimationSet.asset`, Avatar của `Y_Bot` hoặc clip `Idle` vẫn không có, thì **ném lỗi và dừng** (`throw`), không gán `null`. Áp dụng cách này cho mọi builder: thiếu tài nguyên là báo lỗi.
2. Lúc chạy game, `CharacterAnimatorDriver` thiếu `animationSet`, thiếu `Animator`, hoặc Avatar không phải người (`!avatar.isHuman`): ghi `Debug.LogError` **một lần**, rồi tự chuyển sang con nhộng. Không đứng chữ T im lặng.
3. Dựng lại `Arena.unity` và kiểm tra kiếm: khi nhân vật đứng thủ, kiếm phải nằm gọn trong lòng bàn tay, lưỡi chĩa về phía đối thủ. Nếu kiếm lệch, chỉnh góc và vị trí gắn vào `RightHand`.

### 2. Chế độ chụp ảnh tự động

Để Claude và anti **thấy được** game, không chỉ đọc code. Chạy:

```text
GamePK.exe -chupanh "C:\Dev\GamePK\docs\anh_chup\TASK-017" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

Game bỏ qua menu, vào thẳng trận P1 người / P2 hình nộm đứng yên (`Stand`), chạy một **kịch bản phím cố định** (bấm phím giả, đi qua cùng đường nhập phím của người chơi), chụp ảnh ở đúng tick, rồi tự thoát. Exit code 0 nếu chụp đủ ảnh.

Ảnh cần chụp (tên file cố định, PNG):

| File | Lúc chụp |
|---|---|
| `01_tieu_de.png` | Màn tiêu đề (chụp trước khi vào trận) |
| `02_dung_thu.png` | Hai người đứng thủ, cách nhau 3 m, tick 60 |
| `03_chem_manh.png` | P1 đánh Mạnh (`H`), đúng tick đầu tiên hitbox xuất hiện |
| `04_quet_thap.png` | P1 Ngồi Mạnh (`2H`), đúng tick đầu tiên hitbox xuất hiện |
| `05_chem_tren_khong.png` | P1 nhảy tới + Không Mạnh, đúng tick đầu tiên hitbox xuất hiện |
| `06_bi_trung.png` | P2 đang khựng vì trúng đòn Mạnh, tick thứ 5 sau va chạm |
| `07_tuyet_ky.png` | P1 dùng tuyệt kỹ, giữa lúc màn hình dừng (đầy thanh nộ trước khi bấm) |
| `08_hitbox.png` | Giống `03` nhưng bật F1 (hitbox) |

- Code chế độ chụp nằm trong `GamePK.Runtime`, tách file riêng (ví dụ `AutoCapture.cs`, `AutoCaptureScript.cs`). Không có `-chupanh` thì không làm gì.
- Ảnh trong `docs/anh_chup/` đi qua Git LFS (đã có luật `*.png`). Commit ảnh cùng báo cáo.
- **Từ phiếu này trở đi, mọi phiếu có thay đổi hình ảnh đều chạy chế độ này trên bản build cuối cùng và commit ảnh.**

### 3. Đài đấu "Phá Cảnh Đài"

**Ý tưởng:** đài đá cổ trên đỉnh núi, **nổi trên biển mây, lúc hoàng hôn**. Phía xa là các lớp núi kiểu tranh thủy mặc, mờ dần vào sương. Trời ấm (cam, vàng, tím nhạt) làm nổi nhân vật băng màu lạnh (trắng, xanh). Dựng bằng code và shader, **không tải tài nguyên ngoài**.

| Phần | Yêu cầu |
|---|---|
| Bầu trời | Shader chuyển màu: đỉnh xanh tím đậm `#2B2D5C` → giữa cam hồng `#E8956B` → sát chân trời vàng nhạt `#F6D7A0`. Mặt trời là đĩa mờ sáng, lệch về một bên, thấp gần chân trời |
| Núi xa | 3–4 lớp dãy núi hình bóng, tạo lưới từ noise (đỉnh nhọn kiểu núi Hoàng Sơn). Lớp càng xa càng nhạt, càng gần màu trời. Shader unlit, không cần đổ bóng |
| Biển mây | Mặt mây thấp hơn sàn đài khoảng 3–5 m, trải tới chân trời, trôi chậm (noise cuộn). Mây bắt màu hoàng hôn |
| Sàn đài | Đài đá xám ấm, lát đá viên lớn (shader hoặc texture tạo bằng code). Viền đài có bậc và gờ đá thấy rõ ở mép trước. Khu đấu giữa phẳng, không vật cản. Có thể vẽ một vòng hoa văn tròn mờ ở giữa sàn |
| Đồ trang trí | Chỉ đặt **phía sau** khu đấu (không che nhân vật): 2 cột đá hoặc 2 đèn đá hai bên, một cổng đá (pai lou) mờ xa. Dựng từ khối cơ bản là được, miễn hình dáng rõ |
| Hạt bay | Bụi sáng hoặc tuyết nhỏ bay chậm, mật độ thấp. Không lóa, không che đòn đánh |
| Ánh sáng | Đèn chính ấm (hướng mặt trời) chiếu từ trước chéo, để thấy mặt nhân vật; bóng mềm. Đèn viền lạnh xanh từ sau tạo viền sáng cho nhân vật. Ánh sáng môi trường dạng chuyển màu (trời / chân trời / đất) |
| Hậu kỳ (URP Volume) | Tonemapping ACES, Bloom vừa phải (chỉ chỗ thật sáng mới lóa: kiếm, hiệu ứng, mặt trời), chỉnh màu nhẹ, Vignette khoảng 0,25. HUD không bị ảnh hưởng |

### 4. Camera

- Mặc định, nhân vật cao khoảng **40–45% chiều cao màn hình**. Camera thấp hơn hiện tại (ngang ngực nhân vật, nhìn hơi chếch lên), để thấy rõ đường chân trời và núi.
- Camera bám theo **điểm giữa hai người** theo chiều ngang, mượt (không giật). Hai người càng xa nhau thì camera càng lùi ra, nhưng luôn thấy cả hai nhân vật cùng khoảng 0,5 m dư mỗi bên. Dừng ở mép sàn đấu, không lộ khoảng trống ngoài đài.
- Khi nhảy lên cao nhất, đầu nhân vật không bị cắt.
- `CameraShake` vẫn hoạt động, cộng thêm vào vị trí bám.
- Phần tính vị trí camera (điểm giữa, độ lùi, giới hạn mép) viết thành hàm thuần, có test.

### 5. Nhân vật trông hợp cảnh

- Hình nộm dùng shader **tô màu phẳng** (cel-shaded): 2 mức sáng tối, ranh giới rõ, cộng một **viền đen mảnh** bao quanh (inverted hull). P1 trắng ngà với điểm xanh băng; P2 cam đỏ. Đây là chuẩn bị cho phong cách anime của Lăng Sương.
- Lưỡi kiếm phát sáng xanh băng nhẹ (đủ để Bloom bắt). Vệt chém hợp màu đó.
- Hiệu ứng trúng đòn và chiêu cũ giữ nguyên. Nếu màu bị chìm trên nền trời ấm thì chỉnh độ sáng cho nổi, ghi vào báo cáo.

### 6. Test EditMode

1. Mở `Arena.unity` (bằng `EditorSceneManager` trong test): cả hai `CharacterAnimatorDriver` có `animationSet` khác `null`; `Animator` có Avatar là người; bộ animation có clip `Idle` và đủ 13 đòn (có thể là clip thay thế).
2. Camera (hàm thuần):
   - hai người đứng giữa sàn → camera ở giữa;
   - hai người dồn sát mép trái → camera không lộ ngoài mép;
   - hai người xa nhau tối đa → cả hai nằm trong khung hình, kèm phần dư;
   - đầu nhân vật lúc nhảy cao nhất nằm trong khung.
3. Đọc tham số dòng lệnh của chế độ chụp: có `-chupanh <thư mục>` thì bật, không có thì tắt, có cờ nhưng thiếu thư mục thì báo lỗi.

Mọi test cũ phải đạt.

## Không làm trong phiếu này

Model Lăng Sương, VRM, tóc và vải bay, đổi menu hay HUD (chỉ chỉnh nếu chữ bị khó đọc trên nền mới), nhân vật B, âm thanh.

## Điều kiện đạt

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ test ở mục 6
- [ ] `GamePK.Combat`, `GamePK.Flow` không đổi
- [ ] Không có file tài nguyên tải từ ngoài. Mọi thứ trong đài đấu dựng bằng code và shader
- [ ] Chạy chế độ chụp trên **bản build cuối cùng**: exit code 0, đủ 8 ảnh trong `docs/anh_chup/TASK-017/`, đã commit
- [ ] Trong ảnh `02` đến `07`: nhân vật **không** đứng chữ T; tư thế đúng với đòn; kiếm nằm trong tay
- [ ] Trong ảnh `08`: kiếm nằm trong hoặc sát hitbox
- [ ] Bản build chạy 1920×1080 ổn định 60 khung/giây: ghi thời gian mỗi khung trung bình và chậm nhất
- [ ] Mỗi file ≤ 400 dòng; `MatchRunner.cs` ≤ 250; không viết dồn nhiều lệnh lên một dòng
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Mở game: thấy đài đá trên biển mây lúc hoàng hôn; nhân vật cử động khi đứng, đi, đánh
- [ ] **(chủ dự án)** Nhân vật đủ lớn, rõ trên nền; camera bám theo mượt, không làm chóng mặt
- [ ] **(chủ dự án)** Đánh nhau vẫn dễ nhìn: thấy rõ đòn, hiệu ứng, thanh máu

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Exit code chế độ chụp, danh sách ảnh:**

**Thời gian mỗi khung (trung bình / chậm nhất):**

**Exit code build:**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
