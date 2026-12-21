# Implementation Plan: Vận hành, bảo mật triển khai và nghiệm thu MVP

**Trạng thái:** Draft. **Nguồn:** [spec.md](spec.md), SRS §14–16. **Phụ thuộc:** kết quả các feature 001–003; 004 nếu Facebook phát hành.

## Summary & Technical Context

Triển khai theo SRS §14.2: GitHub, Cloudflare Pages Web/PWA, Render Docker .NET, Neon PostgreSQL, Android APK/PWA, iOS PWA; kiểm tra quota/cold start trước khi chốt. Mục tiêu chi phí 0 đồng trong hạn mức miễn phí là mục tiêu, không giả định đã khả thi. EF Core migration có kiểm soát. Không đưa secret vào repo.

## Security & Release Design

TLS/HTTPS đầu cuối; CORS theo Web origins cấu hình. Web/PWA CSP, không render HTML thô, hạn chế third-party script. Native SecureStore, Web localStorage theo SRS. Token_version và role/status được kiểm bởi API (001). Admin audit transaction và retention ≥12 tháng (002). Không ghi password, JWT, Facebook token, secret hoặc tiền công không cần thiết vào log.

## Backup & Restore

Lịch pg_dump hoặc tương đương mỗi ngày; mã hóa trước lưu nơi riêng tư; giữ ≥14 bản gần nhất; theo dõi kết quả chạy. Restore vào DB thử nghiệm trước phát hành và mỗi quý; kiểm tra số liệu tài khoản/đợt/ngày công, không đè DB sản xuất. Ghi thời điểm bản sao, thời điểm restore và kiểm tra RPO ≤24 giờ. Nơi lưu/khóa/người vận hành cần quyết định.

## Verification Matrix

- TC01–18: xác thực/công/API/UI, gồm timezone, qua tháng, race, CORS.
- TC19–22, TC30: Facebook chỉ khi phát hành; §16.2 cho phép hoãn nếu Meta chưa sẵn sàng.
- TC23–29, TC31–37: Admin, phiên, mật khẩu, audit và recovery nếu liên quan Facebook.
- NFR-01: UX tiếng Việt/mobile; NFR-02: đo API đã hoạt động với 5 người; NFR-03–05: bảo mật; NFR-06: mất mạng; NFR-07: backup/restore; NFR-08: mật khẩu; NFR-09: audit.

## Constitution Gates

Không tuyên bố MVP đạt nếu thiếu bằng chứng §16.2. Facebook không được bật nếu chưa thử Meta thật. Không tự thêm tính năng vận hành ngoài SRS.

## Open Decisions

Nơi lưu backup và khóa mã hóa; người vận hành; môi trường/endpoint đo NFR-02; xác nhận SRS §1.5; tình trạng Meta và phạm vi TC hoãn.
