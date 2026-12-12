# Tải animation từ Mixamo (chủ dự án làm)

Mixamo là kho animation miễn phí của Adobe, được dùng trong game bán thương mại. Cần một tài khoản Adobe miễn phí; anti và Claude không đăng nhập thay bạn được. Tổng cộng mất khoảng 30–45 phút.

Trang: <https://www.mixamo.com>

## 1. Tải nhân vật hình nộm (1 lần)

Tab **Characters** → tìm `Y Bot` → **Download**:

| Mục | Chọn |
|---|---|
| Format | `FBX for Unity (.fbx)` |
| Pose | `T-pose` |

Lưu thành `Y_Bot.fbx`.

## 2. Tải animation

Tab **Animations**, tìm theo từ khóa trong bảng. Mỗi dòng chọn **1 animation** ưng ý nhất: xem thử trên hình nộm, ưu tiên động tác **gọn, rõ, có lực**.

**Trước khi bấm Download:**
- Nếu có ô **In Place**, phải **tích vào**. Game tự lo việc di chuyển, animation không được tự đi.
- Bấm **Download**:

| Mục | Chọn |
|---|---|
| Format | `FBX for Unity (.fbx)` |
| Skin | `Without Skin` |
| Frames per Second | `60` |
| Keyframe Reduction | `none` |

**Đặt tên file đúng cột "Tên file"** (anti dựa vào tên để gắn).

| Tên file | Dùng cho | Từ khóa tìm |
|---|---|---|
| `Idle.fbx` | Đứng thủ | `sword idle`, `fighting idle` |
| `WalkForward.fbx` | Đi tới | `sword walk` (tích In Place) |
| `WalkBack.fbx` | Đi lùi | `sword walk back`, `walking backwards` |
| `CrouchIdle.fbx` | Ngồi | `crouch idle`, `sword crouch` |
| `Jump.fbx` | Nhảy | `jump` (tích In Place) |
| `Land.fbx` | Chạm đất | `landing`, `jump land` |
| `AttackLight.fbx` | Nhẹ | `sword stab`, `thrust`, `sword attack` (nhanh) |
| `AttackMedium.fbx` | Vừa | `sword slash`, `outward slash` |
| `AttackHeavy.fbx` | Mạnh | `great sword slash`, `downward slash` |
| `CrouchLight.fbx` | Ngồi Nhẹ | `crouch attack`, `low stab` (không có thì bỏ trống) |
| `CrouchMedium.fbx` | Ngồi Vừa | `crouch slash`, `low sweep` (không có thì bỏ trống) |
| `CrouchHeavy.fbx` | Quét | `spin attack`, `sweep kick` |
| `AirAttack.fbx` | 3 đòn trên không | `jump attack`, `air slash` |
| `Projectile.fbx` | Phi Kiếm | `sword cast`, `spell cast`, `throw` |
| `Rush.fbx` | Ngự Kiếm Lướt | `dash attack`, `lunge` (tích In Place) |
| `AntiAir.fbx` | Hàn Nguyệt Trảm | `uppercut`, `upward slash`, `jump slash` |
| `Super.fbx` | Vạn Kiếm Quy Tông | `power up`, `charge`, `sword salute` |
| `Throw.fbx` | Ném | `grab`, `push`, `palm strike` |
| `Thrown.fbx` | Bị ném | `thrown`, `knocked back` |
| `Block.fbx` | Đỡ đứng | `sword block`, `block idle` |
| `CrouchBlock.fbx` | Đỡ ngồi | `crouch block` (không có thì bỏ trống) |
| `HitLight.fbx` | Bị trúng nhẹ | `hit reaction` (ngắn) |
| `HitHeavy.fbx` | Bị trúng mạnh | `big hit`, `stomach hit` |
| `KnockDown.fbx` | Ngã | `knocked down`, `falling back` |
| `GetUp.fbx` | Đứng dậy | `getting up`, `stand up` |
| `Victory.fbx` | Thắng | `victory`, `sword salute`, `cheering` |

**Thiếu vài dòng cũng không sao:** dòng nào không tìm được thì bỏ trống. Anti sẽ dùng tạm animation gần nhất. Động tác chưa ưng ý cũng không sao, sau này có thể thay bằng gói animation kiếm thuật mua riêng.

## 3. Đặt file

Chép tất cả file `.fbx` vào:

```text
C:\Dev\GamePK\game\Assets\_Game\Art\Characters\Mixamo\
```

Tạo thư mục nếu chưa có. File `.fbx` tự đi qua Git LFS (đã cài đặt sẵn). Xong thì giao [TASK-016](../tasks/TASK-016.md) cho anti.
