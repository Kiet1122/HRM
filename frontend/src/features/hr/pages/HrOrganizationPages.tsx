import { useState, useMemo, useEffect } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { toast } from 'sonner';
import {
  Building2,
  Building,
  ChevronRight,
  ChevronDown,
  Plus,
  Search,
  Edit3,
  Trash2,
  Eye,
  Layers,
  Sparkles,
  ArrowLeft,
  CheckCircle2,
  FolderTree,
  Network,
  Users,
  Info,
  Maximize2,
  Minimize2,
  UserRound,
  History,
  RotateCcw,
} from 'lucide-react';
import type { OrganizationNode } from '@/core/api/contracts';
import {
  useCreateOrganizationNode,
  useOrganizationNodes,
  useUpdateOrganizationNode,
  useInactivateOrganizationNode,
  useReactivateOrganizationNode,
  useScopedEmployees,
  useOrganizationNodeHistory,
} from '@/core/api/hooks';
import { ReasonModal } from '@/shared/components/ui/ReasonModal';

export const ORGANIZATION_LEVELS = ['Công ty', 'Khối', 'Phòng ban', 'Tổ', 'Nhóm'];
export const ORGANIZATION_NODE_TYPES = ['Company', 'Division', 'Department', 'Team', 'Group'] as const;

function getLevelBadgeClass(level: number) {
  switch (level) {
    case 0:
      return 'org-level-0';
    case 1:
      return 'org-level-1';
    case 2:
      return 'org-level-2';
    case 3:
      return 'org-level-3';
    default:
      return 'org-level-4';
  }
}

function HrEmployeeTreePageFlat() {
  const employeesQuery = useScopedEmployees(1, 2000);
  const employees = employeesQuery.data?.items ?? [];
  const groups = useMemo(() => {
    const map = new Map<string, typeof employees>();
    employees.forEach((employee) => { const key = employee.organizationName ?? 'Chưa phân bổ đơn vị'; map.set(key, [...(map.get(key) ?? []), employee]); });
    return [...map.entries()].sort(([a], [b]) => a.localeCompare(b, 'vi'));
  }, [employees]);
  return <main className="org-container"><header className="page-header"><div><div className="position-header-badge"><Users className="w-3.5 h-3.5" /> NHÂN SỰ · CÂY NHÂN VIÊN</div><h1>Cây nhân viên</h1><p>Danh sách nhân viên được nhóm theo đơn vị trong cơ cấu tổ chức.</p></div></header><section className="org-tree-list">{employeesQuery.isLoading ? <div className="org-empty-state">Đang tải danh sách nhân viên...</div> : groups.map(([unit, members]) => <section className="org-node-card level-1-card" key={unit}><div className="org-node-header"><Building2 className="w-5 h-5" /><div><strong>{unit}</strong><small>{members.length} nhân viên</small></div></div><div className="employee-tree-members">{members.map((employee) => <div className="employee-tree-member" key={employee.id}><span className="emp-avatar">{employee.displayName.split(' ').slice(-2).map((part) => part[0]).join('')}</span><span><strong>{employee.displayName}</strong><small>{employee.employeeNumber} · {employee.jobTitle}</small></span><span>{employee.employmentType === 'FullTime' ? 'Toàn thời gian' : employee.employmentType === 'PartTime' ? 'Bán thời gian' : 'Hợp đồng'}</span></div>)}</div></section>)}</section></main>;
}

void HrEmployeeTreePageFlat;

export function HrEmployeeTreePage() {
  const employeesQuery = useScopedEmployees(1, 2000);
  const nodesQuery = useOrganizationNodes();
  const employees = employeesQuery.data?.items ?? [];
  const nodes = nodesQuery.data?.items ?? [];
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const children = useMemo(() => { const map = new Map<string | null, typeof nodes>(); nodes.forEach((node) => map.set(node.parentId, [...(map.get(node.parentId) ?? []), node])); return map; }, [nodes]);
  const byNode = useMemo(() => { const map = new Map<string, typeof employees>(); employees.forEach((employee) => map.set(employee.organizationNodeId, [...(map.get(employee.organizationNodeId) ?? []), employee])); return map; }, [employees]);
  const renderNode = (node: (typeof nodes)[number], depth = 0): React.ReactNode => { const isOpen = expanded[node.id] !== false; const nodeEmployees = byNode.get(node.id) ?? []; const childNodes = children.get(node.id) ?? []; return <div className="employee-tree-node" key={node.id} style={{ marginLeft: depth * 24 }}><button type="button" className="employee-tree-node-row" onClick={() => setExpanded((state) => ({ ...state, [node.id]: !isOpen }))}><ChevronRight className={`tree-toggle ${isOpen ? 'expanded' : ''}`} /><Building2 className="w-4 h-4" /><span><strong>{node.name}</strong><small>{nodeEmployees.length} nhân viên · {node.nodeType}</small></span></button>{isOpen && <div className="employee-tree-children">{nodeEmployees.map((employee) => <div className="employee-tree-member" key={employee.id}><UserRound className="w-4 h-4" /><span><strong>{employee.displayName}</strong><small>{employee.employeeNumber} · {employee.jobTitle}</small></span></div>)}{childNodes.map((child) => renderNode(child, depth + 1))}</div>}</div>; };
  return <main className="org-container"><header className="page-header"><div><div className="position-header-badge"><Users className="w-3.5 h-3.5" /> NHÂN SỰ · CÂY NHÂN VIÊN</div><h1>Cây nhân viên</h1><p>Cây phân cấp nhân viên theo cơ cấu tổ chức.</p></div></header><section className="card employee-tree-card">{employeesQuery.isLoading || nodesQuery.isLoading ? <div className="org-empty-state">Đang tải cây nhân viên...</div> : (children.get(null) ?? []).map((root) => renderNode(root))}</section></main>;
}

