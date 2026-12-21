# Quy định cho `daypay-backend`

Áp dụng cùng `../AGENTS.md`. Đối chiếu `../DayPay_SRS_v1_2.pdf`, đặc biệt mục 4–5, 8–16, trước khi thay đổi API, nghiệp vụ, bảo mật hoặc dữ liệu.

## Kiến trúc và API

- Theo SRS: ASP.NET Core Web API (.NET 10), EF Core, Npgsql, PostgreSQL; phân lớp nhẹ `Api`, `Application`, `Domain`, `Infrastructure`, `Tests`. Không thêm CQRS/MediatR hoặc lớp trừu tượng khi không có nhu cầu thực tế.
- Giữ hợp đồng REST ở mục 12–13 SRS: `/api/periods`, `/api/auth`, `/api/admin`; ưu tiên route cố định `/api/periods/current` trước route id. Ngày `YYYY-MM-DD`, tiền VND nguyên. Dùng 400 cho dữ liệu sai, 401 phiên sai, 403 thiếu quyền, 404 không tồn tại/không thuộc User, 409 xung đột, 429 giới hạn thử.
- Không tin `UserId`, role, số công hoặc tổng tiền từ client. Xác định chủ sở hữu từ phiên; Admin đọc công qua API quản trị riêng. Chỉ trả trường cần thiết, không trả `password_hash`, `token_version`, Facebook token hoặc bí mật khác.

## Đợt công và tính tiền

- Ngày công là ngày lịch `Asia/Ho_Chi_Minh`, lưu `date`; thời điểm kỹ thuật dùng `timestamptz`. Không dùng ngày UTC để suy ra ngày làm ở Việt Nam. Không ghi ngày tương lai/trước `start_date`, không tạo bản ghi ngày nghỉ hoặc tự chấm khi người dùng mở app.
- Một User chỉ có một đợt `Open`, các đợt không chồng lấn; đợt mới bắt đầu sau `end_date` của đợt Closed gần nhất. `daily_rate` là VND nguyên dương, cố định trong đợt. Tổng ngày = số bản ghi `attendances` của toàn đợt; tổng tiền = tổng ngày × đơn giá, dùng kiểu thập phân/chính xác, không dùng `float` hoặc tính theo tháng.
- `PUT` ngày công phải idempotent: gọi lặp hoặc hai thiết bị không tăng công thêm. `DELETE` ngày công gọi lặp không giảm thêm. Chỉ chủ đợt `Open` được ghi/bỏ; đợt `Closed` và lịch sử bất biến.
- Chốt cần ít nhất một ngày công và `expectedVersion` hợp lệ. Trong cùng transaction có khóa đợt, tính lại tổng, lưu `end_date` bằng ngày công lớn nhất, `closed_day_count`, `closed_total`, `closed_at`, đổi trạng thái và tăng `version`. `closed_at` là thời điểm bấm chốt, không phải `end_date`. Xung đột dữ liệu phải trả 409.
- Chỉ xóa đợt `Open` có 0 ngày công, sau khi khóa và kiểm tra trong transaction; đợt đã có công hoặc Closed trả 409, không đổi dữ liệu. Không có API sửa đơn giá sau khi tạo đợt trong MVP.

## Dữ liệu và giao dịch

- Dùng năm bảng chính theo SRS: `users`, `user_external_logins`, `admin_audit_logs`, `work_periods`, `attendances`; đặt tên PostgreSQL `snake_case`, UUID sinh ở Backend. Không thêm bảng nghiệp vụ ngoài MVP khi chưa có yêu cầu.
- Ràng buộc DB tối thiểu: `UNIQUE (work_period_id, work_date)`, một đợt Open/User bằng partial unique index, username duy nhất, `(provider, provider_user_id)` duy nhất và `(user_id, provider)` duy nhất. Duy trì check hợp lệ cho role/status, đơn giá, cặp username/password hash và dữ liệu chốt.
- Dùng transaction/khóa phù hợp khi mở, ghi/bỏ, chốt, hủy đợt; tạo/link Facebook; duyệt/khóa/reset; đăng xuất mọi thiết bị. Xử lý lỗi unique khi yêu cầu đồng thời. Quản lý thay đổi schema bằng EF Core migrations có kiểm soát; không làm mất lịch sử công.

## Xác thực, phân quyền và bảo mật

- Chỉ `Active` và đã đổi mật khẩu tạm mới dùng API nghiệp vụ. Admin không có đợt công, chỉ thao tác tài khoản role User, không tự khóa hoặc sửa Admin khác. Admin có quyền đọc ngày công/tiền công, không có quyền ghi, chốt hoặc xóa. Facebook lần đầu tạo User Pending và không cấp JWT; Pending/Locked không truy cập dữ liệu công.
- Trên mọi API bảo vệ, xác minh chữ ký, issuer, audience, role, status và `token_version` từ DB. Theo SRS: JWT User 30 ngày, Admin 12 giờ, phiên mật khẩu tạm 15 phút chỉ để đổi mật khẩu; không có refresh token trong MVP. Khóa, đổi/reset mật khẩu, gỡ Facebook và đăng xuất mọi thiết bị phải vô hiệu phiên cũ; đăng xuất một thiết bị không tăng `token_version`.
- Mật khẩu 8–128 ký tự, khác username, không thuộc danh sách phổ biến. Mật khẩu tạm sinh tự động dài ít nhất 12 ký tự, hết hạn sau 7 ngày, chỉ trả một lần khi tạo/reset. Dùng `PasswordHasher`; không lưu mật khẩu thuần, token hoặc secret trong Git/log. Giới hạn 5 lần đăng nhập sai trong 15 phút theo username + IP, khóa 15 phút và trả 429; thông báo lỗi không tiết lộ username tồn tại.
- Facebook OAuth xác minh ở Backend: state ngẫu nhiên, ngắn hạn, gắn phiên và dùng một lần; redirect URI allowlist, callback HTTPS, mã dùng một lần, không đưa JWT vào URL; kiểm tra app_id, user_id và hiệu lực token. Không gộp tài khoản theo tên/email. User Active có mật khẩu phải xác thực lại để liên kết. Facebook-only chỉ được Admin cấp username + mật khẩu tạm trước khi gỡ liên kết, giữ nguyên UserId và dữ liệu công.
- Mọi thao tác Admin ghi dữ liệu tài khoản phải ghi một audit log trong cùng transaction; lỗi ghi log làm thao tác thất bại. Audit log chỉ thêm, giữ ít nhất 12 tháng, không chứa mật khẩu/token. CORS chỉ cho origin Web đã cấu hình; dùng HTTPS và hạn chế log dữ liệu công không cần thiết.
- Sao lưu PostgreSQL hằng ngày bằng pg_dump hoặc tương đương, mã hóa ở nơi lưu riêng tư, giữ ít nhất 14 bản. Thử phục hồi trên DB thử nghiệm trước phát hành và mỗi quý; mục tiêu mất dữ liệu tối đa 24 giờ.

## Kiểm chứng

- Viết/chạy kiểm thử cho quy tắc bị ảnh hưởng theo TC trong SRS, ưu tiên tính tiền qua hai tháng, ngày Việt Nam gần 00:00, thao tác lặp và đồng thời, `version` khi chốt, hủy đợt, quyền sở hữu, phân quyền Admin, vòng đời token, Facebook Pending và audit log. Chỉ báo đạt nghiệm thu khi có bằng chứng cho điều kiện mục 16.2.
