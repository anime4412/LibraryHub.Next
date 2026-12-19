# LibraryHub.Next — Hệ thống Quản lý Thư viện Trực tuyến

**LibraryHub.Next** là hệ thống quản lý và tra cứu thư viện trực tuyến xây dựng theo kiến trúc **Modular Monolith / Clean Architecture 4 tầng** trên nền tảng **.NET 10, ASP.NET Core MVC (Razor Views), Minimal API (`/api/v1`), Entity Framework Core 10, ASP.NET Core Identity và SignalR**.

> **Đề tài đồ án:** Website Thư viện Trực tuyến — **Nhóm 3, Lớp SD22302**
> **Bản triển khai cloud (nhánh `online`):** https://libraryhub-online.onrender.com/

![Giao diện trang chủ LibraryHub](docs/screenshots/01_home_hero.png)

---

## Mục lục

- [1. Phân biệt các nhánh Git](#1-phân-biệt-các-nhánh-git)
- [2. Vì sao chọn .NET 10 + Razor/MVC](#2-vì-sao-chọn-net-10--razormvc)
- [3. Tính năng chính theo vai trò](#3-tính-năng-chính-theo-vai-trò)
- [4. Công nghệ & Kiến trúc hệ thống](#4-công-nghệ--kiến-trúc-hệ-thống)
- [5. Cấu trúc thư mục](#5-cấu-trúc-thư-mục)
- [6. Yêu cầu môi trường](#6-yêu-cầu-môi-trường)
- [7. Hướng dẫn cài đặt & chạy local (nhánh `main`)](#7-hướng-dẫn-cài-đặt--chạy-local-nhánh-main)
- [8. Cấu hình dịch vụ tùy chọn (User Secrets / Env)](#8-cấu-hình-dịch-vụ-tùy-chọn-user-secrets--env)
- [9. Tài khoản demo & Lưu ý bảo mật](#9-tài-khoản-demo--lưu-ý-bảo-mật)
- [10. Các nhóm API, QR, Webhook & SignalR chính](#10-các-nhóm-api-qr-webhook--signalr-chính)
- [11. Build & Kiểm thử](#11-build--kiểm-thử)
- [12. Di trú dữ liệu cũ (ETL & Upload)](#12-di-trú-dữ-liệu-cũ-etl--upload)
- [13. Tài liệu & Sơ đồ kèm theo](#13-tài-liệu--sơ-đồ-kèm-theo)

---

## 1. Phân biệt các nhánh Git

Kho mã nguồn này duy trì **2 nhánh tách biệt** cho hai môi trường triển khai khác nhau:

| Nhánh | Cơ sở dữ liệu | Môi trường | Mục đích & điểm chính |
|---|---|---|---|
| **`main`** *(hiện tại)* | **SQL Server / LocalDB** (`Microsoft.EntityFrameworkCore.SqlServer`) | Chạy local (Windows / Visual Studio 2026 / VS Code) | Bản đồ án **Nhóm 3 — SD22302**, gồm script SQL `45` bảng, `7` EF Core migrations, kiểm tra dữ liệu phía client cho 6 form Auth và ảnh mẫu cục bộ. |
| **`online`** | **PostgreSQL (Neon Serverless)** | Cloud (**Docker + Render Singapore**) | Bản triển khai công khai tại [libraryhub-online.onrender.com](https://libraryhub-online.onrender.com/). |

---

## 2. Vì sao chọn .NET 10 + Razor/MVC

Hệ thống là bài toán nghiệp vụ thư viện cỡ vừa, ưu tiên tính toàn vẹn giao dịch mượn–trả–phạt hơn là tách microservice:

- **Một modular monolith duy nhất:** Dễ phát triển, debug, đảm bảo transaction ACID nhất quán khi mượn/trả/tính phạt và chỉ cần một pipeline triển khai.
- **Razor Views kết hợp API v1 + SignalR:** Render HTML phía server nhanh, ít JavaScript; các phần cần tương tác tức thì (giỏ mượn, lọc kho sách, quét QR, thông báo, chat hỗ trợ, chatbot AI) dùng Minimal API (`/api/v1`) và SignalR.
- **Sẵn sàng mở rộng:** Toàn bộ nghiệp vụ ghi đã đi qua tầng `Application` và endpoint `/api/v1`, dễ tách SPA hoặc ứng dụng di động về sau nếu cần.

---

## 3. Tính năng chính theo vai trò

### Khách vãng lai
- Xem trang chủ, kệ sách 3D, danh mục thể loại, sách mới và sách nổi bật.
- Tra cứu nhanh không dấu (`Ctrl+K` qua `/api/v1/search/smart`) và lọc kho sách OPAC theo thể loại, tác giả, tình trạng tồn kho.
- Xem chi tiết đầu sách (vị trí kệ, tồn kho khả dụng, đánh giá sao, bình luận, chia sẻ liên kết).
- Hỏi đáp với **Trợ lý Thư viện AI** (`/api/v1/help/chat`, tích hợp Google Gemini kèm fallback nội bộ) và xem trang trợ giúp.
- Đăng ký tài khoản độc giả, đăng nhập (hỗ trợ OAuth 2.0 Google/Facebook khi cấu hình) và quên/đặt lại mật khẩu với kiểm tra dữ liệu trực tiếp trên trình duyệt.

### Độc giả
- Không gian cá nhân: theo dõi tổng quan, giỏ mượn sách (giữ giỏ nếu phải đăng nhập giữa chừng), gửi phiếu mượn kèm chống gửi lặp (`Idempotency-Key`).
- Xem tiến trình phiếu mượn, mã QR phiếu, tự hủy phiếu khi chưa giao sách và gửi yêu cầu gia hạn trực tuyến.
- Đặt trước sách đang tạm hết, theo dõi hàng chờ và hủy đặt trước khi chưa nhận sách.
- Xem chi tiết khoản phạt (trễ hạn, hư hỏng, mất sách), quét mã **VietQR (EMVCo NAPAS 247)** và báo đã chuyển khoản (hoặc tự động đối soát qua Webhook SePay/Casso).
- Quản lý hồ sơ cá nhân, thẻ thư viện điện tử có mã QR, lịch sử/tiến độ đọc, tủ sách yêu thích, ghim sách nổi bật trên hồ sơ công khai.
- Chấm điểm 1–5 sao, bình luận/trả lời, thích bình luận, báo cáo bình luận vi phạm.
- Nhận thông báo thời gian thực qua SignalR (`/hubs/notifications`) và tạo phiếu hỗ trợ chat trực tiếp với thủ thư (`/hubs/support`).

### Thủ thư / Nhân viên thư viện
- Duyệt hoặc từ chối phiếu mượn (đối chiếu tồn kho khả dụng sau khi trừ số bản giữ chỗ).
- Quét mã QR tại quầy bằng webcam hoặc ảnh tải lên (`jsQR 1.4.0`), lập phiếu mượn trực tiếp tại quầy (Walk-in) và in phiếu mượn có mã QR SVG.
- Duyệt/từ chối yêu cầu gia hạn sách.
- Ghi nhận trả sách (một phần hoặc toàn phần) theo tình trạng nguyên vẹn/hư hỏng/mất sách; hệ thống tự động tính tiền phạt và cập nhật tồn kho.
- Thu tiền phạt tại quầy, duyệt/từ chối chuyển khoản VietQR hoặc miễn giảm phạt.
- Quản lý hàng chờ đặt trước, kho sách (CRUD, upload ảnh bìa, tạm ngừng/bảo trì/thu hồi khẩn cấp/khôi phục sách) và 4 danh mục nền (Thể loại, Tác giả, Nhà xuất bản, Kệ sách).
- Quản lý hồ sơ bạn đọc, khóa/mở khóa quyền bình luận, kiểm duyệt báo cáo bình luận vi phạm và tiếp nhận/đóng yêu cầu hỗ trợ.

### Quản trị viên & Tự động hóa nền
- Dashboard thống kê bằng biểu đồ SVG nội bộ (`/api/v1/reports/overview`) và xuất báo cáo CSV (`/admin/exports/{kind}.csv`).
- Quản lý nhân viên, chức vụ (kiểm tra tuổi, CCCD, SĐT Việt Nam, mức lương) và phân quyền **RBAC theo vai trò + ghi đè riêng lẻ từng nhân viên** (`Allow`/`Deny`).
- Cấu hình quy định thư viện (hạn mượn, số sách tối đa, mức phạt/ngày, gia hạn, nhắc hạn email).
- Phát thông báo broadcast, xem nhật ký kiểm toán (`AuditLogs`), lịch sử đối soát thanh toán (`/api/v1/admin/webhooks/logs`) và giả lập webhook kiểm thử (`/api/v1/admin/webhooks/simulate`).
- Tác vụ nền **`PickupExpirationWorker`** chạy định kỳ mỗi **5 phút** để hủy phiếu duyệt/đặt trước quá hạn nhận, đánh dấu phiếu quá hạn và phối hợp **`BorrowReminderEmailService`** gửi email nhắc hạn không trùng lặp.

---

## 4. Công nghệ & Kiến trúc hệ thống

| Tầng / Thành phần | Công nghệ & Phiên bản (nhánh `main`) | Vai trò |
|---|---|---|
| Runtime & Ngôn ngữ | **.NET 10 (`net10.0`)**, C# (`Nullable=enable`, `TreatWarningsAsErrors=true`) | Nền tảng backend, SSR, API và kiểm thử |
| Web & Realtime | **ASP.NET Core MVC (Razor Views)**, Minimal API (`/api/v1`), **SignalR** (`2` hubs) | Giao diện người dùng, REST API, thông báo & chat hỗ trợ realtime |
| ORM & CSDL | **EF Core `10.0.9`**, **SQL Server / LocalDB** (`7` migrations) | Lưu trữ quan hệ, ACID transaction, khóa dòng & tối ưu truy vấn |
| Xác thực & Phân quyền | **ASP.NET Core Identity `10.0.9`**, Google/Facebook OAuth `10.0.9` | Cookie auth, Lockout, vai trò (`Administrator`, `Staff`, `Reader`) và RBAC override |
| QR & Thanh toán | **QRCoder `1.6.0`**, **jsQR `1.4.0`**, EMVCo VietQR, SePay/Casso Webhook | Sinh mã QR SVG phía server, quét webcam phía client và đối soát chuyển khoản |
| Frontend & Giao diện | **Bootstrap 5** (`@layer`), Vanilla ES6+, `<dialog>`, Three.js, GSAP, Lenis, Anime.js | Giao diện responsive, kệ 3D, biểu đồ SVG nội bộ, validate form trực tiếp |
| Cache & Nén | `IMemoryCache` (`CatalogReadCache`), Brotli & Gzip | Tăng tốc tìm kiếm OPAC tức thì và nén phản hồi HTTP |
| AI & Email | **Google Gemini API** (tùy chọn), `System.Net.Mail` (SMTP) | Trợ lý AI hỏi đáp sách/quy định và gửi email nhắc hạn/xác thực |

> Chi tiết thêm xem tại [`STACK.md`](STACK.md) và [`ARCHITECTURE.md`](ARCHITECTURE.md).

---

## 5. Cấu trúc thư mục

```text
LibraryHub.Next/
├── src/
│   ├── LibraryHub.Domain/           # Thực thể, enum tiếng Việt, ngoại lệ & quy tắc miền
│   ├── LibraryHub.Application/      # Use case mượn/trả/đặt trước/phạt/quyền, interface
│   ├── LibraryHub.Infrastructure/   # LibraryDbContext, Identity, SQL Server, 7 migrations, SMTP
│   └── LibraryHub.Web/              # 6 MVC Controllers, Razor Views, API v1, 2 SignalR Hubs,
│                                    # QRCoder/VietQR, GeminiChatbotService, Workers, wwwroot/
├── tests/
│   ├── LibraryHub.UnitTests/        # Kiểm thử đơn vị nghiệp vụ cốt lõi
│   └── LibraryHub.IntegrationTests/ # Kiểm thử tích hợp với SQL Server
├── database/
│   └── LibraryHubNext_Full_Schema_And_Data.sql  # Script idempotent 45 bảng + 8 danh mục + 32 sách
├── migration/                       # Script ETL chuyển đổi dữ liệu cũ & script copy upload
├── docs/
│   ├── BaoCao_Website_ThuVienTrucTuyen_Nhom3.docx
│   ├── BaoCao_LibraryHub_Online_TB02357_NguyenHuuDuong.docx
│   ├── diagrams/                    # 45 sơ đồ StarUML (HTML/PNG) + ERD Explorer tương tác
│   ├── screenshots/                 # 28 ảnh chụp màn hình thực tế
│   └── *.md                         # Kiến trúc, bàn giao, SQL Express, Email, OAuth, Di trú
├── ARCHITECTURE.md
├── DESIGN.md
├── STACK.md
├── Directory.Build.props
├── Directory.Packages.props
├── LibraryHub.Next.slnx
├── .env.example
└── showcase-libraryhub.html
```

---

## 6. Yêu cầu môi trường

- **Hệ điều hành:** Windows 10/11 (khuyến nghị khi dùng SQL Server LocalDB).
- **SDK:** [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`net10.0`).
- **IDE:** Visual Studio 2026 (workload **ASP.NET and web development**) hoặc Visual Studio Code + C# Dev Kit.
- **Cơ sở dữ liệu:** Microsoft SQL Server 2019/2022 hoặc SQL Server LocalDB (`(localdb)\MSSQLLocalDB`).
- **Công cụ EF Core CLI** *(nếu chạy migration qua terminal)*:

```powershell
dotnet tool install --global dotnet-ef
```

---

## 7. Hướng dẫn cài đặt & chạy local (nhánh `main`)

### Bước 1: Clone repo và vào đúng nhánh

```powershell
git clone https://github.com/anime4412/LibraryHub.Next.git
cd LibraryHub.Next
git checkout main
```

### Bước 2: Khởi tạo CSDL (chọn 1 trong 2 cách)

#### Cách A — Dùng .NET User Secrets + EF Core Migrations *(khuyên dùng)*

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=LibraryHubNext;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;" --project src/LibraryHub.Web
dotnet restore
dotnet ef database update --project src/LibraryHub.Infrastructure --startup-project src/LibraryHub.Web
```

#### Cách B — Chạy trực tiếp script SQL đầy đủ

Mở **SQL Server Management Studio (SSMS)** (hoặc `sqlcmd`) và chạy file idempotent:

```text
database/LibraryHubNext_Full_Schema_And_Data.sql
```

Script tự động tạo đủ **45 bảng** (`__EFMigrationsHistory` + 44 bảng ứng dụng) kèm dữ liệu mẫu **8 danh mục** và **32 đầu sách** sử dụng bộ ảnh WebP cục bộ đã được đưa sẵn vào `src/LibraryHub.Web/wwwroot/uploads/` (`32` bìa `seed-*.webp`, `16` ảnh danh mục, `3` ảnh editorial).

> Xem hướng dẫn riêng cho SQL Server Express tại [`docs/SQL-EXPRESS-SETUP.md`](docs/SQL-EXPRESS-SETUP.md).

### Bước 3: Chạy ứng dụng

```powershell
dotnet run --project src/LibraryHub.Web
```

Hoặc mở **`LibraryHub.Next.slnx`** bằng Visual Studio 2026, chọn **`LibraryHub.Web`** làm Startup Project và nhấn `F5` / `Ctrl+F5`.

- Địa chỉ mặc định (`Properties/launchSettings.json`): **`https://localhost:49239`** hoặc **`http://localhost:49240`**
- Kiểm tra tình trạng dịch vụ: **`/health`**

---

## 8. Cấu hình dịch vụ tùy chọn (User Secrets / Env)

Không ghi mật khẩu, API key hoặc connection string thật vào `appsettings*.json` hay `.env.example`. Trong môi trường phát triển, dùng `dotnet user-secrets`; trên môi trường triển khai, truyền biến môi trường tương ứng (ASP.NET Core ánh xạ `__` thành `:`):

| Nhóm | Khóa cấu hình (`:` / `__`) | Mục đích |
|---|---|---|
| CSDL *(bắt buộc)* | `ConnectionStrings:DefaultConnection` | Chuỗi kết nối SQL Server (ứng dụng sẽ dừng an toàn nếu để trống) |
| Trợ lý AI Gemini | `Gemini:ApiKey`, `Gemini:Model` | Bật chatbot AI thật (mặc định model `gemini-flash-lite-latest`) |
| Email SMTP | `Email:Smtp:Host`, `Port`, `Username`, `Password`, `FromAddress`, `FromName`, `Email:PublicBaseUrl` | Gửi email xác thực, đặt lại mật khẩu và nhắc hạn mượn trả |
| OAuth 2.0 | `Authentication:Google:ClientId` / `ClientSecret`, `Authentication:Facebook:AppId` / `AppSecret` | Bật đăng nhập bằng Google / Facebook |
| VietQR Webhook | `Payments:VietQr:BankBin`, `BankName`, `AccountNumber`, `AccountName`, `StaticQrImagePath`, `WebhookApiKey` | Cấu hình tài khoản nhận phạt VietQR và xác thực webhook SePay/Casso |

Ví dụ cấu hình SMTP & Google OAuth:

```powershell
dotnet user-secrets set "Email:Smtp:Host" "smtp.gmail.com" --project src/LibraryHub.Web
dotnet user-secrets set "Email:Smtp:Port" "587" --project src/LibraryHub.Web
dotnet user-secrets set "Email:Smtp:Username" "<email_gui_thu>" --project src/LibraryHub.Web
dotnet user-secrets set "Email:Smtp:Password" "<mat_khau_ung_dung>" --project src/LibraryHub.Web
dotnet user-secrets set "Email:Smtp:FromAddress" "<email_gui_thu>" --project src/LibraryHub.Web
dotnet user-secrets set "Email:Smtp:FromName" "LibraryHub" --project src/LibraryHub.Web
dotnet user-secrets set "Authentication:Google:ClientId" "<google_client_id>" --project src/LibraryHub.Web
dotnet user-secrets set "Authentication:Google:ClientSecret" "<google_client_secret>" --project src/LibraryHub.Web
```

Xem chi tiết tại [`docs/EMAIL-SETUP.md`](docs/EMAIL-SETUP.md) và [`docs/OAUTH-CONFIGURATION.md`](docs/OAUTH-CONFIGURATION.md).

---

## 9. Tài khoản demo & Lưu ý bảo mật

Khi ứng dụng khởi động trên cơ sở dữ liệu quan hệ, `InitialAccountSeeder` tự động đồng bộ role Identity, mã quyền RBAC, ảnh danh mục mặc định và **4 tài khoản demo** phục vụ kiểm thử/đồ án:

| Vai trò | Email |
|---|---|
| Quản trị viên (`Administrator`) | `admin@library.com` |
| Thủ thư (`Staff`) | `librarian@library.com` |
| Độc giả (`Reader`) | `reader@library.com` |
| Độc giả (`Reader`) | `docgia@gmail.com` |

> **Lưu ý bảo mật:**
> - Xem mật khẩu khởi tạo trực tiếp trong `src/LibraryHub.Web/InitialAccountSeeder.cs` khi chạy đồ án local; **hãy đổi mật khẩu hoặc tắt seed tài khoản demo trước khi vận hành thực tế**.
> - Các form xác thực (`Login`, `Register`, `ForgotPassword`, `ResetPassword`, `ExternalLoginConfirmation`, `ExternalLoginLink`) đã được bổ sung kiểm tra dữ liệu phía client (`applyClientValidation` trong `wwwroot/js/app.js`) song song với validation phía server.
> - Hệ thống kiểm tra CSRF bằng `AntiForgeryToken` cho MVC và header `X-LibraryHub-Request` cho Minimal API, kết hợp Lockout khi đăng nhập sai nhiều lần.
> - Theo ghi chú trong [`STACK.md`](STACK.md), các gói `Identity 10.0.9` hiện còn cảnh báo `NU1902`/`NU1903` (đang được cho phép qua `WarningsNotAsErrors`), nên nâng cấp bản vá khi đưa lên môi trường sản xuất.

---

## 10. Các nhóm API, QR, Webhook & SignalR chính

| Kênh / Prefix | Mô tả |
|---|---|
| `/api/v1/books`, `/api/v1/search/smart` | Tra cứu, lọc OPAC, tìm kiếm tiếng Việt không dấu tức thì |
| `/api/v1/borrows`, `/api/v1/reservations` | Giỏ mượn, tạo phiếu mượn idempotent, duyệt/giao/trả, gia hạn, đặt trước |
| `/api/v1/moderation`, `/api/v1/support` | Kiểm duyệt bình luận vi phạm, tạo và xử lý phiếu hỗ trợ độc giả |
| `/api/v1/employees`, `/api/v1/readers` | Quản lý nhân sự, chức vụ, phân quyền RBAC và hồ sơ độc giả |
| `/api/v1/help/chat` | Hỏi đáp với Trợ lý Thư viện AI (`GeminiChatbotService`) |
| `/api/v1/reports/overview`, `/admin/exports/{kind}.csv` | Số liệu biểu đồ Dashboard và xuất báo cáo CSV |
| `/qr/slip/{id}.svg`, `/qr/reader/{id}.svg`, `/qr/book/{id}.svg`, `/qr/vietqr/{fineId}.svg` | Sinh mã QR SVG cho phiếu mượn, thẻ độc giả, sách và chuyển khoản VietQR |
| `/webhooks/sepay`, `/webhooks/casso` | Nhận callback đối soát chuyển khoản tự động (kèm công cụ giả lập `/api/v1/admin/webhooks/simulate` và nhật ký `/api/v1/admin/webhooks/logs`) |
| `/hubs/notifications`, `/hubs/support` | Kênh WebSocket SignalR cho thông báo hệ thống và chat hỗ trợ trực tiếp |
| `/health` | Kiểm tra tình trạng hoạt động của ứng dụng |

---

## 11. Build & Kiểm thử

```powershell
dotnet build LibraryHub.Next.slnx --configuration Release
dotnet test tests/LibraryHub.UnitTests/LibraryHub.UnitTests.csproj --configuration Release
dotnet test tests/LibraryHub.IntegrationTests/LibraryHub.IntegrationTests.csproj --configuration Release
```

- Toàn bộ solution hiện có **94** phương thức kiểm thử xUnit (`[Fact]` / `[Theory]`) chia thành `LibraryHub.UnitTests` và `LibraryHub.IntegrationTests` (yêu cầu SQL Server local khả dụng cho integration test).

---

## 12. Di trú dữ liệu cũ (ETL & Upload)

1. Sao lưu (backup) CSDL cũ và thư mục `wwwroot/uploads`; thu hồi toàn bộ OAuth/SMTP secret cũ.
2. Tạo CSDL mới bằng EF Core migration (`dotnet ef database update`).
3. Chỉnh tên DB nguồn/đích trong `migration/01-migrate-data.sql` và chạy thử trên **bản sao**.
4. Chạy các truy vấn đối soát ở cuối script để kiểm tra số lượng và ràng buộc.
5. Chạy `migration/02-copy-uploads.ps1` với tham số `-WhatIf` trước, kiểm tra danh sách rồi mới chép thật.
6. Thực hiện UAT và cutover theo [`docs/MIGRATION.md`](docs/MIGRATION.md).

> Không chạy ETL trực tiếp trên CSDL production ở lần đầu tiên.

---

## 13. Tài liệu & Sơ đồ kèm theo

| Tài liệu | Nội dung |
|---|---|
| [`docs/BaoCao_Website_ThuVienTrucTuyen_Nhom3.docx`](docs/BaoCao_Website_ThuVienTrucTuyen_Nhom3.docx) | Báo cáo đồ án cập nhật của **Nhóm 3 — SD22302** |
| [`docs/BaoCao_LibraryHub_Online_TB02357_NguyenHuuDuong.docx`](docs/BaoCao_LibraryHub_Online_TB02357_NguyenHuuDuong.docx) | Bản báo cáo đối chiếu cho phiên bản `online` |
| [`docs/diagrams/index.html`](docs/diagrams/index.html) | Thư viện **45** sơ đồ StarUML (HTML/PNG) |
| [`docs/diagrams/00_ERD_Explorer_Interactive.html`](docs/diagrams/00_ERD_Explorer_Interactive.html) | Công cụ tra cứu ERD tương tác |
| [`showcase-libraryhub.html`](showcase-libraryhub.html) | Trang giới thiệu nhanh giao diện LibraryHub |
| [`docs/HANDOVER.md`](docs/HANDOVER.md) | Hướng dẫn bàn giao, mở bằng Visual Studio 2026 & demo |
| [`docs/SQL-EXPRESS-SETUP.md`](docs/SQL-EXPRESS-SETUP.md) | Thiết lập SQL Server Express / LocalDB |
| [`docs/EMAIL-SETUP.md`](docs/EMAIL-SETUP.md) & [`docs/OAUTH-CONFIGURATION.md`](docs/OAUTH-CONFIGURATION.md) | Cấu hình Gmail SMTP và Google/Facebook OAuth 2.0 |
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) & [`docs/FUNCTION-MATRIX.md`](docs/FUNCTION-MATRIX.md) | Kiến trúc chi tiết & ma trận chức năng |
| [`docs/MIGRATION.md`](docs/MIGRATION.md) & [`docs/VISUAL-TEST-REPORT.md`](docs/VISUAL-TEST-REPORT.md) | Hướng dẫn di trú dữ liệu & báo cáo kiểm thử giao diện |
