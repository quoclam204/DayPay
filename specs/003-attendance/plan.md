# Implementation Plan: Đợt công, ngày công và lịch sử

**Trạng thái:** Draft. **Nguồn:** [spec.md](spec.md), SRS §8, §10–12. **Phụ thuộc:** [001](../001-authentication/plan.md).

## Summary & Technical Context

Backend .NET 10/EF Core/Npgsql/PostgreSQL; Client Expo/TypeScript/Expo Router/TanStack Query cho Android, iOS và Web/PWA. Backend là nguồn tính tổng. Dùng ngày date theo Asia/Ho_Chi_Minh, numeric VND nguyên và transaction khi thay đổi.

## Data & Concurrency Design

Migration work_periods/attendances theo §10; FK/unique/check/index §11.2. Unique (user_id) WHERE status=Open và (work_period_id, work_date). Khi mở khóa user để ngăn đợt chồng lấn. Khi ghi/bỏ/chốt/hủy khóa work_periods và kiểm tra status/owner trong transaction; xử lý unique race. Version tăng khi thay đổi; close so expectedVersion rồi tính lại COUNT × rate, end_date lớn nhất, snapshot closed_*; lịch sử bất biến. Hủy chỉ khi count=0.

## API Contract

`GET /api/periods/current`, `POST /api/periods`, `GET /api/periods/{id}`, `GET /api/periods/{id}/attendances?from=&to=`, `PUT/DELETE /api/periods/{id}/attendances/{date}`, `DELETE /api/periods/{id}`, `POST /api/periods/{id}/close`, `GET /api/periods?status=closed`. Route current ưu tiên {id:guid}. Không nhận UserId/count/total từ client; trả dayCount/totalAmount/version từ server. 404 cho không tồn tại/không thuộc User, 409 cho race/trạng thái/version. Cần chốt body/status khi current rỗng và DELETE lặp.

## Client Flow

Nhóm (user): bắt đầu đợt, trang chính/lịch, chốt, lịch sử/chi tiết. Tải lại khi mở màn hình và sau thao tác; lịch thay tháng chỉ đổi phần hiển thị. Disable nút khi gửi; thành công sau phản hồi server; mất phản hồi tải GET trước khi thử lại. Closed chỉ đọc, hủy rỗng có xác nhận, 409 yêu cầu tải lại. Ngày hiển thị theo Việt Nam, không chuyển YYYY-MM-DD sang UTC gây lệch.

## Constitution Gates

Owner/role và tiền ở server. Không tự chấm, không sửa rate, không reset tháng, không xóa Closed. Đồng bộ API/Client/kiểm thử.

## Verification & Exit

TC02–17 ở API/UI, đặc biệt race ghi/chốt/hủy, timezone 00:00, 21 công qua tháng, lịch sử và quyền User khác. Test GET rỗng/DELETE lặp theo quyết định contract.

## Open Decisions

Các giả định §1.5 liên quan công/chốt và hai response còn thiếu ở §12.1.