function getNodeCardClass(level: number) {
  return `org-node-card level-${Math.min(level, 4)}-card`;
}

/* ==========================================================================
   1. ORGANIZATION TREE PAGE (/manage/hr/organization)
   ========================================================================== */
export function HrOrganizationTreePage() {
  const navigate = useNavigate();
  const query = useOrganizationNodes();
  const inactivateNode = useInactivateOrganizationNode();
  const reactivateNode = useReactivateOrganizationNode();
  const nodes = query.data?.items ?? [];

  const [search, setSearch] = useState('');
  const [expandedNodes, setExpandedNodes] = useState<Record<string, boolean>>({});
  const [archiveNode, setArchiveNode] = useState<OrganizationNode | null>(null);
  const [archiveReason, setArchiveReason] = useState('');
  const [lifecycleAction, setLifecycleAction] = useState<'archive' | 'reactivate'>('archive');

  // Group nodes by parentId
  const childrenByParent = useMemo(() => {
    const map = new Map<string, OrganizationNode[]>();
    for (const node of nodes) {
      const key = node.parentId ?? 'root';
      map.set(key, [...(map.get(key) ?? []), node]);
    }
    return map;
  }, [nodes]);

  const roots = childrenByParent.get('root') ?? [];

  // Toggle expand/collapse for a node
  const toggleExpand = (nodeId: string) => {
    setExpandedNodes((prev) => ({ ...prev, [nodeId]: !prev[nodeId] }));
  };

  const expandAll = () => {
    const allState: Record<string, boolean> = {};
    nodes.forEach((n) => (allState[n.id] = true));
    setExpandedNodes(allState);
  };

  const collapseAll = () => {
    setExpandedNodes({});
  };

  // Ngừng áp dụng cấu hình tổ chức, không xóa cứng.
  const handleArchive = (node: OrganizationNode) => {
    setArchiveNode(node);
    setArchiveReason('');
    setLifecycleAction(node.effectiveTo ? 'reactivate' : 'archive');
  };

  const submitArchive = async () => {
    if (!archiveNode || !archiveReason.trim()) return;
    try {
      const effectiveDate = new Date().toISOString().slice(0, 10);
      if (lifecycleAction === 'archive') {
        await inactivateNode.mutateAsync([archiveNode.id, archiveNode.version, effectiveDate, archiveReason.trim()]);
        toast.success(`Đã ngừng hiệu lực đơn vị ${archiveNode.name}`);
      } else {
        await reactivateNode.mutateAsync([archiveNode.id, archiveNode.version, effectiveDate, archiveReason.trim()]);
        toast.success(`Đã kích hoạt lại đơn vị ${archiveNode.name}`);
      }
      setArchiveNode(null);
      setArchiveReason('');
      setLifecycleAction('archive');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể ngừng hiệu lực đơn vị');
    }
  };

  // Search filter matching
  const matchingNodeIds = useMemo(() => {
    if (!search.trim()) return null;
    const term = search.trim().toLowerCase();
    const matches = new Set<string>();

    const searchBranch = (node: OrganizationNode) => {
      const match =
        node.name.toLowerCase().includes(term) || node.code.toLowerCase().includes(term);
      if (match) {
        matches.add(node.id);
        // Include parent path
        let curr: string | null = node.parentId;
        while (curr) {
          matches.add(curr);
          const parentObj = nodes.find((n) => n.id === curr);
          curr = parentObj?.parentId ?? null;
        }
      }
      const children = childrenByParent.get(node.id) ?? [];
      children.forEach(searchBranch);
    };

    roots.forEach(searchBranch);
    return matches;
  }, [search, roots, childrenByParent, nodes]);

  // Statistics
  const totalCount = nodes.length;
  const companyLevelCount = nodes.filter((n) => n.descriptiveLevel <= 1).length;
  const departmentCount = nodes.filter((n) => n.descriptiveLevel >= 2).length;
  const totalEmployeeCount = roots.reduce((sum, node) => sum + node.employeeCount, 0);

  return (
    <main className="org-container">
      {/* Page Header */}
      <header className="page-header">
        <div>
          <div className="position-header-badge">
            <Sparkles className="w-3.5 h-3.5" />
            VẬN HÀNH NHÂN SỰ · SƠ ĐỒ TỔ CHỨC
          </div>
          <h1>Cây Cơ Cấu Tổ Chức</h1>
          <p>Quản lý toàn bộ sơ đồ đơn vị, cấp bậc tổ chức (Công ty → Khối → Phòng ban → Tổ → Nhóm) và quan hệ trực thuộc.</p>
        </div>
        <button
          className="btn-primary-action"
          onClick={() => navigate('/manage/hr/organization/new')}
        >
          <Plus className="w-4 h-4" />
          <span>Thêm đơn vị mới</span>
        </button>
      </header>

      {/* Metric Stat Cards */}
      <section className="org-metrics-grid">
        <article className="org-metric-card" style={{ '--metric-accent': '#1e3a8a', '--metric-bg': '#eef2ff' } as React.CSSProperties}>
          <div className="org-metric-header">
            <span>Tổng đơn vị tổ chức</span>
            <div className="org-metric-icon">
              <FolderTree className="w-5 h-5" />
            </div>
          </div>
          <div className="org-metric-value">{query.isLoading ? '—' : totalCount}</div>
          <div className="org-metric-footer">
            <Network className="w-3.5 h-3.5" />
            <span>Phân cấp đa tầng Enterprise</span>
          </div>
        </article>

        <article className="org-metric-card" style={{ '--metric-accent': '#6b21a8', '--metric-bg': '#faf5ff' } as React.CSSProperties}>
          <div className="org-metric-header">
            <span>Cấp Công ty & Khối</span>
            <div className="org-metric-icon">
              <Building className="w-5 h-5" />
            </div>
          </div>
          <div className="org-metric-value">{query.isLoading ? '—' : companyLevelCount}</div>
          <div className="org-metric-footer">
            <Building2 className="w-3.5 h-3.5" />
            <span>Đơn vị điều hành cấp cao</span>
          </div>
        </article>

        <article className="org-metric-card" style={{ '--metric-accent': '#0369a1', '--metric-bg': '#f0f9ff' } as React.CSSProperties}>
          <div className="org-metric-header">
            <span>Phòng ban & Tổ/Nhóm</span>
            <div className="org-metric-icon">
              <Users className="w-5 h-5" />
            </div>
          </div>
          <div className="org-metric-value">{query.isLoading ? '—' : departmentCount}</div>
          <div className="org-metric-footer">
            <Layers className="w-3.5 h-3.5" />
            <span>Đơn vị vận hành trực tiếp</span>
          </div>
        </article>

        <article className="org-metric-card" style={{ '--metric-accent': '#047857', '--metric-bg': '#ecfdf5' } as React.CSSProperties}>
          <div className="org-metric-header">
            <span>Tổng nhân viên</span>
            <div className="org-metric-icon">
              <Users className="w-5 h-5" />
            </div>
          </div>
          <div className="org-metric-value">{query.isLoading ? '—' : totalEmployeeCount}</div>
          <div className="org-metric-footer">
            <Users className="w-3.5 h-3.5" />
            <span>Nhân viên đang làm việc</span>
          </div>
        </article>
      </section>

      {/* Control Toolbar */}
      <section className="org-toolbar">
        <div className="org-search-box">
          <Search className="org-search-icon" />
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Tìm theo tên hoặc mã đơn vị (VD: HR, DEV...)"
          />
          {search && (
            <button className="position-clear-btn" onClick={() => setSearch('')}>
              ✕
            </button>
          )}
        </div>

        <div className="flex items-center gap-2">
          <button className="filter-pill" onClick={expandAll} title="Mở rộng tất cả đơn vị">
            <Maximize2 className="w-3.5 h-3.5" /> Mở rộng
          </button>
          <button className="filter-pill" onClick={collapseAll} title="Thu gọn tất cả đơn vị">
            <Minimize2 className="w-3.5 h-3.5" /> Thu gọn
          </button>
        </div>
      </section>

      {/* Organization Tree Section */}
      <section className="org-tree-card">
        <div className="org-tree-header">
          <h2>Sơ Đồ Phân Cấp Tổ Chức</h2>
          <span className="text-xs font-semibold text-slate-500">
            Hiển thị {roots.length} đơn vị cấp gốc
          </span>
        </div>

        {query.isLoading ? (
          <div className="p-12 text-center text-slate-500">
            <div className="inline-block animate-spin mb-3 text-slate-400">⚡</div>
            <p className="font-semibold">Đang tải cơ cấu tổ chức...</p>
          </div>
        ) : roots.length === 0 ? (
          <div className="p-12 text-center text-slate-500 flex flex-col items-center gap-2">
            <Building2 className="w-10 h-10 text-slate-300" />
            <p className="font-bold text-slate-700">Chưa có đơn vị tổ chức nào</p>
            <p className="text-sm">Bấm "Thêm đơn vị mới" để khởi tạo cấu trúc tổ chức công ty.</p>
          </div>
        ) : (
          <div className="flex flex-col gap-2">
            {roots.map((rootNode) => (
              <OrganizationBranch
                key={rootNode.id}
                node={rootNode}
                childrenByParent={childrenByParent}
                expandedNodes={expandedNodes}
                toggleExpand={toggleExpand}
                matchingNodeIds={matchingNodeIds}
                onArchive={handleArchive}
                depth={0}
              />
            ))}
          </div>
        )}
      </section>
      <ReasonModal
        open={Boolean(archiveNode)}
        title={lifecycleAction === 'archive' ? 'Ngừng hiệu lực đơn vị' : 'Kích hoạt lại đơn vị'}
        description={archiveNode ? `Đơn vị ${archiveNode.code} · ${archiveNode.name}. Lý do sẽ được lưu vào lịch sử và audit log.` : ''}
        confirmLabel={lifecycleAction === 'archive' ? 'Ngừng hiệu lực' : 'Kích hoạt lại'}
        value={archiveReason}
        busy={inactivateNode.isPending || reactivateNode.isPending}
        onChange={setArchiveReason}
        onCancel={() => { if (!inactivateNode.isPending && !reactivateNode.isPending) { setArchiveNode(null); setArchiveReason(''); setLifecycleAction('archive'); } }}
        onConfirm={() => void submitArchive()}
      />
    </main>
  );
}

