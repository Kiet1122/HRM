/**
 * HrEmployeeTreePage — /manage/hr/employees/org-tree
 *
 * Interactive org-tree that maps every employee onto the organization
 * hierarchy.  Supports:
 *   • Tree view  — collapsible node-by-node hierarchy
 *   • Department view — flat grid of department cards
 *   • Live search — highlights matching employee names
 *   • Expand-all / Collapse-all controls
 *   • Clickable employee rows → navigate to employee detail
 */

import { useState, useMemo } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Users,
  Search,
  Network,
  LayoutGrid,
  Building2,
  ChevronRight,
  ChevronsDownUp,
  ChevronsUpDown,
  UserRound,
  Shield,
  Sparkles,
  UserCheck,
  Layers,
} from 'lucide-react';
import type { OrganizationNode, EmployeeDirectoryItem } from '@/core/api/contracts';
import { useScopedEmployees, useOrganizationNodes } from '@/core/api/hooks';

/* ── colour helpers ── */
const PALETTE = [
  '#6d28d9', '#1e3a8a', '#0369a1', '#0e7490',
  '#059669', '#d97706', '#dc2626', '#db2777', '#7c3aed',
];
function nodeColor(id: string) {
  let h = 0;
  for (const ch of id) h = (h * 31 + ch.charCodeAt(0)) & 0xffff;
  return PALETTE[h % PALETTE.length];
}
function avatarColor(name: string) {
  let h = 0;
  for (const ch of name) h = (h * 31 + ch.charCodeAt(0)) & 0xff;
  return PALETTE[h % PALETTE.length];
}
function initials(name: string) {
  const p = name.trim().split(/\s+/);
  return p.length === 1 ? p[0][0].toUpperCase() : (p[0][0] + p[p.length - 1][0]).toUpperCase();
}

/* ── level metadata ── */
const LEVEL_LABELS = ['Công ty', 'Khối', 'Phòng ban', 'Tổ', 'Nhóm'];
const LEVEL_CSS = ['etree-l0', 'etree-l1', 'etree-l2', 'etree-l3', 'etree-l4'];

function LevelBadge({ level }: { level: number }) {
  const cls = LEVEL_CSS[Math.min(level, 4)];
  const label = LEVEL_LABELS[Math.min(level, 4)] ?? `Cấp ${level}`;
  return <span className={`etree-level-badge ${cls}`}>{label}</span>;
}

function EmpStatusBadge({ status }: { status: string }) {
  const isActive = status === 'Active';
  return (
    <span className={`etree-emp-badge ${isActive ? 'etree-emp-active' : 'etree-emp-inactive'}`}>
      {isActive ? 'Đang làm' : 'Ngừng HĐ'}
    </span>
  );
}

/* ── single employee row ── */
function EmployeeRow({ emp, searchTerm }: { emp: EmployeeDirectoryItem; searchTerm: string }) {
  const navigate = useNavigate();
  const name = emp.displayName;
  const color = avatarColor(name);

  const highlightedName = useMemo(() => {
    if (!searchTerm) return <span>{name}</span>;
    const idx = name.toLowerCase().indexOf(searchTerm.toLowerCase());
    if (idx < 0) return <span>{name}</span>;
    return (
      <span>
        {name.slice(0, idx)}
        <mark className="etree-highlight">{name.slice(idx, idx + searchTerm.length)}</mark>
        {name.slice(idx + searchTerm.length)}
      </span>
    );
  }, [name, searchTerm]);

  return (
    <div
      className="etree-emp-row"
      role="button"
      tabIndex={0}
      onClick={() => navigate(`/manage/hr/employees/${emp.id}`)}
      onKeyDown={(e) => e.key === 'Enter' && navigate(`/manage/hr/employees/${emp.id}`)}
    >
      <div className="etree-emp-avatar" style={{ background: color }}>
        {initials(name)}
      </div>
      <div className="etree-emp-info">
        <span className="etree-emp-name">{highlightedName}</span>
        <div className="etree-emp-meta">
          <span className="font-mono text-xs">{emp.employeeNumber}</span>
          <span>·</span>
          <span>{emp.jobTitle}</span>
        </div>
      </div>
      <EmpStatusBadge status={emp.employmentStatus} />
    </div>
  );
}

