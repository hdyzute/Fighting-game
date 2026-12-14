# TASK-023: Nâng hình Lăng Sương không tốn tiền, và thử chế độ pixel

Giai đoạn 3: nhân vật A. Trạng thái: **chờ làm. Chủ dự án làm phần "Chủ dự án làm trước" xong mới giao.**

## Vì sao có phiếu này

TASK-022 đạt về kỹ thuật, nhưng chủ dự án thấy hình "chưa ổn". PM xem ảnh và thấy 4 nguyên nhân:

1. Animation Mixamo hiện tại là **thế đấm bốc**: tay trái nắm đấm giơ lên, kiếm cầm như gậy.
2. Áo hoodie, quần thể thao mặc định của VRoid.
3. Áo trắng chìm vào nền mây sáng, thiếu tương phản.
4. Camera xa, nhân vật nhỏ.

**Ràng buộc: không tốn tiền.** Chỉ dùng Mixamo (miễn phí, cho dùng thương mại), gói miễn phí trên Unity Asset Store, và code.

Phiếu này cũng **thử một chế độ hình kiểu pixel art** dựng từ chính model 3D: vẽ cảnh ở độ phân giải thấp rồi phóng to, không làm mịn. Mục đích là để chủ dự án nhìn ảnh rồi chọn hướng art, không phải vẽ lại từng khung hình.

**`GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi; 5 mã băm giữ nguyên.**

## Chủ dự án làm trước (khoảng 1 giờ, miễn phí)

1. Vào https://www.mixamo.com, gõ **`sword`** vào ô tìm kiếm. Chỉ lấy clip **kiếm một tay** (tay phải cầm kiếm, tay trái trống hoặc cầm khiên). **Không lấy** clip "Great Sword" (kiếm to cầm hai tay). Bấm thử từng clip để xem trước. Cố gắng tìm đủ các ô dưới đây, ô nào không tìm được thì bỏ trống:

   | Đặt tên file | Tìm clip có động tác |
   |---|---|
   | `Idle.fbx` | đứng thủ cầm kiếm, thở nhẹ |
   | `WalkForward.fbx` | bước tới cầm kiếm |
   | `WalkBack.fbx` | lùi cầm kiếm |
   | `AttackLight.fbx` | chém nhanh, ngắn |
   | `AttackMedium.fbx` | chém ngang |
   | `AttackHeavy.fbx` | chém mạnh từ trên xuống hoặc chém vòng |
   | `AirAttack.fbx` | chém trên không, hoặc chém nhảy |
   | `Block.fbx` | đỡ đòn |
   | `HitLight.fbx`, `HitHeavy.fbx` | bị trúng đòn khi cầm kiếm |
   | `Victory.fbx` | ăn mừng hoặc tra kiếm |

2. Cài đặt khi tải về, giống lần trước: **FBX for Unity**, **Without Skin**, 30 khung/giây, không giảm khung hình. Clip đi bộ thì tick **In Place**.
3. Lưu vào thư mục mới (không ghi đè bộ cũ, vì Y Bot P2 vẫn dùng bộ cũ):
   `C:\Dev\GamePK\game\Assets\_Game\Art\Characters\Mixamo\Sword\`
4. (Không bắt buộc) Trên Unity Asset Store, gói miễn phí **"Sword and Shield Animations Pack"**: https://assetstore.unity.com/packages/3d/animations/sword-and-shield-animations-pack-164596. Bấm *Add to My Assets* (miễn phí). Nếu làm bước này thì báo người làm, để họ nhập gói bằng Package Manager → My Assets.
5. (Không bắt buộc) Đổi áo trong VRoid rồi xuất đè `LangSuong.vrm`. Cách miễn phí: tự tô màu trong Edit Texture (áo ngà `#F2EFE8`, đai xanh băng `#7CC8E8`, quần `#2E3A48`), hoặc lấy đồ hán phục **miễn phí** trên BOOTH. Với đồ BOOTH, chỉ lấy bộ nào có ghi rõ cho dùng trong game thương mại.

## Việc cần làm

### 1. Bộ animation kiếm cho Lăng Sương

- Tạo `FighterAnimationSet` mới cho Lăng Sương, dùng các clip trong `Mixamo/Sword/` (và trong gói Asset Store nếu chủ dự án có thêm). Ô nào không có clip kiếm thì dùng lại clip cũ. Ghi bảng "ô → clip đang dùng" vào báo cáo.
- `LangSuong.asset` trỏ tới bộ mới. `YBot_P2.asset` giữ bộ cũ.
- Đo lại ImpactTime bằng `ImpactTimeProfileMeasurer` cho bộ mới. Lần này **được ghi ImpactTime vào bộ animation của Lăng Sương** (đây là phần hình, không phải số liệu đòn). **Không đổi `Data/Moves/`.** Đòn nào kiếm vẫn không qua hộp đỏ ở đúng `ActiveStartTick` thì ghi vào báo cáo.

