# Quy định cho `daypay-client`

Áp dụng cùng `../AGENTS.md`. Đối chiếu `../DayPay_SRS_v1_2.pdf`, đặc biệt mục 2–3, 12–16, trước khi thay đổi luồng hoặc giao diện.

## Công nghệ và cấu trúc

- Theo kiến trúc SRS: React Native, Expo, TypeScript, Expo Router, React Native Web, PWA và TanStack Query; một frontend cho Android, iOS, Web/PWA và Admin. Tổ chức route theo nhóm `(auth)`, `(user)`, `(admin)`; `/admin` dành cho Admin.
- Dùng cùng HTTPS REST API và hợp đồng ở mục 12–13 SRS. Không truy cập PostgreSQL trực tiếp; trong luồng User chỉ tải công của chính User, còn Admin đọc công qua API quản trị. Không tự tính tổng tiền làm nguồn dữ liệu chuẩn. Tiền VND nguyên, ngày gửi API dạng `YYYY-MM-DD`; biểu diễn ngày công theo `Asia/Ho_Chi_Minh`, tránh lệch ngày do chuyển sang UTC.
- Tải lại dữ liệu khi mở màn hình, sau thao tác và khi cần đồng bộ giữa thiết bị. Đổi tháng trên lịch chỉ đổi phần hiển thị; số công và tổng tiền luôn thuộc toàn bộ đợt mở.

## Luồng User

- Sau đăng nhập và thiết lập đợt, thao tác chấm công hôm nay cần một lần bấm. Trang chính ưu tiên tổng ngày, tổng tiền và nút chấm công; không tự ghi công khi mở ứng dụng. Chỉ cho chọn ngày từ `start_date` đến hôm nay; không hiển thị ngày nghỉ như bản ghi công.
- Hiển thị rõ trạng thái đang tải, thành công và lỗi. Chỉ báo ghi công thành công sau phản hồi server; vô hiệu hóa nút khi đang gửi. Khi mất mạng hoặc không rõ kết quả vì mất phản hồi, tải lại dữ liệu trước khi thử tiếp; không tự tạo trạng thái thành công giả.
- Trước khi bỏ công, chốt công hoặc hủy đợt, yêu cầu xác nhận. Nút hủy chỉ hiện cho đợt mở chưa có công; nếu server trả 409, tải lại dữ liệu và giải thích xung đột. Đợt đã chốt và chi tiết lịch sử chỉ đọc.
- Màn hình chốt hiển thị `start_date`, ngày công cuối, số công, đơn giá, tổng tiền; nêu rõ chốt nghĩa là đã nhận đủ tiền và cảnh báo nếu hôm nay chưa chấm. Gửi `expectedVersion`; khi xung đột phải yêu cầu xem lại số liệu trước khi chốt tiếp.
- Có màn hình đăng nhập, chờ duyệt, bắt đầu đợt, trang chính, chốt, lịch sử, tài khoản và đổi mật khẩu tạm theo SRS. Tài khoản Pending/Locked không vào dữ liệu công; phiên mật khẩu tạm chỉ dùng màn hình đổi mật khẩu.

## Xác thực và Admin

- Sau đăng nhập, điều hướng theo role. User không thấy menu Admin và không truy cập trang Admin; vẫn xử lý 401/403 từ API vì quyền được quyết định ở server. Hết phiên hoặc bị khóa thì xóa dữ liệu phiên phù hợp và đưa về đăng nhập.
- Native lưu JWT trong SecureStore. Web/PWA theo SRS lưu JWT trong localStorage để giữ phiên khi tải lại; tránh render HTML thô, hạn chế script bên thứ ba và hỗ trợ CSP chặt. Đăng xuất thiết bị này xóa token/cache cục bộ; đăng xuất mọi thiết bị gọi API rồi xóa token/cache và yêu cầu xác nhận trước thao tác.
- Facebook Login và nút liên kết Facebook phải bật/tắt theo cấu hình; không hiện là chức năng sẵn dùng khi Meta chưa cấu hình, thử nghiệm và phát hành. Không đặt JWT trong URL. Liên kết yêu cầu xác thực lại mật khẩu theo luồng API.
- Trang Admin chỉ cung cấp dashboard, danh sách/tìm/lọc/phân trang User, duyệt, khóa/mở khóa, tạo/reset mật khẩu, hỗ trợ Facebook-only, gỡ liên kết, xem công và nhật ký. Dữ liệu công và nhật ký chỉ đọc; không tạo nút chấm/sửa/chốt thay User hoặc nâng quyền Admin.
- Với thao tác Admin làm thay đổi trạng thái, hiện bước xác nhận và thông báo lỗi 403/409 phù hợp. Mật khẩu tạm được hiển thị một lần cho Admin sau tạo/reset; không lưu trong cache, log hoặc giao diện lịch sử.

## Giao diện và kiểm chứng

- Giao diện tiếng Việt, ưu tiên mobile, chữ tối thiểu 16 px, vùng bấm tối thiểu 44 × 44 px, tương phản rõ; dấu ✓ đi kèm màu. Website tự điều chỉnh theo màn hình.
- Kiểm thử các luồng bị ảnh hưởng theo TC trong SRS: công qua hai tháng, chấm lặp, mất mạng, chốt/hủy, lịch sử chỉ đọc, phân quyền Admin, đăng xuất một/mọi thiết bị và mật khẩu tạm. Kiểm tra trên Web và thiết bị/giả lập phù hợp khi thay đổi hành vi đa nền tảng.
