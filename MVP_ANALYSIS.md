# DayPay MVP — phân tích và lộ trình để duyệt

**Trạng thái:** Lộ trình đề xuất; chủ dự án đã xác nhận toàn bộ giả định SRS §1.5 cho backend, các quyết định triển khai khác vẫn cần kiểm chứng. **Nguồn chính:** `DayPay_SRS_v1_2.pdf` (21 trang, v1.2). **Quy tắc:** `AGENTS.md`, hai AGENTS theo thư mục, `SPEC_KIT.md`, `.specify/memory/constitution.md`. Đây là bước phân tích trước khi dùng `$speckit-specify` cho từng lát chức năng; không phải đặc tả tính năng hay xác nhận SRS mục 1.5.

## 1. Mục tiêu, vai trò và phạm vi

DayPay cho mỗi User ghi một công/ngày bằng một lần bấm, cộng ngày và tiền theo **toàn đợt**, không theo tháng, rồi tự chốt khi đã nhận đủ tiền. Ngày nghỉ không có bản ghi; lịch tháng chỉ phục vụ chọn/hiển thị ngày. Backend là nguồn chuẩn của công, tiền và quyền. Admin quản lý tài khoản User, xem công/tiền và nhật ký, không chấm, sửa, hủy hoặc chốt thay. Khách/Pending/Locked không vào dữ liệu công. Tham chiếu SRS §1–3, FR-01–12, FR-16–27, BR-01–16.

Phạm vi loại trừ theo §1.4: GPS, QR, sinh trắc, ca/giờ/nửa công, tăng ca, thuế/bảo hiểm, phòng ban, nhiều việc đồng thời, thưởng/ứng, đăng ký mật khẩu công khai, nhiều cấp Admin, offline-first, đồng bộ tức thời, chuyển tiền thật.

## 2. Module MVP và liên kết yêu cầu

| Module | Chức năng, ranh giới | SRS |
|---|---|---|
| Nền tảng dữ liệu | 5 bảng users, user_external_logins, admin_audit_logs, work_periods, attendances; migrations, unique/check/FK, transaction, ngày Việt Nam, tiền nguyên | §9–11, BR-01–03, BR-05–06, NFR-03 |
| Xác thực mật khẩu/phiên | Admin khởi tạo an toàn; đăng nhập, đổi mật khẩu thường/tạm, kiểm tra role/status/token_version, giới hạn thử, đăng xuất thiết bị này/mọi thiết bị | FR-01,10,15,16,25; BR-13,16; NFR-03–05,08; TC01,18,23,27,31–34 |
| Đợt công và ngày công | Tạo một đợt Open/User, ghi/bỏ ngày lặp an toàn, tổng toàn đợt, hủy Open rỗng, chốt theo version, lịch sử bất biến | FR-02–09,11,12,24; BR-01–10,15; TC02–17 |
| Client User | Đăng nhập/chờ duyệt/đổi mật khẩu tạm; mở đợt, trang chính/lịch, chấm/bỏ, chốt/hủy, lịch sử, tài khoản/đăng xuất; trạng thái mạng và tải lại | §2,6,12; NFR-01,04,06; TC01–17,31–34 |
| Quản trị tài khoản và audit | Tạo User, tìm/lọc/phân trang, duyệt Pending, khóa/mở, reset, xem nhật ký; mọi thao tác ghi tài khoản + audit cùng transaction | FR-17–22,27; BR-11,13,14,16; NFR-09; TC20,24–27,29,36,37 |
| Admin đọc công | Dashboard và xem đợt/ngày/tổng của từng User qua API riêng, chỉ đọc | FR-17,23; BR-10,14; TC23,28,29 |
| Facebook (có điều kiện phát hành) | OAuth xác minh ở server, tài khoản mới Pending, liên kết User Active, duyệt, khôi phục Facebook-only bằng mật khẩu tạm, gỡ liên kết; bật nút sau cấu hình và thử thực tế | FR-13,14,20,22,26; BR-11,12; §14.2; TC19–22,30,35 |
| Vận hành và nghiệm thu | HTTPS/CORS/CSP, sao lưu mã hóa hằng ngày và thử phục hồi, kiểm thử API/UI, kiểm tra Web/Android/Safari iOS, hiệu năng | NFR-02–07,09; §14–16 |

