# Feature Specification: Xác thực mật khẩu và phiên

**Trạng thái:** Draft — giả định SRS §1.5 đã được xác nhận cho backend. **Phạm vi:** FR-01, FR-10, FR-15, FR-16, FR-25; BR-13, BR-16; NFR-03–05, NFR-08; TC01, TC18, TC23, TC27, TC31–34. Facebook được đặc tả tại [004](../004-facebook/spec.md).

## User Scenarios & Testing

### US1 (P1) — Đăng nhập đúng vai trò
User/Admin có username, mật khẩu và trạng thái Active đăng nhập; User vào màn công, Admin vào /admin. Tài khoản Pending/Locked, mật khẩu sai hoặc mật khẩu tạm quá hạn không vào dữ liệu công. Phiên mật khẩu tạm còn hạn chỉ truy cập đổi mật khẩu.
**Độc lập kiểm chứng:** TC01, TC23, TC33–34.

### US2 (P1) — Đổi mật khẩu
Người có mật khẩu nhập mật khẩu hiện tại và mật khẩu mới hợp lệ. Sau khi đổi, token cũ bị từ chối; với mật khẩu tạm, xóa cờ buộc đổi và hạn tạm. Mật khẩu sai/yếu không đổi dữ liệu.
**Độc lập kiểm chứng:** TC27, TC33–34.

### US3 (P2) — Quản lý phiên
Đăng xuất thiết bị này xóa token/cache cục bộ; thiết bị khác vẫn hoạt động. Đăng xuất mọi thiết bị vô hiệu toàn bộ token cũ; thiết bị khác nhận 401 ở yêu cầu tiếp theo.
**Độc lập kiểm chứng:** TC31–32.

## Functional Requirements

- **AUTH-01:** Chỉ Active và không còn nghĩa vụ đổi mật khẩu tạm được dùng API nghiệp vụ; Admin không dùng API ghi công (FR-01,16; BR-13).
- **AUTH-02:** Login cấp JWT User 30 ngày, Admin 12 giờ; mật khẩu tạm chỉ cấp phiên 15 phút để đổi mật khẩu; không refresh token (NFR-03).
- **AUTH-03:** Mọi API bảo vệ xác minh chữ ký, issuer, audience, role, status và token_version từ DB; khóa, đổi/reset mật khẩu, gỡ Facebook và logout-all vô hiệu phiên cũ (NFR-03; BR-13).
- **AUTH-04:** Đổi mật khẩu xác thực mật khẩu hiện tại; mật khẩu 8–128 ký tự, khác username, không thuộc danh sách phổ biến; mật khẩu tạm tự sinh ≥12 ký tự, hạn 7 ngày (FR-15; NFR-08).
- **AUTH-05:** Sau 5 lần sai trong 15 phút theo username + IP, khóa tạm 15 phút và trả 429; lỗi không tiết lộ sự tồn tại username (NFR-05).
- **AUTH-06:** Logout thiết bị này xóa token/cache cục bộ, không tăng token_version; logout-all tăng token_version nguyên tử (FR-10,25).
- **AUTH-07:** Native lưu JWT SecureStore; Web/PWA lưu localStorage theo SRS, áp dụng CSP chặt, không render HTML thô, hạn chế script bên thứ ba; không ghi secret/token/password vào Git/log (NFR-04).
- **AUTH-08:** Admin ban đầu tạo một lần qua cấu hình bí mật; không có API đăng ký username công khai hay tự nâng quyền (BR-16; §14.2).

## Edge Cases

Sai tài khoản và sai mật khẩu phải có lỗi không phân biệt. Phiên cũ sau khóa/reset/logout-all bị từ chối dù JWT chưa hết hạn. Nhiều thiết bị cùng logout-all chỉ làm token cũ vô hiệu. Mật khẩu tạm hết hạn không được dùng để đổi nếu login không thành công. Người dùng bị khóa khi đang mở Client được đưa về đăng nhập sau phản hồi 401/403 phù hợp.

## Key Entities

`users`: id, username, display_name, password_hash, role, status, status_before_lock, must_change_password, temp_password_expires_at, token_version, timestamps. Không đưa hash/version vào DTO thông thường.

## Measurable Outcomes

TC01, TC18, TC23, TC27, TC31–34 đều đạt trên API và Client liên quan; không có token cũ dùng được sau thao tác vô hiệu; không lộ bí mật trong response/log. NFR-02 được kiểm tra ở [005](../005-operations/spec.md).

## Dependencies, Assumptions & Clarifications

Phải có migration users và quy trình Admin bootstrap. SRS §1.5 chưa xác nhận thời hạn phiên, localStorage và hạn mật khẩu tạm. Cần chốt cách chuẩn hóa username, quy trình cấp bí mật Admin và cách phân biệt 401/403 trong luồng đổi trạng thái. Không tự thay đổi SRS khi chưa có quyết định.
