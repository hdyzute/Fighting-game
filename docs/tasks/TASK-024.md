# TASK-024: Thay ma-nơ-canh cam bằng nhân vật B (thể tu) dựng bằng VRoid

Giai đoạn 4: nhân vật B, **phần hình**. Trạng thái: **chờ làm. Chủ dự án xuất `TheTu.vrm` xong mới giao.**

## Vì sao có phiếu này

Sau TASK-023, thứ xấu nhất trên màn hình là **nửa bên phải vẫn là Y Bot màu cam**. Nhân vật B theo kế hoạch là **thể tu**: luyện thân thể, đánh tay không, áp sát, màu đỏ cam. Bộ animation Mixamo cũ kiểu đấm bốc (đang làm Lăng Sương xấu đi) lại **rất hợp với thể tu**. Vì vậy phiếu này dùng lại bộ đó, không tốn tiền.

Phiếu này **chỉ đổi phần hình của P2**. Bộ chiêu riêng của B (lướt tới đấm, chụp quăng, né phản đòn, liên hoàn quyền) làm ở phiếu sau. Tạm thời B vẫn dùng số liệu đòn hiện tại.

**`GamePK.Combat`, `GamePK.Flow`, `Data/Moves/` không đổi; 5 mã băm giữ nguyên.**

## Chủ dự án làm trước (2–4 giờ, miễn phí, trong VRoid Studio)

Làm theo các bước trong `docs/nhan_vat/HUONG_DAN_VROID.md` (cài đặt, cách xuất file), nhưng thay thiết kế bằng:

- **Nam**, cao khoảng **1,80 m**, vai rộng, tay to. Kéo thanh trượt cơ bắp và độ rộng vai lên cao. Người phải **to hơn Lăng Sương rõ rệt** khi đứng cạnh nhau.
- **Tóc:** ngắn, dựng hoặc buộc chỏm, màu nâu đỏ sẫm `#5A2418`. Không để tóc dài (đánh tay không, cần nhìn rõ đầu).
- **Mắt:** màu hổ phách `#D98A2B`, mày rậm.
- **Áo:** để lộ tay. Áo ngắn tay hoặc áo không tay, màu **đỏ son `#B8322A`**. Dùng bộ đồ có sẵn trong VRoid rồi đổi màu bằng ô mã màu, không cần vẽ.
- **Quần:** dài, màu nâu đen `#2A1E1A`. Có đai vải màu cam `#E07A2E` thì tốt, không có thì bỏ qua.
- **Tay:** để trần, hoặc thêm băng quấn cổ tay (accessory có sẵn) nếu có.
- Không làm vũ khí.

Xuất **VRM** (1.0 là được). Chỉ cần giảm đa giác xuống khoảng 50 nghìn. Ở phần bản quyền, chọn *Allow* cho "Violent Usage" và "Commercial Usage". Lưu thành:
`C:\Dev\GamePK\game\Assets\_Game\Art\Characters\TheTu\TheTu.vrm`

Lăng Sương: nếu kịp thì tô lại áo trong VRoid (áo ngà `#F2EFE8`, đai xanh băng `#7CC8E8`, quần `#2E3A48`) rồi xuất đè `LangSuong.vrm`. Không bắt buộc.

## Việc cần làm

### 1. Đưa `TheTu.vrm` vào game cho P2

- Dùng lại đường ống của Lăng Sương: `VrmMaterialConverter`, `CelCharacterTextured`, `FighterVisualProfile`, `VrmSpringBoneController`. Tạo `TheTu.asset`.
- **Không gắn kiếm** cho thể tu. Thêm ô "không có vũ khí" trong hồ sơ. Vệt chém (`SwordTrail`) chuyển sang **vệt nắm đấm** theo xương tay đang đánh (tay phải hoặc tay trái tùy đòn), màu cam lửa. Đòn đá thì vệt theo bàn chân, nếu làm được.
- Animation: dùng bộ Mixamo cũ (`YBotAnimationSet` hoặc bản sao đặt tên `TheTuAnimationSet`). Đo lại ImpactTime bằng `ImpactTimeProfileMeasurer`, đo theo **nắm tay hoặc bàn chân** (không phải mũi kiếm), và được ghi vào bộ animation của thể tu. **Không đổi `Data/Moves/`.**
- Viền sáng sau lưng màu **cam ấm** (TASK-023 đã chuẩn bị sẵn).
- `ArenaSceneBuilder`: P1 = `LangSuong.asset`, P2 = `TheTu.asset`. Vẫn giữ `YBot_P2.asset` để đổi lại khi cần.