### 2. Tay trái "kiếm chỉ"

Khi tay trái không cầm gì, đặt các ngón tay trái thành **kiếm chỉ**: ngón trỏ và ngón giữa duỗi thẳng chụm lại, ngón áp út và ngón út co lại, ngón cái đè lên hai ngón co. Làm bằng code: ghi đè góc xương ngón tay sau khi animation chạy (trong `LateUpdate`, hoặc một layer Humanoid chỉ ảnh hưởng tay trái). Bật/tắt được trong hồ sơ nhân vật. Không ảnh hưởng logic.

### 3. Tương phản và camera

- Thêm **đèn viền sau lưng** (rim light) cho nhân vật, trong shader `CelCharacterTextured` hoặc bằng một đèn riêng: viền sáng màu xanh băng nhạt cho Lăng Sương, màu cam ấm cho P2. Mục tiêu: áo trắng không chìm vào nền mây trong `02`, `09`.
- Kéo camera trận đấu gần hơn sao cho lúc hai nhân vật đứng ở vị trí xuất phát, nhân vật cao khoảng **40–45% chiều cao màn hình** (hiện khoảng 38%). Vẫn phải thấy đủ cả hai người, không cắt chân.

### 4. Thử chế độ pixel (thử nghiệm, bật bằng lệnh)

- Thêm tham số dòng lệnh `-pixel`: camera trận đấu vẽ vào một render texture có chiều cao **270 điểm ảnh** (bằng 1/4 của 1080), lọc `Point` (không làm mịn), rồi phóng lên toàn màn hình. HUD vẫn vẽ ở độ phân giải thật cho chữ rõ.
- Viền đen nhân vật vẫn phải nhìn thấy sau khi thu nhỏ (có thể cần viền dày hơn khi bật `-pixel`). Có thể thêm bước giảm số màu (posterize), chỉ làm nếu ảnh đẹp hơn rõ rệt.
- Không có `-pixel` thì game chạy y như cũ.
- Chạy `-chupanh` thêm một lần với `-pixel`, lưu ảnh vào `docs/anh_chup/TASK-023/pixel/`.

## Không làm trong phiếu này

Mua gói trả tiền, nhân vật B, đổi số liệu đòn, đổi đài đấu, đổi menu, sửa model trong VRoid.

## Điều kiện đạt

- [ ] Test EditMode: exit 0, tất cả đạt; **5 mã băm không đổi**; `Combat/`, `Flow/`, `Data/Moves/` không đổi
- [ ] Bảng "ô animation → clip" trong báo cáo; bảng ImpactTime trước và sau khi đổi
- [ ] Thêm test: bộ animation của Lăng Sương không để trống ô nào; Y Bot P2 vẫn dùng bộ cũ
- [ ] `-chupanh` trên **bản build cuối cùng**, chế độ thường: exit 0, đủ 12 ảnh trong `docs/anh_chup/TASK-023/`, đã commit
- [ ] `-chupanh -pixel`: exit 0, đủ 12 ảnh trong `docs/anh_chup/TASK-023/pixel/`, đã commit
- [ ] `02`, `11`: Lăng Sương đứng thế cầm kiếm, **không** còn thế đấm bốc; tay trái kiếm chỉ (nếu tay trái trống)
- [ ] `08`: lưỡi kiếm đi qua hộp đỏ
- [ ] `02`, `09`: có viền sáng, áo trắng tách rõ khỏi nền
- [ ] 5 lần `-chupanh` liên tiếp ở 1920×1080, chế độ thường: chậm nhất < 25 ms. Thêm 1 lần với `-pixel`: ghi trung bình và chậm nhất
- [ ] Mọi `.cs` ≤ 400 dòng; `MatchRunner.cs` ≤ 250
- [ ] Build `BuildScript.BuildWindows`: ghi exit code; `git status` sạch trước khi viết báo cáo
- [ ] Phần kiểm tra bằng mắt tả đúng ảnh. Không chắc thì ghi "không chắc"
- [ ] **(chủ dự án)** So sánh ảnh thường và ảnh pixel, chọn hướng art

---

## Báo cáo (người làm điền)

**Bảng ô animation → clip:**

**ImpactTime trước / sau:**

**Kiếm chỉ (cách làm):**

**Viền sáng, camera (số liệu trước / sau):**

**Chế độ pixel (cách làm, độ phân giải, nhận xét):**

**Exit code test, build, chụp ảnh; 5 mã băm:**

**Thời gian khung: 5 lần thường + 1 lần pixel:**

**Kiểm tra bằng mắt từng ảnh:**

**`git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
