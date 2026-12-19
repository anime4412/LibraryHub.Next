# LibraryHub.Online — Hệ thống Quản lý Thư viện Trực tuyến (Cloud Deploy)

Phiên bản triển khai trực tuyến của hệ thống thư viện trên **.NET 10, ASP.NET Core MVC, EF Core 10 / PostgreSQL (Neon), ASP.NET Core Identity, SignalR, Docker (Render)**, tích hợp kệ sách 3D tương tác, Blog & phòng thảo luận thời gian thực, thanh toán VietQR (SePay / Casso) và **Trợ lý AI Gemini** truyền phát trực tiếp (SSE).

- **Trang web đang chạy:** https://libraryhub-online.onrender.com/
- **Kho mã nguồn:** https://github.com/anime4412/LibraryHub.Next (nhánh **`online`**)

---

## 1. Phân biệt các nhánh Git

| Nhánh | Mục đích | Cơ sở dữ liệu & Triển khai | Điểm khác biệt chính |
|---|---|---|---|
| **`online`** *(nhánh này)* | Triển khai web trực tuyến trên Render | **PostgreSQL (Neon)** + Docker | Có **Trợ lý AI Gemini (SSE)**, **Blog & Phòng thảo luận SignalR + mục Tim bạn thích**, **Kệ sách 3D**, **đăng nhập nhanh phục vụ demo** |
| **`main`** | Bản đồ án chạy cục bộ (Nhóm 3) | **SQL Server / LocalDB** | 6 MVC Controller, 2 SignalR Hub, kèm script SQL đầy đủ và bộ tài liệu/báo cáo |

---

## 2. Tính năng nổi bật

- **Trang chủ kệ sách 3D (`/`):** Kệ sách cong 3D tương tác kéo/cuộn/phím mũi tên, tự nhận diện sách mới lên kệ, xem trước bìa 3D, đồng bộ giao diện Sáng / Tối toàn trang.
- **Kho sách (`/catalog`, `/books`) & Chi tiết sách (`/books/{id}`):** Tìm kiếm thông minh tiếng Việt không dấu/lỗi chính tả nhẹ, lọc theo thể loại/tác giả/còn sẵn, xem giá bìa niêm yết, thời hạn mượn tiêu chuẩn, đánh giá sao, bình luận, yêu thích, đặt trước và gợi ý đọc sách bằng Gemini AI.
- **Trợ lý Thư viện AI (`GEMINI AI · TRỰC TUYẾN`):** Truyền phát SSE (`/api/v1/help/chat/stream`), đọc chính xác danh mục và quy định từ hệ thống, hỗ trợ kiểm tra phiếu mượn/hạn trả/điểm uy tín cho độc giả đã đăng nhập, nút `+ Giỏ` ngay trong khung chat, và nút chuyển sang **Yêu cầu hỗ trợ** gặp nhân viên thật.
- **Blog & Phòng thảo luận riêng (`/blog`, `/blog/{id}`):** Mỗi bài viết mở sẵn một phòng chat trực tuyến qua SignalR, đính kèm sách trong kho, tải ảnh minh họa nén WebP, thả tim thật lưu riêng vào mục **Tim bạn thích**, lọc theo chủ đề/tìm kiếm/đã thích, ghim/khóa/sửa/xóa bài.
- **Không gian độc giả (`/me/*`):** Tổng quan & điểm uy tín độc giả (kèm công thức minh bạch), giỏ mượn, phiếu mượn đang xử lý + mã QR nhận/trả sách, lịch sử phiếu mượn (đã trả, đã hủy, mất/hư hỏng kèm bộ lọc), gia hạn trực tuyến, đặt trước, thanh toán phạt VietQR (SePay / Casso), sách yêu thích, thông báo, thẻ độc giả điện tử có mã QR.
- **Quản trị & Thủ thư (`/admin/*`):** Quản lý kho sách, danh mục, vòng đời sách, duyệt phiếu mượn/trả/gia hạn, xử lý phạt & đối soát VietQR Webhook, gửi email nhắc sắp đến hạn/quá hạn tự động, quản lý độc giả/nhân sự, phân quyền RBAC, kiểm duyệt bình luận, hỗ trợ real-time và nhật ký kiểm toán.
- **Đường dẫn chuyển hướng:** `/help` tự động chuyển hướng sang `/blog`. Đường dẫn đăng nhập/đăng ký là `/login` và `/register`.

