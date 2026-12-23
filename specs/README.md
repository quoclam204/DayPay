# DayPay MVP — bộ tài liệu Spec Kit

**Trạng thái chung:** Draft để duyệt. Nguồn sản phẩm chính là [SRS v1.2](../DayPay_SRS_v1_2.pdf); áp dụng [Constitution](../.specify/memory/constitution.md), [AGENTS](../AGENTS.md) và [lộ trình](../MVP_ANALYSIS.md). Tài liệu này chia MVP thành các lát có thể kiểm chứng; chưa triển khai mã và giả định §1.5 đã được chủ dự án xác nhận cho backend. Các `plan.md`/`tasks.md` là kế hoạch đề xuất, cần cập nhật sau `$speckit-clarify`.

| Lát | Nội dung | Phụ thuộc chính | SRS |
|---|---|---|---|
| [001 Authentication](001-authentication/spec.md) | Mật khẩu, phiên, quyền, đăng xuất | Xác nhận §1.5; users/bootstrap | FR-01,10,15,16,25; TC01,18,23,27,31–34 |
| [002 User management](002-employee-management/spec.md) | Admin tạo/quản lý User, dashboard, đọc công, audit | 001; 003 cho công/dashboard | FR-17–23,27; TC23–29,36–37 |
| [003 Attendance](003-attendance/spec.md) | Đợt, ngày công, tổng, chốt/hủy, lịch sử | 001 | FR-02–09,11,12,24; TC02–17 |
| [004 Facebook](004-facebook/spec.md) | OAuth, link, Pending, recovery/unlink | 001,002; 003 để kiểm giữ lịch sử; Meta | FR-13,14,20,22,26; TC19–22,30,35 |
| [005 Operations](005-operations/spec.md) | Bảo mật triển khai, backup/restore, nghiệm thu | 001–003; 004 nếu phát hành | NFR-01–09; §14–16; TC01–37 |

## Coverage

- **FR:** FR-01–27 được phân vào các lát trên; FR-20/22 nằm ở 002 và 004 vì chức năng Facebook cần Admin.
- **BR:** BR-01–10,15 ở 003; BR-11–13 ở 001/004; BR-14,16 ở 002; BR-13 cũng áp dụng 001.
- **NFR:** NFR-01,06 ở 003/005; NFR-02,07,09 ở 005; NFR-03–05,08 ở 001/004/005.
- **TC:** TC01–37 được gắn vào các lát và ma trận nghiệm thu 005. Theo §16.2 chỉ TC19–22, TC30 được ghi là hoãn khi Meta chưa sẵn sàng; TC35 phụ thuộc Facebook nhưng không nằm trong danh sách TC được phép hoãn ở §16.2; cần người phụ trách sản phẩm xác nhận cách nghiệm thu khi Facebook chưa phát hành, không được tự báo đạt hoặc tự miễn.

## Phụ thuộc và thứ tự

Xác nhận §1.5 → 001 nền tảng → 003 công cá nhân → 002 phần dashboard/xem công; 002 tạo/quản lý tài khoản có thể bắt đầu sau 001, nhưng audit phải đi cùng thao tác ghi. 004 sau 001/002 và cấu hình Meta. 005 theo xuyên suốt, hoàn tất trước phát hành.

## Điểm chờ xác nhận

SRS §1.5; thời điểm Facebook; quy trình Admin bootstrap; chuẩn hóa username; phản hồi current rỗng và DELETE ngày lặp; nơi lưu backup/khóa/restore; môi trường đo NFR-02. Chi tiết trong từng spec/plan và [lộ trình](../MVP_ANALYSIS.md).

## Cách dùng Spec Kit

Duyệt từng lát, chạy `$speckit-clarify` cho các điểm chưa rõ, cập nhật spec/plan/tasks rồi `$speckit-analyze`. Spec Kit lưu một feature active trong `.specify/feature.json`; khi làm từng lát cần trỏ đúng thư mục và xem lại tài liệu trước khi dùng `$speckit-implement`. Không chạy implement khi bản nháp còn quyết định chặn.
