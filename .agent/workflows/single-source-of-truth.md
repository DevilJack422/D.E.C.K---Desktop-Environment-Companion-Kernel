---
description: Quy chuẩn Single Source of Truth (SSOT), Strict Boundary, Dual-Track Collaboration, Đặc tả 5 phần và Audit Checklist cho dự án D.E.C.K
---

# QUY CHUẨN SINGLE SOURCE OF TRUTH (SSOT) & ĐẶC TẢ KỸ THUẬT — D.E.C.K

Tài liệu này là nguồn tham chiếu bắt buộc cho mọi Chặng (Stage) phát triển và mọi lần Review Code của dự án **D.E.C.K** (*Desktop Environment & Companion Kernel*).

---

## 1. Ranh giới làm việc & Quy chế Dual-Track Collaboration

### 1.1. Ranh giới bắt buộc (Strict Boundary)
- **Tuyệt đối không can thiệp codebase trực tiếp:** AI không tự ý tạo, sửa, ghi đè hay xóa bất kỳ file mã nguồn hoặc file cấu hình nào của dự án (`.cs`, `.xaml`, `.csproj`, `.json`, `.gitignore`...). Mọi đoạn mã XAML và đặc tả kỹ thuật chỉ trình bày trong khung chat để User tự thực hiện.
- **Ngoại lệ duy nhất được phép ghi file:** Các tài liệu quản lý dự án (`PROJECT_PLAN.md`, `PROGRESS_LOG.md`, `TEST_REPORT.log`) và quy chuẩn trong `.agent/workflows/`.

### 1.2. Phân tách 2 luồng
1. **Luồng 1 (UI/UX — Cung cấp XAML hoàn chỉnh trong khung chat):**
   - Áp dụng cho `Resources/Styles/`, `Resources/Themes/`, `Views/`, `Views/Controls/`.
   - Bắt buộc dùng `{DynamicResource ...}` cho mọi màu sắc, brush, độ mờ để hỗ trợ **Live Theme Switcher** không cần khởi động lại ứng dụng.
   - Tương thích đa DPI trên Windows 11 (`UseLayoutRounding="True"`, `SnapsToDevicePixels="True"`).
2. **Luồng 2 (Logic C# — Không viết sẵn code C# hoặc pseudocode dạng lệnh `SET/IF/THEN`):**
   - Trình bày ngắn gọn, tự nhiên, dễ hiểu bằng tiếng Việt:
     1. **Mục đích & Thành phần trong Class:** Class/Interface làm nhiệm vụ gì, gồm các hằng số, biến nội bộ, property, sự kiện và chữ ký hàm nào.
     2. **Luồng xử lý nghiệp vụ từng hàm:** Mô tả rõ thứ tự logic cần làm (kiểm tra điều kiện gì trước, biến đổi dữ liệu ra sao, phần nào cần gom hàm con để tránh lặp, phần nào chạy nền hay trên UI Thread, cập nhật trạng thái gì ở cuối).
     3. **Lưu ý & Bẫy kỹ thuật:** Chỉ ra các điểm dễ vấp (xung đột WPF/WinForms, thread-safety, hàm bị ẩn gợi ý trên IDE, vòng đời tài nguyên).

---

## 2. Quy chuẩn SSOT & Coding Standards

### 2.1. Cấm Magic Number & Magic String
- **Không** gõ cứng số nghiệp vụ, kích thước lưới, khoảng thời gian (`ms`/`s`), ngưỡng biên, đơn vị quy đổi (`1024`), đường dẫn cục bộ, tên file JSON, hay Resource Key trong thân hàm.
- **Ngoại lệ duy nhất:** Các hằng số toán học cơ bản `0`, `1`, `-1`, `/ 2`, `% 2`.
- **Phân cấp hằng số:**
  - Dùng nội bộ 1 class: khai báo `private const` hoặc `private static readonly` ở đầu class, đặt tên `PascalCase` kèm hậu tố đơn vị (`Ms`, `Seconds`, `Days`, `Bytes`, `Percent`, `Px`).
  - Dùng chung từ 2 file trở lên: gom duy nhất về `Constants/AppConstants.cs`.

### 2.2. Nguyên tắc "1 Biến gốc – 1 Hàm gốc – 1 Class/Interface gốc"
- Luôn kiểm tra `Constants/AppConstants.cs`, `DisposableServiceBase`, và các helper dùng chung trước khi viết mới.
- Cấm copy-paste logic giữa các nhánh `if/else`, giữa các service hoặc view (tách thành `local function` hoặc `private/shared method`).

### 2.3. Interface-First & Vòng đời tài nguyên
- Mọi service trong `Services/` bắt buộc có cặp `I<Tên>Service.cs` và `<Tên>Service.cs`.
- Mọi service quản lý timer (`PeriodicTimer`, `DispatcherTimer`), khóa đồng bộ (`SemaphoreSlim`), event hệ thống, hoặc tài nguyên OS bắt buộc kế thừa `DisposableServiceBase` và giải phóng trong `Dispose(bool disposing)`.

### 2.4. Hiệu năng & Bộ nhớ (NFR)
- **RAM chạy nền < 50 MB.**
- Mọi tác vụ I/O, đo phần cứng, quét tiến trình, gọi Ollama REST API, tra lyrics `.lrc`, nén `.zip`, xử lý thumbnail ảnh phải chạy bất đồng bộ (`Task.Run` / `PeriodicTimer`), tuyệt đối không chặn UI Thread.
- Không cấp phát mảng/object thừa trong vòng lặp timer tần suất cao (Eye-Tracking, Blink, VU Meter, Hardware Polling).
- Tạm dừng hoặc giãn chu kỳ timer khi Dynamic Island thu gọn hoặc Control Deck bị ẩn.
- Hạn chế P/Invoke thô; ưu tiên API chuẩn .NET 10 / WPF / WinForms và các thư viện đã chọn (`H.NotifyIcon.Wpf`, `NHotkey.Wpf`, `Hardware.Info`).

### 2.5. Quy tắc đặt tên
- `PascalCase`: `class`, `interface` (tiền tố `I`), `enum`, `method`, `property`, hằng số (`const` / `static readonly`), tên file `.cs` / `.xaml`.
- `camelCase`: biến cục bộ, tham số hàm.
- `_camelCase`: field `private`.

---

## 3. Audit Checklist (Dùng khi Review Code mỗi Chặng)
1. **Build:** `dotnet build` đạt **0 Warning, 0 Error**.
2. **SSOT & DRY:** Không còn Magic Number / Magic String; không lặp code giữa các nhánh xử lý.
3. **Architecture:** Đủ cặp `I<Tên>Service` / `<Tên>Service`; kế thừa `DisposableServiceBase` nếu giữ tài nguyên cần giải phóng.
4. **Thread-Safety & Performance:** Đối tượng UI WPF chỉ khởi tạo/cập nhật bên trong `Dispatcher`; không `.Result` / `.Wait()` trên UI thread; không cấp phát thừa trong timer loop; timer biết pause/throttle khi ẩn.
5. **Security & Lifecycle:** `CommandSecurityGuard` tách bạch `Auto` vs `RequireConfirmation`; `ProtectedProcesses` bất khả xâm phạm; `SessionEnding` dọn Clipboard đúng lúc Shutdown (giữ khi Sleep); `PostDropCleanupDelayMs` hoạt động đúng cho Cargo Bay.
6. **UI/UX:** 100% màu sắc/brush dùng `{DynamicResource}`; đổi theme không cần restart; DPI scaling sắc nét.