Facebook được phép **hoãn phát hành** theo §1.3, §14.2, §16.2 nếu Meta chưa sẵn sàng; khi đó MVP chạy bằng mật khẩu và TC19–22, TC30 chuyển sang bản sau. Các quy tắc liên quan Facebook khác chỉ được báo hoàn tất khi phần Facebook thực sự triển khai và kiểm thử.

## 3. Quan hệ phụ thuộc

```text
Xác nhận giả định §1.5
    ↓
Schema + migration + Admin ban đầu
    ↓
Xác thực mật khẩu, phiên, quyền ───────────────┐
    ↓                                         │
API đợt/ngày công + transaction + tổng/chốt    │
    ↓                                         │
Client User + kiểm thử hai thiết bị             │
    ├──────────────→ Admin đọc công/dashboard ←┘
    └──────────────→ Lịch sử

Schema tài khoản + xác thực + audit
    ↓
Admin tạo/duyệt/khóa/reset + Client Admin
    ↓
Facebook OAuth/liên kết/khôi phục (phụ thuộc Meta)

Mọi nhánh → kiểm thử tích hợp/bảo mật → backup và thử restore → nghiệm thu
```

Các phụ thuộc bắt buộc khi chia feature: (1) Admin tạo User cần audit ngay, không thêm audit sau; (2) chốt công cần ghi/bỏ và version, khóa transaction; (3) Admin xem công cần API User và chính sách quyền riêng; (4) Facebook-only recovery cần Facebook identity, reset-password, username và unlink; (5) client chỉ có thể xác nhận thành công sau phản hồi API, tải lại khi phản hồi không rõ; (6) backup/restore là điều kiện nghiệm thu, không phải việc tùy chọn sau phát hành.

## 4. Thứ tự triển khai đề xuất

| Giai đoạn | Backend | Client | Cổng kiểm tra / đầu ra |
|---|---|---|---|
| 0. Xác nhận yêu cầu | Rà SRS §1.5, hợp đồng API, kiến trúc template hiện tại | Rà màn hình và luồng đa nền tảng | Trả lời các điểm chặn ở mục 5; chưa viết feature spec phụ thuộc |
| 1. Nền tảng | Migration 5 bảng, ràng buộc, Admin bootstrap, hash/chính sách mật khẩu, login/me/change-password/logout/logout-all, role/status/token_version/rate limit | Khung Expo/Web/PWA, route auth/user/admin, lưu phiên theo nền tảng, đăng nhập và đổi mật khẩu tạm | TC01,18,23,27,31–34; bảo mật nền tảng |
| 2. Công cá nhân | API tạo/xem đợt, ghi/bỏ ngày, tính tổng, hủy rỗng, chốt, lịch sử; transaction và kiểm thử race | Mở đợt, trang chính/lịch, chấm/bỏ, chốt/hủy, lịch sử, xử lý mạng | TC02–17; đặc biệt qua tháng, 00:00, hai thiết bị, version |
| 3. Admin | API dashboard, các thao tác tài khoản được SRS cho phép, đọc công, audit nguyên tử và truy vấn | Trang Admin: tổng quan, tài khoản, duyệt/khóa/reset, xem công, nhật ký | TC23–29,36,37; không có quyền ghi công |
| 4. Facebook nếu sẵn sàng | OAuth login/link, Pending, recovery/unlink, kiểm tra Meta thực tế | Nút theo cấu hình, callback, chờ duyệt, liên kết và hỗ trợ tài khoản | TC19–22,30,35; nếu chưa sẵn sàng, hoãn theo §16.2 |
| 5. Phát hành | HTTPS, CORS, backup mã hóa, lịch chạy, thử restore, kiểm tra hiệu năng | Kiểm thử Web/Android/Safari iOS, CSP và trạng thái phiên/mạng | NFR-01–09 liên quan, §15.1 và §16.2; biên bản bằng chứng |