/* ── recursive tree node ── */
function TreeNode({
  node,
  depth,
  childrenMap,
  byNodeMap,
  searchTerm,
  expandedMap,
  onToggle,
}: {
  node: OrganizationNode;
  depth: number;
  childrenMap: Map<string | null, OrganizationNode[]>;
  byNodeMap: Map<string, EmployeeDirectoryItem[]>;
  searchTerm: string;
  expandedMap: Map<string, boolean>;
  onToggle: (id: string) => void;
}) {
  const childNodes = childrenMap.get(node.id) ?? [];
  const emps = byNodeMap.get(node.id) ?? [];
  const isOpen = expandedMap.get(node.id) !== false;
  const hasContent = childNodes.length > 0 || emps.length > 0;
  const color = nodeColor(node.id);
  const level = node.descriptiveLevel;

  /* filter: if searching, only show if this node or any descendant matches */
  const searchLower = searchTerm.toLowerCase();
  const nodeMatchesSearch = !searchTerm ||
    node.name.toLowerCase().includes(searchLower) ||
    node.code.toLowerCase().includes(searchLower) ||
    emps.some((e) => e.displayName.toLowerCase().includes(searchLower) || e.employeeNumber.toLowerCase().includes(searchLower));

  if (searchTerm && !nodeMatchesSearch) return null;

  const filteredEmps = searchTerm
    ? emps.filter(
        (e) =>
          e.displayName.toLowerCase().includes(searchLower) ||
          e.employeeNumber.toLowerCase().includes(searchLower) ||
          e.jobTitle.toLowerCase().includes(searchLower),
      )
    : emps;

  return (
    <div className="etree-node">
      <button
        type="button"
        className="etree-node-row"
        onClick={() => hasContent && onToggle(node.id)}
        style={{ paddingLeft: `${depth * 1.5 + 0.75}rem` }}
      >
        {/* toggle arrow */}
        <span className={`etree-node-toggle ${isOpen ? 'open' : ''}`}>
          {hasContent ? <ChevronRight className="w-4 h-4" /> : <span className="w-4" />}
        </span>

        {/* node icon */}
        <div className="etree-node-icon" style={{ background: color, opacity: 0.9 }}>
          {level === 0 ? <Shield className="w-3.5 h-3.5" /> : <Building2 className="w-3.5 h-3.5" />}
        </div>

        {/* label */}
        <div className="etree-node-label">
          <strong>{node.name}</strong>
          <small>{node.code}</small>
        </div>

        {/* chips */}
        <div className="etree-node-chips">
          <LevelBadge level={level} />
          {emps.length > 0 && (
            <span className="etree-chip etree-chip-emp">
              <UserRound className="w-2.5 h-2.5" />
              {emps.length}
            </span>
          )}
          {childNodes.length > 0 && (
            <span className="etree-chip etree-chip-child">
              <Layers className="w-2.5 h-2.5" />
              {childNodes.length}
            </span>
          )}
          {emps.length === 0 && childNodes.length === 0 && (
            <span className="etree-chip etree-chip-empty">Trống</span>
          )}
        </div>
      </button>

      {/* expanded content */}
      {isOpen && (
        <div className="etree-children">
          {/* employee rows */}
          {filteredEmps.length > 0 && (
            <div className="etree-emp-list">
              {filteredEmps.map((emp) => (
                <EmployeeRow key={emp.id} emp={emp} searchTerm={searchTerm} />
              ))}
            </div>
          )}

          {/* child nodes */}
          {childNodes.map((child) => (
            <TreeNode
              key={child.id}
              node={child}
              depth={depth + 1}
              childrenMap={childrenMap}
              byNodeMap={byNodeMap}
              searchTerm={searchTerm}
              expandedMap={expandedMap}
              onToggle={onToggle}
            />
          ))}
        </div>
      )}
    </div>
  );
}

/* ── flat department card ── */
function DeptCard({ deptName, emps, searchTerm }: { deptName: string; emps: EmployeeDirectoryItem[]; searchTerm: string }) {
  const searchLower = searchTerm.toLowerCase();
  const filtered = searchTerm
    ? emps.filter(
        (e) =>
          e.displayName.toLowerCase().includes(searchLower) ||
          e.employeeNumber.toLowerCase().includes(searchLower) ||
          e.jobTitle.toLowerCase().includes(searchLower),
      )
    : emps;

  if (searchTerm && filtered.length === 0) return null;

  return (
    <article className="etree-dept-card">
      <div className="etree-dept-head">
        <div className="etree-dept-icon">
          <Building2 className="w-4 h-4" />
        </div>
        <span className="etree-dept-name">{deptName}</span>
        <span className="etree-dept-count">{filtered.length} người</span>
      </div>
      <div className="etree-dept-members">
        {filtered.map((emp) => (
          <EmployeeRow key={emp.id} emp={emp} searchTerm={searchTerm} />
        ))}
      </div>
    </article>
  );
}

