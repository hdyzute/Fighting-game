# TASK-021: Đưa nhân vật Lăng Sương (VRoid) vào game

Giai đoạn 3: nhân vật A. Trạng thái: **021A, 021B đã xong** (`f41413e` hồ sơ `FighterVisualProfile` + `YBot_P1/P2.asset`; `9f454b7` công cụ đo ImpactTime theo hồ sơ). **Việc còn lại là 021C dưới đây: giao cho anti/Codex ngay**, file model đã có.

## Vì sao có phiếu này

Nhân vật đang là hình nộm Y Bot của Mixamo. Đã chốt (mục 7 `KE_HOACH.md`): nhân vật dựng bằng **VRoid Studio**, xuất `.vrm`, animation lấy từ Mixamo. Chủ dự án **đã dựng và xuất bản đầu của Lăng Sương** (13/12/2026), nên không cần Lăng Sương `LangSuong` nữa: làm thẳng với Lăng Sương.

Phiếu này **chỉ đổi phần hình** của P1. P2 vẫn là Y Bot màu cam để so sánh. **`GamePK.Combat`, `GamePK.Flow` không đổi; 5 mã băm dấu vân tay (TASK-020) giữ nguyên.**

## File đầu vào (chủ dự án đã làm)

`game/Assets/_Game/Art/Characters/LangSuong/LangSuong.vrm` (16 MB, **chưa commit**, phải đi qua Git LFS: `.gitattributes` đã có `*.vrm`). PM đã đọc phần đầu file:

- **VRM 1.0** (`VRMC_vrm` 1.0, `VRMC_springBone`, `VRMC_materials_mtoon`), không phải 0.x. Dùng bộ nhập **`com.vrmc.vrm`** (Vrm10).
- 50.014 tam giác, 3 mesh (mặt, thân, tóc), 3 skin, 141 node, 14 vật liệu, 24 ảnh texture.
- Vật liệu: mặt (FaceMouth, EyeIris, EyeHighlight, EyeWhite, FaceBrow, FaceEyelash, FaceEyeline, Face_SKIN), Body_SKIN, HairBack, Hair, Tops, Bottoms, Shoes.
- Bản đầu: tóc đuôi ngựa đen xanh `#1C2230`, mắt xanh băng `#6E9FC4`, áo khoác trắng cổ cao, quần xám, giày. **Màu áo quần chưa đúng thiết kế** (sẽ sửa trong VRoid sau). Đường ống phải chạy lại được khi thả file mới đè lên.
- Thông tin bản quyền trong file: tác giả là chủ dự án; ô "dùng thương mại" đang là `personalNonProfit`, ô "bạo lực" đang tắt. Chủ dự án là tác giả nên không cản việc làm game. **Không sửa trong Unity**: chủ dự án sẽ chỉnh lại khi xuất lần sau. Chỉ ghi vào `Art/Characters/LangSuong/NGUON.md`.

## Việc cần làm

### 1. Cài UniVRM

- Cài **UniVRM** (bộ nhập VRM chính thức của cộng đồng VRM, `vrm-c/UniVRM` trên GitHub) qua Package Manager bằng **git URL có gắn tag phiên bản** trong `Packages/manifest.json`. Không chép mã nguồn vào `Assets/`.
- Chọn bản mới nhất chạy được với Unity 6000.6. Bắt buộc `com.vrmc.gltf` và `com.vrmc.vrm` (VRM 1.0, vì file Lăng Sương là 1.0). `com.vrmc.univrm` (0.x) thêm cũng được nhưng không bắt buộc. Ghi số phiên bản vào báo cáo.
- Biên dịch: 0 `error CS`, 0 `warning CS` trong code của mình (cảnh báo bên trong gói UniVRM thì ghi số lượng vào báo cáo, không phải sửa).

### 2. Hồ sơ hình của nhân vật (đã có từ 021A, chỉ bổ sung)