---

## 3. Cấu trúc mã nguồn

```text
src/
  LibraryHub.Domain/          Entity, enum, domain rules & SystemSettings
  LibraryHub.Application/     Use case mượn/trả/gia hạn/phạt/đặt trước/quyền
  LibraryHub.Infrastructure/  EF Core (Npgsql/PostgreSQL), Identity, SMTP, persistence
  LibraryHub.Web/             MVC, API v1, SignalR, Gemini AI, Blog, VietQR, Razor UI
tests/
  LibraryHub.UnitTests/       Kiểm thử đơn vị nghiệp vụ, chatbot & PostgreSQL
  LibraryHub.IntegrationTests/ Kiểm thử tích hợp (cần chuỗi kết nối phù hợp)
Dockerfile                    Build & đóng gói chạy trên Render
```

---

## 4. Chạy local & Triển khai Render

### Biến môi trường chính

| Khóa cấu hình / Env | Vai trò |
|---|---|
| `ConnectionStrings__DefaultConnection` | Chuỗi kết nối PostgreSQL (Neon hoặc PostgreSQL local) |
| `Gemini__ApiKey` *(hoặc `GEMINI_API_KEY`)* | Khóa API Google Gemini cho Trợ lý AI & phân tích sách |
| `Gemini__Model` | Model Gemini chính (mặc định `gemini-flash-lite-latest`) |
| `Email__PublicBaseUrl` | URL công khai dùng trong liên kết email nhắc hạn (tự fallback sang `RENDER_EXTERNAL_URL` nếu chạy trên Render) |
| `Email__Smtp__*` | Cấu hình SMTP gửi email nhắc hạn & đặt lại mật khẩu |
| `Payments__VietQr__*` | Cấu hình tài khoản nhận VietQR và `WebhookApiKey` cho SePay/Casso |
| `Authentication__Google__*`, `Authentication__Facebook__*` | OAuth đăng nhập ngoài (chỉ bật khi cấu hình đủ khóa) |

*Không commit mật khẩu, API key hoặc chuỗi kết nối thật vào Git.*

### Build & Kiểm thử

```powershell
dotnet build LibraryHub.Next.slnx --configuration Release
dotnet test tests/LibraryHub.UnitTests/LibraryHub.UnitTests.csproj --configuration Release
```

---

## 5. Tài khoản demo & Lưu ý bảo mật

- Hệ thống seed sẵn các vai trò mẫu qua `InitialAccountSeeder.cs` để phục vụ trình bày đồ án:
  - Quản trị viên: `admin@library.com`
  - Thủ thư: `librarian@library.com`
  - Độc giả: `reader@library.com`, `docgia@gmail.com`
- Bản demo `online` hiện bật nút **Đăng nhập nhanh (1 chạm)** trên thanh điều hướng và `/login` để thuận tiện trình bày (mật khẩu demo nằm trong mã nguồn `InitialAccountSeeder.cs`, không ghi trực tiếp trong README). Khi triển khai vận hành thực tế cần tắt tính năng đăng nhập nhanh, đổi toàn bộ mật khẩu mặc định và bật biến môi trường riêng trên máy chủ.
- Đăng ký độc giả mới tại `/register` kích hoạt tài khoản ngay để trải nghiệm liền mạch (không bắt buộc xác minh email SMTP); luồng liên kết OAuth bên ngoài vẫn kiểm tra trạng thái xác thực email của nhà cung cấp để bảo vệ tài khoản.
