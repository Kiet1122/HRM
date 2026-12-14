import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { Briefcase, CheckCircle2, Edit3, History, List, Plus, RotateCcw, Search, Users, X, XCircle } from 'lucide-react';
import { isApiMode } from '@/core/api/config';
import { hrmApi } from '@/core/api/hrm-api';
import { useJobPositionHistory } from '@/core/api/hooks';
import { ReasonModal } from '@/shared/components/ui/ReasonModal';

type PositionItem = {
  id: string;
  code: string;
  name: string;
  description: string | null;
  isActive: boolean;
  version: number;
  employeeCount: number;
};

export function HrJobPositionsPage() {
  const queryClient = useQueryClient();
  const positionsQuery = useQuery({
    queryKey: ['hrm-api', 'job-positions'],
    queryFn: hrmApi.jobPositions,
    enabled: isApiMode,
  });
  const createMutation = useMutation({
    mutationFn: hrmApi.createJobPosition,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['hrm-api', 'job-positions'] }),
  });
  const updateMutation = useMutation({
    mutationFn: ({ id, version, input }: { id: string; version: number; input: { name: string; description: string | null } }) => hrmApi.updateJobPosition(id, version, input),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['hrm-api', 'job-positions'] }),
  });
  const deactivateMutation = useMutation({
    mutationFn: ({ id, version, reason }: { id: string; version: number; reason: string }) => hrmApi.inactivateJobPosition(id, version, reason),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['hrm-api', 'job-positions'] }),
  });

  const [search, setSearch] = useState('');
  const [filter, setFilter] = useState<'all' | 'active' | 'inactive'>('all');
  const [view, setView] = useState<'cards' | 'table'>('cards');
  const [modalOpen, setModalOpen] = useState(false);
  const [editing, setEditing] = useState<PositionItem | null>(null);
  const [form, setForm] = useState({ code: '', name: '', description: '' });
  const [historyId, setHistoryId] = useState<string>();
  const [statusDialogItem, setStatusDialogItem] = useState<PositionItem | null>(null);
  const [statusReason, setStatusReason] = useState('');
  const [statusBusy, setStatusBusy] = useState(false);
  const historyQ = useJobPositionHistory(historyId);

  const items = (positionsQuery.data?.items ?? []) as PositionItem[];
  const activeCount = items.filter((item) => item.isActive).length;
  const filtered = items.filter((item) => {
    const term = search.trim().toLowerCase();
    const matchesSearch = `${item.code} ${item.name} ${item.description ?? ''}`.toLowerCase().includes(term);
    const matchesFilter = filter === 'all' || (filter === 'active' ? item.isActive : !item.isActive);
    return matchesSearch && matchesFilter;
  });

  const openModal = (item?: PositionItem) => {
    setEditing(item ?? null);
    setForm(item ? { code: item.code, name: item.name, description: item.description ?? '' } : { code: '', name: '', description: '' });
    setModalOpen(true);
  };

  const save = async () => {
    const code = form.code.trim().toUpperCase();
    const name = form.name.trim();
    const description = form.description.trim() || null;
    if (!code || !name) {
      toast.error('Vui lòng nhập mã và tên chức vụ.');
      return;
    }
    try {
      if (editing) {
        await updateMutation.mutateAsync({ id: editing.id, version: editing.version, input: { name, description } });
      } else {
        await createMutation.mutateAsync({ code, name, description });
      }
      setModalOpen(false);
      toast.success(editing ? 'Đã cập nhật chức vụ.' : 'Đã tạo chức vụ.');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể lưu chức vụ.');
    }
  };

  const toggleStatus = (item: PositionItem) => {
    setStatusDialogItem(item);
    setStatusReason('');
  };

  const submitStatusChange = async () => {
    const item = statusDialogItem;
    const reason = statusReason.trim();
    if (!item || !reason) return;
    setStatusBusy(true);
    try {
      if (item.isActive) {
        await deactivateMutation.mutateAsync({ id: item.id, version: item.version, reason });
        toast.success(`Đã ngừng sử dụng ${item.code}.`);
      } else {
        await hrmApi.reactivateJobPosition(item.id, item.version, reason);
        await queryClient.invalidateQueries({ queryKey: ['hrm-api', 'job-positions'] });
        toast.success(`Đã kích hoạt lại ${item.code}.`);
      }
      setStatusDialogItem(null);
      setStatusReason('');
    } catch (error) {
      toast.error(error instanceof Error ? error.message : 'Không thể thay đổi trạng thái.');
    } finally {
      setStatusBusy(false);
    }
  };

  return (
    <main className="job-positions-container">
      <header className="page-header">
        <div>
          <span className="eyebrow">VẬN HÀNH NHÂN SỰ</span>
          <h1>Danh mục chức vụ</h1>
          <p>Quản lý mã, tên và mô tả chức vụ dùng trong hồ sơ nhân sự.</p>
        </div>
        <button className="btn-primary-action" onClick={() => openModal()}><Plus className="w-4 h-4" /> Thêm chức vụ</button>
      </header>

      <section className="position-metrics-grid">
        <article className="position-metric-card"><span>Tổng chức vụ</span><strong>{positionsQuery.isLoading ? '—' : items.length}</strong><small>Dữ liệu từ HRM API</small></article>
        <article className="position-metric-card"><span>Đang sử dụng</span><strong>{positionsQuery.isLoading ? '—' : activeCount}</strong><small>Có thể gán cho hồ sơ</small></article>
        <article className="position-metric-card"><span>Ngừng sử dụng</span><strong>{positionsQuery.isLoading ? '—' : items.length - activeCount}</strong><small>Giữ lại để đối soát</small></article>
      </section>

      <section className="positions-toolbar">
        <div className="toolbar-top-row">
          <label className="position-search-box"><Search className="position-search-icon" /><input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm theo mã, tên hoặc mô tả chức vụ" />{search && <button className="position-clear-btn" onClick={() => setSearch('')} aria-label="Xóa tìm kiếm">×</button>}</label>
          <div className="view-mode-toggle"><button className={`view-mode-btn ${view === 'cards' ? 'active' : ''}`} onClick={() => setView('cards')}>Thẻ</button><button className={`view-mode-btn ${view === 'table' ? 'active' : ''}`} onClick={() => setView('table')}><List className="w-4 h-4" /> Bảng</button></div>
        </div>
        <div className="filter-pills-row"><span className="text-xs font-semibold text-slate-500">Lọc:</span>{(['all', 'active', 'inactive'] as const).map((value) => <button key={value} className={`filter-pill ${filter === value ? 'active' : ''}`} onClick={() => setFilter(value)}>{value === 'all' ? 'Tất cả' : value === 'active' ? 'Đang sử dụng' : 'Ngừng sử dụng'} <span className="filter-count">{value === 'all' ? items.length : value === 'active' ? activeCount : items.length - activeCount}</span></button>)}</div>
      </section>

      {!isApiMode ? <div className="p-12 text-center bg-white border border-slate-200 rounded-2xl text-slate-500">API HR chưa được bật.</div> : positionsQuery.isLoading ? <div className="p-12 text-center bg-white border border-slate-200 rounded-2xl text-slate-500">Đang tải danh mục chức vụ...</div> : filtered.length === 0 ? <div className="p-12 text-center bg-white border border-slate-200 rounded-2xl text-slate-500">Chưa có chức vụ phù hợp trong cơ sở dữ liệu.</div> : view === 'cards' ? <section className="position-cards-grid">{filtered.map((item) => <article key={item.id} className={`position-card-item ${!item.isActive ? 'inactive-card' : ''}`}><div className="position-card-head"><span className="position-code-badge">{item.code}</span><span className={`status-indicator-badge ${item.isActive ? 'active' : 'inactive'}`}><span className="status-pulse-dot" />{item.isActive ? 'Đang sử dụng' : 'Ngừng sử dụng'}</span></div><h3 className="position-card-title">{item.name}</h3>{item.description && <p className="mt-2 text-sm text-slate-500">{item.description}</p>}<div className="mt-2 inline-flex items-center gap-1.5 rounded-full bg-blue-50 px-2.5 py-1 text-xs font-semibold text-blue-700"><Users className="h-3.5 w-3.5" />{item.employeeCount} nhân viên</div><div className="position-card-meta"><span className="text-slate-400 text-xs font-mono">{item.id}</span><div className="position-card-actions"><button className="btn-icon-soft" onClick={() => openModal(item)} aria-label={`Sửa ${item.name}`}><Edit3 className="w-4 h-4" /></button><button className="btn-icon-soft" onClick={() => setHistoryId(item.id)} aria-label={`Xem lịch sử ${item.name}`}><History className="w-4 h-4" /></button><button className={`btn-icon-soft ${item.isActive ? 'danger' : ''}`} onClick={() => void toggleStatus(item)} aria-label={item.isActive ? `Ngừng sử dụng ${item.name}` : `Kích hoạt ${item.name}`}>{item.isActive ? <XCircle className="w-4 h-4" /> : <RotateCcw className="w-4 h-4" />}</button></div></div></article>)}</section> : <section className="position-table-container"><table className="position-table"><thead><tr><th>Mã chức vụ</th><th>Tên chức vụ</th><th>Mô tả</th><th>Nhân viên</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{filtered.map((item) => <tr key={item.id}><td><span className="position-code-badge">{item.code}</span></td><td><strong>{item.name}</strong></td><td>{item.description || '—'}</td><td><span className="font-semibold text-blue-700">{item.employeeCount}</span></td><td><span className={`status-indicator-badge ${item.isActive ? 'active' : 'inactive'}`}><span className="status-pulse-dot" />{item.isActive ? 'Đang sử dụng' : 'Ngừng sử dụng'}</span></td><td><div className="flex items-center"><button className="btn-icon-soft" onClick={() => openModal(item)} aria-label={`Sửa ${item.name}`}><Edit3 className="w-4 h-4" /></button><button className="btn-icon-soft" onClick={() => setHistoryId(item.id)} aria-label={`Xem lịch sử ${item.name}`}><History className="w-4 h-4" /></button><button className="btn-icon-soft" onClick={() => void toggleStatus(item)} aria-label={item.isActive ? `Ngừng sử dụng ${item.name}` : `Kích hoạt ${item.name}`}>{item.isActive ? <XCircle className="w-4 h-4" /> : <RotateCcw className="w-4 h-4" />}</button></div></td></tr>)}</tbody></table></section>}

      {historyId && <div className="position-modal-backdrop" onClick={(event) => event.target === event.currentTarget && setHistoryId(undefined)}><div className="position-modal-dialog" role="dialog" aria-modal="true"><div className="position-modal-header"><div className="flex items-center gap-2"><History className="w-5 h-5" /><h3>Lịch sử chức vụ</h3></div><button className="btn-icon-soft" onClick={() => setHistoryId(undefined)} aria-label="Đóng"><X className="w-4 h-4" /></button></div><div className="position-modal-body">{historyQ.isLoading ? <p>Đang tải lịch sử...</p> : (historyQ.data?.items ?? []).length === 0 && (historyQ.data?.versions ?? []).length === 0 ? <p className="text-slate-500">Chưa có lịch sử trong database.</p> : <div className="space-y-2">{[...(historyQ.data?.items ?? []), ...(historyQ.data?.versions ?? [])].map((item, index) => <div key={`${String(item.id ?? index)}-${index}`} className="rounded-xl border border-slate-200 p-3 text-sm"><strong>{String(item.operation ?? item.action ?? item.changeType ?? 'Thay đổi')}</strong><span className="ml-2 text-slate-500">{String(item.occurredAtUtc ?? item.changedAtUtc ?? '')}</span></div>)}</div>}</div></div></div>}

      {modalOpen && <div className="position-modal-backdrop" onClick={(event) => event.target === event.currentTarget && setModalOpen(false)}><div className="position-modal-dialog" role="dialog" aria-modal="true" aria-labelledby="position-modal-title"><div className="position-modal-header"><div className="flex items-center gap-2"><Briefcase className="w-5 h-5 text-slate-700" /><h3 id="position-modal-title">{editing ? 'Chỉnh sửa chức vụ' : 'Thêm chức vụ mới'}</h3></div><button className="btn-icon-soft" onClick={() => setModalOpen(false)} aria-label="Đóng"><X className="w-4 h-4" /></button></div><div className="position-modal-body"><div className="form-group-custom"><label htmlFor="position-code">Mã chức vụ</label><input id="position-code" value={form.code} onChange={(event) => setForm({ ...form, code: event.target.value.toUpperCase() })} placeholder="Ví dụ: TP, PP, CV" autoFocus={!editing} readOnly={Boolean(editing)} /></div><div className="form-group-custom"><label htmlFor="position-name">Tên chức vụ</label><input id="position-name" value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} placeholder="Ví dụ: Trưởng phòng Nhân sự" /></div><div className="form-group-custom"><label htmlFor="position-description">Mô tả chức vụ <span className="text-slate-400">(không bắt buộc)</span></label><textarea id="position-description" value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} placeholder="Mô tả ngắn về vai trò và phạm vi trách nhiệm" rows={3} /></div><div className="rounded-xl border border-blue-100 bg-blue-50 p-3 text-xs text-blue-800"><strong>Thông tin lưu trữ</strong><p className="mt-1">Mã chức vụ là định danh cố định và không thể sửa sau khi tạo. Chức vụ đã từng được sử dụng chỉ được ngừng áp dụng, không xóa cứng.</p></div></div><div className="position-modal-footer"><button className="filter-pill" onClick={() => setModalOpen(false)}>Hủy</button><button className="btn-primary-action" disabled={createMutation.isPending || updateMutation.isPending || !form.code.trim() || !form.name.trim()} onClick={() => void save()}><CheckCircle2 className="w-4 h-4" />{createMutation.isPending || updateMutation.isPending ? 'Đang lưu...' : 'Lưu chức vụ'}</button></div></div></div>}
      <ReasonModal
        open={Boolean(statusDialogItem)}
        title={statusDialogItem?.isActive ? 'Ngừng áp dụng chức vụ' : 'Kích hoạt lại chức vụ'}
        description={statusDialogItem ? `Thao tác với ${statusDialogItem.code} · ${statusDialogItem.name}. Lý do sẽ được lưu vào lịch sử và audit log.` : ''}
        confirmLabel={statusDialogItem?.isActive ? 'Ngừng áp dụng' : 'Kích hoạt lại'}
        value={statusReason}
        busy={statusBusy}
        onChange={setStatusReason}
        onCancel={() => { if (!statusBusy) { setStatusDialogItem(null); setStatusReason(''); } }}
        onConfirm={() => void submitStatusChange()}
      />
    </main>
  );
}
