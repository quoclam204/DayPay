# DayPay Constitution

## Nguồn yêu cầu và phạm vi

- `DayPay_SRS_v1_2.pdf` là nguồn yêu cầu sản phẩm chính. Mỗi đặc tả tính năng phải dẫn chiếu FR, BR, NFR và TC liên quan, giữ đúng phạm vi MVP ở mục 1.3–1.4.
- `AGENTS.md` ở gốc và từng thư mục là quy tắc triển khai hiện hành. Khi tài liệu mâu thuẫn, làm rõ trước khi quyết định hành vi sản phẩm.
- Các giả định ở SRS mục 1.5 đã được chủ dự án xác nhận cho lần triển khai backend này. Nếu thay đổi các giả định, phải cập nhật đặc tả và kiểm thử liên quan trước khi thay đổi hành vi.

## Quyền sở hữu dữ liệu và bảo mật

- Backend là nguồn dữ liệu chuẩn cho ngày công, tổng tiền, tài khoản và quyền. Client chỉ dùng API; backend kiểm tra quyền, chủ sở hữu và phép tính tiền.
- User chỉ ghi và sửa công của mình. Admin quản lý tài khoản User và đọc dữ liệu công; Admin không ghi, sửa, chốt hoặc xóa công thay User.
- Không đưa mật khẩu, token, khóa bí mật hoặc dữ liệu nhạy cảm vào Git, log hay phản hồi API không cần thiết. Facebook Login chỉ được coi là sẵn sàng sau khi cấu hình Meta và kiểm thử thực tế.

## Kiến trúc và thay đổi

- Frontend theo SRS: React Native, Expo, TypeScript, Expo Router và Web/PWA. Backend theo SRS: ASP.NET Core Web API .NET 10, EF Core, Npgsql và PostgreSQL. Đánh giá bộ khung hiện có trước khi tái sử dụng; ADR của template không vượt lên SRS.
- Giữ hợp đồng REST và quy tắc dữ liệu ở SRS mục 8–13. Khi đổi API hoặc dữ liệu dùng chung, cập nhật client, backend và kiểm thử liên quan.
- Chia việc theo lát chức năng có thể kiểm chứng. Ghi rõ phần đã có, phần còn thiếu và phụ thuộc.

## Kiểm chứng

- Mỗi đặc tả nêu tiêu chí nghiệm thu có thể kiểm tra và dẫn chiếu TC/NFR tương ứng. Ưu tiên quyền sở hữu, tính tiền qua nhiều tháng, thao tác lặp và đồng thời, chốt và hủy đợt, phiên đăng nhập, Admin và audit log.
- Trước khi báo hoàn tất, chạy kiểm tra phù hợp và ghi kết quả cùng giới hạn. Chỉ tuyên bố đạt nghiệm thu MVP khi có bằng chứng cho SRS mục 16.2.

## Quản trị

Constitution này áp dụng cho đặc tả, kế hoạch và nhiệm vụ Spec Kit của DayPay. Sửa đổi phải nêu lý do, đối chiếu SRS và cập nhật tài liệu liên quan. Không dùng Constitution để tự thay đổi yêu cầu sản phẩm.

**Version**: 1.0.0 | **Created**: 2026-12-22 | **Last amended**: 2026-12-22
