# Feature Specification: Vận hành, bảo mật triển khai và nghiệm thu MVP

**Trạng thái:** Draft — chờ quyết định vận hành. **Nguồn:** SRS §14–16; NFR-01–09; TC01–37 và điều kiện §16.2. Đây là công việc cần cho MVP, không phải chức năng mới.

## User Scenarios & Testing

### US1 (P1) — Dùng chung dữ liệu đa nền tảng
User chấm trên một thiết bị và xem cùng tổng trên Web/Android/Safari iOS; Admin xem đúng dữ liệu ở quyền chỉ đọc. Giao diện tiếng Việt, mobile-first, nút chấm hôm nay một lần bấm sau đăng nhập và mở đợt.
**Độc lập kiểm chứng:** TC07, TC11, TC23, TC28, NFR-01.

### US2 (P1) — Phục hồi dữ liệu
Người vận hành có bản sao lưu PostgreSQL mã hóa hằng ngày, tối thiểu 14 bản gần nhất, và đã thử restore trên DB thử nghiệm trước phát hành; mục tiêu mất dữ liệu tối đa 24 giờ.
**Độc lập kiểm chứng:** NFR-07, §16.2.

### US3 (P2) — Phát hành an toàn
API qua HTTPS, CORS chỉ origin Web cấu hình, CSP Web chặt; không có secret/password/token trong Git/log; audit giữ tối thiểu 12 tháng. API mục tiêu <2 giây với 5 người dùng đồng thời khi dịch vụ đã hoạt động, không tính cold start.
**Độc lập kiểm chứng:** NFR-02–05, NFR-09, TC18, TC37.

## Functional & Nonfunctional Requirements

- **OPS-01:** Một Client React Native/Expo/Web/PWA dùng cùng HTTPS REST API và PostgreSQL backend; dữ liệu công/tiền chỉ lấy từ server (FR-11; §12.2).
- **OPS-02:** UI tiếng Việt, chữ ≥16 px, vùng bấm ≥44×44 px, tương phản rõ, dấu ✓ đi kèm màu, Web responsive (NFR-01; §2).
- **OPS-03:** Không báo chấm thành công khi mất mạng, cho tải lại và thử an toàn; không thêm offline-first (NFR-06).
- **OPS-04:** HTTPS, CORS origin cấu hình, CSP chặt, không render HTML thô; không secret trong Git/log và không log tiền công không cần thiết (NFR-03–05).
- **OPS-05:** Backup PostgreSQL hằng ngày bằng pg_dump hoặc tương đương, mã hóa trước khi lưu riêng tư, giữ ≥14 bản, thử restore trước phát hành và mỗi quý; mục tiêu mất dữ liệu ≤24 giờ (NFR-07).
- **OPS-06:** Audit chỉ thêm, giữ ≥12 tháng, không chứa password/token; lỗi ghi audit rollback thao tác (NFR-09).
- **OPS-07:** API mục tiêu <2 giây với 5 người dùng đồng thời khi đã hoạt động, loại cold start (NFR-02).
- **OPS-08:** Nghiệm thu theo toàn bộ FR/TC MVP trên API/UI, Web/Android/Safari iOS dùng chung dữ liệu, Admin đúng quyền, backup chạy và restore đã thử. Facebook chỉ bật sau thử thật; nếu hoãn theo §16.2, ghi rõ TC được hoãn. TC35 phụ thuộc Facebook nhưng chưa được §16.2 liệt kê là có thể hoãn, nên phải xin quyết định nghiệm thu riêng.

## Edge Cases

Backup thành công nhưng restore thất bại không đạt nghiệm thu. Backup lưu chung nơi không bảo vệ không đạt NFR-07. Cold start không dùng để đánh giá NFR-02 nhưng phải được ghi khi kiểm tra quota/triển khai. Nếu Meta chưa sẵn sàng, nút Facebook tắt và không báo TC Facebook đạt. Audit thiếu một bản hoặc lộ mật khẩu/token là thất bại. Web/Android/iOS lệch tổng phải truy nguồn API.

## Key Evidence

Báo cáo test TC01–37, kết quả hiệu năng NFR-02, cấu hình HTTPS/CORS/CSP (không lộ secret), lịch backup và số bản giữ, biên bản restore trên DB thử nghiệm, kiểm tra Web/Android/Safari iOS, quyết định Facebook.

## Measurable Outcomes

NFR-01–09 đạt theo tiêu chí SRS; tất cả TC MVP không được hoãn đạt; đã có backup hằng ngày và restore thành công; quyền Admin/User được kiểm thử. Chỉ tuyên bố MVP hoàn tất khi §16.2 có bằng chứng.

## Dependencies, Assumptions & Clarifications

Phụ thuộc [001](../001-authentication/spec.md), [002](../002-employee-management/spec.md), [003](../003-attendance/spec.md); [004](../004-facebook/spec.md) có điều kiện. Xác nhận §1.5 về backup/RPO, phiên Web/PWA và vai trò Admin. Chọn nơi lưu bản sao lưu, người giữ khóa, tiêu chí restore và môi trường/endpoint đo NFR-02 trước nghiệm thu.
