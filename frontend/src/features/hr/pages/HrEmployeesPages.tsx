import { useState, useMemo, useEffect } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import {
  Users,
  Plus,
  Search,
  LayoutGrid,
  List,
  ChevronRight,
  ArrowLeft,
  User,
  Briefcase,
  Phone,
  Mail,
  Sparkles,
  Building2,
  UserCheck,
  UserX,
  RefreshCcw,
  Shield,
  SlidersHorizontal,
  CheckCircle2,
  UserMinus,
  History,
  Upload,
} from 'lucide-react';
import type { EmployeeDirectoryItem, EmployeeProfile } from '@/core/api/contracts';
import { useSessionStore } from '@/app/store/session.store';
import { ReasonModal } from '@/shared/components/ui/ReasonModal';
import {
  useScopedEmployees,
  useScopedEmployee,
  useUpdateEmployee,
  useDeactivateEmployee,
  useCreateEmployee,
  useOrganizationNodes,
  useJobPositions,
  useEmployeeOrganizationAssignments,
  useEmployeeManagerAssignments,
  useAssignEmployeePosition,
  useAssignEmployeeOrganization,
  useAssignEmployeeManager,
  useEmployeeHistory,
  useReactivateEmployee,
} from '@/core/api/hooks';

const ETHNICITY_OPTIONS = ['Kinh', 'Tày', 'Thái', 'Mường', 'Khmer', 'Hoa', 'Nùng', "H'Mông", 'Dao', 'Ê Đê', 'Gia Rai', 'Chăm', 'Ba Na', 'Sán Dìu', 'Khác'];

/* ========== helpers ========== */
const AVATAR_COLORS = [
  '#6d28d9', '#0369a1', '#0891b2', '#059669', '#d97706',
  '#dc2626', '#db2777', '#7c3aed', '#1d4ed8', '#0e7490',
];

function avatarColor(name: string) {
  let hash = 0;
  for (const ch of name) hash = (hash * 31 + ch.charCodeAt(0)) & 0xff_ff;
  return AVATAR_COLORS[hash % AVATAR_COLORS.length];
}