/* ═══════════════════════════════════════════════════════════════════════════
   MAIN EXPORT
   ═══════════════════════════════════════════════════════════════════════════ */
export function HrEmployeeTreePage() {
  const empQ = useScopedEmployees(1, 2000);
  const nodeQ = useOrganizationNodes();
  const employees = empQ.data?.items ?? [];
  const nodes = nodeQ.data?.items ?? [];

  const [search, setSearch] = useState('');
  const [viewMode, setViewMode] = useState<'tree' | 'dept'>('tree');
  const [expandedMap, setExpandedMap] = useState<Map<string, boolean>>(new Map());

  /* build lookup maps */
  const childrenMap = useMemo(() => {
    const map = new Map<string | null, OrganizationNode[]>();
    for (const n of nodes) {
      const list = map.get(n.parentId) ?? [];
      list.push(n);
      map.set(n.parentId, list);
    }
    return map;
  }, [nodes]);

  const byNodeMap = useMemo(() => {
    const map = new Map<string, EmployeeDirectoryItem[]>();
    for (const e of employees) {
      const list = map.get(e.organizationNodeId) ?? [];
      list.push(e);
      map.set(e.organizationNodeId, list);
    }
    return map;
  }, [employees]);

  const deptGroups = useMemo(() => {
    const map = new Map<string, EmployeeDirectoryItem[]>();
    for (const e of employees) {
      const key = e.organizationName ?? 'Chưa phân bổ';
      const list = map.get(key) ?? [];
      list.push(e);
      map.set(key, list);
    }
    return [...map.entries()].sort(([a], [b]) => a.localeCompare(b, 'vi'));
  }, [employees]);

  const rootNodes = childrenMap.get(null) ?? [];

  /* metrics */
  const totalNodes = nodes.length;
  const totalEmps = employees.length;
  const activeEmps = employees.filter((e) => e.employmentStatus === 'Active').length;
  const unassigned = employees.filter((e) => !nodes.some((n) => n.id === e.organizationNodeId)).length;

  /* expand/collapse all */
  const toggleAll = (open: boolean) => {
    const m = new Map<string, boolean>();
    for (const n of nodes) m.set(n.id, open);
    setExpandedMap(m);
  };

  const toggleNode = (id: string) => {
    setExpandedMap((prev) => {
      const next = new Map(prev);
      next.set(id, !(prev.get(id) !== false));
      return next;
    });
  };

  const isLoading = empQ.isLoading || nodeQ.isLoading;

  return (
    <main className="etree-page">
      {/* ── Page Header ── */}
      <header className="page-header">
        <div>
          <div className="position-header-badge">
            <Sparkles className="w-3.5 h-3.5" />
            VẬN HÀNH NHÂN SỰ · CÂY NHÂN VIÊN
          </div>
          <h1>Cây Nhân Viên Theo Tổ Chức</h1>
          <p>
            Xem toàn bộ nhân viên được ánh xạ theo cơ cấu tổ chức phân cấp.
            Nhấn vào từng nhân viên để truy cập hồ sơ chi tiết.
          </p>
        </div>
      </header>

      {/* ── Metrics ── */}
      <section className="etree-metrics">
        <article
          className="etree-metric"
          style={{ '--etm-accent': '#1e3a8a', '--etm-bg': '#eef2ff' } as React.CSSProperties}
        >
          <div className="etree-metric-hd">
            <span>Tổng nhân viên</span>
            <div className="etree-metric-ico"><Users className="w-4 h-4" /></div>
          </div>
          <div className="etree-metric-val">{isLoading ? '—' : totalEmps}</div>
          <div className="etree-metric-ft"><Shield className="w-3 h-3" /> Trong phạm vi HR</div>
        </article>

        <article
          className="etree-metric"
          style={{ '--etm-accent': '#16a34a', '--etm-bg': '#f0fdf4' } as React.CSSProperties}
        >
          <div className="etree-metric-hd">
            <span>Đang làm việc</span>
            <div className="etree-metric-ico"><UserCheck className="w-4 h-4" /></div>
          </div>
          <div className="etree-metric-val">{isLoading ? '—' : activeEmps}</div>
          <div className="etree-metric-ft">
            <span className="font-bold text-emerald-700">
              {totalEmps ? `${Math.round((activeEmps / totalEmps) * 100)}%` : '—'}
            </span>
            <span>tỉ lệ hoạt động</span>
          </div>
        </article>

        <article
          className="etree-metric"
          style={{ '--etm-accent': '#0369a1', '--etm-bg': '#f0f9ff' } as React.CSSProperties}
        >
          <div className="etree-metric-hd">
            <span>Đơn vị tổ chức</span>
            <div className="etree-metric-ico"><Building2 className="w-4 h-4" /></div>
          </div>
          <div className="etree-metric-val">{isLoading ? '—' : totalNodes}</div>
          <div className="etree-metric-ft"><Network className="w-3 h-3" /> Nút trong cây</div>
        </article>

        <article
          className="etree-metric"
          style={{ '--etm-accent': '#d97706', '--etm-bg': '#fffbeb' } as React.CSSProperties}
        >
          <div className="etree-metric-hd">
            <span>Chưa phân bổ</span>
            <div className="etree-metric-ico"><UserRound className="w-4 h-4" /></div>
          </div>
          <div className="etree-metric-val">{isLoading ? '—' : unassigned}</div>
          <div className="etree-metric-ft">Chưa gán đơn vị</div>
        </article>
      </section>

      {/* ── Toolbar ── */}
      <section className="etree-toolbar">
        {/* Search */}
        <div className="etree-search">
          <Search className="etree-search-ico w-4 h-4" />
          <input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Tìm nhân viên, đơn vị, mã..."
          />
        </div>

        {/* Expand / Collapse (tree view only) */}
        {viewMode === 'tree' && (
          <>
            <button className="etree-control-btn" onClick={() => toggleAll(true)}>
              <ChevronsUpDown className="w-3.5 h-3.5" /> Mở rộng tất cả
            </button>
            <button className="etree-control-btn" onClick={() => toggleAll(false)}>
              <ChevronsDownUp className="w-3.5 h-3.5" /> Thu gọn tất cả
            </button>
          </>
        )}

        <div className="etree-toolbar-spacer" />

        {/* View toggle */}
        <div className="etree-view-toggle">
          <button
            className={`etree-view-btn ${viewMode === 'tree' ? 'active' : ''}`}
            onClick={() => setViewMode('tree')}
          >
            <Network className="w-4 h-4" /> Cây phân cấp
          </button>
          <button
            className={`etree-view-btn ${viewMode === 'dept' ? 'active' : ''}`}
            onClick={() => setViewMode('dept')}
          >
            <LayoutGrid className="w-4 h-4" /> Theo phòng ban
          </button>
        </div>
      </section>

      {/* ── Content ── */}
      {isLoading ? (
        <div className="etree-card">
          <div className="etree-empty">
            <div className="etree-empty-ico"><Users className="w-6 h-6" /></div>
            <p className="font-semibold">Đang tải cây nhân viên...</p>
          </div>
        </div>
      ) : viewMode === 'tree' ? (
        /* ── Tree View ── */
        <section className="etree-card">
          <div className="etree-card-head">
            <h2>
              Cây phân cấp tổ chức
              <span className="ml-2 text-slate-400 font-normal text-sm">({totalNodes} đơn vị · {totalEmps} nhân viên)</span>
            </h2>
          </div>
          <div className="etree-body">
            {rootNodes.length === 0 ? (
              <div className="etree-empty">
                <div className="etree-empty-ico"><Building2 className="w-6 h-6" /></div>
                <p className="font-bold text-slate-700">Chưa có cơ cấu tổ chức</p>
                <p className="text-sm">Tạo đơn vị gốc trong trang Cơ Cấu Tổ Chức.</p>
              </div>
            ) : (
              rootNodes.map((root) => (
                <TreeNode
                  key={root.id}
                  node={root}
                  depth={0}
                  childrenMap={childrenMap}
                  byNodeMap={byNodeMap}
                  searchTerm={search}
                  expandedMap={expandedMap}
                  onToggle={toggleNode}
                />
              ))
            )}
          </div>
        </section>
      ) : (
        /* ── Department Grid View ── */
        <section className="etree-flat-grid">
          {deptGroups.map(([dept, emps]) => (
            <DeptCard key={dept} deptName={dept} emps={emps} searchTerm={search} />
          ))}
          {deptGroups.length === 0 && (
            <div className="etree-card" style={{ gridColumn: '1/-1' }}>
              <div className="etree-empty">
                <div className="etree-empty-ico"><Users className="w-6 h-6" /></div>
                <p className="font-bold text-slate-700">Không có nhân viên nào</p>
              </div>
            </div>
          )}
        </section>
      )}
    </main>
  );
}
