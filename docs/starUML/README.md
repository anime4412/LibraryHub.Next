# Bộ sơ đồ StarUML — LibraryHub.Online

Thư mục này chứa file dự án gốc **StarUML (`.mdj`)** và toàn bộ **46 ảnh PNG** độ phân giải 2× theo phong cách cổ điển StarUML (nền lưới nhạt, viền đen sắc nét, bóng đổ nhẹ, chữ Arial chuẩn UML 2), đồng bộ trực tiếp theo mã nguồn nhánh `online` (`4babaa3`).

## Thành phần trong thư mục

- [`LibraryHub_Online.mdj`](./LibraryHub_Online.mdj) — File dự án StarUML gồm 7 gói (`UMLModel` / `ERDDataModel`) và đầy đủ 46 sơ đồ (kiểm tra tự động: `0` trùng `_id`, `0` tham chiếu `$ref` gãy). Có thể mở trực tiếp bằng StarUML Desktop để xem hoặc chỉnh sửa tiếp.
- [`png/`](./png/) — 46 ảnh PNG sắc nét (device scale factor `2x`) phục vụ chèn vào báo cáo hoặc trình chiếu giảng viên.

> Ghi chú kiểm chứng: máy tạo file hiện không cài sẵn ứng dụng StarUML Desktop ở đường dẫn mặc định nên `LibraryHub_Online.mdj` đã được kiểm tra toàn vẹn cấu trúc JSON và liên kết `$ref` theo đúng định dạng StarUML mẫu, chưa mở trực tiếp trong giao diện StarUML Desktop.

## Thông số hệ thống phản ánh trong bộ sơ đồ

- **Kiến trúc:** Clean Architecture (.NET 10, `net10.0`), **7 Controllers**, **95 Minimal API endpoints**, **3 SignalR Hubs** (`/hubs/notifications`, `/hubs/support`, `/hubs/blog`).
- **Cơ sở dữ liệu (PostgreSQL / Neon):** **38 bảng chính** (`AspNetUsers` + 37 bảng nghiệp vụ) / **45 bảng dữ liệu** (`46` kể cả `__EFMigrationsHistory`). Đã loại bỏ 3 bảng không còn dùng (`ReadingHistories`, `BookViewHistories`, `ProfileTagPins`).
- **Cập nhật nghiệp vụ mới nhất:**
  - Tách `/me/borrows` (phiếu đang xử lý) và `/me/history` (**Lịch sử phiếu mượn**, bỏ khái niệm *Lịch sử đọc*).
  - Chuẩn hóa đường dẫn API mượn/trả là `/api/v1/borrows/*`.
  - Đăng ký độc giả kích hoạt tức thì (`RequireConfirmedEmail = false`) tại `24_Seq_Register_InstantLogin.png`.
  - Phân quyền `/admin/employees` & `/api/v1/employees` chỉ dành cho `AdministratorOnly`.
  - Thông số gia hạn: `MaxExtensionDays = 7`, `MaxExtensionCount` mặc định `1` (môi trường live `2`).

## Danh mục 46 sơ đồ

### 1. Kiến trúc & Triển khai (3 sơ đồ — `01_Architecture_And_Deployment`)
- `png/01_System_Architecture.png`
- `png/02_API_SignalR_Webhook_AI_Architecture.png`
- `png/03_Deployment_Diagram.png`

### 2. Use Case (4 sơ đồ — `02_Use_Case_Model`)
- `png/04_UC_Overview.png`
- `png/05_UC_Guest_Reader.png`
- `png/06_UC_Librarian.png`
- `png/07_UC_Admin.png`

### 3. ERD Dữ liệu (6 sơ đồ — `03_Data_Model_ERD`)
- `png/08_ERD_Overview.png`
- `png/09_ERD_Catalog_Books.png`
- `png/10_ERD_Users_Staff_RBAC.png`
- `png/11_ERD_Circulation_Fines.png`
- `png/12a_ERD_Community.png`
- `png/12b_ERD_Support_Audit_Integration.png`

### 4. Class Diagram (3 sơ đồ — `04_Class_Model`)
- `png/13_Class_Circulation_Finance.png`
- `png/14_Class_Catalog_Identity_RBAC.png`
- `png/15_Class_Application_Services.png`

### 5. State Machine (4 sơ đồ — `05_State_Machines`)
- `png/16_State_BorrowSlip.png`
- `png/17_State_Book_Reservation.png`
- `png/18_State_Fine.png`
- `png/19_State_Support_Moderation.png`

### 6. Activity Diagram (4 sơ đồ — `06_Activity_Diagrams`)
- `png/20_Activity_Borrow_Return_Flow.png`
- `png/21_Activity_Reservation_Queue.png`
- `png/22_Activity_Book_Lifecycle.png`
- `png/23_Activity_VietQR_Webhook.png`

### 7. Sequence Diagram (22 sơ đồ — `07_Sequence_Diagrams`)
- `png/24_Seq_Register_InstantLogin.png`
- `png/25_Seq_Login_OAuth.png`
- `png/26_Seq_Forgot_Reset_Password.png`
- `png/27_Seq_Auth_RBAC_Permission.png`
- `png/28_Seq_OPAC_SmartSearch_3D.png`
- `png/29_Seq_BorrowCart_CreateSlip.png`
- `png/30_Seq_Approve_Reject_QR_Deliver.png`
- `png/31_Seq_WalkIn_Borrow_PrintSlip.png`
- `png/32_Seq_Extension_Request_Decision.png`
- `png/33_Seq_Return_Partial_Full_Fine.png`
- `png/34_Seq_Reservation_To_Borrow.png`
- `png/35_Seq_VietQR_Manual_And_Webhook.png`
- `png/36_Seq_Book_CRUD_UploadCover.png`
- `png/37_Seq_Book_Suspend_Recall_Restore.png`
- `png/38_Seq_Catalog_CRUD.png`
- `png/39_Seq_Reader_Management.png`
- `png/40_Seq_Employee_Position_RBAC.png`
- `png/41_Seq_Community_Rating_Comment_Moderation.png`
- `png/42_Seq_AI_Chatbot_Support_SignalR.png`
- `png/43_Seq_Background_Workers_Email_Notifications.png`
- `png/44_Seq_Dashboard_ExportCSV_Settings.png`
- `png/45_Seq_Blog_Realtime_Chat_Likes.png`
