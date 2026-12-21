# DayPay — quy định chung cho Codex

- Áp dụng cho toàn dự án. Đọc thêm `daypay-client/AGENTS.md` hoặc `daypay-backend/AGENTS.md` khi làm việc trong thư mục tương ứng.
- `DayPay_SRS_v1_2.pdf` là nguồn yêu cầu sản phẩm chính. Đối chiếu FR, BR, NFR, TC liên quan trước khi thay đổi hành vi; không tự mở rộng phạm vi MVP. Các giả định ở mục 1.5 chưa được xác nhận phải được làm rõ khi ảnh hưởng đến quyết định triển khai.
- Backend là nguồn dữ liệu chuẩn cho ngày công, tổng tiền, tài khoản và quyền truy cập. Client chỉ dùng API; mọi kiểm tra quyền và tính tiền phải được thực thi ở server.
- Bảo vệ dữ liệu theo chủ sở hữu và vai trò: User chỉ sửa công của mình; Admin chỉ quản lý tài khoản User và đọc dữ liệu công, không chấm/chốt/sửa công thay.
- Không đưa mật khẩu, token, khóa bí mật hoặc dữ liệu nhạy cảm vào Git, log, phản hồi API không cần thiết. Không coi Facebook Login là đã sẵn sàng khi chưa cấu hình và kiểm thử thực tế.
- Khi thay đổi API hoặc dữ liệu dùng chung, cập nhật cả client, backend và kiểm thử liên quan. Trước khi báo hoàn tất, chạy kiểm tra phù hợp và nêu rõ kết quả cùng giới hạn chưa kiểm chứng.
