# TASK-008: Đòn ngồi, đòn trên không, quét ngã

Giai đoạn 2 (phần 5/7). Trạng thái: **chờ làm**.

## Mục tiêu

Mỗi người có 9 đòn thay vì 3:

- **Ba đòn ngồi** đánh thấp: người đứng đỡ sẽ bị trúng.
- **Ba đòn trên không** đánh cao: người ngồi đỡ sẽ bị trúng.
- **Đòn ngồi Mạnh là đòn quét**: trúng thì đối thủ ngã.

Kết quả: đỡ không còn là "giữ lùi là xong", người đỡ phải đoán đứng hay ngồi. Nhảy qua đầu đối thủ rồi đánh từ phía sau (cross-up) cũng làm họ phải đoán hướng đỡ.

Giai đoạn 2 nay chia 7 phiếu: 004 đòn đứng, 005 cảm giác đánh, 006 đỡ đòn, 007 hiệp đấu, **008 đòn ngồi và trên không** (phiếu này), 009 nối đòn thành combo, 010 ném.

## Việc cần làm

### 0. Chuẩn bị

1. Commit riêng các file tài liệu Claude vừa sửa: `KE_HOACH.md`, `docs/tasks/TASK-007.md`, `docs/tasks/TASK-008.md`.
2. **Tách `Match.cs`** (đang 760 dòng): đưa luật hiệp (`InitializeRound`, `TickIntro`, `TickFighting` phần đồng hồ, `FinishRound`, `TickRoundEnd`, `TickMatchEnd`) sang file riêng, ví dụ `RoundFlow.cs`. Đòn ngồi và đòn trên không viết trong `AttackSystem.cs` hoặc file mới, **không** viết thêm vào `Match.cs`. Hết phiếu, `Match.cs` không quá 400 dòng. Commit riêng việc tách, chạy test trước khi commit.
3. **Script build:** thêm `GamePK.EditorTools.BuildScript.BuildWindows`, build scene `Arena` ra `game/Builds/GamePK.exe` (Windows 64-bit). Từ phiếu này, cuối mỗi phiếu chạy lệnh build và ghi exit code vào báo cáo để chủ dự án có bản chơi thử mới. Thư mục `game/Builds/` đã nằm trong `.gitignore`.

### 1. Sửa lỗi cũ: đứng hình giữa không trung khi hết hiệp

Hiện nay trong `RoundEnd`, chỉ người bị K.O. còn chuyển động. Người còn lại đang nhảy thì treo giữa không trung, đang ra đòn thì đứng im giữa đòn.

**Luật mới:** trong `RoundEnd` và `MatchEnd`, người không bị K.O. vẫn chạy như bình thường **với input coi như trống**:

- đang trên không thì rơi xuống, chạm đất, `Landing`, rồi `Standing`;
- đang ra đòn, bị khựng hoặc đang đỡ thì chạy hết rồi về `Standing`;
- **không** xét trúng đòn (hitbox còn lại không gây sát thương, không phát sự kiện `Hit` hay `Blocked`);
- vẫn chặn biên sàn và chặn hai người chồng lên nhau như bình thường.

### 2. Bộ đòn 9 ô

- `MoveSet` có thêm `CrouchLight`, `CrouchMedium`, `CrouchHeavy`, `AirLight`, `AirMedium`, `AirHeavy`. **Giữ** constructor 3 tham số cũ (6 ô mới để `null`), để test cũ chạy y nguyên.
- Ô `null` nghĩa là không ra đòn. Không được lấy đòn đứng thay vào ô trống.
- `MoveData` thêm `Knockdown` (`bool`, mặc định `false`). `Hitbox.Y` được phép âm, dùng cho đòn trên không đánh xuống dưới chân.
- `MoveAssetBuilder` tạo thêm 6 file trong `Data/Moves/`: `CrouchLight`, `CrouchMedium`, `CrouchHeavy`, `AirLight`, `AirMedium`, `AirHeavy`. **Đã có file thì không ghi đè.** `ArenaSceneBuilder` gán đủ 9 file cho cả hai người.
- Test vẫn tự tạo `MoveData` bằng code theo bảng dưới, không đọc asset.

