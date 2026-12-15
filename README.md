# HRM – Nền tảng quản lý nhân sự thông minh

Đây là mã nguồn đồ án **“Xây dựng nền tảng quản lý nhân sự thông minh và có khả năng cấu hình cho Công ty Bình Dương Media”**.

Hệ thống kết nối các nghiệp vụ nhân sự trong một luồng thống nhất: từ hồ sơ nhân viên, tổ chức và ca làm việc đến chấm công, nghỉ phép, tăng ca, chính sách, công thức và tính lương. Dữ liệu được quản lý theo thời gian hiệu lực, có phân quyền và lưu vết các thao tác quan trọng.

## Chức năng chính

- Quản lý nhân viên, chức vụ và cơ cấu tổ chức.
- Cấu hình ca làm việc, lịch doanh nghiệp và chính sách.
- Ghi nhận chấm công, xử lý ngoại lệ và chốt công.
- Tiếp nhận, xử lý yêu cầu nghỉ phép và tăng ca.
- Quản lý hồ sơ lương, công thức, kỳ lương và phiếu lương.
- Cung cấp báo cáo, thông báo và chức năng phân tích hỗ trợ.

Hệ thống có giao diện phù hợp với năm nhóm người dùng: **Nhân viên, Quản lý trực tiếp, Nhân sự, Giám đốc và Quản trị hệ thống**. Mỗi nhóm chỉ được truy cập chức năng và dữ liệu trong phạm vi được cấp.

## Công nghệ

| Thành phần | Công nghệ |
|---|---|
| Giao diện | React, TypeScript, Vite |
| Backend | ASP.NET Core 10, Entity Framework Core |
| Cơ sở dữ liệu | SQL Server |
| Xác thực | Keycloak |
| Nhận diện khuôn mặt | Python, FastAPI, OpenCV |

Repository này chỉ chứa **mã nguồn và cấu hình mẫu**. Dữ liệu nhân sự, bản sao lưu cơ sở dữ liệu, ảnh/vector khuôn mặt, mật khẩu và khóa bí mật không được đưa lên GitHub.
