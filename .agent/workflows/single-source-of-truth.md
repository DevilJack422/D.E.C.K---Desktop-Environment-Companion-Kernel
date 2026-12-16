---
description: Quy chuẩn Single Source of Truth (SSOT), Coding Standards, Dual-Track Collaboration và Audit Checklist cho dự án D.E.C.K
---

# QUY CHUẨN SINGLE SOURCE OF TRUTH (SSOT) — D.E.C.K

Tài liệu này là nguồn tham chiếu bắt buộc cho mọi Chặng (Stage) phát triển và mọi lần Review Code của dự án **D.E.C.K** (*Desktop Environment & Companion Kernel*).

---

## 1. Quy chế Dual-Track Collaboration
1. **Luồng 1 (UI/UX — AI bàn giao XAML hoàn chỉnh):**
   - Toàn bộ XAML nằm trong `Resources/Styles/`, `Resources/Themes/`, `Views/`, `Views/Controls/`.
   - Bắt buộc dùng `{DynamicResource ...}` cho mọi màu sắc, brush, độ mờ, font-family để hỗ trợ **Live Theme Switcher** mà không cần khởi động lại ứng dụng.
   - Tương thích đa DPI trên Windows 11 (sử dụng đơn vị độc lập thiết bị DIU, `UseLayoutRounding="True"`, `SnapsToDevicePixels="True"`).
2. **Luồng 2 (Logic C# — AI chỉ bàn giao Đặc tả 4 bước, User tự viết code):**
   - AI **không** tự ý tạo hoặc ghi đè file `.cs` khi chưa được yêu cầu.
   - Mỗi thành phần C# được đặc tả theo đúng 4 mục:
     1. `Class / Interface`
     2. `Properties`
     3. `Method Signatures`
     4. `Workflow & Validation Rules`
   - User triển khai code C# và chạy `dotnet build` đạt **0 Warning, 0 Error**.

---

## 2. Quy chuẩn SSOT & Coding Standards

### 2.1. Cấm Magic Number & Magic String
- **Không** gõ cứng số nghiệp vụ, kích thước lưới, khoảng thời gian (`ms`/`s`), ngưỡng biên, đơn vị quy đổi (`1024`), đường dẫn cục bộ, tên file JSON, hay Resource Key trong thân hàm.
- **Ngoại lệ duy nhất:** Các hằng số toán học cơ bản `0`, `1`, `-1`, `/ 2`, `% 2`.
- **Phân cấp hằng số:**
  - Dùng nội bộ 1 class: khai báo `private const` hoặc `private static readonly` ở đầu class, đặt tên `PascalCase` kèm hậu tố đơn vị (`Ms`, `Seconds`, `Days`, `Bytes`, `Percent`, `Px`).
  - Dùng chung từ 2 file trở lên: gom duy nhất về `Constants/AppConstants.cs`.

### 2.2. Nguyên tắc "1 Biến gốc – 1 Hàm gốc – 1 Class/Interface gốc"
- Luôn kiểm tra `Constants/AppConstants.cs`, `DisposableServiceBase`, và các helper dùng chung (`Clamp`, format tốc độ/dung lượng, hash...) trước khi viết mới.
- Cấm copy-paste logic giữa các service hoặc view.

### 2.3. Interface-First & Vòng đời tài nguyên
- Mọi service trong `Services/` bắt buộc có cặp `I<Tên>Service.cs` và `<Tên>Service.cs`.
- Mọi service quản lý timer (`PeriodicTimer`, `DispatcherTimer`), event hệ thống, hoặc tài nguyên OS bắt buộc kế thừa `DisposableServiceBase` và giải phóng đúng cách trong `Dispose(bool disposing)`.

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
2. **SSOT:** Không còn Magic Number / Magic String; hằng số dùng chung nằm ở `Constants/AppConstants.cs`.
3. **Architecture:** Đủ cặp `I<Tên>Service` / `<Tên>Service`; kế thừa `DisposableServiceBase` nếu có timer/unmanaged/event subscription.
4. **Async & Performance:** Không `Thread.Sleep`, không `.Result` / `.Wait()` trên UI thread; không cấp phát thừa trong timer loop; timer biết pause/throttle khi ẩn.
5. **Security & Lifecycle:** `CommandSecurityGuard` tách bạch `Auto` vs `RequireConfirmation`; `ProtectedProcesses` bất khả xâm phạm; `SessionEnding` dọn Clipboard đúng lúc Shutdown (giữ khi Sleep); `PostDropCleanupDelayMs` hoạt động đúng cho Cargo Bay.
6. **UI/UX:** 100% màu sắc/brush dùng `{DynamicResource}`; đổi theme không cần restart; DPI scaling sắc nét.