### 3. Thông số

Cách đếm tick như TASK-004. Lợi thế = `Hitstun` (hoặc `Blockstun`) − (`Active` − 1 + `Recovery`), tính khi trúng ở tick active đầu tiên.

**Đòn ngồi** (`HitLevel = Low`):

| Đòn | Startup | Active | Recovery | Damage | Hitstun | Hitstop | Pushback | Blockstun | BlockHitstop | BlockPushback | Lợi thế khi trúng / khi bị đỡ |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Ngồi Nhẹ | 4 | 2 | 8 | 250 | 13 | 7 | 250 | 10 | 5 | 450 | +4 / +1 |
| Ngồi Vừa | 7 | 3 | 15 | 550 | 20 | 9 | 350 | 14 | 7 | 650 | +3 / −3 |
| Ngồi Mạnh (quét) | 10 | 3 | 24 | 900 | (ngã) | 11 | 600 | 18 | 9 | 1000 | ngã / −8 |

| Đòn | Hitbox X | Y | Rộng | Cao |
|---|---|---|---|---|
| Ngồi Nhẹ | 400 | 100 | 500 | 300 |
| Ngồi Vừa | 500 | 50 | 700 | 250 |
| Ngồi Mạnh | 550 | 0 | 800 | 250 |

Ngồi Mạnh có `Knockdown = true`, `Hitstun` để 0.

**Đòn trên không** (`HitLevel = High`; `Y` tính từ chân người đánh, âm là thấp hơn chân):

| Đòn | Startup | Active | Recovery | Damage | Hitstun | Hitstop | Pushback | Blockstun | BlockHitstop | BlockPushback |
|---|---|---|---|---|---|---|---|---|---|---|
| Không Nhẹ | 4 | 6 | 8 | 300 | 14 | 7 | 300 | 12 | 5 | 400 |
| Không Vừa | 6 | 5 | 12 | 550 | 18 | 9 | 350 | 15 | 7 | 500 |
| Không Mạnh | 9 | 5 | 14 | 850 | 21 | 11 | 400 | 18 | 9 | 600 |

| Đòn | Hitbox X | Y | Rộng | Cao |
|---|---|---|---|---|
| Không Nhẹ | 300 | −100 | 500 | 400 |
| Không Vừa | 150 | −300 | 700 | 450 |
| Không Mạnh | 450 | −350 | 700 | 500 |

Không Vừa có hitbox chìa ra sau lưng một chút, nên nó là đòn **cross-up** (nhảy qua đầu rồi đánh trúng từ phía sau).

**Hằng số mới** trong `CombatConfig`: `KnockdownTicks = 50`.

### 4. Luật

**Đòn ngồi:**
- Ra được từ `Standing` hoặc `Crouching` khi đang giữ bất kỳ hướng xuống nào (xuống, xuống-lùi, xuống-tiến). Không giữ xuống thì ra đòn đứng.
- Ra **ngay tick bấm**: đang đứng mà giữ xuống và bấm cùng tick thì ra đòn ngồi luôn, không phải ngồi trước 1 tick. Lỗi trễ 1 tick ghi ở TASK-004 được sửa luôn.
- Trong lúc ra đòn ngồi, hurtbox cao 1100 như khi ngồi.
- Hết đòn mà vẫn giữ xuống thì về `Crouching`, không thì về `Standing`.

**Đòn trên không:**
- Ra được khi đang `Airborne` (cả lúc bay lên lẫn rơi xuống). Không ra được trong `JumpSquat`, `AirHitstun` hay `KoLaunched`.
- **Mỗi cú nhảy chỉ một đòn.** Đòn đã hết mà vẫn còn trên không thì không bấm được đòn thứ hai.
- Ra đòn **không làm đổi đường bay**: vận tốc ngang và dọc chạy y như khi nhảy không đánh.
- Hurtbox trên không như cũ (`Y` đến `Y + 1500`).
- **Chạm đất khi đòn chưa hết:** đòn mất ngay ở tick chạm đất (không còn hitbox ở tick đó), rồi vào `Landing` 3 tick như cú nhảy thường.
- Trúng đối thủ đang đứng hoặc ngồi thì họ bị `Hitstun` trên đất như đòn đứng. Trúng đối thủ đang trên không thì họ bị `AirHitstun` như hiện nay.

