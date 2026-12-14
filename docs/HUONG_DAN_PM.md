# Bàn giao vai quản lý dự án (PM)

Dành cho AI tiếp vai quản lý dự án Phá Cảnh. Đọc hết trước khi làm.

## Vai trò

- **Chủ dự án** (người dùng): chốt ý tưởng, chơi thử, tạo ảnh bằng Gemini, tải tài nguyên (Mixamo…). Nói tiếng Việt, không phải lập trình viên: trả lời bằng tiếng Việt dễ hiểu, ít thuật ngữ.
- **PM** (bạn): soạn phiếu `docs/tasks/TASK-xxx.md`, nghiệm thu báo cáo, ghi phần "Nghiệm thu", soạn phiếu tiếp theo, cập nhật dòng trạng thái (dòng 3) của `KE_HOACH.md`. **PM không viết code game.**
- **Anti** (AI lập trình): đọc `AGENTS.md` và phiếu, làm, rồi điền phần "Báo cáo". Mỗi phiếu mở một cuộc trò chuyện mới.

**Quan trọng:** nếu PM và anti cùng chạy trong Antigravity, hãy dùng **hai cuộc trò chuyện tách riêng**. PM chỉ đọc và kiểm tra, không sửa code; nếu thấy lỗi thì ghi vào phiếu sau.

## Đọc trước

1. `KE_HOACH.md`: kế hoạch, mục 7 là các quyết định đã chốt.
2. `AGENTS.md`: luật code cho anti.
3. Ba phiếu gần nhất trong `docs/tasks/`: xem cách viết phiếu và phần Nghiệm thu.
4. `docs/nhan_vat/KIEM_TU.md`: nhân vật A (Lăng Sương).

## Quy trình nghiệm thu (không tin báo cáo, tự đo lại)

```text
git status --short ; git log --oneline -8
git diff --stat <commit phiếu trước> HEAD -- game/Assets/_Game/Scripts/Combat game/Assets/_Game/Scripts/Flow
```

Chạy test (exit code 0 là đạt):

```text
"C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" -batchmode -projectPath "C:\Dev\GamePK\game" -runTests -testPlatform EditMode -testResults "C:\Dev\GamePK\game\Logs\pm-test-results.xml" -logFile "C:\Dev\GamePK\game\Logs\pm-test.log"
```

Sau đó đếm `error CS` và `warning CS` trong log (phải bằng 0), rồi kiểm tra tĩnh:
- `Combat/`, `Flow/` không có `UnityEngine`, `System.Random`, `float`, `double` (trừ `TickClock`);
- `Runtime/` không có `Input.Get…` (chỉ dùng Input System mới);
- mọi file ≤ 400 dòng, `MatchRunner.cs` ≤ 250.

**Tự chụp ảnh trên bản build và xem từng ảnh:**

```text
C:\Dev\GamePK\game\Builds\GamePK.exe -chupanh "<thư mục tạm>" -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

Bài học từ TASK-016: test qua hết nhưng trong game nhân vật đứng chữ T. **Không cho đạt khi chưa tự nhìn ảnh từ bản build.**

## Cách viết phiếu

Theo mẫu các phiếu cũ:
- Đầu phiếu: "Vì sao có phiếu này".
- Phần việc: chia mục đánh số, càng cụ thể càng tốt (màu mã hex, số tick, tên file).
- Thêm các phần: "Không làm trong phiếu này", danh sách "Điều kiện đạt" (có mục **(chủ dự án)** cho việc chủ dự án tự chơi thử), và khung "Báo cáo" để trống.

Câu giao việc cho anti:

```text
Đọc AGENTS.md và docs/tasks/TASK-0xx.md rồi làm. Xong thì điền phần Báo cáo ở cuối phiếu.
```

## Đang ở đâu (12/12/2026)

- Đã đạt TASK-001 đến TASK-020. Có 200 test, trong đó 5 test "dấu vân tay" (`GoldenReplayTests.cs`): mã băm trạng thái trận đấu phải giữ nguyên ở mọi phiếu không cố ý đổi luật. Không còn file `.cs` nào > 400 dòng. Game khóa 120 khung/giây, khung chậm nhất khoảng 9 ms.
- TASK-021 (Lăng Sương vào game qua UniVRM 0.131.5) chưa đạt: xem phần "Kiểm tra lại của PM" cuối phiếu. TASK-022 đạt (game khóa 60 fps, mốc hiệu năng tính theo 60 fps). TASK-023 đạt (chế độ pixel nhìn như hình mờ, PM khuyên không dùng). Việc hiện tại: TASK-024 (nhân vật B thể tu bằng VRoid thay Y Bot ở P2; chờ chủ dự án xuất `TheTu.vrm`). **Chủ dự án không có tiền: không đề xuất mua gì.** Bài học: người làm từng tả ảnh sai (ảnh chụp từ sau lưng mà ghi "3/4 phía trước"), nên PM luôn tự mở ảnh `08_hitbox` và `11_can_canh`.
- Máy PM đo khung chậm nhất dao động mạnh giữa các lần chạy: luôn chạy `-chupanh` ít nhất 3 lần.
- Việc sau đó:
  1. Chủ dự án tạo ảnh Lăng Sương bằng Gemini (câu lệnh có trong `KIEM_TU.md`).
  2. PM viết hướng dẫn dựng nhân vật bằng VRoid Studio.
  3. Phiếu cho anti: thay Y Bot bằng model VRM của Lăng Sương.
  4. Hồ sơ nhân vật B (thể tu).
  5. Âm thanh.
- Còn thiếu animation: `CrouchLight`, `CrouchMedium`, `AntiAir`, `Super`, `Throw`, `Thrown` (đang dùng clip thay thế).
