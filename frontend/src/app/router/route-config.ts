import type { Actor, Permission } from '@/core/permissions/authorization';
import { BarChart3, Bell, BriefcaseBusiness, Building2, CalendarDays, Clock3, Database, FileCog, FileSpreadsheet, Fingerprint, Gauge, GitBranch, KeyRound, LayoutDashboard, Settings, ShieldCheck, Sparkles, UserRound, UsersRound, WalletCards, type LucideIcon } from 'lucide-react';

export interface AppRoute { slug:string; label:string; title:string; description:string; actor:Actor; permission:Permission; icon:LucideIcon; kind?:'dashboard'|'table'|'workflow'|'form'|'report'|'profile'; hiddenFromNavigation?: boolean; }
const r=(actor:Actor,permission:Permission,icon:LucideIcon,slug:string,label:string,title:string,description:string,kind:AppRoute['kind']='table',hiddenFromNavigation=false):AppRoute=>({actor,permission,icon,slug,label,title,description,kind,hiddenFromNavigation});
export const appRoutes: AppRoute[] = [
  r('employee','personal.read',LayoutDashboard,'dashboard','Trang chủ','Chào buổi sáng, Minh Trần','Tổng quan ngày làm việc và các tác vụ cá nhân','dashboard'),
  r('employee','attendance.self',Fingerprint,'attendance','Chấm công','Chấm công hôm nay','Xác minh Wi-Fi, GPS và khuôn mặt','workflow'),
  r('employee','attendance.self',Clock3,'attendance/history','Lịch sử','Lịch sử chấm công','Theo dõi giờ vào, giờ ra và ngoại lệ cá nhân'),
  r('employee','leave.self',CalendarDays,'leave','Nghỉ phép','Nghỉ phép của tôi','Số dư, gửi yêu cầu và lịch sử phê duyệt','workflow'),
  r('employee','payslip.self',WalletCards,'payslips','Phiếu lương','Phiếu lương','Chỉ hiển thị phiên bản cuối cùng mới nhất'),
  r('employee','personal.read',Bell,'notifications','Thông báo','Thông báo','Cập nhật quan trọng dành riêng cho bạn'),
  r('employee','personal.read',UserRound,'profile','Hồ sơ','Hồ sơ cá nhân','Thông tin cá nhân, hợp đồng và tài liệu','profile'),
  r('manager','dashboard.view_scope',LayoutDashboard,'dashboard','Tổng quan','Bảng điều khiển quản lý','Nhịp vận hành của nhóm Kỹ thuật nền tảng','dashboard'),
  r('manager','employee.view_scope',UsersRound,'team','Đội ngũ','Thành viên trong phạm vi','Nhân viên thuộc cấp dưới trực tiếp'),
  r('manager','attendance.view_scope',Clock3,'attendance','Dữ liệu chấm công','Chấm công nhóm','Tình trạng đi làm và ngoại lệ hôm nay'),
  r('manager','attendance.view_scope',ShieldCheck,'attendance/exceptions','Ngoại lệ','Xử lý ngoại lệ chấm công','Xác nhận hoặc trả lại các log chấm công cần giải trình','workflow'),
  r('manager','leave.approve_manager',CalendarDays,'approvals','Duyệt phép','Hàng đợi duyệt nghỉ phép','Chỉ yêu cầu của cấp dưới trực tiếp','workflow'),
  r('manager','overtime.view_scope',Clock3,'overtime','Tăng ca','Xin phép tăng ca','Gửi yêu cầu tăng ca cho Nhân sự','form'),
  r('manager','report.run',BarChart3,'reports','Báo cáo','Báo cáo phòng ban','Xu hướng chấm công và nguồn lực trong phạm vi','report'),
  r('manager','notification.view_self',Bell,'notifications','Thông báo','Thông báo quản lý','Yêu cầu và cảnh báo trong phạm vi'),
  r('manager','account.view_self',UserRound,'profile','Hồ sơ','Hồ sơ & phạm vi tổ chức','Quyền rõ ràng theo cây tổ chức','profile',true),
  r('hr','employees.manage',LayoutDashboard,'dashboard','Điều hành','Trung tâm điều hành nhân sự','Công việc cần xử lý trên toàn tổ chức','dashboard'),
  r('hr','employees.manage',UsersRound,'employees','Nhân viên','Danh bạ nhân viên','Hồ sơ, hợp đồng, ca làm và vòng đời'),
  r('hr','employees.manage',GitBranch,'employees/org-tree','Cây nhân viên','Cây nhân viên theo cơ cấu tổ chức','Xem nhân viên theo cây tổ chức','report'),
  r('hr','employees.manage',Building2,'organization','Tổ chức','Cấu trúc tổ chức','Cây tổ chức và quan hệ quản lý trong phạm vi'),
  r('hr','attendance.manage',Clock3,'attendance','Dữ liệu chấm công','Vận hành dữ liệu chấm công','Giám sát, ngoại lệ, điều chỉnh và chốt kỳ','workflow'),
  r('hr','leave.hr-approve',CalendarDays,'leave','Nghỉ phép','Vận hành nghỉ phép','Phê duyệt cuối, số dư và lịch công ty','workflow'),
  r('hr','attendance.manage',BriefcaseBusiness,'overtime','Tăng ca','Vận hành tăng ca','Hàng đợi và chi tiết yêu cầu tăng ca'),
  r('hr','payroll.manage',WalletCards,'payroll','Tiền lương','Trung tâm tiền lương','Chu kỳ, đồng bộ, tính toán, đối soát và chốt','workflow'),
  r('hr','configuration.manage',WalletCards,'compensation','Hồ sơ lương','Hồ sơ lương nhân viên','Mức lương và khoản định kỳ theo version','form'),
  r('hr','configuration.manage',FileCog,'formulas','Công thức','Thư viện công thức','Phiên bản, mô phỏng và toán tử an toàn','form'),
  r('hr','configuration.manage',ShieldCheck,'policies','Chính sách','Danh mục chính sách','Kiểm tra, kích hoạt và lịch sử phiên bản','form'),
  r('hr','configuration.manage',CalendarDays,'calendar','Lịch doanh nghiệp','Lịch làm việc toàn công ty','Ngày lễ, nghỉ, làm bù và version áp dụng','workflow'),
  r('hr','configuration.manage',GitBranch,'workflows','Quy trình','Thư viện quy trình','Luồng phê duyệt, mô phỏng và theo dõi','workflow'),
  r('hr','leave.hr-approve',ShieldCheck,'approvals','Phê duyệt','Hàng đợi phê duyệt','Task nghỉ phép, chấm công và tăng ca cần HR xử lý','workflow'),
  r('hr','reports.hr',FileSpreadsheet,'reports','Báo cáo','Trung tâm báo cáo HR','Nhân sự, chấm công, nghỉ phép và chi phí lương','report'),
  r('hr','reports.hr',Database,'import-export','Trung tâm dữ liệu','Trung tâm dữ liệu HR','Nhập và xuất dữ liệu theo mẫu, đúng phạm vi và có kiểm soát','workflow'),
  r('hr','ai.review',Sparkles,'ai-insights','AI tham vấn','Phân tích chuyên sâu AI','Chỉ đưa khuyến nghị; luôn cần con người xem xét','report'),
  r('hr','employees.manage',Bell,'notifications','Thông báo','Trung tâm thông báo','Thông báo nghiệp vụ và bảo mật'),
  r('hr','employees.manage',Clock3,'activity','Lịch sử','Lịch sử hoạt động HR','Dấu vết kiểm toán không thể chỉnh sửa'),
  r('director','reports.strategic',Gauge,'dashboard','Điều hành','Bảng điều khiển chiến lược','Chỉ số tổng hợp dành cho ban điều hành','dashboard'),
  r('director','reports.strategic',Building2,'organization','Tổ chức','Tổng quan tổ chức','Cơ cấu và sức khỏe nguồn lực tổng hợp','report'),
  r('director','reports.strategic',FileSpreadsheet,'reports','Báo cáo','Chấm công, nghỉ phép, tăng ca và chi phí lương tổng hợp','Chọn một loại báo cáo trong cùng một trung tâm báo cáo','report'),
  r('director','reports.strategic',UsersRound,'employees','Nhân viên','Danh sách nhân viên','Danh sách chỉ xem theo phạm vi Director','report'),
  r('director','escalation.review',ShieldCheck,'escalations','Vấn đề','Vấn đề chiến lược cần xem xét','Chỉ các trường hợp đã được phép chuyển cấp','workflow'),
  r('director','ai.review',Sparkles,'ai-insights','AI tham vấn','AI phân tích chấm công','Tín hiệu tham vấn, không tự động ra quyết định','report',true),
  r('director','reports.strategic',Bell,'notifications','Thông báo','Thông báo điều hành','Cảnh báo chiến lược đã tổng hợp'),
  r('director','personal.read',UserRound,'profile','Hồ sơ','Hồ sơ giám đốc','Thông tin cá nhân và phạm vi điều hành','profile',true),
  r('admin','accounts.manage',LayoutDashboard,'dashboard','Hệ thống','Quản trị hệ thống','Tình trạng tài khoản, quyền và cấu hình','dashboard'),
  r('admin','accounts.manage',UsersRound,'accounts','Tài khoản','Quản lý tài khoản','Tạo, khóa, mở khóa và kiểm tra tài khoản'),
  r('admin','roles.manage',KeyRound,'permissions','Phân quyền','Ma trận quyền hệ thống','Actor + quyền rõ ràng + phạm vi tổ chức'),
  r('admin','organization.configure',Building2,'organization','Tổ chức','Cấu hình tổ chức','Cấp bậc, cây tổ chức và nút tổ chức'),
  r('admin','access_context.configure',Settings,'settings','Thiết lập','Cấu hình hệ thống','Trạng thái kỹ thuật và cấu hình runtime an toàn','form'),
  r('admin','accounts.manage',Clock3,'activity','Nhật ký','Nhật ký hoạt động','Dấu vết quản trị bảo mật'),
];
appRoutes.splice(appRoutes.findIndex((route)=>route.actor==='hr' && route.slug==='attendance') + 1, 0,
  r('hr','employees.manage',Clock3,'shifts','Ca / kíp','Quản lý ca / kíp','Cấu hình ca làm việc, phân bổ nhân sự và theo dõi thay đổi ca','workflow'));
appRoutes.splice(appRoutes.findIndex((route)=>route.actor==='hr' && route.slug==='employees') + 1, 0,
  r('hr','employees.manage',BriefcaseBusiness,'job-positions','Chức vụ','Danh mục chức vụ','Quản lý chức vụ được dùng trong hồ sơ nhân viên'));
appRoutes.push(
  r('employee','personal.read',Clock3,'shifts','Ca / kíp','Lịch ca của tôi','Xem lịch ca áp dụng cho bản thân'),
  r('manager','shift_schedule.view',Clock3,'shifts','Ca / kíp','Lịch ca trong phạm vi','Xem lịch ca của bản thân và nhân viên trực tiếp'),
  r('director','reports.strategic',Clock3,'shifts','Ca / kíp','Tổng quan lịch ca','Xem tổng hợp lịch ca theo phạm vi'),
);
export const allRoutesForActor=(actor:Actor)=>appRoutes.filter((route)=>route.actor===actor);
export const routesForActor=(actor:Actor)=>allRoutesForActor(actor).filter((route)=>!route.hiddenFromNavigation);
export const homeForActor=(actor:Actor)=>actor==='employee'?'/personal/dashboard':`/manage/${actor}/dashboard`;