**Hướng đỡ theo vị trí người đánh (cross-up):**
- Hướng lùi để đỡ = hướng **ra xa người đánh**, tính theo vị trí X của hai người ở tick đó, **không** theo hướng quay mặt của người đỡ.
- Hai người cùng X thì dùng hướng quay mặt như cũ.
- Với đòn đất bình thường, kết quả không đổi so với TASK-006.

**Bị ngã (`Knockdown`):**
- Trúng đòn có `Knockdown = true` (đỡ thì không tính) thì người bị đánh mất máu, rồi vào `KnockedDown` trong `KnockdownTicks`, đếm sau hitstop.
- Trong lúc nằm: **không có hurtbox** (không ai đánh trúng được), không nhận input, vẫn bị đẩy lùi theo `Pushback`.
- Hết thời gian thì đứng dậy về `Standing`, quay mặt về phía đối thủ, và ngay tick đó đã đi, đỡ hay đánh được (có tính bộ đệm phím).
- Trúng đòn quét lúc đang bị khựng (`Hitstun`) cũng ngã.
- K.O. vẫn như TASK-005: nằm luôn, không đứng dậy.

**Bị đánh trên không (`AirHitstun`): không có hurtbox.** Bị đánh khi đang nhảy thì rơi xuống mà không bị đánh thêm cho đến khi chạm đất. Việc này chặn chuyện tung đối thủ lên rồi đánh mãi không cho rơi. Nối đòn trên không để sau.

### 5. Hình ảnh (con nhộng, chưa phải nhân vật thật)

- **Đòn ngồi:** con nhộng ngồi thấp; kiếm đâm hoặc chém sát đất (Ngồi Mạnh quét một vòng cung thấp ngang mặt sàn). Vệt chém như cũ.
- **Đòn trên không:** kiếm chém chéo xuống dưới, phía trước. Không Vừa chém vòng ra cả sau lưng.
- **Ngã:** dùng lại dáng nằm khi K.O., rồi đứng dậy. Không làm chậm thời gian, không dùng chữ K.O.
- Hiệu ứng trúng, đỡ, rung màn hình và âm thanh dùng lại theo độ mạnh Nhẹ/Vừa/Mạnh. Thêm một tiếng "ngã xuống đất" từ gói Kenney đã có (ghi vào `CREDITS.md` nếu là file mới).
- F1 hiện đủ hitbox của đòn mới.

### 6. Test EditMode

