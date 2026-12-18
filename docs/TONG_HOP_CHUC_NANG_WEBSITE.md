# Đặc tả Chức năng Website Thư viện Trực tuyến

Tài liệu dưới đây mô tả trực tiếp từng chức năng đang vận hành trên Website Thư viện Trực tuyến (LibraryHub.Online) theo từng nhóm người dùng, bằng tiếng Việt phổ thông để bất kỳ ai cũng đọc hiểu dễ dàng.

---

## 1. Chức năng Công khai (Khách ghé thăm)

| STT | Tên chức năng | Đối tượng dùng | Đặc tả chi tiết chức năng |
|---|---|---|---|
| 1 | **Xem Trang chủ & Kệ sách 3D** | Mọi người dùng | Hiển thị các cuốn sách trên kệ sách 3D uốn cong, cho phép xoay chọn trực tiếp từng cuốn để mở xem thông tin. Sách mới nhập tự động hiển thị trên kệ kèm nhãn **"MỚI"**. Hiển thị danh mục thể loại, sách nổi bật và sách mới. |
| 2 | **Tìm kiếm & Lọc sách thông minh** | Mọi người dùng | Gõ tên sách, tên tác giả hoặc mã sách (hỗ trợ gõ tiếng Việt không dấu) để nhận kết quả gợi ý ngay lập tức. Tại kho sách, người dùng lọc theo thể loại, tác giả, tình trạng còn sách và sắp xếp thứ tự. |
| 3 | **Xem Chi tiết sách & Chia sẻ** | Mọi người dùng | Hiển thị ảnh bìa, tóm tắt nội dung, tác giả, nhà xuất bản, năm xuất bản, số trang, vị trí kệ sách trong thư viện, số bản còn có thể mượn, điểm đánh giá sao, bình luận và nút sao chép liên kết chia sẻ. |
| 4 | **Trò chuyện với Trợ lý AI** | Mọi người dùng | Đặt câu hỏi bằng tiếng Việt tự nhiên để được tư vấn quy định mượn trả hoặc gợi ý sách phù hợp theo nhu cầu, tâm trạng. Có sẵn nút đưa sách được gợi ý vào giỏ mượn và nút chuyển sang gửi yêu cầu hỗ trợ cho nhân viên. |
| 5 | **Đọc Blog & Xem Thảo luận** | Mọi người dùng | Xem danh sách các bài viết chia sẻ sách, bài hướng dẫn cộng đồng, bộ lọc chủ đề và đọc toàn bộ nội dung trò chuyện bên trong từng phòng thảo luận. |
| 6 | **Đăng ký tài khoản dùng ngay** | Khách chưa có tài khoản | Nhập họ tên, thư điện tử, số điện thoại và mật khẩu để tạo tài khoản độc giả. Tài khoản được kích hoạt sử dụng ngay lập tức mà không bị chặn chờ bước xác minh rườm rà. |
| 7 | **Đăng nhập, 1 chạm & Quên mật khẩu** | Mọi người dùng | Đăng nhập bằng tài khoản đã đăng ký, lấy lại mật khẩu qua thư điện tử, đăng nhập liên kết bên thứ ba (khi được bật) hoặc dùng nút **Đăng nhập nhanh 1 chạm** với 3 tài khoản mẫu (Độc giả, Thủ thư, Quản trị viên). |
| 8 | **Chuyển chế độ Sáng / Tối** | Mọi người dùng | Chuyển đổi toàn bộ giao diện website giữa nền Sáng và nền Tối dễ nhìn, ghi nhớ lựa chọn theo trình duyệt người dùng. |

---

## 2. Chức năng dành cho Độc giả