Backend và Client làm theo từng lát API/UI, nhưng Backend phải quyết định quyền và tiền. Không nên coi một giai đoạn xong nếu API/UI liên quan chưa nhất quán.

## 5. Điểm cần người phụ trách sản phẩm xác nhận

**Chặn trước đặc tả/triển khai phụ thuộc:**

1. Xác nhận toàn bộ giả định §1.5, ưu tiên: một ngày = một công, đơn giá cố định VND nguyên; chốt = đã nhận đủ; Admin đọc được tiền nhưng không chấm; `end_date` là ngày công cuối; không tự mở đợt; thời hạn phiên và nơi lưu JWT Web/PWA; mật khẩu tạm 7 ngày; recovery Facebook-only do Admin; backup hằng ngày/RPO 24 giờ.
2. Có triển khai và phát hành Facebook trong đợt đầu không? Nếu không, giữ đường đăng nhập mật khẩu, tắt nút Facebook và ghi rõ TC được hoãn theo §16.2.
3. Tài khoản Admin đầu tiên sẽ được cấp bằng quy trình vận hành nào, ai giữ bí mật khởi tạo và có yêu cầu đổi mật khẩu ngay lần đầu không? SRS chỉ nói “qua cấu hình bí mật một lần”.
4. Nơi lưu bản sao lưu mã hóa, người chịu trách nhiệm giữ khóa và cách xác nhận restore thành công là gì? NFR-07 nêu mục tiêu nhưng chưa chọn phương án vận hành.

**Nên làm rõ trước khi chốt hợp đồng chi tiết:**

5. Khi `GET /api/periods/current` chưa có đợt, “null” là body JSON `null` với HTTP 200 hay hợp đồng khác? SRS §12.1 chưa định nghĩa đầy đủ.
6. Khi `DELETE` ngày công được gọi lặp, kết quả HTTP/body cụ thể là gì? BR yêu cầu không giảm thêm nhưng chưa định nghĩa phản hồi.
7. Quy tắc chuẩn hóa username khi tạo/đăng nhập là gì ngoài “chữ thường” và UNIQUE? Cần thống nhất cách xử lý khoảng trắng, Unicode và trùng sau chuẩn hóa.
8. Với tài khoản Locked/Pending, API `/api/auth/me` và client cần hiển thị/điều hướng thế nào sau khi trạng thái đổi giữa phiên? SRS nêu chặn quyền và đăng nhập lại nhưng chưa mô tả đầy đủ phản hồi.
9. Nếu Facebook hoãn, có triển khai sẵn bảng/liên kết và giao diện Admin “chờ duyệt/gỡ liên kết” ở bản mật khẩu đầu không? §14.2 nói không cần đổi DB, nhưng phạm vi UI khi tắt Facebook chưa rõ.
10. Tiêu chí đo NFR-02 (API dưới 2 giây với 5 người đồng thời) dùng thao tác nào và môi trường nào? Cần quy định để nghiệm thu có thể lặp lại.

11. Nếu hoãn Facebook, TC35 (khôi phục Facebook-only) được xử lý trong nghiệm thu ra sao? §16.2 chỉ liệt kê TC19–22 và TC30 là có thể hoãn, dù TC35 cũng phụ thuộc Facebook. Cần quyết định rõ, không tự miễn.

Các mục 5–11 là chi tiết chưa đủ rõ để viết hợp đồng/kiểm thử, không phải đề xuất thêm chức năng.

## 6. Cách dùng Spec Kit sau khi duyệt

Sau khi xác nhận mục 5, tạo **một feature spec cho mỗi lát độc lập** bằng `$speckit-specify`, dẫn FR/BR/NFR/TC; làm rõ với `$speckit-clarify`; lập `$speckit-plan`, `$speckit-tasks`, `$speckit-analyze` trước khi triển khai. Năm bộ `spec.md`, `plan.md`, `tasks.md` cho các lát MVP nằm trong `specs/` và được lập chỉ mục ở `specs/README.md`; tất cả vẫn là bản nháp cần duyệt, chưa phải kế hoạch triển khai đã chốt.