### 2. Chiều cao và hộp trúng đòn

Thể tu cao hơn, nhưng **hộp trúng đòn trong `Combat/` không đổi** ở phiếu này. Chỉnh `chiều cao hiển thị` trong hồ sơ sao cho người thể tu **không thò ra ngoài hộp xanh quá 10%** (kiểm tra trong `08_hitbox`). Ghi số đo vào báo cáo. Nếu phải thu nhỏ quá nhiều mới vừa, ghi lại để PM quyết có nới hộp trúng đòn ở phiếu bộ chiêu B hay không.

### 3. Ảnh chụp

- `-chupanh` vẫn 12 ảnh. Đổi `12_kiem_can_canh` thành `12_the_tu_can_canh`: cận cảnh thể tu đứng thủ, thấy rõ mặt, tóc, áo đỏ, nắm đấm.
- `10_nhay_sang` (P2 bị trúng): thể tu nháy sáng giữ texture và viền.

## Không làm trong phiếu này

Bộ chiêu riêng của B, đổi hộp trúng đòn, chọn nhân vật ở menu, âm thanh, sửa model trong VRoid.

## Điều kiện đạt

- [ ] Test EditMode: exit 0, tất cả đạt; **5 mã băm không đổi**; `Combat/`, `Flow/`, `Data/Moves/` không đổi
- [ ] Test mới: `TheTu.asset` hợp lệ (Humanoid, có xương hai tay, chiều cao đúng hồ sơ ± 2 cm, mọi vật liệu dùng shader của mình, mặt và mắt không có viền); thể tu không có kiếm
- [ ] `-chupanh` trên **bản build cuối cùng**: exit 0, đủ 12 ảnh trong `docs/anh_chup/TASK-024/`, đã commit
- [ ] `02`, `09`: không còn ma-nơ-canh. P2 là thể tu, đứng thủ quay về phía Lăng Sương, to hơn rõ rệt
- [ ] `08`: tay hoặc chân của đòn P2 (nếu có đòn P2 trong ảnh) và kiếm của P1 đi qua hộp đỏ. Thể tu không thò ra ngoài hộp xanh quá 10%
- [ ] `10`: thể tu nháy sáng không mất texture hay viền
- [ ] `12_the_tu_can_canh`: thấy rõ mặt và áo đỏ
- [ ] 5 lần `-chupanh` liên tiếp ở 1920×1080: chậm nhất < 25 ms
- [ ] `.vrm` đi qua Git LFS; ghi nguồn vào `Art/Characters/TheTu/NGUON.md`
- [ ] Mọi `.cs` ≤ 400 dòng; `MatchRunner.cs` ≤ 250
- [ ] Build `BuildScript.BuildWindows`: ghi exit code; `git status` sạch trước khi viết báo cáo
- [ ] Phần kiểm tra bằng mắt tả đúng ảnh. Không chắc thì ghi "không chắc"
- [ ] **(chủ dự án)** Đứng cạnh nhau, hai nhân vật nhìn ra hai phong cách khác nhau (kiếm tu nhẹ nhàng, thể tu nặng nề)

---

## Báo cáo (người làm điền)

**Đã làm:**

**Chiều cao hiển thị, tỉ lệ, so với hộp trúng đòn:**

**Vệt nắm đấm (cách làm):**

**ImpactTime thể tu trước / sau:**

**Exit code test, build, chụp ảnh; 5 mã băm:**

**Thời gian khung, 5 lần:**

**Kiểm tra bằng mắt từng ảnh:**

**`git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