- Thêm ScriptableObject `FighterVisualProfile` (trong `GamePK.Runtime`), mỗi nhân vật một file, gồm:
  - model (prefab sinh ra từ `.vrm`, hoặc Y Bot);
  - bộ animation (`FighterAnimationSet`, dùng chung bộ Mixamo hiện tại);
  - chiều cao hiển thị mong muốn (mét), để model khớp với hộp trúng đòn (hurtbox), dù model gốc cao bao nhiêu;
  - vị trí và góc gắn kiếm vào xương tay phải;
  - bảng màu (màu sáng, màu tối, viền) dùng khi model không có texture;
  - có bật tóc, vải bay (spring bone) hay không.
- Đã có `YBot_P1.asset`, `YBot_P2.asset` (021A). Thêm `LangSuong.asset`.
- `ArenaSceneBuilder` đọc hồ sơ để dựng nhân vật thay vì viết cứng Y Bot. Cho P1 dùng `LangSuong`, P2 dùng `YBot`. Đổi qua lại chỉ cần sửa một dòng trong builder hoặc một ô trong scene, ghi rõ cách đổi trong báo cáo.

### 3. Tô màu anime cho model VRoid

Model VRoid dùng shader MToon và nhiều texture (da, mắt, tóc, áo). Không dùng thẳng MToon mà chuyển sang shader của mình, để nháy sáng (`_FlashColor`, `_FlashAmount`) và viền đen hoạt động giống Y Bot.

- Mở rộng `CelCharacter.shader` (hoặc tạo `CelCharacterTextured.shader` dùng chung phần nháy sáng và viền), thêm:
  - texture màu chính `_BaseMap`, có nhân `_BaseColor`;
  - màu vùng tối lấy từ `_ShadeColor` của MToon (hoặc texture vùng tối nếu có);
  - **cắt theo độ trong** (alpha cutout) cho lông mi, tóc mái, viền mắt;
  - độ dày viền theo từng vật liệu: **mặt, mắt, lông mi không có viền** (viền trên mặt nhìn rất bẩn), tóc và quần áo có viền.
- Script Editor chuyển vật liệu: đọc các vật liệu MToon của prefab sinh ra từ `.vrm`, tạo vật liệu mới dùng shader của mình, giữ texture và màu, lưu vào `Art/Characters/<Tên>/Materials/`. Chạy lại được nhiều lần (idempotent), không sửa tay file `.mat`.
- Nhân vật vẫn chỉ đổi màu bằng `MaterialPropertyBlock`, **không thay vật liệu lúc chạy** (luật từ TASK-018).

### 4. Gắn kiếm và animation

- Kiếm gắn vào `HumanBodyBones.RightHand` của Lăng Sương theo vị trí trong hồ sơ. Kiếm nằm đúng trong lòng bàn tay, lưỡi hướng theo cánh tay khi chém (kiểm tra trong `03`, `08`).
- Bộ animation Mixamo hiện tại chạy trên Lăng Sương qua Humanoid. Kiểm tra: không đứng chữ T, chân chạm sàn (không lơ lửng, không lún quá 3 cm), tay không xuyên vào người ở tư thế đứng thủ.
- Chạy lại hiệu chỉnh `ImpactTimeCalibrator` cho Lăng Sương (tay dài ngắn khác Y Bot nên khung kiếm chạm hitbox có thể lệch). Ghi kết quả vào báo cáo. **Không đổi số liệu đòn** trong `Data/Moves/`. Nếu lệch nhiều thì ghi vào báo cáo để PM quyết.

### 5. Tóc và vải bay

- Bật spring bone của VRM cho tóc (và váy nếu có). Đây là hình ảnh thuần túy: chạy ở `LateUpdate`, không ảnh hưởng logic.
- Khi dừng màn hình (hitstop, dừng tuyệt kỹ), tóc cũng dừng theo, không tiếp tục đung đưa.
- Khi bắt đầu hiệp mới hoặc nhân vật bị dịch chuyển tức thời (về vị trí xuất phát), đặt lại tóc để không bị giật văng.

