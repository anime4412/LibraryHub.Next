# Hướng dẫn đưa **LibraryHub Online** lên **Render (Docker) + Neon (PostgreSQL)**

Bản sao `LibraryHub.Online` đã được chuyển đổi hoàn toàn sang **PostgreSQL (Npgsql)**, tích hợp sẵn bộ dữ liệu sách + hình bìa + mã VietQR BIDV trong [SeedData/catalog-seed.json](src/LibraryHub.Web/SeedData/catalog-seed.json), lưu DataProtection keys vào database và có sẵn `Dockerfile` + `render.yaml`.

---

## Bước 1: Tạo Database PostgreSQL miễn phí trên Neon
1. Truy cập https://neon.tech → Đăng nhập bằng GitHub (**không cần thẻ Visa**).
2. Chọn **Create Project**:
   - Tên project: `libraryhub-online`
   - Postgres version: `16` hoặc `17`
   - Region: **AWS Asia Pacific (Singapore)** *(hoặc Tokyo để ping từ Việt Nam nhanh nhất)*.
3. Ở màn hình **Connection string**, copy nguyên chuỗi dạng `postgresql://neondb_owner:...@.../neondb?sslmode=require` (chọn mục **Pooled connection**).

---

## Bước 2: Đẩy thư mục `LibraryHub.Online` lên một GitHub Repository mới
Mở PowerShell tại `d:\test\LibraryHub.Online` và chạy:

```powershell
git remote add origin https://github.com/<USERNAME>/<TEN-REPO-MOI>.git
git push -u origin main
```

---

## Bước 3: Deploy Web Service lên Render
1. Truy cập https://dashboard.render.com → Đăng nhập bằng GitHub.
2. Chọn **New +** → **Blueprint** (hoặc **Web Service**):
   - Kết nối tới repo `<TEN-REPO-MOI>` vừa đẩy.
   - Nếu chọn **Blueprint**, Render sẽ tự đọc file [render.yaml](render.yaml) (chọn region Singapore, runtime Docker, plan Free, health check `/health`).
   - Nếu tạo **Web Service** thủ công:
     - Runtime: **Docker**
     - Region: **Singapore**
     - Instance Type: **Free**
     - Health Check Path: `/health`
3. Trong mục **Environment Variables**, điền các biến bắt buộc sau:

| Biến môi trường | Giá trị |
|---|---|
| `ConnectionStrings__DefaultConnection` | Chuỗi `postgresql://...` vừa copy từ Neon |
| `Email__PublicBaseUrl` | URL Render cấp cho bạn (vd: `https://libraryhub-online.onrender.com`) |
| `Email__Smtp__Host` | `smtp.gmail.com` |
| `Email__Smtp__Port` | `587` |
| `Email__Smtp__Username` | Gmail của bạn |
| `Email__Smtp__Password` | App Password 16 ký tự của Gmail |
| `Email__Smtp__FromAddress` | Gmail của bạn |
| `Payments__VietQr__WebhookApiKey` | Chuỗi bí mật bất kỳ để nối SePay / Casso |
| `Gemini__ApiKey` | *(Tùy chọn)* API Key Gemini cho chatbot AI |

4. Bấm **Deploy**. Khi container khởi động lần đầu, app sẽ tự:
   - Chạy EF Core Migration (`InitialPostgres`) tạo toàn bộ bảng trên Neon.
   - Khởi tạo tài khoản mẫu (`admin@library.com` / `Admin@123`, `librarian@library.com` / `Librarian@123`, `reader@library.com` / `Reader@123`).
   - Nạp toàn bộ **8 danh mục + 32 đầu sách** từ `SeedData/catalog-seed.json`.

---

## Bước 4: Giữ Render Free không bị ngủ (nhận Webhook & gửi Email nhắc hạn 24/7)
1. Vào https://uptimerobot.com hoặc https://cron-job.org (miễn phí).
2. Tạo monitor **HTTP(s)** ping tới `https://<ten-app>.onrender.com/health` mỗi **10 phút**.
3. Trong SePay / Casso, trỏ Webhook về:
   - SePay: `https://<ten-app>.onrender.com/webhooks/sepay`
   - Casso: `https://<ten-app>.onrender.com/webhooks/casso`
   - Kèm API Key trùng với `Payments__VietQr__WebhookApiKey`.
