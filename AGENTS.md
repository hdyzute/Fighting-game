# Luật làm việc cho Antigravity

Đọc file này trước mọi nhiệm vụ.

## Dự án

Game đối kháng 2.5D (nhân vật 3D, đánh trên mặt phẳng ngang), kiểu Street Fighter 6, điều khiển đơn giản như 2XKO. Chi tiết ở `KE_HOACH.md`.

- Unity **6000.6.10f1**, URP, C#, Input System mới (không dùng `UnityEngine.Input` cũ)
- Gốc repo: `C:\Dev\GamePK`
- Dự án Unity: `C:\Dev\GamePK\game`
- Phiếu việc: `docs/tasks/TASK-xxx.md`

## Vai trò

- Bạn (Antigravity): viết code, làm hình, làm chiêu theo phiếu việc.
- Claude: quản lý dự án, viết phiếu và nghiệm thu.
- Chủ dự án: quyết định cuối cùng, chơi thử.

## Cách làm một phiếu

1. Đọc hết phiếu trước khi sửa gì.
2. Chỉ làm đúng phần "Việc cần làm". Thấy việc khác nên làm thì ghi vào báo cáo, không tự làm.
3. Yêu cầu không rõ hoặc không làm được thì dừng lại và hỏi.
4. Tự kiểm tra các mục trong "Điều kiện đạt" mà bạn kiểm tra được. Mục ghi **(chủ dự án)** là việc người chơi thử, bạn không đánh dấu.
5. Commit, rồi điền phần "Báo cáo" ở cuối phiếu.

Trong báo cáo, ghi đúng sự thật: mục nào chưa kiểm tra được thì ghi "chưa kiểm tra", test lỗi thì dán lỗi.

## Quy tắc kỹ thuật

1. Logic chiến đấu là C# thuần, nằm trong assembly `GamePK.Combat`, **không tham chiếu UnityEngine** (asmdef bật `noEngineReferences`).
2. Logic chiến đấu chạy cố định **60 tick/giây**. Mỗi tick gọi một hàm `Tick(input người 1, input người 2)`; logic không biết thời gian thực.
3. Trạng thái trận đấu chỉ dùng **số nguyên**, không `float`/`double`: 1 mét = 1000 đơn vị, vận tốc tính theo đơn vị/tick. Lý do: kết quả phải giống hệt nhau trên mọi máy để sau này làm online và replay. Chỉ lớp chia nhịp tick (nhận thời gian trôi qua từ Unity) được dùng `double`.
4. Không dùng Rigidbody hay Collider của Unity cho di chuyển và đòn đánh. Tự tính hitbox, hurtbox.
5. Phần hiển thị (MonoBehaviour) chỉ **đọc** trạng thái từ logic rồi vẽ ra, không tự quyết định kết quả trận đấu.
6. Phần đọc phím chỉ tạo ra dữ liệu input cho mỗi tick. Logic không đọc bàn phím trực tiếp.
7. Thông số chiêu (khung ra đòn, khung trúng, khung hồi, sát thương, choáng, đẩy lùi) nằm trong file dữ liệu, không viết cứng trong code. Vì `GamePK.Combat` không dùng được ScriptableObject, dữ liệu chiêu là ScriptableObject trong `GamePK.Runtime`, khi vào trận thì chuyển sang class C# thuần của `GamePK.Combat`.
8. Logic mới phải có test EditMode.
9. Không sửa tay file `.unity`, `.prefab`, `.asset`. Cần tạo hoặc sửa scene, prefab thì viết script Editor rồi chạy bằng lệnh (xem dưới), để lần sau chạy lại được.
10. Chữ debug trên màn hình dùng `OnGUI`. Chưa dùng TextMeshPro hay UI Toolkit cho đến phiếu làm giao diện.

## Cấu trúc thư mục

```
game/Assets/_Game/
  Scripts/
    Combat/        C# thuần (asmdef GamePK.Combat)
    Runtime/       MonoBehaviour, hiển thị, input (asmdef GamePK.Runtime)
    Editor/        script Editor (asmdef GamePK.Editor, namespace GamePK.EditorTools)
  Data/Moves/      dữ liệu chiêu
  Scenes/
  Prefabs/
  Art/
  Tests/EditMode/  asmdef GamePK.Tests.EditMode
```

Không đặt namespace là `GamePK.Editor`: trùng tên với class `UnityEditor.Editor` và gây lỗi biên dịch.

## Git

- Mỗi commit bắt đầu bằng mã phiếu, ví dụ: `TASK-001: thêm vòng lặp 60 tick`.
- Không commit `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, file build.
- Luôn commit file `.meta` đi kèm.
- Ảnh, model, âm thanh đi qua Git LFS (đã khai báo trong `.gitattributes`).
- Không viết lại lịch sử (`reset --hard`, `push --force`).

## Lệnh chạy Unity bằng dòng lệnh

**Đóng Unity Editor trước**, nếu không lệnh sẽ báo dự án đang mở. Chạy trong PowerShell.

Chạy test EditMode:

```powershell
$p = Start-Process -Wait -PassThru "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -ArgumentList '-batchmode -projectPath C:\Dev\GamePK\game -runTests -testPlatform EditMode -testResults C:\Dev\GamePK\game\Logs\test-results.xml -logFile C:\Dev\GamePK\game\Logs\test.log'; "Exit code: $($p.ExitCode)"
```

Exit code `0` = tất cả đạt, `2` = có test lỗi (xem `test-results.xml`), số khác = không chạy được (xem `test.log`).

Chạy một hàm Editor (ví dụ dựng scene):

```powershell
$p = Start-Process -Wait -PassThru "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -ArgumentList '-batchmode -quit -projectPath C:\Dev\GamePK\game -executeMethod GamePK.EditorTools.ArenaSceneBuilder.Build -logFile C:\Dev\GamePK\game\Logs\editor.log'; "Exit code: $($p.ExitCode)"
```

Exit code `0` là chạy xong. Lỗi biên dịch C# cũng nằm trong file log, tìm chữ `error CS`.