| STT | Tên chức năng | Đối tượng dùng | Đặc tả chi tiết chức năng |
|---|---|---|---|
| 9 | **Tổng quan cá nhân & Điểm uy tín** | Độc giả | Hiển thị số sách đang mượn, số sách cần trả gấp, tổng tiền phạt chưa nộp, chuỗi ngày đọc liên tiếp và **Điểm uy tín độc giả (thang 100 điểm)** tính từ lịch sử trả sách đúng hạn và mức độ tuân thủ quy định. |
| 10 | **Giỏ mượn sách & Tạo phiếu mượn** | Độc giả | Chọn nhiều cuốn sách cùng lúc vào giỏ mượn (tự động giữ nguyên giỏ nếu người dùng chọn sách trước rồi mới đăng nhập), nhập ghi chú và gửi phiếu mượn. Hệ thống tự kiểm tra hạn thẻ, độ tuổi phù hợp sách, giới hạn số sách mượn tối đa và tình trạng nợ phạt. |
| 11 | **Theo dõi phiếu & Tự hủy phiếu** | Độc giả | Xem tiến trình xử lý từng phiếu (Chờ duyệt -> Chờ đến lấy -> Đang mượn -> Đã trả), mở mã QR riêng của phiếu để quét khi nhận sách và tự hủy phiếu khi chưa nhận sách. |
| 12 | **Xin gia hạn sách trực tuyến** | Độc giả | Gửi yêu cầu xin gia hạn thêm ngày mượn kèm lý do ngay trên từng cuốn sách đang mượn (chỉ cho phép khi còn lượt gia hạn, không có nợ phạt và chưa có người khác đặt trước cuốn đó). |
| 13 | **Đặt trước sách đang hết** | Độc giả | Đăng ký giữ chỗ xếp hàng khi cuốn sách muốn mượn tạm hết bản khả dụng. Theo dõi vị trí hàng chờ, nhận thông báo khi sách sẵn sàng và hủy đặt trước nếu không còn nhu cầu. |
| 14 | **Xem & Nộp phạt qua mã chuyển khoản** | Độc giả | Xem chi tiết lý do và số tiền từng khoản phạt (trễ hạn, hư hỏng, mất sách). Quét mã QR chuyển khoản ngân hàng đã điền sẵn số tài khoản, số tiền và mã nội dung phạt; hệ thống tự động gạch nợ khi nhận giao dịch hoặc cho phép bấm báo đã chuyển khoản. |
| 15 | **Hồ sơ, Thẻ thư viện QR & Công khai** | Độc giả | Cập nhật thông tin cá nhân, đổi mật khẩu, xem thẻ thư viện điện tử có mã QR cá nhân, chọn tối đa 4 cuốn sách yêu thích trưng bày trên hồ sơ công khai và viết lời nhắn trên tường hồ sơ bạn đọc khác. |
| 16 | **Lịch sử đọc & Tủ sách Yêu thích** | Độc giả | Lưu lại số trang đang đọc dở ở từng cuốn sách để theo dõi tiến độ đọc và lưu giữ các cuốn sách yêu thích vào danh sách riêng. |
| 17 | **Đánh giá sao, Bình luận & Báo cáo** | Độc giả | Chấm điểm 1–5 sao, viết nhận xét, trả lời bình luận của người khác, thả thích bình luận và gửi báo cáo các bình luận có nội dung không phù hợp. |
| 18 | **Đăng bài Blog & Phòng chat riêng** | Độc giả (và Nhân sự) | Tạo bài viết mới kèm chủ đề, tự nén ảnh tải lên cho nhẹ dung lượng, đính kèm sách trong kho (người đọc bấm thêm giỏ mượn trực tiếp từ bài viết), chỉnh sửa hoặc xóa bài viết của mình. Mỗi bài viết có một phòng chat thời gian thực riêng để nhắn tin, trả lời nhau và sao chép liên kết mời người khác vào thảo luận. |
| 19 | **Thả tim, "Tim bạn thích" & Chi tiết lượt tim** | Độc giả (và Nhân sự) | Bấm thả tim hoặc bỏ tim trực tiếp ngoài danh sách hoặc trong chi tiết bài Blog, số tim cập nhật tức thì cho mọi người đang xem. Các bài đã tim được gom vào khu vực riêng **"Tim bạn thích"** để xem lại nhanh, kèm bảng **"Chi tiết lượt thả tim"** liệt kê rõ tên và vai trò của những người đã thích. |
| 20 | **Thông báo & Hỗ trợ trực tuyến** | Độc giả | Nhận danh sách thông báo sự kiện (duyệt phiếu, nhắc hạn, phạt, thu hồi sách, phản hồi hỗ trợ...), đánh dấu đã đọc. Tạo yêu cầu hỗ trợ mới và nhắn tin trực tiếp thời gian thực với thủ thư. |

---

## 3. Chức năng dành cho Thủ thư / Nhân viên Thư viện