/* Branch Renderer Component */
function OrganizationBranch({
  node,
  childrenByParent,
  expandedNodes,
  toggleExpand,
  matchingNodeIds,
  onArchive,
  depth = 0,
}: {
  node: OrganizationNode;
  childrenByParent: Map<string, OrganizationNode[]>;
  expandedNodes: Record<string, boolean>;
  toggleExpand: (id: string) => void;
  matchingNodeIds: Set<string> | null;
  onArchive: (node: OrganizationNode) => void;
  depth?: number;
}) {
  const navigate = useNavigate();
  const children = childrenByParent.get(node.id) ?? [];
  const hasChildren = children.length > 0;

  // Filter visibility when searching
  if (matchingNodeIds !== null && !matchingNodeIds.has(node.id)) {
    return null;
  }

  // Default root open, otherwise check state
  const isOpen = expandedNodes[node.id] ?? (depth === 0 || matchingNodeIds !== null);

  return (
    <div className="org-branch-item">
      <div className={getNodeCardClass(node.descriptiveLevel)}>
        <div className="org-node-main">
          {hasChildren ? (
            <button
              className="org-toggle-btn"
              onClick={() => toggleExpand(node.id)}
              title={isOpen ? 'Thu gọn' : 'Mở rộng'}
            >
              {isOpen ? <ChevronDown className="w-4 h-4" /> : <ChevronRight className="w-4 h-4" />}
            </button>
          ) : (
            <div className="w-7 h-7 flex items-center justify-center text-slate-300">•</div>
          )}

          <div className="org-node-info">
            <div className="org-node-title">
              <span className="org-code-pill">{node.code}</span>
              <span>{node.name}</span>
              <span className={`org-level-badge ${getLevelBadgeClass(node.descriptiveLevel)}`}>
                {ORGANIZATION_LEVELS[node.descriptiveLevel] ?? 'Đơn vị'}
              </span>
              {node.effectiveTo && <span className="status-indicator-badge inactive">Ngừng hiệu lực</span>}
            </div>
            <div className="org-node-sub">
              <span>Hiệu lực từ: {node.effectiveFrom}</span>
              {hasChildren && <span>· {children.length} đơn vị con</span>}
            </div>
            <div className="mt-2 inline-flex items-center gap-1.5 rounded-full bg-blue-50 px-2.5 py-1 text-xs font-semibold text-blue-700">
              <Users className="h-3.5 w-3.5" />
              {node.employeeCount} nhân viên
            </div>
          </div>
        </div>

        {/* Node Actions Bar */}
        <div className="org-node-actions">
          <button
            className="btn-icon-soft"
            onClick={() => navigate(`/manage/hr/organization/nodes/${node.id}`)}
            title="Xem chi tiết đơn vị"
          >
            <Eye className="w-3.5 h-3.5" />
          </button>

          <button
            className="btn-icon-soft"
            onClick={() =>
              navigate(`/manage/hr/organization/new?parentId=${encodeURIComponent(node.id)}`)
            }
            title={`Thêm đơn vị con thuộc ${node.name}`}
          >
            <Plus className="w-3.5 h-3.5" />
          </button>

          <button
            className="btn-icon-soft"
            onClick={() =>
              navigate(`/manage/hr/organization/new?editId=${encodeURIComponent(node.id)}`)
            }
            title={`Sửa ${node.name}`}
          >
            <Edit3 className="w-3.5 h-3.5" />
          </button>

          <button
            className={`btn-icon-soft ${node.effectiveTo ? '' : 'danger'}`}
            onClick={() => onArchive(node)}
            title={node.effectiveTo ? `Kích hoạt lại ${node.name}` : `Ngừng hiệu lực ${node.name}`}
          >
            {node.effectiveTo ? <RotateCcw className="w-3.5 h-3.5" /> : <Trash2 className="w-3.5 h-3.5" />}
          </button>
        </div>
      </div>

      {isOpen && hasChildren && (
        <div className="org-children-container">
          {children.map((child) => (
            <OrganizationBranch
              key={child.id}
              node={child}
              childrenByParent={childrenByParent}
              expandedNodes={expandedNodes}
              toggleExpand={toggleExpand}
              matchingNodeIds={matchingNodeIds}
              onArchive={onArchive}
              depth={depth + 1}
            />
          ))}
        </div>
      )}
    </div>
  );
}

