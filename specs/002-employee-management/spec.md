# Feature Specification: Quản lý tài khoản User và Admin đọc dữ liệu

**Trạng thái:** Draft. Tên thư mục employee-management chỉ để nhóm tài khoản User gia đình; không thêm mô hình nhân sự. **Nguồn:** SRS §3, §5, §7, §9, §13; FR-17–23, FR-27; BR-10, BR-14, BR-16; NFR-09; TC23–29, TC36–37. Duyệt/gỡ/recovery Facebook phối hợp với [004](../004-facebook/spec.md).

## User Scenarios & Testing

### US1 (P1) — Tạo và tìm User
Admin Active tạo User Active bằng display_name, username duy nhất và mật khẩu tạm nhập hoặc tự sinh, xem mật khẩu tạm đúng một lần. Admin tìm theo tên, lọc trạng thái, phân trang, xem chi tiết/phương thức đăng nhập không lộ bí mật.
**Độc lập kiểm chứng:** TC24, TC33, TC36.

### US2 (P1) — Khóa/mở và reset
Admin khóa Pending/Active; mở Locked về status_before_lock, không tự duyệt Pending. Reset mật khẩu User, buộc đổi và vô hiệu phiên cũ. Không tác động dữ liệu công; không thao tác trên Admin.
**Độc lập kiểm chứng:** TC25–27.

### US3 (P2) — Dashboard, công và nhật ký
Admin xem số User theo trạng thái, số đợt Open, tổng ngày/tiền của các đợt Open; xem công/lịch sử User chỉ đọc. Xem audit phân trang, lọc theo User; User gọi API Admin bị 403.
**Độc lập kiểm chứng:** TC23, TC28–29, TC37.

## Functional Requirements

- **ADM-01:** Chỉ Admin Active gọi /api/admin; target của thao tác ghi luôn là role User; không tự khóa/sửa Admin (FR-16; BR-16).
- **ADM-02:** Tạo User với username unique; mật khẩu tạm theo NFR-08, hạn 7 ngày, chỉ hiển thị một lần; trùng username 409 (FR-18).
- **ADM-03:** Danh sách/tìm/lọc/phân trang và chi tiết User chỉ trả trường cần thiết (FR-19).
- **ADM-04:** Khóa/mở giữ status_before_lock; thay trạng thái/token_version nguyên tử; dữ liệu công giữ nguyên (FR-21; BR-14).
- **ADM-05:** Reset mật khẩu User buộc đổi, hạn 7 ngày và vô hiệu phiên cũ; không lộ mật khẩu cũ (FR-22).
- **ADM-06:** Dashboard tổng hợp trên **toàn bộ đợt Open**, không mặc định theo tháng; Admin xem đợt/ngày/tổng của User qua API riêng, không ghi/chốt/hủy (FR-17,23).
- **ADM-07:** Mỗi thao tác ghi tài khoản tạo đúng một admin_audit_logs cùng transaction; lỗi audit làm toàn thao tác thất bại; audit chỉ thêm, giữ tối thiểu 12 tháng, không chứa mật khẩu/token (FR-27; NFR-09).
- **ADM-08:** Duyệt Facebook Pending, cấp mật khẩu cho Facebook-only và gỡ liên kết chỉ có khi chức năng [004](../004-facebook/spec.md) được triển khai/bật (FR-20,22,26).

## Edge Cases

Username trùng dù hai request đồng thời → 409. Hai Admin cùng đổi trạng thái phải không làm sai status_before_lock/audit. Mở User từng Pending vẫn Pending. Reset User Locked không tự mở khóa. Dashboard phải tính tổng server, kể cả đợt qua tháng. Audit thất bại → rollback. Không bao giờ trả password_hash/token_version.

## Key Entities

`users` (tài khoản/trạng thái), `admin_audit_logs` (actor, target, action, created_at), `work_periods`/`attendances` chỉ đọc. Các action audit theo SRS: create_user, approve, lock, unlock, reset_password, unlink_facebook.

## Measurable Outcomes

TC23–29, TC36–37 đạt; 100% thao tác ghi tài khoản được kiểm chứng có đúng một audit record; Admin không thể ghi/chốt công. TC20/35 chỉ tính khi Facebook phát hành.

## Dependencies, Assumptions & Clarifications

Phụ thuộc [001](../001-authentication/spec.md); dashboard/xem công phụ thuộc [003](../003-attendance/spec.md). Xác nhận §1.5: Admin đọc tiền gia đình, Admin không chấm, Facebook-only recovery. Cần chốt xử lý audit retention vận hành ở [005](../005-operations/spec.md).