1. **Đòn ngồi ra ngay:** đang đứng, giữ xuống và bấm Nhẹ cùng tick: Ngồi Nhẹ bắt đầu ngay tick đó. Giữ xuống-tiến cũng vậy. Suốt đòn, hurtbox cao 1100.
2. Ô đòn ngồi để `null` (bộ 3 đòn cũ): giữ xuống và bấm Nhẹ thì không ra đòn nào.
3. Đòn ngồi là `Low`: giữ lùi đứng thì bị trúng, giữ xuống-lùi thì đỡ được.
4. Lợi thế: khi bị đỡ, Ngồi Nhẹ +1, Ngồi Vừa −3, Ngồi Mạnh −8; khi trúng, Ngồi Nhẹ +4, Ngồi Vừa +3.
5. **Quét ngã:** Ngồi Mạnh trúng thì đối thủ vào `KnockedDown` và mất 900 máu. Trong lúc nằm, một đòn Nhẹ có hitbox đè lên chỗ nằm không trúng. Đứng dậy đúng 50 tick sau hitstop, quay mặt về đối thủ, và giữ lùi ngay tick đứng dậy thì đỡ được.
6. **Đòn trên không:** nhảy rồi bấm Nhẹ thì ra Không Nhẹ. Sau khi đòn hết, vẫn trên không, bấm Nhẹ lần nữa thì không ra.
7. Nhảy thẳng và bấm Mạnh ở tick thứ 5 trên không: chạm đất đúng tick như nhảy không đánh (41 tick trên không), X không đổi.
8. **Chạm đất giữa đòn:** bấm Không Mạnh lúc sắp chạm đất: tick chạm đất không còn hitbox, `Landing` đúng 3 tick, rồi đi được.
9. Đòn trên không là `High`: giữ xuống-lùi thì bị trúng, giữ lùi đứng thì đỡ được.
10. **Cross-up:** người 2 đứng ở X = 0, quay mặt sang trái. Người 1 ở trên không tại X = +300, Y = 600, vẫn quay mặt sang phải, đang ở tick active đầu tiên của Không Vừa (dựng trạng thái qua `internal set`). Người 2 giữ trái (ra xa người đánh) thì đỡ được; giữ phải thì bị trúng.
11. **Không đánh thêm khi đang bị đánh trên không:** người 1 nhảy, người 2 dùng Mạnh đứng đánh trúng. Trong lúc người 1 rơi, đòn Nhẹ của người 2 chồng lên không trúng. Sau khi người 1 chạm đất thì đánh trúng lại bình thường.
12. **Hết hiệp khi đang trên không:** người 1 K.O. người 2 bằng Không Mạnh. Người 1 vẫn rơi, chạm đất, về `Standing` trước khi hết `RoundEnd`. Giữ phím đi suốt `RoundEnd` cũng không đi được.
13. **Hết giờ khi đang nhảy** (dựng `TimerTicks` nhỏ): người đang nhảy rơi xuống chạm đất. Đòn đang ra dở chạy hết mà không gây trúng, dù hitbox đè lên đối thủ.
14. Tất định: 3000 tick input ngẫu nhiên (seed 12345, có đủ 9 đòn) với `MatchRules.Versus`, chạy hai lần: trạng thái và sự kiện từng tick giống nhau.

Mọi test cũ phải tiếp tục đạt và không được nới lỏng giá trị kiểm tra. Nếu một test cũ buộc phải đổi vì luật mới (ví dụ hướng đỡ theo vị trí), ghi rõ trong báo cáo: test nào, đổi gì, vì sao.

## Không làm trong phiếu này

Nối đòn (combo) và hủy đòn, giảm sát thương trong combo, bộ đếm combo (TASK-009); ném (TASK-010); đòn đặc biệt; đòn khi chạy; chọn nhân vật.

## Điều kiện đạt

- [ ] Test EditMode: exit code 0, tất cả đạt, có đủ 14 test ở mục 6
- [ ] `Match.cs` không quá 400 dòng; `MatchRunner.cs` không quá 250 dòng
- [ ] 9 file đòn trong `Data/Moves/` đúng bảng ở mục 3, file cũ không bị ghi đè
- [ ] Các luật kỹ thuật cũ vẫn đúng (UnityEngine, float/double, `set` công khai, Input cũ, không `TrailRenderer`)
- [ ] `BuildScript.BuildWindows` chạy được: ghi exit code và đường dẫn file `.exe`
- [ ] `git status` sạch ngay trước khi viết báo cáo; số liệu trong báo cáo đo ngay lúc viết
- [ ] **(chủ dự án)** Đối thủ đứng giữ lùi: đòn ngồi trúng. Đối thủ ngồi giữ lùi: đòn trên không trúng
- [ ] **(chủ dự án)** Quét ngã: đối thủ nằm rồi đứng dậy, trong lúc nằm không đánh trúng được
- [ ] **(chủ dự án)** Nhảy qua đầu đối thủ đang đỡ rồi đánh Không Vừa: phải giữ hướng ngược lại mới đỡ được

---

## Báo cáo (Antigravity điền)

**Đã làm:**

**Kết quả từng điều kiện đạt:**

**Exit code và số test:**

**Exit code build, đường dẫn `.exe`:**

**Test cũ phải đổi (nếu có):**

**Kết quả `git status` lúc viết báo cáo:**

**Vấn đề hoặc đề xuất:**