/* ==========================================================================
   2. ORGANIZATION CRUD PAGE (/manage/hr/organization/new)
   ========================================================================== */
export function HrOrganizationCrudPage() {
  const create = useCreateOrganizationNode();
  const update = useUpdateOrganizationNode();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();

  const parentFromQuery = searchParams.get('parentId') ?? '';
  const editFromQuery = searchParams.get('editId') ?? '';
  const requestedLevel = Number(searchParams.get('level'));

  const nodesQuery = useOrganizationNodes();
  const allNodes = nodesQuery.data?.items ?? [];

  const parentNode = allNodes.find((n) => n.id === parentFromQuery);
  const editingNode = allNodes.find((n) => n.id === editFromQuery);

  const defaultNextLevel = parentNode
    ? Math.min(parentNode.descriptiveLevel + 1, ORGANIZATION_LEVELS.length - 1)
    : Number.isInteger(requestedLevel) && requestedLevel >= 0 && requestedLevel < ORGANIZATION_LEVELS.length
    ? requestedLevel
    : 0;

  const [form, setForm] = useState({
    code: '',
    name: '',
    parentId: parentFromQuery,
    descriptiveLevel: String(defaultNextLevel),
    effectiveFrom: new Date().toISOString().slice(0, 10),
  });

  useEffect(() => {
    if (editingNode) {
      setForm({
        code: editingNode.code,
        name: editingNode.name,
        parentId: editingNode.parentId ?? '',
        descriptiveLevel: String(editingNode.descriptiveLevel),
        effectiveFrom: editingNode.effectiveFrom,
      });
      return;
    }
    if (parentFromQuery) {
      setForm((current) => ({
        ...current,
        parentId: parentFromQuery,
        descriptiveLevel: String(defaultNextLevel),
      }));
    }
  }, [editingNode, parentFromQuery, defaultNextLevel]);

  // Compute full parent breadcrumb path for Live Preview
  const parentBreadcrumbTrail = useMemo(() => {
    const trail: OrganizationNode[] = [];
    let currId: string | null = form.parentId || null;
    while (currId) {
      const found = allNodes.find((n) => n.id === currId);
      if (!found) break;
      trail.unshift(found);
      currId = found.parentId;
    }
    return trail;
  }, [form.parentId, allNodes]);

  const save = async () => {
    const cleanCode = form.code.trim().toUpperCase();
    const cleanName = form.name.trim();

    if (!cleanCode || !cleanName) {
      toast.error('Vui lòng điền mã và tên đơn vị');
      return;
    }

    try {
      if (editingNode) {
        await update.mutateAsync([
          editingNode.id,
          editingNode.version,
          {
            name: cleanName,
            parentId: form.parentId || null,
            descriptiveLevel: Number(form.descriptiveLevel),
            nodeType: ORGANIZATION_NODE_TYPES[Number(form.descriptiveLevel)],
            effectiveTo: null,
            reason: 'HR cập nhật thông tin đơn vị tổ chức',
          },
        ]);
        toast.success(`Đã cập nhật đơn vị ${cleanName}`);
      } else {
        await create.mutateAsync({
          code: cleanCode,
          name: cleanName,
          parentId: form.parentId || null,
          descriptiveLevel: Number(form.descriptiveLevel),
          nodeType: ORGANIZATION_NODE_TYPES[Number(form.descriptiveLevel)],
          effectiveFrom: form.effectiveFrom,
        });
        toast.success(`Đã khởi tạo đơn vị ${cleanName}`);
      }
      navigate('/manage/hr/organization');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể lưu đơn vị tổ chức');
    }
  };

  return (
    <main className="org-container">
      {/* Top Bar */}
      <div className="flex items-center gap-3">
        <button className="btn-icon-soft" onClick={() => navigate('/manage/hr/organization')}>
          <ArrowLeft className="w-4 h-4" />
        </button>
        <span className="text-xs font-bold text-slate-500 uppercase tracking-widest">
          SƠ ĐỒ TỔ CHỨC / {editingNode ? 'CHỈNH SỬA' : 'TẠO MỚI'}
        </span>
      </div>

      <header className="page-header">
        <div>
          <h1>{editingNode ? `Sửa Đơn Vị: ${editingNode.name}` : 'Tạo Đơn Vị Tổ Chức Mới'}</h1>
          <p>
            {editingNode
              ? 'Cập nhật mã, tên, cấp tổ chức và mối quan hệ trực thuộc của đơn vị.'
              : 'Thêm đơn vị mới vào sơ đồ cây tổ chức doanh nghiệp.'}
          </p>
        </div>
      </header>

      {/* Main Form Card */}
      <section className="org-form-card">
        <div className="form-grid">
          <div className="form-group-custom">
            <label>Mã Đơn Vị (Code)</label>
            <input
              type="text"
              value={form.code}
              onChange={(e) => setForm({ ...form, code: e.target.value.toUpperCase() })}
              placeholder="Ví dụ: HR, DEV, MKT..."
              disabled={!!editingNode}
              autoFocus
            />
          </div>

          <div className="form-group-custom">
            <label>Tên Đơn Vị (Name)</label>
            <input
              type="text"
              value={form.name}
              onChange={(e) => setForm({ ...form, name: e.target.value })}
              placeholder="Ví dụ: Phòng Quản Trị Nhân Sự..."
            />
          </div>

          <div className="form-group-custom">
            <label>Cấp Tổ Chức</label>
            <select
              value={form.descriptiveLevel}
              onChange={(e) => setForm({ ...form, descriptiveLevel: e.target.value })}
            >
              {ORGANIZATION_LEVELS.map((lvl, index) => (
                <option key={lvl} value={index}>
                  Cấp {index}: {lvl}
                </option>
              ))}
            </select>
          </div>

          <div className="form-group-custom">
            <label>Đơn Vị Cấp Trên (Trực Thuộc)</label>
            <select
              value={form.parentId}
              onChange={(e) => {
                const pId = e.target.value;
                const pObj = allNodes.find((n) => n.id === pId);
                const calcLvl = pObj
                  ? Math.min(pObj.descriptiveLevel + 1, ORGANIZATION_LEVELS.length - 1)
                  : Number(form.descriptiveLevel);
                setForm({ ...form, parentId: pId, descriptiveLevel: String(calcLvl) });
              }}
            >
              <option value="">-- Cấp Gốc (Không thuộc đơn vị nào) --</option>
              {allNodes.map((n) => (
                <option key={n.id} value={n.id}>
                  {n.code} - {n.name} ({ORGANIZATION_LEVELS[n.descriptiveLevel] ?? 'Đơn vị'})
                </option>
              ))}
            </select>
          </div>

          <div className="form-group-custom">
            <label>Ngày Bắt Đầu Hiệu Lực</label>
            <input
              type="date"
              value={form.effectiveFrom}
              onChange={(e) => setForm({ ...form, effectiveFrom: e.target.value })}
            />
          </div>
        </div>

        {/* Live Hierarchy Path Preview */}
        <div className="org-path-preview-box">
          <div className="org-path-title">
            <Network className="w-3.5 h-3.5 text-slate-500" /> Live Hierarchy Preview (Vị Trí Sơ Đồ Cây)
          </div>
          <div className="org-breadcrumb-trail">
            {parentBreadcrumbTrail.map((item) => (
              <span key={item.id} className="flex items-center gap-1.5">
                <span className="org-breadcrumb-item">
                  <span className="org-code-pill">{item.code}</span> {item.name}
                </span>
                <ChevronRight className="w-4 h-4 text-slate-400" />
              </span>
            ))}

            <span className="org-breadcrumb-item active-target">
              <span className="org-code-pill">{form.code || 'CODE'}</span>
              <span>{form.name || 'Đơn vị mới'}</span>
              <span className={`org-level-badge ${getLevelBadgeClass(Number(form.descriptiveLevel))}`}>
                {ORGANIZATION_LEVELS[Number(form.descriptiveLevel)]}
              </span>
            </span>
          </div>
        </div>

        {/* Action Buttons */}
        <div className="flex items-center justify-end gap-3 mt-6 pt-4 border-t border-slate-100">
          <button className="filter-pill" onClick={() => navigate('/manage/hr/organization')}>
            Hủy
          </button>
          <button
            className="btn-primary-action"
            disabled={create.isPending || update.isPending || !form.code.trim() || !form.name.trim()}
            onClick={save}
          >
            <CheckCircle2 className="w-4 h-4" />
            <span>{create.isPending || update.isPending ? 'Đang lưu...' : 'Lưu đơn vị tổ chức'}</span>
          </button>
        </div>
      </section>
    </main>
  );
}