function initials(name: string) {
  const parts = name.trim().split(/\s+/);
  if (parts.length === 1) return parts[0][0]?.toUpperCase() ?? '?';
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

function formatDate(iso: string | null | undefined) {
  if (!iso) return '—';
  try {
    return new Date(`${iso}T00:00:00`).toLocaleDateString('vi-VN');
  } catch {
    return iso;
  }
}

function EmploymentTypeBadge({ type }: { type: string }) {
  const map: Record<string, { label: string; cls: string }> = {
    FullTime: { label: 'Toàn thời gian', cls: 'emp-type-fulltime' },
    PartTime: { label: 'Bán thời gian', cls: 'emp-type-parttime' },
    Contract: { label: 'Hợp đồng', cls: 'emp-type-contract' },
  };
  const info = map[type] ?? { label: type, cls: 'emp-type-fulltime' };
  return <span className={`emp-type-badge ${info.cls}`}>{info.label}</span>;
}

function StatusBadgeEmp({ status }: { status: string }) {
  const isActive = status === 'Active';
  return (
    <span className={`emp-status-badge ${isActive ? 'emp-status-active' : 'emp-status-inactive'}`}>
      <span className="emp-status-dot" />
      {isActive ? 'Đang làm việc' : 'Ngừng hoạt động'}
    </span>
  );
}

function Avatar({ name, size = 40 }: { name: string; size?: number }) {
  return (
    <div
      className="emp-avatar"
      style={{ width: size, height: size, background: avatarColor(name), fontSize: size * 0.4 }}
    >
      {initials(name)}
    </div>
  );
}

/* ========================================================================
   1.  HR EMPLOYEES LIST PAGE  (/manage/hr/employees)
   ======================================================================== */
export function HrEmployeesPage() {
  const navigate = useNavigate();
  const actor = useSessionStore((state) => state.actor);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(25);
  const nodesQ = useOrganizationNodes();
  const nodeMap = useMemo(() => {
    const m = new Map<string, string>();
    for (const n of nodesQ.data?.items ?? []) m.set(n.id, `${n.code} · ${n.name}`);
    return m;
  }, [nodesQ.data]);

  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all');
  const [viewMode, setViewMode] = useState<'table' | 'grid'>('table');
  const result = useScopedEmployees(page, pageSize, 'displayName', 'asc', search, statusFilter);
  useEffect(() => { setPage(1); }, [search, statusFilter]);
  const rows = result.data?.items ?? [];

  const filtered = useMemo(() => {
    return rows.filter((emp) => {
      const term = search.trim().toLowerCase();
      const matchSearch =
        !term ||
        emp.displayName.toLowerCase().includes(term) ||
        emp.employeeNumber.toLowerCase().includes(term) ||
        emp.jobTitle.toLowerCase().includes(term);
      const matchStatus =
        statusFilter === 'all' ||
        (statusFilter === 'active' && emp.employmentStatus === 'Active') ||
        (statusFilter === 'inactive' && emp.employmentStatus !== 'Active');
      return matchSearch && matchStatus;
    });
  }, [rows, search, statusFilter]);

  const totalCount = result.data?.totalCount ?? rows.length;
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  const activeCount = result.data?.activeCount ?? rows.filter((e) => e.employmentStatus === 'Active').length;
  const inactiveCount = result.data?.inactiveCount ?? (totalCount - activeCount);

  return (
    <main className="emp-page">
      {/* Header */}
      <header className="page-header">
        <div>
          <div className="position-header-badge">
            <Sparkles className="w-3.5 h-3.5" />
            VẬN HÀNH NHÂN SỰ · HỒ SƠ NHÂN VIÊN
          </div>
          <h1>Danh Sách Nhân Viên</h1>
          <p>Quản lý hồ sơ, thông tin cá nhân và trạng thái làm việc toàn bộ nhân sự trong phạm vi phân quyền HR.</p>
        </div>
        <div className="flex flex-wrap items-center justify-end gap-2">
          {actor === 'hr' && (
            <Link className="btn-secondary-action" to="/manage/hr/import-export">
              <Upload className="w-4 h-4" />
              Trung tâm dữ liệu
            </Link>
          )}
          <button className="btn-primary-action" onClick={() => navigate('/manage/hr/employees/new')}>
            <Plus className="w-4 h-4" />
            Tạo hồ sơ nhân viên
          </button>
        </div>
      </header>

      {/* Metrics */}
      <section className="emp-metrics-grid">
        <article className="emp-metric-card" style={{ '--emp-accent': '#1e3a8a', '--emp-icon-bg': '#eef2ff' } as React.CSSProperties}>
          <div className="emp-metric-header">
            <span>Tổng nhân viên</span>
            <div className="emp-metric-icon"><Users className="w-5 h-5" /></div>
          </div>
          <div className="emp-metric-value">{result.isLoading ? '—' : totalCount}</div>
          <div className="emp-metric-footer"><Shield className="w-3.5 h-3.5" /> Trong phạm vi HR</div>
        </article>

        <article className="emp-metric-card" style={{ '--emp-accent': '#16a34a', '--emp-icon-bg': '#f0fdf4' } as React.CSSProperties}>
          <div className="emp-metric-header">
            <span>Đang làm việc</span>
            <div className="emp-metric-icon"><UserCheck className="w-5 h-5" /></div>
          </div>
          <div className="emp-metric-value">{result.isLoading ? '—' : activeCount}</div>
          <div className="emp-metric-footer">
            <span className="font-bold text-emerald-700">
              {totalCount ? `${Math.round((activeCount / totalCount) * 100)}%` : '—'}
            </span>
            <span>tỉ lệ đang hoạt động</span>
          </div>
        </article>

        <article className="emp-metric-card" style={{ '--emp-accent': '#64748b', '--emp-icon-bg': '#f8fafc' } as React.CSSProperties}>
          <div className="emp-metric-header">
            <span>Ngừng hoạt động</span>
            <div className="emp-metric-icon"><UserX className="w-5 h-5" /></div>
          </div>
          <div className="emp-metric-value">{result.isLoading ? '—' : inactiveCount}</div>
          <div className="emp-metric-footer"><RefreshCcw className="w-3.5 h-3.5" /> Lưu trữ lịch sử nhân sự</div>
        </article>

        <article className="emp-metric-card" style={{ '--emp-accent': '#0369a1', '--emp-icon-bg': '#f0f9ff' } as React.CSSProperties}>
          <div className="emp-metric-header">
            <span>Đơn vị tổ chức</span>
            <div className="emp-metric-icon"><Building2 className="w-5 h-5" /></div>
          </div>
          <div className="emp-metric-value">{nodesQ.isLoading ? '—' : (nodesQ.data?.items.length ?? 0)}</div>
          <div className="emp-metric-footer"><Building2 className="w-3.5 h-3.5" /> Phòng ban & Khối</div>
        </article>
      </section>

      {/* Toolbar */}
      <section className="emp-toolbar">
        <div className="emp-toolbar-row">
          <div className="emp-search-box">
            <Search className="emp-search-icon w-4 h-4" />
            <input
              type="text"
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Tìm theo tên, mã nhân viên, chức danh..."
            />
            {search && (
              <button className="position-clear-btn" onClick={() => setSearch('')}>✕</button>
            )}
          </div>

          <div className="emp-view-toggle">
            <button className={`emp-view-btn ${viewMode === 'table' ? 'active' : ''}`} onClick={() => setViewMode('table')}>
              <List className="w-4 h-4" /> Bảng
            </button>
            <button className={`emp-view-btn ${viewMode === 'grid' ? 'active' : ''}`} onClick={() => setViewMode('grid')}>
              <LayoutGrid className="w-4 h-4" /> Thẻ
            </button>
          </div>
        </div>

        <div className="emp-filter-pills">
          <span className="flex items-center gap-1 text-xs font-semibold text-slate-500 mr-1">
            <SlidersHorizontal className="w-3.5 h-3.5" /> Lọc:
          </span>
          {([['all', 'Tất cả', totalCount], ['active', 'Đang làm', activeCount], ['inactive', 'Ngừng HĐ', inactiveCount]] as const).map(([key, label, count]) => (
            <button
              key={key}
              className={`filter-pill ${statusFilter === key ? 'active' : ''}`}
              onClick={() => setStatusFilter(key)}
            >
              {label}
              <span className="filter-count">{count}</span>
            </button>
          ))}
        </div>
      </section>

      {/* Content */}
      {result.isLoading ? (
        <div className="emp-empty-state bg-white border border-slate-200 rounded-2xl">
          <div className="emp-empty-icon"><Users className="w-6 h-6" /></div>
          <p className="font-semibold text-slate-600">Đang tải danh sách nhân viên...</p>
        </div>
      ) : filtered.length === 0 ? (
        <div className="emp-empty-state bg-white border border-slate-200 rounded-2xl">
          <div className="emp-empty-icon"><Users className="w-6 h-6" /></div>
          <p className="font-bold text-slate-700">Không tìm thấy nhân viên phù hợp</p>
          <p className="text-sm">Thử đổi từ khóa hoặc bộ lọc trạng thái.</p>
          {(search || statusFilter !== 'all') && (
            <button className="filter-pill mt-2" onClick={() => { setSearch(''); setStatusFilter('all'); }}>
              Xóa bộ lọc
            </button>
          )}
        </div>
      ) : viewMode === 'table' ? (
        <section className="emp-table-container">
          <div className="emp-table-head">
            <h2>Danh sách nhân viên <span className="text-slate-400 font-normal text-sm">({filtered.length})</span></h2>
          </div>
          <table className="emp-table">
            <thead>
              <tr>
                <th>Nhân viên</th>
                <th>Ngày sinh</th>
                <th>Giới tính</th>
                <th>Dân tộc</th>
                <th>Đơn vị</th>
                <th>Chức danh</th>
                <th>Loại hình</th>
                <th>Trạng thái</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {filtered.map((emp) => (
                <tr key={emp.id}>
                  <td>
                    <div className="emp-cell-name">
                      <Avatar name={emp.displayName} size={38} />
                      <div className="emp-name-block">
                        <strong>{emp.displayName}</strong>
                        <small>{emp.employeeNumber}</small>
                      </div>
                    </div>
                  </td>
                  <td>{formatDate(emp.dateOfBirth)}</td>
                  <td>{emp.gender ?? '—'}</td>
                  <td>{emp.ethnicity ?? '—'}</td>
                  <td>
                    <span className="text-sm">
                      {emp.organizationName || nodeMap.get(emp.organizationNodeId) || '—'}
                    </span>
                  </td>
                  <td><span className="text-sm font-medium">{emp.jobTitle}</span></td>
                  <td><EmploymentTypeBadge type={emp.employmentType} /></td>
                  <td><StatusBadgeEmp status={emp.employmentStatus} /></td>
                  <td>
                    <button
                      className="btn-icon-soft"
                      onClick={() => navigate(`/manage/hr/employees/${emp.id}`)}
                      title="Xem hồ sơ chi tiết"
                    >
                      <ChevronRight className="w-4 h-4" />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </section>
      ) : (
        <section className="emp-cards-grid">
          {filtered.map((emp) => (
            <EmployeeCard key={emp.id} emp={emp} nodeMap={nodeMap} onClick={() => navigate(`/manage/hr/employees/${emp.id}`)} />
          ))}
        </section>
      )}
      <div className="emp-pagination"><span>Trang {page} / {totalPages} · {totalCount} nhân viên</span><div className="flex items-center gap-2"><select className="filter-pill" value={pageSize} onChange={(event) => { setPageSize(Number(event.target.value)); setPage(1); }}><option value={25}>25 / trang</option><option value={50}>50 / trang</option><option value={2000}>Tất cả</option></select><button className="filter-pill" disabled={page <= 1} onClick={() => setPage((current) => Math.max(1, current - 1))}>Trước</button><button className="filter-pill" disabled={page >= totalPages} onClick={() => setPage((current) => Math.min(totalPages, current + 1))}>Sau</button></div></div>
    </main>
  );
}

function EmployeeCard({ emp, nodeMap, onClick }: { emp: EmployeeDirectoryItem; nodeMap: Map<string, string>; onClick: () => void }) {
  return (
    <article className="emp-card" onClick={onClick}>
      <div className="emp-card-top">
        <div className="emp-card-avatar-block">
          <Avatar name={emp.displayName} size={48} />
          <div className="emp-card-info">
            <strong>{emp.displayName}</strong>
            <small>{emp.employeeNumber}</small>
          </div>
        </div>
        <StatusBadgeEmp status={emp.employmentStatus} />
      </div>

      <div className="emp-card-meta">
        <div className="emp-meta-item">
          <span className="emp-meta-label">Chức danh</span>
          <span className="emp-meta-value">{emp.jobTitle}</span>
        </div>
        <div className="emp-meta-item">
          <span className="emp-meta-label">Đơn vị</span>
          <span className="emp-meta-value text-xs">{emp.organizationName || nodeMap.get(emp.organizationNodeId) || '—'}</span>
        </div>
        <div className="emp-meta-item">
          <span className="emp-meta-label">Ngày sinh</span>
          <span className="emp-meta-value">{formatDate(emp.dateOfBirth)}</span>
        </div>
        <div className="emp-meta-item">
          <span className="emp-meta-label">Giới tính</span>
          <span className="emp-meta-value">{emp.gender ?? '—'}</span>
        </div>
        <div className="emp-meta-item">
          <span className="emp-meta-label">Dân tộc</span>
          <span className="emp-meta-value">{emp.ethnicity ?? '—'}</span>
        </div>
      </div>

      <div className="emp-card-footer">
        <span className="text-xs text-slate-400 font-mono">{emp.id.slice(0, 16)}...</span>
        <ChevronRight className="w-4 h-4 text-slate-400" />
      </div>
    </article>
  );
}

/* ========================================================================
   2.  EMPLOYEE DETAIL PAGE  (/manage/hr/employees/:employeeId)
   ======================================================================== */
export function HrEmployeeDetailPage() {
  const { employeeId } = useParams();
  const result = useScopedEmployee(employeeId);
  const update = useUpdateEmployee();
  const archive = useDeactivateEmployee();
  const reactivate = useReactivateEmployee();
  const historyQ = useEmployeeHistory(employeeId);
  const navigate = useNavigate();
  const nodesQ = useOrganizationNodes();
  const nodes = nodesQ.data?.items ?? [];
  const positionsQ = useJobPositions();
  const employeesQ = useScopedEmployees(1, 2000);
  const organizationAssignmentsQ = useEmployeeOrganizationAssignments(employeeId);
  const managerAssignmentsQ = useEmployeeManagerAssignments(employeeId);
  const assignPosition = useAssignEmployeePosition();
  const assignOrganization = useAssignEmployeeOrganization();
  const assignManager = useAssignEmployeeManager();

  const employee = result.data as EmployeeProfile | undefined;

  const [displayName, setDisplayName] = useState('');
  const [workPhone, setWorkPhone] = useState('');
  const [personalEmail, setPersonalEmail] = useState('');
  const [personalPhone, setPersonalPhone] = useState('');
  const [workLocation, setWorkLocation] = useState('');
  const [dateOfBirth, setDateOfBirth] = useState('');
  const [gender, setGender] = useState('');
  const [ethnicity, setEthnicity] = useState('');
  const [organizationNodeId, setOrganizationNodeId] = useState('');
  const [profileImages, setProfileImages] = useState<string[]>([]);
  const [selectedPositionId, setSelectedPositionId] = useState('');
  const [selectedManagerId, setSelectedManagerId] = useState('');
  const [positionAssignmentDialogOpen, setPositionAssignmentDialogOpen] = useState(false);
  const [positionAssignmentReason, setPositionAssignmentReason] = useState('');
  const [isDirty, setIsDirty] = useState(false);
  const [statusDialog, setStatusDialog] = useState<'archive' | 'reactivate' | null>(null);
  const [statusReason, setStatusReason] = useState('');

  useEffect(() => {
    if (!employee) return;
    setDisplayName(employee.displayName);
    setWorkPhone(employee.workPhone ?? '');
    setPersonalEmail(employee.personalEmail ?? '');
    setPersonalPhone(employee.personalPhone ?? '');
    setWorkLocation(employee.workLocation ?? '');
    setDateOfBirth((employee as EmployeeProfile & { dateOfBirth?: string }).dateOfBirth ?? '');
    setGender((employee as EmployeeProfile & { gender?: string }).gender ?? '');
    setEthnicity(employee.ethnicity ?? '');
    setOrganizationNodeId(employee.organizationNodeId);
    setProfileImages(employee.profileImageUrl && !employee.profileImageUrl.startsWith('data:') ? [employee.profileImageUrl] : []);
    setIsDirty(false);
  }, [employee]);

  const handleChange = (setter: (v: string) => void) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) => {
    setter(e.target.value);
    setIsDirty(true);
  };

  const save = async () => {
    if (!employee) return;
    const organizationChanged = Boolean(organizationNodeId && organizationNodeId !== employee.organizationNodeId);
    const organizationReason = organizationChanged ? window.prompt('Nhập lý do chuyển đơn vị:') : null;
    if (organizationChanged && !organizationReason?.trim()) return;
    try {
      await update.mutateAsync([employee.id, employee.version, {
        preferredName: employee.preferredName,
        displayName,
        workEmail: employee.workEmail,
        workPhone: workPhone || null,
        personalEmail: personalEmail || null,
        personalPhone: personalPhone || null,
        jobTitle: employee.jobTitle,
        employmentType: employee.employmentType,
        workLocation: workLocation || null,
        employmentStartDate: employee.employmentStartDate,
        employmentStatus: employee.employmentStatus,
        dateOfBirth: dateOfBirth || null,
        gender: gender || null,
        ethnicity: ethnicity || null,
        organizationNodeId: undefined,
        profileImageUrl: profileImages.find((image) => !image.startsWith('data:')) ?? null,
      }]);
      if (organizationChanged && organizationReason) {
        const currentAssignment = organizationAssignmentsQ.data?.items.find((item) => item.effectiveTo === null);
        await assignOrganization.mutateAsync({
          employeeId: employee.id,
          organizationNodeId,
          effectiveFrom: new Date().toISOString().slice(0, 10),
          expectedAssignmentVersion: currentAssignment?.version ?? 0,
          reason: organizationReason.trim(),
        });
      }
      toast.success('Đã lưu hồ sơ nhân viên thành công');
      setIsDirty(false);
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Không thể cập nhật hồ sơ');
    }
  };

  const handleArchive = () => {
    if (!employee || employee.employmentStatus === 'Inactive') return;
    setStatusReason('');
    setStatusDialog('archive');
  };

  const handleReactivate = () => {
    if (!employee || employee.employmentStatus !== 'Inactive') return;
    setStatusReason('');
    setStatusDialog('reactivate');
  };

  const submitStatusChange = async () => {
    if (!employee || !statusDialog || !statusReason.trim()) return;
    try {
      const reason = statusReason.trim();
      if (statusDialog === 'archive') {
        await archive.mutateAsync([employee.id, employee.version, new Date().toISOString().slice(0, 10), reason]);
        toast.success('Đã ngừng hoạt động hồ sơ nhân viên');
        setStatusDialog(null);
        navigate('/manage/hr/employees');
      } else {
        await reactivate.mutateAsync([employee.id, employee.version, reason]);
        toast.success('Đã kích hoạt lại hồ sơ và tự mở khóa tài khoản liên kết.');
        setStatusDialog(null);
      }
      setStatusReason('');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Không thể thay đổi trạng thái hồ sơ');
    }
  };

  const submitPositionAssignment = async () => {
    if (!employeeId || !selectedPositionId || !positionAssignmentReason.trim()) return;
    try {
      await assignPosition.mutateAsync([employeeId, {
        jobPositionId: selectedPositionId,
        effectiveFrom: new Date().toISOString().slice(0, 10),
        reason: positionAssignmentReason.trim(),
      }]);
      setSelectedPositionId('');
      setPositionAssignmentReason('');
      setPositionAssignmentDialogOpen(false);
      toast.success('Đã ghi nhận phân công chức vụ');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Không thể phân công chức vụ');
    }
  };

  if (result.isLoading) {
    return (
      <main className="emp-page">
        <div className="emp-empty-state bg-white border border-slate-200 rounded-2xl">
          <div className="emp-empty-icon"><User className="w-6 h-6" /></div>
          <p className="font-semibold">Đang tải hồ sơ nhân viên...</p>
        </div>
      </main>
    );
  }

  if (!employee) {
    return (
      <main className="emp-page">
        <div className="emp-empty-state bg-white border border-slate-200 rounded-2xl">
          <div className="emp-empty-icon"><User className="w-6 h-6" /></div>
          <p className="font-bold text-slate-700">Không tìm thấy hồ sơ nhân viên</p>
          <button className="btn-primary-action mt-2" onClick={() => navigate('/manage/hr/employees')}>
            Quay lại danh sách
          </button>
        </div>
      </main>
    );
  }

  return (
    <main className="emp-page">
      {/* Back */}
      <div className="flex items-center gap-3">
        <button className="btn-icon-soft" onClick={() => navigate('/manage/hr/employees')}>
          <ArrowLeft className="w-4 h-4" />
        </button>
        <span className="text-xs font-bold text-slate-500 uppercase tracking-widest">
          HỒ SƠ NHÂN VIÊN / CHI TIẾT
        </span>
      </div>

      {/* Banner */}
      <div className="emp-detail-banner">
        <div className="emp-detail-banner-left">
          <div className="emp-detail-avatar" style={{ background: avatarColor(employee.displayName) }}>
            {initials(employee.displayName)}
          </div>
          <div>
            <h1>{employee.displayName}</h1>
            <p>{employee.jobTitle} · {employee.employeeNumber}</p>
            <div className="emp-detail-badge-row">
              <StatusBadgeEmp status={employee.employmentStatus} />
              <EmploymentTypeBadge type={employee.employmentType} />
            </div>
          </div>
        </div>
        <div className="flex items-center gap-2">
          <button
            className="btn-primary-action"
            disabled={update.isPending || !isDirty || !displayName.trim()}
            onClick={() => void save()}
          >
            <CheckCircle2 className="w-4 h-4" />
            {update.isPending ? 'Đang lưu...' : 'Lưu thay đổi'}
          </button>
        </div>
      </div>

      {/* Form Sections */}
      <div className="emp-detail-sections">
        {/* Personal Info */}
        <section className="emp-detail-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><User className="w-4 h-4" /></div>
            <h3>Thông Tin Cá Nhân</h3>
          </div>
          <div className="emp-field-grid">
            <div className="emp-field">
              <label>Ảnh hồ sơ (tham chiếu hiển thị)</label>
              <input value={profileImages[0] ?? ''} onChange={(event) => { setProfileImages(event.target.value.trim() ? [event.target.value] : []); setIsDirty(true); }} placeholder="https://.../avatar.jpg" />
              <small className="text-slate-500">Chỉ dùng để hiển thị hồ sơ; không dùng làm dữ liệu khuôn mặt hoặc đối chiếu chấm công.</small>
            </div>
            <div className="emp-field">
              <label>Tên hiển thị</label>
              <input value={displayName} onChange={handleChange(setDisplayName)} placeholder="Họ và tên đầy đủ" />
            </div>
            <div className="emp-field">
              <label>Mã nhân viên</label>
              <input value={employee.employeeNumber} readOnly />
            </div>
            <div className="emp-field">
              <label>Ngày sinh</label>
              <input type="date" value={dateOfBirth} onChange={handleChange(setDateOfBirth)} />
            </div>
            <div className="emp-field">
              <label>Giới tính</label>
              <select value={gender} onChange={handleChange(setGender)}>
                <option value="">Chưa xác định</option>
                <option value="Nam">Nam</option>
                <option value="Nữ">Nữ</option>
                <option value="Khác">Khác</option>
              </select>
            </div>
            <div className="emp-field">
              <label>Dân tộc</label>
              <select value={ethnicity} onChange={handleChange(setEthnicity)}>
                <option value="">Chưa xác định</option>
                {ETHNICITY_OPTIONS.map((item) => <option key={item} value={item}>{item}</option>)}
              </select>
            </div>
          </div>
        </section>

        {/* Work Info */}
        <section className="emp-detail-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><Briefcase className="w-4 h-4" /></div>
            <h3>Thông Tin Công Việc</h3>
          </div>
          <div className="emp-field-grid">
            <div className="emp-field">
              <label>Chức vụ hiện tại</label>
              <input value={employee.jobTitle} readOnly />
              <small className="text-slate-500">Đọc từ phân công chức vụ có hiệu lực; thay đổi thực hiện bằng thao tác phân công.</small>
              <div className="flex gap-2 mt-2">
                <select value={selectedPositionId} onChange={(event) => setSelectedPositionId(event.target.value)}>
                  <option value="">Chọn chức vụ mới</option>
                  {(positionsQ.data?.items ?? []).filter((position) => position.isActive).map((position) => <option key={position.id} value={position.id}>{position.code} · {position.name}</option>)}
                </select>
                <button type="button" className="btn-secondary-action" disabled={!selectedPositionId || assignPosition.isPending} onClick={() => { setPositionAssignmentReason(''); setPositionAssignmentDialogOpen(true); }}>Gán chức vụ</button>
              </div>
            </div>
            <div className="emp-field">
              <label>Đơn vị tổ chức</label>
              <select value={organizationNodeId} onChange={handleChange(setOrganizationNodeId)}>
                <option value="">-- Chọn đơn vị --</option>
                {nodes.map((n) => (
                  <option key={n.id} value={n.id}>{n.code} · {n.name}</option>
                ))}
              </select>
            </div>
            <div className="emp-field">
              <label>Quản lý trực tiếp</label>
              <input value={managerAssignmentsQ.data?.items.find((item) => item.effectiveTo === null)?.managerName ?? 'Chưa phân công'} readOnly />
              <div className="flex gap-2 mt-2">
                <select value={selectedManagerId} onChange={(event) => setSelectedManagerId(event.target.value)}>
                  <option value="">Chọn quản lý mới</option>
                  {(employeesQ.data?.items ?? []).filter((candidate) => candidate.id !== employee.id && candidate.employmentStatus === 'Active').map((candidate) => <option key={candidate.id} value={candidate.id}>{candidate.employeeNumber} · {candidate.displayName}</option>)}
                </select>
                <button type="button" className="btn-secondary-action" disabled={!selectedManagerId || assignManager.isPending} onClick={() => void (async () => {
                  const reason = window.prompt('Nhập lý do phân công quản lý:');
                  if (!reason?.trim() || !employeeId) return;
                  const currentAssignment = managerAssignmentsQ.data?.items.find((item) => item.effectiveTo === null);
                  await assignManager.mutateAsync([employeeId, { managerEmployeeId: selectedManagerId, effectiveFrom: new Date().toISOString().slice(0, 10), expectedAssignmentRevision: currentAssignment?.revision ?? 0, reason: reason.trim() }]);
                  setSelectedManagerId('');
                  toast.success('Đã ghi nhận quản lý trực tiếp');
                })()}>Gán quản lý</button>
              </div>
            </div>
            <div className="emp-field">
              <label>Ngày bắt đầu</label>
              <input value={employee.employmentStartDate} readOnly />
            </div>
            <div className="emp-field">
              <label>Loại hình làm việc</label>
              <input value={employee.employmentType === 'FullTime' ? 'Toàn thời gian' : employee.employmentType === 'PartTime' ? 'Bán thời gian' : 'Hợp đồng'} readOnly />
            </div>
          </div>
        </section>

        {/* Contact Info */}
        <section className="emp-detail-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><Phone className="w-4 h-4" /></div>
            <h3>Liên Hệ & Địa Điểm</h3>
          </div>
          <div className="emp-field-grid">
            <div className="emp-field">
              <label>Email cá nhân</label>
              <input type="email" value={personalEmail} onChange={handleChange(setPersonalEmail)} placeholder="name@email.com" />
            </div>
            <div className="emp-field">
              <label>Điện thoại cá nhân</label>
              <input value={personalPhone} onChange={handleChange(setPersonalPhone)} placeholder="0901 234 567" />
            </div>
            <div className="emp-field">
              <label>Email công việc</label>
              <input value={employee.workEmail ?? ''} readOnly placeholder="Chưa có email" />
            </div>
            <div className="emp-field">
              <label>Điện thoại công việc</label>
              <input value={workPhone} onChange={handleChange(setWorkPhone)} placeholder="Số điện thoại" />
            </div>
            <div className="emp-field">
              <label>Nơi làm việc</label>
              <input value={workLocation} onChange={handleChange(setWorkLocation)} placeholder="Văn phòng / địa điểm" />
            </div>
          </div>
        </section>

        {/* System Info */}
        <section className="emp-detail-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><Shield className="w-4 h-4" /></div>
            <h3>Thông Tin Hệ Thống</h3>
          </div>
          <div className="emp-field-grid">
            <div className="emp-field">
              <label>ID hệ thống</label>
              <input value={employee.id} readOnly />
            </div>
            <div className="emp-field">
              <label>Phiên bản hồ sơ</label>
              <input value={`v${employee.version}`} readOnly />
            </div>
            <div className="emp-field">
              <label>Đăng ký khuôn mặt</label>
              <div className="flex flex-wrap items-center gap-2">
                <StatusBadgeEmp status={employee.faceEnrolled ? 'Đã đăng ký' : 'Chưa đăng ký'} />
                {employee.faceEnrolledAtUtc && <small className="text-slate-500">{new Intl.DateTimeFormat('vi-VN', { dateStyle: 'medium' }).format(new Date(employee.faceEnrolledAtUtc))}</small>}
              </div>
              <small className="text-slate-500">Nhân viên tự đăng ký một lần trong Không gian Cá nhân. HR chỉ xem trạng thái; thao tác yêu cầu đăng ký lại sẽ được bổ sung sau.</small>
            </div>
          </div>
        </section>
      </div>

      {/* Danger Zone */}
      {employee.employmentStatus === 'Active' && (
        <div className="emp-danger-zone">
          <div className="emp-danger-info">
            <h4>Ngừng Hoạt Động Hồ Sơ</h4>
            <p>Nhân viên sẽ bị chuyển sang trạng thái Ngừng hoạt động. Dữ liệu lịch sử vẫn được giữ lại đầy đủ.</p>
          </div>
          <button
            className="emp-btn-danger"
            disabled={archive.isPending}
            onClick={() => void handleArchive()}
          >
            <UserMinus className="w-4 h-4" />
            {archive.isPending ? 'Đang xử lý...' : 'Ngừng hoạt động'}
          </button>
        </div>
      )}
      {employee.employmentStatus === 'Inactive' && (
        <div className="emp-danger-zone">
          <div className="emp-danger-info"><h4>Kích Hoạt Lại Hồ Sơ</h4><p>Phục hồi trạng thái làm việc và tự mở khóa tài khoản liên kết.</p></div>
          <button className="btn-secondary-action" disabled={reactivate.isPending} onClick={() => void handleReactivate()}><RefreshCcw className="w-4 h-4" />{reactivate.isPending ? 'Đang xử lý...' : 'Kích hoạt lại'}</button>
        </div>
      )}
      <section className="emp-detail-section">
        <div className="emp-section-heading"><div className="emp-section-icon"><History className="w-4 h-4" /></div><h3>Lịch sử & Audit</h3></div>
        {historyQ.isLoading ? <p className="text-sm text-slate-500">Đang tải lịch sử...</p> : (historyQ.data?.items ?? []).length === 0 ? <p className="text-sm text-slate-500">Chưa có bản ghi lịch sử trong database.</p> : <div className="space-y-2">{(historyQ.data?.items ?? []).map((item, index) => <div key={`${String(item.id ?? index)}-${index}`} className="rounded-xl border border-slate-200 bg-slate-50 p-3 text-sm"><strong>{String(item.operation ?? item.action ?? item.eventType ?? 'Thay đổi')}</strong><span className="ml-2 text-slate-500">{String(item.occurredAtUtc ?? item.changedAtUtc ?? '')}</span><p className="mt-1 text-slate-600">{String(item.reason ?? item.changeReason ?? 'Có ghi nhận thay đổi')}</p></div>)}</div>}
      </section>
      <ReasonModal
        open={Boolean(statusDialog)}
        title={statusDialog === 'archive' ? 'Ngừng hoạt động hồ sơ' : 'Kích hoạt lại hồ sơ'}
        description={statusDialog === 'archive'
          ? `Hồ sơ ${employee.displayName} sẽ chuyển sang Inactive và tài khoản liên kết bị khóa ngay.`
          : `Hồ sơ ${employee.displayName} sẽ chuyển sang Active và tài khoản liên kết được mở khóa.`}
        confirmLabel={statusDialog === 'archive' ? 'Ngừng hoạt động' : 'Kích hoạt lại'}
        value={statusReason}
        busy={archive.isPending || reactivate.isPending}
        onChange={setStatusReason}
        onCancel={() => { if (!archive.isPending && !reactivate.isPending) { setStatusDialog(null); setStatusReason(''); } }}
        onConfirm={() => void submitStatusChange()}
      />
      <ReasonModal
        open={positionAssignmentDialogOpen}
        title="Phân công chức vụ"
        description={`Gán chức vụ mới cho ${employee.displayName}. Thao tác sẽ được lưu vào lịch sử và audit.`}
        confirmLabel="Xác nhận phân công"
        value={positionAssignmentReason}
        busy={assignPosition.isPending}
        onChange={setPositionAssignmentReason}
        onCancel={() => { if (!assignPosition.isPending) { setPositionAssignmentDialogOpen(false); setPositionAssignmentReason(''); } }}
        onConfirm={() => void submitPositionAssignment()}
      />
    </main>
  );
}

/* ========================================================================
   3.  CREATE EMPLOYEE PAGE  (/manage/hr/employees/new)
   ======================================================================== */
const BLANK_FORM = {
  employeeNumber: '',
  displayName: '',
  preferredName: '',
  workEmail: '',
  workPhone: '',
  personalEmail: '',
  personalPhone: '',
  jobTitle: '',
  employmentType: 'FullTime',
  workLocation: '',
  employmentStartDate: new Date().toISOString().slice(0, 10),
  employmentStatus: 'Active',
  organizationNodeId: '',
  dateOfBirth: '',
  gender: '',
  ethnicity: '',
};

export function HrCreateEmployeePage() {
  const navigate = useNavigate();
  const create = useCreateEmployee();
  const nodesQ = useOrganizationNodes();
  const positionsQ = useJobPositions();
  const nodes = nodesQ.data?.items ?? [];
  const positions = (positionsQ.data?.items ?? []).filter((p) => p.isActive);

  const [form, setForm] = useState(BLANK_FORM);
  const [profileImageReference, setProfileImageReference] = useState('');
  const set = (field: keyof typeof form) => (e: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
    setForm((f) => ({ ...f, [field]: e.target.value }));

  // When picking a position from catalog, fill jobTitle
  const [selectedPositionId, setSelectedPositionId] = useState('');
  const handlePositionSelect = (e: React.ChangeEvent<HTMLSelectElement>) => {
    const pid = e.target.value;
    setSelectedPositionId(pid);
    const pos = positions.find((p) => p.id === pid);
    if (pos) setForm((f) => ({ ...f, jobTitle: pos.name }));
  };

  const isValid = form.employeeNumber.trim() && form.displayName.trim() && selectedPositionId && form.organizationNodeId;

  const save = async () => {
    if (!isValid) {
      toast.error('Vui lòng điền đầy đủ: Mã nhân viên, Tên, Chức vụ và Đơn vị tổ chức.');
      return;
    }
    try {
      await create.mutateAsync({
        ...form,
        preferredName: form.preferredName.trim() || form.displayName.trim(),
        workEmail: form.workEmail.trim() || null,
        workPhone: form.workPhone.trim() || null,
        personalEmail: form.personalEmail.trim() || null,
        personalPhone: form.personalPhone.trim() || null,
        workLocation: form.workLocation.trim() || null,
        dateOfBirth: form.dateOfBirth || null,
        gender: form.gender || null,
        ethnicity: form.ethnicity || null,
        profileImageUrl: profileImageReference.trim() || null,
        jobPositionId: selectedPositionId,
      });
      toast.success('Đã tạo hồ sơ nhân viên thành công');
      navigate('/manage/hr/employees');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Không thể tạo hồ sơ nhân viên');
    }
  };

  return (
    <main className="emp-page">
      {/* Back nav */}
      <div className="flex items-center gap-3">
        <button className="btn-icon-soft" onClick={() => navigate('/manage/hr/employees')}>
          <ArrowLeft className="w-4 h-4" />
        </button>
        <span className="text-xs font-bold text-slate-500 uppercase tracking-widest">
          HỒ SƠ NHÂN VIÊN / TẠO MỚI
        </span>
      </div>

      {/* Page Header */}
      <header className="page-header">
        <div>
          <h1>Tạo Hồ Sơ Nhân Viên Mới</h1>
          <p>Điền đầy đủ thông tin để khởi tạo hồ sơ nhân viên trong hệ thống HRM.</p>
        </div>
      </header>

      {/* Form */}
      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '1.25rem' }} className="emp-create-form-wrapper">

        {/* Section 1: Identity */}
        <section className="emp-create-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><User className="w-4 h-4" /></div>
            <h3>Thông Tin Cá Nhân</h3>
          </div>
          <div className="emp-field">
            <label>Ảnh hồ sơ (tham chiếu hiển thị)</label>
            <input value={profileImageReference} onChange={(event) => setProfileImageReference(event.target.value)} placeholder="https://.../avatar.jpg" />
            <small>Chỉ dùng để hiển thị hồ sơ; không dùng làm dữ liệu khuôn mặt hoặc đối chiếu chấm công.</small>
          </div>
          <div className="emp-field">
            <label>Mã nhân viên <span className="text-red-500">*</span></label>
            <input value={form.employeeNumber} onChange={set('employeeNumber')} placeholder="Ví dụ: NV-0102" autoFocus />
          </div>
          <div className="emp-field">
            <label>Tên hiển thị (Họ và tên) <span className="text-red-500">*</span></label>
            <input value={form.displayName} onChange={set('displayName')} placeholder="Nguyễn Văn A" />
          </div>
          <div className="emp-field">
            <label>Tên gọi ưu tiên</label>
            <input value={form.preferredName} onChange={set('preferredName')} placeholder="Mặc định dùng tên hiển thị" />
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '1rem' }}>
            <div className="emp-field">
              <label>Ngày sinh</label>
              <input type="date" value={form.dateOfBirth} onChange={set('dateOfBirth')} />
            </div>
            <div className="emp-field">
              <label>Giới tính</label>
              <select value={form.gender} onChange={set('gender')}>
                <option value="">Chưa xác định</option>
                <option value="Nam">Nam</option>
                <option value="Nữ">Nữ</option>
                <option value="Khác">Khác</option>
              </select>
            </div>
            <div className="emp-field">
              <label>Dân tộc</label>
              <select value={form.ethnicity} onChange={set('ethnicity')}>
                <option value="">Chưa xác định</option>
                {ETHNICITY_OPTIONS.map((item) => <option key={item} value={item}>{item}</option>)}
              </select>
            </div>
          </div>
        </section>

        {/* Section 2: Work */}
        <section className="emp-create-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><Briefcase className="w-4 h-4" /></div>
            <h3>Thông Tin Công Việc</h3>
          </div>
          <div className="emp-field">
            <label>Chức vụ từ danh mục</label>
            <select value={selectedPositionId} onChange={handlePositionSelect} disabled={positionsQ.isLoading}>
              <option value="">{positionsQ.isLoading ? 'Đang tải...' : '-- Chọn từ danh mục --'}</option>
              {positions.map((p) => <option key={p.id} value={p.id}>{p.code} · {p.name}</option>)}
            </select>
          </div>
          <div className="emp-field">
            <label>Chức vụ đã chọn</label>
            <input value={form.jobTitle} readOnly placeholder="Chọn chức vụ từ danh mục phía trên" />
          </div>
          <div className="emp-field">
            <label>Đơn vị tổ chức <span className="text-red-500">*</span></label>
            <select value={form.organizationNodeId} onChange={set('organizationNodeId')}>
              <option value="">-- Chọn đơn vị --</option>
              {nodes.map((n) => <option key={n.id} value={n.id}>{n.code} · {n.name}</option>)}
            </select>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '1rem' }}>
            <div className="emp-field">
              <label>Loại hình</label>
              <select value={form.employmentType} onChange={set('employmentType')}>
                <option value="FullTime">Toàn thời gian</option>
                <option value="PartTime">Bán thời gian</option>
                <option value="Contract">Hợp đồng</option>
              </select>
            </div>
            <div className="emp-field">
              <label>Ngày bắt đầu</label>
              <input type="date" value={form.employmentStartDate} onChange={set('employmentStartDate')} />
            </div>
          </div>
        </section>

        {/* Section 3: Contact */}
        <section className="emp-create-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><Mail className="w-4 h-4" /></div>
            <h3>Liên Hệ</h3>
          </div>
          <div className="emp-field">
            <label>Email cá nhân</label>
            <input type="email" value={form.personalEmail} onChange={set('personalEmail')} placeholder="name@email.com" />
          </div>
          <div className="emp-field">
            <label>Điện thoại cá nhân</label>
            <input value={form.personalPhone} onChange={set('personalPhone')} placeholder="0901 234 567" />
          </div>
          <div className="emp-field">
            <label>Email công việc</label>
            <input type="email" value={form.workEmail} onChange={set('workEmail')} placeholder="name@company.vn" />
          </div>
          <div className="emp-field">
            <label>Điện thoại công việc</label>
            <input value={form.workPhone} onChange={set('workPhone')} placeholder="0901 234 567" />
          </div>
          <div className="emp-field">
            <label>Nơi làm việc</label>
            <input value={form.workLocation} onChange={set('workLocation')} placeholder="Văn phòng HCM / Hà Nội" />
          </div>
        </section>

        {/* Section 4: Status */}
        <section className="emp-create-section">
          <div className="emp-section-heading">
            <div className="emp-section-icon"><Shield className="w-4 h-4" /></div>
            <h3>Trạng Thái Ban Đầu</h3>
          </div>
          <div className="emp-field">
            <label>Trạng thái làm việc</label>
            <select value={form.employmentStatus} onChange={set('employmentStatus')}>
              <option value="Active">Đang làm việc</option>
              <option value="Inactive">Ngừng hoạt động</option>
            </select>
          </div>
          <div className="mt-4 p-4 rounded-xl bg-slate-50 border border-slate-200">
            <p className="text-xs font-semibold text-slate-500 uppercase tracking-wider mb-2">Xem trước hồ sơ</p>
            <div className="flex items-center gap-3">
              <div
                className="emp-avatar"
                style={{ width: 44, height: 44, background: form.displayName ? avatarColor(form.displayName) : '#cbd5e1', fontSize: 18 }}
              >
                {form.displayName ? initials(form.displayName) : '?'}
              </div>
              <div>
                <p className="font-bold text-slate-900 text-sm">{form.displayName || 'Tên nhân viên'}</p>
                <p className="text-xs text-slate-500">{form.employeeNumber || 'Mã NV'} · {form.jobTitle || 'Chức danh'}</p>
              </div>
            </div>
          </div>

          {/* Action row */}
          <div className="flex items-center justify-end gap-3 mt-auto pt-6">
            <button className="filter-pill" onClick={() => navigate('/manage/hr/employees')}>Hủy</button>
            <button
              className="btn-primary-action"
              disabled={create.isPending || !isValid}
              onClick={() => void save()}
            >
              <CheckCircle2 className="w-4 h-4" />
              {create.isPending ? 'Đang lưu...' : 'Tạo hồ sơ nhân viên'}
            </button>
          </div>
        </section>

      </div>
    </main>
  );
}