| STT | Tên chức năng | Đối tượng dùng | Đặc tả chi tiết chức năng |
|---|---|---|---|
| 21 | **Duyệt hoặc Từ chối phiếu mượn** | Thủ thư | Kiểm tra danh sách phiếu chờ duyệt, đối chiếu tồn kho khả dụng (đã trừ số bản đang giữ chỗ cho người khác), phê duyệt giữ sách trong thời hạn đến lấy hoặc từ chối kèm lý do. |
| 22 | **Quét mã QR giao sách & Cho mượn tại quầy** | Thủ thư | Dùng webcam máy tính, ảnh QR hoặc máy quét mã đọc mã trên phiếu/thẻ độc giả để mở nhanh thông tin phiếu và xác nhận đã giao sách. Hỗ trợ lập phiếu mượn trực tiếp cho người đến quầy và in phiếu mượn giấy có sẵn mã QR. |
| 23 | **Duyệt gia hạn sách** | Thủ thư | Xem danh sách độc giả xin gia hạn, phê duyệt cộng thêm ngày trả mới hoặc từ chối để giữ nguyên hạn trả cũ. |
| 24 | **Ghi nhận trả sách & Tự động tính phạt** | Thủ thư | Ghi nhận trả đủ hoặc trả trước một phần số sách trên phiếu; chọn tình trạng sách khi trả (nguyên vẹn, hư hỏng theo phần trăm, hoặc mất). Hệ thống tự tính tiền phạt trễ hạn, hư hỏng hoặc đền bù mất sách và tự cộng/trừ lại số lượng tồn kho. |
| 25 | **Quản lý Thu phạt & Duyệt chuyển khoản** | Thủ thư | Thu tiền mặt tại quầy, duyệt hoặc từ chối xác nhận các giao dịch chuyển khoản ngân hàng của độc giả, hoặc miễn giảm tiền phạt khi cần. |
| 26 | **Quản lý Hàng chờ Đặt trước** | Thủ thư | Duyệt yêu cầu đặt trước, chuyển trạng thái sẵn sàng nhận khi có sách trả về và chuyển đổi trực tiếp thành phiếu mượn cho độc giả tới nhận. |
| 27 | **Quản lý Kho sách & Vòng đời sách** | Thủ thư, Quản trị | Thêm mới, sửa thông tin, tải ảnh bìa, xóa mềm đầu sách. Kiểm tra trước số phiếu bị ảnh hưởng rồi thực hiện tạm ngừng phục vụ, bảo trì, thu hồi khẩn cấp (tự hủy phiếu chờ và báo cho người đang mượn) hoặc khôi phục sách về bình thường. |
| 28 | **Quản lý 4 Danh mục nền** | Thủ thư | Thêm, sửa, xóa mềm Thể loại (kèm ảnh minh họa), Tác giả, Nhà xuất bản và Kệ sách vật lý; tự động chặn xóa nếu vẫn còn sách đang thuộc danh mục đó. |
| 29 | **Quản lý Bạn đọc & Khóa bình luận** | Thủ thư | Tìm kiếm, cập nhật hồ sơ độc giả, gia hạn thẻ, điều chỉnh hạn mức số sách mượn tối đa và khóa tạm thời hoặc vĩnh viễn quyền bình luận nếu vi phạm nội quy. |
| 30 | **Kiểm duyệt Bình luận, Blog & CSKH** | Thủ thư | Xem và xử lý báo cáo bình luận vi phạm; ghim bài viết quan trọng, khóa/mở khóa khung chat phòng thảo luận hoặc xóa bài Blog vi phạm; nhận xử lý, nhắn tin và đóng các phiếu hỗ trợ độc giả. |

---

## 4. Chức năng dành cho Quản trị viên & Tự động hóa Hệ thống

| STT | Tên chức năng | Đối tượng dùng | Đặc tả chi tiết chức năng |
|---|---|---|---|
| 31 | **Bảng điều khiển Thống kê & Xuất báo cáo** | Thủ thư, Quản trị | Theo dõi chỉ số vận hành qua 4 biểu đồ trực quan (xu hướng mượn trả, cơ cấu thể loại, tình trạng phạt, sức khỏe kho sách) và tải tệp bảng tính báo cáo. |
| 32 | **Quản lý Nhân viên & Chức vụ** | Quản trị viên | Thêm, sửa, cập nhật nghỉ việc nhân viên và chức vụ kèm kiểm tra quy tắc hợp lệ (độ tuổi lao động, giấy tờ tùy thân, số điện thoại, mức lương). |
| 33 | **Phân quyền chi tiết & Ghi đè từng nhân viên** | Quản trị viên | Cấu hình bộ quyền theo vai trò và cho phép bật hoặc tắt ghi đè từng quyền riêng lẻ cho từng nhân viên cụ thể; tự động thu hồi quyền khi nhân viên nghỉ việc và chặn tự hạ quyền của chính quản trị viên đang dùng. |
| 34 | **Cấu hình Quy định thư viện & Thư nhắc hạn** | Quản trị viên | Điều chỉnh các tham số vận hành: số ngày mượn, số sách mượn tối đa, mức phạt mỗi ngày quá hạn, số lần/số ngày gia hạn, thời gian nhắc hạn. Xem lịch sử gửi thư, gửi thư thử và kích hoạt kiểm tra nhắc hạn ngay. |
| 35 | **Phát thông báo chung & Đối soát ngân hàng** | Quản trị viên | Gửi thông báo toàn hệ thống tới mọi tài khoản người dùng; xem nhật ký đối soát giao dịch chuyển khoản ngân hàng và kiểm thử giả lập nhận giao dịch tự động. |
| 36 | **Nhật ký kiểm toán (Audit Log)** | Quản trị viên | Ghi lại toàn bộ lịch sử thêm, sửa, xóa dữ liệu (người thực hiện, thời gian, địa chỉ, chi tiết thay đổi trước và sau bằng tiếng Việt) kèm bộ lọc tra cứu. |
| 37 | **Tác vụ tự động chạy nền định kỳ** | Hệ thống tự động | Tự động kiểm tra định kỳ mỗi 5 phút: hủy các phiếu duyệt hoặc đặt trước quá hạn đến nhận để hoàn lại số lượng vào kho, chuyển trạng thái phiếu quá hạn trả, đồng thời gửi thông báo và thư điện tử nhắc hạn không trùng lặp. |