/* ==========================================================================
   3. ORGANIZATION NODE DETAIL PAGE (/manage/hr/organization/nodes/:nodeId)
   ========================================================================== */
export function HrOrganizationNodePage() {
  const { nodeId } = useParams();
  const navigate = useNavigate();
  const nodesQuery = useOrganizationNodes();
  const employeesQuery = useScopedEmployees();
  const historyQuery = useOrganizationNodeHistory(nodeId);

  const allNodes = nodesQuery.data?.items ?? [];
  const node = allNodes.find((n) => n.id === nodeId);

  // Find direct child units
  const childNodes = useMemo(
    () => allNodes.filter((n) => n.parentId === nodeId),
    [allNodes, nodeId]
  );

  // Find parent trail
  const parentTrail = useMemo(() => {
    const trail: OrganizationNode[] = [];
    if (!node) return trail;
    let currId: string | null = node.parentId;
    while (currId) {
      const found = allNodes.find((n) => n.id === currId);
      if (!found) break;
      trail.unshift(found);
      currId = found.parentId;
    }
    return trail;
  }, [node, allNodes]);

  // Find employees in this org node
  const employeesInNode = useMemo(() => {
    const items = employeesQuery.data?.items ?? [];
    return items.filter((emp) => emp.organizationNodeId === nodeId);
  }, [employeesQuery.data, nodeId]);

  if (nodesQuery.isLoading) {
    return (
      <main className="org-container p-12 text-center text-slate-500">
        <div className="inline-block animate-spin mb-3">⚡</div>
        <p>Đang tải chi tiết đơn vị...</p>
      </main>
    );
  }

  if (!node) {
    return (
      <main className="org-container">
        <div className="p-12 text-center bg-white rounded-2xl border border-slate-200 flex flex-col items-center gap-3">
          <Info className="w-10 h-10 text-slate-400" />
          <h2 className="font-bold text-lg text-slate-800">Không tìm thấy đơn vị tổ chức</h2>
          <p className="text-slate-500 text-sm">Mã đơn vị không tồn tại hoặc đã bị xóa.</p>
          <button className="btn-primary-action mt-2" onClick={() => navigate('/manage/hr/organization')}>
            Quay lại cây tổ chức
          </button>
        </div>
      </main>
    );
  }

  return (
    <main className="org-container">
      {/* Back Bar */}
      <div className="flex items-center gap-3">
        <button className="btn-icon-soft" onClick={() => navigate('/manage/hr/organization')}>
          <ArrowLeft className="w-4 h-4" />
        </button>

        {/* Breadcrumb Path */}
        <div className="flex items-center gap-2 text-xs font-semibold text-slate-500">
          <span
            className="cursor-pointer hover:underline"
            onClick={() => navigate('/manage/hr/organization')}
          >
            Sơ đồ tổ chức
          </span>
          {parentTrail.map((p) => (
            <span key={p.id} className="flex items-center gap-1.5">
              <ChevronRight className="w-3.5 h-3.5 text-slate-400" />
              <span
                className="cursor-pointer hover:underline"
                onClick={() => navigate(`/manage/hr/organization/nodes/${p.id}`)}
              >
                {p.name}
              </span>
            </span>
          ))}
          <ChevronRight className="w-3.5 h-3.5 text-slate-400" />
          <span className="text-slate-900 font-bold">{node.name}</span>
        </div>
      </div>

      {/* Banner */}
      <div className="node-detail-banner">
        <div>
          <div className="flex items-center gap-2 mb-2">
            <span className="org-code-pill bg-white/10 text-white border-white/20 border">
              {node.code}
            </span>
            <span className={`org-level-badge ${getLevelBadgeClass(node.descriptiveLevel)}`}>
              {ORGANIZATION_LEVELS[node.descriptiveLevel] ?? 'Đơn vị'}
            </span>
          </div>
          <h1>{node.name}</h1>
          <p>
            Mã định danh hệ thống: <code className="font-mono text-slate-300">{node.id}</code> · Hiệu lực từ:{' '}
            {node.effectiveFrom}
          </p>
        </div>

        <div className="flex items-center gap-2">
          <button
            className="btn-primary-action"
            onClick={() =>
              navigate(`/manage/hr/organization/new?parentId=${encodeURIComponent(node.id)}`)
            }
          >
            <Plus className="w-4 h-4" />
            <span>Thêm đơn vị con</span>
          </button>
          <button
            className="filter-pill bg-white/10 text-white border-white/20 hover:bg-white/20"
            onClick={() =>
              navigate(`/manage/hr/organization/new?editId=${encodeURIComponent(node.id)}`)
            }
          >
            <Edit3 className="w-4 h-4" /> Chỉnh sửa
          </button>
        </div>
      </div>

      {/* Detail Stats */}
      <div className="node-detail-stats">
        <article className="org-metric-card" style={{ '--metric-accent': '#0369a1', '--metric-bg': '#f0f9ff' } as React.CSSProperties}>
          <div className="org-metric-header">
            <span>Đơn vị trực thuộc (Con)</span>
            <div className="org-metric-icon">
              <FolderTree className="w-5 h-5" />
            </div>
          </div>
          <div className="org-metric-value">{childNodes.length}</div>
          <div className="org-metric-footer">
            <span>Trực thuộc nhánh {node.name}</span>
          </div>
        </article>

        <article className="org-metric-card" style={{ '--metric-accent': '#16a34a', '--metric-bg': '#f0fdf4' } as React.CSSProperties}>
          <div className="org-metric-header">
            <span>Nhân sự trong đơn vị</span>
            <div className="org-metric-icon">
              <Users className="w-5 h-5" />
            </div>
          </div>
          <div className="org-metric-value">{employeesInNode.length}</div>
          <div className="org-metric-footer">
            <span>Đã gán mã đơn vị {node.code}</span>
          </div>
        </article>
      </div>

      {/* Child Units Section */}
      <section className="org-tree-card">
        <div className="org-tree-header">
          <h2>Danh Sách Đơn Vị Con ({childNodes.length})</h2>
        </div>

        {childNodes.length === 0 ? (
          <p className="text-slate-500 text-sm py-4 text-center">
            Chưa có đơn vị con nào trực thuộc đơn vị này.
          </p>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {childNodes.map((child) => (
              <div key={child.id} className={getNodeCardClass(child.descriptiveLevel)}>
                <div className="org-node-main">
                  <div className="org-node-info">
                    <div className="org-node-title">
                      <span className="org-code-pill">{child.code}</span>
                      <span>{child.name}</span>
                    </div>
                    <div className="org-node-sub">
                      <span>Cấp: {ORGANIZATION_LEVELS[child.descriptiveLevel]}</span>
                    </div>
                  </div>
                </div>
                <button
                  className="btn-icon-soft"
                  onClick={() => navigate(`/manage/hr/organization/nodes/${child.id}`)}
                >
                  <Eye className="w-3.5 h-3.5" />
                </button>
              </div>
            ))}
          </div>
        )}
      </section>
      <section className="org-tree-card mt-5">
        <div className="org-tree-header"><h2><History className="inline-block mr-2 h-5 w-5" />Lịch sử & Audit đơn vị</h2></div>
        {historyQuery.isLoading ? <p className="text-sm text-slate-500">Đang tải lịch sử...</p> : (historyQuery.data?.items ?? []).length === 0 ? <p className="text-sm text-slate-500">Chưa có bản ghi lịch sử trong database.</p> : <div className="space-y-2">{(historyQuery.data?.items ?? []).map((item, index) => <div key={`${String(item.id ?? index)}-${index}`} className="rounded-xl border border-slate-200 bg-slate-50 p-3 text-sm"><strong>{String(item.operation ?? item.action ?? item.eventType ?? 'Thay đổi')}</strong><span className="ml-2 text-slate-500">{String(item.occurredAtUtc ?? '')}</span><p className="mt-1 text-slate-600">{String(item.reason ?? 'Có ghi nhận thay đổi')}</p></div>)}</div>}
      </section>
    </main>
  );
}