### 6. Ảnh chụp và test

- `-chupanh` thêm ảnh `11_can_canh.png`: camera gần P1 đang đứng thủ, thấy rõ mặt, tóc, áo và kiếm, chiếm khoảng 70% chiều cao khung.
- Test EditMode:
  1. Hồ sơ `LangSuong.asset` hợp lệ: có model, avatar là Humanoid, có xương tay phải, chiều cao sau khi chỉnh tỉ lệ đúng giá trị trong hồ sơ (sai số ≤ 2 cm).
  2. Mọi vật liệu của Lăng Sương sau khi chuyển đều dùng shader của mình, có `_FlashAmount`; vật liệu mặt, mắt có độ dày viền bằng 0.
  3. Hồ sơ `YBot_P2.asset` dựng ra đúng như trước (vật liệu, tỉ lệ).

## Không làm trong phiếu này

Sửa model Lăng Sương trong VRoid (màu áo, kiểu áo), nhân vật B, animation mới, hiệu ứng băng riêng cho nhân vật, đổi số liệu đòn, đổi đài đấu, đổi menu. Không đổi hộp trúng đòn trong `Combat/`.

## Điều kiện đạt

- [ ] UniVRM cài qua `manifest.json` có tag phiên bản; ghi phiên bản
- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 3 test ở mục 6; **5 mã băm dấu vân tay không đổi**
- [ ] `GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi
- [ ] Không còn chỗ nào thay vật liệu nhân vật lúc chạy
- [ ] Chạy `-chupanh` trên **bản build cuối cùng**: exit code 0, đủ 11 ảnh trong `docs/anh_chup/TASK-021/`, đã commit
- [ ] `02`, `03`, `08`, `11`: P1 là Lăng Sương, đứng đúng tư thế (không chữ T), có màu texture, có viền ở tóc và áo, **mặt không có viền đen bẩn**, kiếm nằm trong tay
- [ ] `10` (P2 nháy) và một ảnh P1 bị trúng đòn: nháy sáng không làm mất texture hay viền
- [ ] `05`: P1 nhảy, tóc bay theo hướng hợp lý, không xuyên qua mặt
- [ ] Chạy `-chupanh` 3 lần liên tiếp ở 1920×1080: cả 3 lần chậm nhất < 25 ms; ghi trung bình, P99, chậm nhất
- [ ] Mọi file `.cs` ≤ 400 dòng; `MatchRunner.cs` ≤ 250; không viết dồn nhiều lệnh lên một dòng
- [ ] File `.vrm` đi qua Git LFS; ghi nguồn (tự dựng bằng VRoid Studio 2.17.1, ngày xuất, ảnh concept ở `docs/nhan_vat/anh/`) và thông tin bản quyền trong file vào `Art/Characters/LangSuong/NGUON.md`
- [ ] Build `BuildScript.BuildWindows`: ghi exit code
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] Phần kiểm tra bằng mắt **tả đúng những gì thấy trong ảnh**
- [ ] **(chủ dự án)** Lăng Sương trong game nhìn ra phong cách anime, không bẩn, không méo
- [ ] **(chủ dự án)** Đánh thử vài đòn: kiếm nằm trong tay, đòn chém nhìn trúng đúng lúc đối thủ bị trúng

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Phiên bản UniVRM, số cảnh báo bên trong gói:**

**Cách đổi nhân vật cho P1/P2:**

**Kết quả hiệu chỉnh ImpactTime cho Lăng Sương:**

**Kết quả từng điều kiện đạt:**

**Exit code test, build, chụp ảnh; 5 mã băm:**

**Thời gian mỗi khung, 3 lần chạy (trung bình / P99 / chậm nhất):**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
