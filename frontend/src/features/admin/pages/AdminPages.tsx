import { useEffect, useMemo, useState } from 'react';
import type { FormEvent, ReactNode } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { Activity, BellRing, Building2, CheckCircle2, ChevronLeft, ChevronRight, ChevronRight as ChevronRightIcon, CircleAlert, Database, KeyRound, Layers3, Lock, RefreshCw, Search, ServerCog, ShieldCheck, Unlock, UserPlus, UsersRound, X, XCircle } from 'lucide-react';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { useSessionStore } from '@/app/store/session.store';
import { useAccountAccessContext, useAccountHistory, useAccountProvisionCandidates, useAccounts, useAccessContextCatalog, useOrganizationNodes } from '@/core/api/hooks';
import type { AdminAccount } from '@/core/api/hrm-api';
import { hrmApi, type DashboardMetric, type DashboardResult } from '@/core/api/hrm-api';

function Heading({title,description}:{title:string;description:string}){return <header className="page-header"><div><span className="eyebrow">SYSTEM ADMINISTRATION</span><h1>{title}</h1><p>{description}</p></div></header>}
function auditSnapshotRevision(value:string|null){if(!value)return '—';try{return JSON.parse(value).revision??'—';}catch{return '—';}}

const adminMetricNames: Record<string, string> = {
  ActiveAccounts: 'Tài khoản đang hoạt động',
  LockedAccounts: 'Tài khoản đang khóa',
  PendingNotificationOutbox: 'Thông báo chờ gửi',
  OpenWorkflowBlockers: 'Workflow đang bị chặn',
};

function AdminDashboardMetric({ metric }: { metric: DashboardMetric }) {
  const icon = metric.metricCode === 'ActiveAccounts' ? <UsersRound /> : metric.metricCode === 'LockedAccounts' ? <Lock /> : metric.metricCode === 'PendingNotificationOutbox' ? <BellRing /> : <ServerCog />;
  const tone = metric.metricCode === 'LockedAccounts' || metric.metricCode === 'OpenWorkflowBlockers' ? 'warning' : metric.metricCode === 'PendingNotificationOutbox' ? 'info' : 'success';
  return <article className={`admin-dashboard-metric ${tone}`}><span className="admin-dashboard-metric-icon">{icon}</span><div><small>{adminMetricNames[metric.metricCode] ?? metric.name}</small><strong>{metric.value === null ? '—' : metric.value.toLocaleString('vi-VN')}</strong><span>{metric.source} · dữ liệu thật</span></div></article>;
}

export function AdminDashboardPage(){
  const [data,setData]=useState<DashboardResult|null>(null);
  const [loading,setLoading]=useState(true);
  const [error,setError]=useState('');
  const load=async()=>{setLoading(true);setError('');try{setData(await hrmApi.dashboard('admin'));}catch(reason){setError(reason instanceof Error?reason.message:'Không tải được dashboard Admin.');}finally{setLoading(false);}};
  useEffect(()=>{void load();},[]);
  const metric=(code:string)=>data?.metrics.find(item=>item.metricCode===code);
  const active=metric('ActiveAccounts')?.value??0;
  const locked=metric('LockedAccounts')?.value??0;
  const pending=metric('PendingNotificationOutbox')?.value??0;
  const blockers=metric('OpenWorkflowBlockers')?.value??0;
  return <main className="page admin-dashboard-page">
    <header className="admin-dashboard-hero"><div><span className="admin-dashboard-eyebrow"><ShieldCheck/> ADMIN · TECHNICAL CONTROL CENTER</span><h1>Quản trị hệ thống</h1><p>Theo dõi tài khoản, hàng đợi kỹ thuật và trạng thái workflow trong phạm vi quản trị. Không hiển thị dữ liệu HR nhạy cảm.</p><div className="admin-dashboard-live"><i/> Dữ liệu live từ HRM API</div></div><button type="button" className="btn secondary" onClick={()=>void load()} disabled={loading}><RefreshCw className={loading?'animate-spin':''}/>{loading?'Đang tải…':'Làm mới'}</button></header>
    {error&&<section className="admin-dashboard-error"><CircleAlert/><div><strong>Không tải được dữ liệu</strong><p>{error}</p><button type="button" className="btn secondary" onClick={()=>void load()}>Thử lại</button></div></section>}
    {!error&&<>
      <section className="admin-dashboard-metrics" aria-label="Chỉ số kỹ thuật">{loading&&!data?<div className="admin-dashboard-loading">Đang tổng hợp chỉ số kỹ thuật…</div>:data?.metrics.map(item=><AdminDashboardMetric key={item.metricCode} metric={item}/>)}</section>
      <section className="admin-dashboard-layout">
        <article className="admin-dashboard-panel admin-dashboard-health"><div className="admin-dashboard-panel-head"><div><span className="admin-dashboard-section-label">TÌNH TRẠNG HỆ THỐNG</span><h2>Độ sẵn sàng vận hành</h2><p>Các chỉ số cần Admin theo dõi hằng ngày.</p></div><Activity/></div><div className="admin-dashboard-health-list"><div><span><UsersRound/> Tài khoản hoạt động</span><strong>{active.toLocaleString('vi-VN')}</strong><i className="good" style={{width:active?'100%':'8%'}}/></div><div><span><Lock/> Tài khoản bị khóa</span><strong>{locked.toLocaleString('vi-VN')}</strong><i className={locked?'attention':'good'} style={{width:`${Math.min(100,Math.max(8,locked*10))}%`}}/></div><div><span><BellRing/> Thông báo chờ gửi</span><strong>{pending.toLocaleString('vi-VN')}</strong><i className={pending?'attention':'good'} style={{width:`${Math.min(100,Math.max(8,pending*10))}%`}}/></div><div><span><ServerCog/> Workflow blocker</span><strong>{blockers.toLocaleString('vi-VN')}</strong><i className={blockers?'attention':'good'} style={{width:`${Math.min(100,Math.max(8,blockers*10))}%`}}/></div></div></article>
        <article className="admin-dashboard-panel admin-dashboard-quick"><div className="admin-dashboard-panel-head"><div><span className="admin-dashboard-section-label">TRUY CẬP NHANH</span><h2>Tác vụ quản trị</h2><p>Đi tới đúng khu vực kỹ thuật cần xử lý.</p></div><Database/></div><a href="/manage/admin/accounts"><span><UsersRound/><strong>Tài khoản</strong><small>Khóa, mở khóa, cấp tài khoản</small></span><ChevronRight/></a><a href="/manage/admin/permissions"><span><KeyRound/><strong>Phân quyền</strong><small>Profile, scope và revision</small></span><ChevronRight/></a><a href="/manage/admin/activity"><span><Activity/><strong>Nhật ký hệ thống</strong><small>Audit và hoạt động quản trị</small></span><ChevronRight/></a></article>
      </section>
      <section className="admin-dashboard-footer"><ShieldCheck/><div><strong>Phạm vi bảo mật của Admin</strong><p>Dashboard chỉ hiển thị số liệu kỹ thuật. Admin không mặc nhiên được xem, duyệt hoặc chỉnh sửa nghiệp vụ HR.</p></div><span>{data?`Cập nhật ${new Date(data.asOf).toLocaleString('vi-VN')}`:'Đang tải'}</span></section>
    </>}
  </main>;
}

export function AdminAccountsPage(){
  const [search,setSearch]=useState('');
  const [status,setStatus]=useState('all');
  const accountsQ=useAccounts(search,status);
  const queryClient=useQueryClient();
  const [selected,setSelected]=useState<AdminAccount|null>(null);
  const currentAccountId=useSessionStore(state=>state.accountId);
  const [editorActor,setEditorActor]=useState('Employee');
  const [editorScopeId,setEditorScopeId]=useState('');
  const [provisionOpen,setProvisionOpen]=useState(false);
  const [candidateId,setCandidateId]=useState('');
  const [action,setAction]=useState<'lock'|'unlock'|'reset'|null>(null);
  const [reason,setReason]=useState('');
  const [busy,setBusy]=useState(false);
  const [temporaryPassword,setTemporaryPassword]=useState<string|null>(null);
  const candidates=useAccountProvisionCandidates(provisionOpen);
  const access=useAccountAccessContext(selected?.id);
  const history=useAccountHistory(selected?.id);
  const accessCatalog=useAccessContextCatalog(Boolean(selected));
  const permissionCatalog=useQuery({queryKey:['hrm-api','permission-catalog'],queryFn:hrmApi.permissionCatalog,enabled:Boolean(selected)});
  const items=accountsQ.data?.items??[];
  const profile=useMemo(()=>accessCatalog.data?.profiles.find(item=>item.id===access.data?.profileVersionId),[access.data?.profileVersionId,accessCatalog.data?.profiles]);
  const scope=useMemo(()=>accessCatalog.data?.scopes.find(item=>item.id===access.data?.scopeVersionId),[access.data?.scopeVersionId,accessCatalog.data?.scopes]);
  const node=useMemo(()=>scope?.nodes.find(item=>item.nodeId===access.data?.organizationNodeId),[access.data?.organizationNodeId,scope?.nodes]);
  const effectiveScopeId=editorScopeId||access.data?.scopeVersionId||accessCatalog.data?.scopes[0]?.id||'';
  const editorScope=accessCatalog.data?.scopes.find(item=>item.id===effectiveScopeId);
  const availableProfiles=(accessCatalog.data?.profiles??[]).filter(item=>item.actor===editorActor);
  const isOwnAdminAccount=selected?.id===currentAccountId;
  useEffect(()=>{setEditorActor(access.data?.actor??'Employee');setEditorScopeId(access.data?.scopeVersionId??'');},[selected?.id,access.data?.actor,access.data?.scopeVersionId]);
  const invalidateAccounts=()=>queryClient.invalidateQueries({queryKey:['hrm-api','accounts']});
  const createAccount=async()=>{if(!candidateId)return;setBusy(true);try{const result=await hrmApi.provisionAccount(candidateId);await invalidateAccounts();setProvisionOpen(false);setCandidateId('');setSelected(result.account);toast.success('Đã cấp tài khoản. Username và mật khẩu tạm là mã nhân viên; lần đăng nhập đầu phải đổi mật khẩu.');}catch(error){toast.error(error instanceof Error?error.message:'Không thể cấp tài khoản');}finally{setBusy(false);}};
  const runAction=async()=>{if(!selected||!action||!reason.trim())return;setBusy(true);try{if(action==='lock')await hrmApi.lockAccount(selected.id,selected.version,reason.trim());if(action==='unlock')await hrmApi.unlockAccount(selected.id,selected.version,reason.trim());if(action==='reset'){const result=await hrmApi.resetAccountPassword(selected.id,selected.version,reason.trim());if(result.temporaryPassword)setTemporaryPassword(result.temporaryPassword);else toast.info('Lệnh đã được xử lý trước đó; mật khẩu tạm chỉ hiển thị một lần. Hãy tạo yêu cầu đặt lại mới nếu chưa nhận được.');}await invalidateAccounts();setSelected(await hrmApi.account(selected.id));await history.refetch();setAction(null);setReason('');toast.success(action==='reset'?'Đã đặt lại mật khẩu và buộc đổi ở lần đăng nhập kế tiếp.':'Đã cập nhật trạng thái tài khoản và ghi nhật ký.');}catch(error){toast.error(error instanceof Error?error.message:'Không thể cập nhật tài khoản');}finally{setBusy(false);}};
  const saveAccess=async(event:FormEvent<HTMLFormElement>)=>{event.preventDefault();if(!selected)return;const form=new FormData(event.currentTarget);const actor=String(form.get('actor'));const profileVersionId=String(form.get('profileVersionId'));const scopeVersionId=String(form.get('scopeVersionId'));const organizationNodeId=String(form.get('organizationNodeId'));if(!actor||!profileVersionId||!scopeVersionId||!organizationNodeId){toast.error('Chọn đầy đủ vai trò, bộ quyền, phạm vi và đơn vị gốc.');return;}setBusy(true);try{const configured=await hrmApi.configureAccessContext(selected.id,access.data?.revision??0,{actor,profileVersionId,organizationNodeId,scopeVersionId});await hrmApi.activateAccessContext(selected.id,configured.context.revision);await access.refetch();toast.success('Đã cập nhật phân quyền, kích hoạt phiên bản mới và ghi audit.');}catch(error){toast.error(error instanceof Error?error.message:'Không thể cập nhật phân quyền');}finally{setBusy(false);}};
  return <main className="page">
    <Heading title="Quản lý tài khoản" description="Cấp và quản lý tài khoản đăng nhập, trạng thái bảo mật, phân quyền và lịch sử. Không cấp quyền nghiệp vụ HR cho Admin."></Heading>
    <section className="card p-4">
      <div className="flex flex-wrap items-center gap-3">
        <label className="relative min-w-[240px] flex-1"><Search className="absolute left-3 top-3.5 h-4 w-4 text-slate-400"/><input className="form-input w-full pl-10" value={search} onChange={e=>setSearch(e.target.value)} placeholder="Tìm mã nhân viên, họ tên, tên đăng nhập" aria-label="Tìm tài khoản"/></label>
        <select className="form-input w-auto min-w-[180px]" value={status} onChange={e=>setStatus(e.target.value)} aria-label="Lọc trạng thái"><option value="all">Tất cả trạng thái</option><option value="active">Đang hoạt động</option><option value="locked">Đã khóa</option><option value="inactive">Nhân viên ngừng hoạt động</option><option value="must-change">Chờ đổi mật khẩu</option></select>
        <button className="btn secondary" onClick={()=>void accountsQ.refetch()} disabled={accountsQ.isFetching}><RefreshCw className={accountsQ.isFetching?'animate-spin':''}/>Làm mới</button>
        <button className="btn primary" onClick={()=>setProvisionOpen(true)}><UserPlus/>Cấp tài khoản</button>
      </div>
      {accountsQ.isError&&<div className="mt-4 rounded-xl bg-rose-50 p-4 text-rose-800">Không tải được danh sách tài khoản. <button className="underline" onClick={()=>void accountsQ.refetch()}>Thử lại</button></div>}
      <div className="table-wrap mt-4"><table><thead><tr><th>Nhân viên</th><th>Tên đăng nhập</th><th>Quyền đang dùng</th><th>Trạng thái</th><th>Bảo mật</th><th>Lần đăng nhập cuối</th><th>Thao tác</th></tr></thead><tbody>
        {accountsQ.isLoading?<tr><td colSpan={7}>Đang tải tài khoản…</td></tr>:items.length===0?<tr><td colSpan={7} className="py-10 text-center text-slate-500">Không tìm thấy tài khoản phù hợp.</td></tr>:items.map(account=><tr key={account.id}><td><strong>{account.employeeName}</strong><small className="block">{account.employeeNumber}</small></td><td>{account.userName}</td><td><span className="text-slate-500">Mở chi tiết để xem</span></td><td><StatusBadge status={!account.isActive?'Ngừng hoạt động':account.isLocked?'Đã khóa':'Hoạt động'}/></td><td>{account.mustChangePassword?'Bắt buộc đổi mật khẩu':'Mật khẩu đã thiết lập'}</td><td>{account.lastLoginAtUtc?new Date(account.lastLoginAtUtc).toLocaleString('vi-VN'):'Chưa đăng nhập'}</td><td><button className="btn secondary compact" onClick={()=>{setSelected(account);setTemporaryPassword(null);}}>Chi tiết</button></td></tr>)}
      </tbody></table></div>
      <p className="mt-3 text-sm text-slate-500">Hiển thị {items.length} tài khoản · Mật khẩu/hash không được hiển thị trong danh sách.</p>
    </section>

    {provisionOpen&&<Dialog title="Cấp tài khoản cho nhân viên" onClose={()=>{if(!busy)setProvisionOpen(false);}}><p className="mb-4 text-sm text-slate-600">Chỉ chọn nhân viên đang Active và chưa có tài khoản. Tên đăng nhập và mật khẩu tạm ban đầu là mã nhân viên; buộc đổi mật khẩu khi đăng nhập lần đầu.</p><label className="field-label">Nhân viên<select className="form-input mt-1 w-full" value={candidateId} onChange={e=>setCandidateId(e.target.value)}><option value="">Chọn nhân viên</option>{(candidates.data?.items??[]).map(item=><option key={item.employeeId} value={item.employeeId}>{item.employeeNumber} · {item.employeeName}</option>)}</select></label>{candidates.isError&&<p className="mt-3 text-rose-700">Không tải được danh sách nhân viên đủ điều kiện. <button className="underline" onClick={()=>void candidates.refetch()}>Thử lại</button></p>}<div className="mt-5 flex justify-end gap-2"><button className="btn secondary" onClick={()=>setProvisionOpen(false)} disabled={busy}>Hủy</button><button className="btn primary" onClick={()=>void createAccount()} disabled={!candidateId||busy}>{busy?'Đang cấp…':'Cấp tài khoản'}</button></div></Dialog>}

    {selected&&<Dialog title={`Tài khoản · ${selected.employeeName}`} onClose={()=>{if(!busy)setSelected(null);}} wide><div className="grid gap-5 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)]">
      <section className="space-y-4"><div className="rounded-xl bg-slate-50 p-4"><p><strong>{selected.employeeNumber} · {selected.employeeName}</strong></p><p className="mt-1 text-sm">Tên đăng nhập: <strong>{selected.userName}</strong></p><p className="mt-1 text-sm">Trạng thái: {!selected.isActive?'Nhân viên ngừng hoạt động':selected.isLocked?'Đang khóa':'Đang hoạt động'}</p><p className="mt-1 text-sm">{selected.mustChangePassword?'Bắt buộc đổi mật khẩu ở lần đăng nhập kế tiếp':'Mật khẩu đã được thiết lập'}</p><p className="mt-1 text-sm">Lần đăng nhập cuối: {selected.lastLoginAtUtc?new Date(selected.lastLoginAtUtc).toLocaleString('vi-VN'):'Chưa đăng nhập'}</p></div>
        <div className="flex flex-wrap gap-2">{selected.isActive&&!selected.isLocked?<button className="btn secondary" onClick={()=>{setReason('');setAction('lock');}}><Lock/>Khóa tài khoản</button>:selected.isActive&&selected.isLocked?<button className="btn secondary" onClick={()=>{setReason('');setAction('unlock');}}><Unlock/>Mở khóa</button>:null}<button className="btn secondary" disabled={!selected.isActive} onClick={()=>{setReason('');setAction('reset');}}><KeyRound/>Đặt lại mật khẩu</button></div>
        {temporaryPassword&&<div className="rounded-xl border border-amber-300 bg-amber-50 p-4"><strong>Mật khẩu tạm — chỉ hiển thị lần này</strong><p className="my-2 break-all font-mono">{temporaryPassword}</p><p className="text-sm">Hãy bàn giao an toàn cho người dùng. Hệ thống không thể xem lại mật khẩu này.</p><button className="btn secondary compact mt-2" onClick={()=>setTemporaryPassword(null)}>Đã lưu, ẩn mật khẩu</button></div>}
        <div><h3 className="font-semibold">Phân quyền hiện tại</h3>{access.isLoading?<p>Đang tải…</p>:access.isError?<p className="text-rose-700">Không tải được access context. <button className="underline" onClick={()=>void access.refetch()}>Thử lại</button></p>:!access.data?<p className="mt-2 rounded-xl border border-amber-200 bg-amber-50 p-3 text-sm">Tài khoản chưa được gán vai trò/phạm vi nên chưa thể đăng nhập. Hãy cấu hình access context bên dưới.</p>:<div className="mt-2 rounded-xl border p-3 text-sm"><p>Vai trò: <strong>{access.data.actor}</strong></p><p>Profile: <strong>{profile?`${profile.code} v${profile.profileVersion}`:access.data.profileVersionId}</strong></p><p>Phạm vi: <strong>{scope?.code??access.data.scopeVersionId} · {node?`${node.name} (${node.code})`:access.data.organizationNodeId}</strong></p><p>Phiên bản quyền: {access.data.revision} · {access.data.active?'Đang hoạt động':'Chưa kích hoạt'}</p><details className="mt-2"><summary className="cursor-pointer font-medium">Xem quyền hiệu lực ({profile?.permissions.length??0})</summary><div className="mt-2 flex flex-wrap gap-1">{profile?.permissions.map(code=><code key={code} className="rounded bg-slate-100 px-2 py-1">{code}</code>)}</div></details></div>}</div>
      </section>
      <section><h3 className="font-semibold">Đổi vai trò / phạm vi</h3><p className="mb-3 text-sm text-slate-600">Tạo phiên bản access context mới rồi kích hoạt. Thay đổi có `If-Match` và audit; không sửa trực tiếp profile quyền.{isOwnAdminAccount?' Admin không thể tự cấp cho mình quyền nghiệp vụ.':''}</p>{accessCatalog.isLoading||permissionCatalog.isLoading?<p>Đang tải danh mục quyền…</p>:accessCatalog.isError||permissionCatalog.isError?<p className="text-rose-700">Không tải được danh mục quyền hoặc phạm vi.</p>:<form className="space-y-3" onSubmit={event=>void saveAccess(event)}><label className="field-label">Vai trò<select name="actor" className="form-input mt-1 w-full" value={editorActor} onChange={event=>setEditorActor(event.target.value)}>{['Employee','Manager','HR','Director','Admin'].filter(actor=>!isOwnAdminAccount||actor==='Admin').map(actor=><option key={actor}>{actor}</option>)}</select></label><label className="field-label">Profile quyền<select name="profileVersionId" className="form-input mt-1 w-full" defaultValue={availableProfiles.find(item=>item.id===access.data?.profileVersionId)?.id??availableProfiles[0]?.id}>{availableProfiles.map(item=><option key={item.id} value={item.id}>{item.code} v{item.profileVersion} ({item.permissions.length} quyền)</option>)}</select></label><label className="field-label">Phạm vi tổ chức<select name="scopeVersionId" className="form-input mt-1 w-full" value={editorScopeId||accessCatalog.data?.scopes[0]?.id||''} onChange={event=>setEditorScopeId(event.target.value)}>{(accessCatalog.data?.scopes??[]).map(item=><option key={item.id} value={item.id}>{item.code} · revision {item.revision}</option>)}</select></label><label className="field-label">Đơn vị gốc<select name="organizationNodeId" className="form-input mt-1 w-full" defaultValue={editorScope?.nodes.find(item=>item.nodeId===access.data?.organizationNodeId)?.nodeId??editorScope?.nodes[0]?.nodeId}>{(editorScope?.nodes??[]).map(item=><option key={item.nodeId} value={item.nodeId}>{item.name} · {item.code}</option>)}</select></label><button className="btn primary w-full" disabled={busy||!availableProfiles.length||!editorScope?.nodes.length}>{busy?'Đang lưu…':'Lưu và kích hoạt phân quyền'}</button></form>}</section>
      <section className="lg:col-span-2"><div className="flex items-center justify-between"><h3 className="font-semibold">Lịch sử tài khoản</h3><button className="btn secondary compact" onClick={()=>void history.refetch()} disabled={history.isFetching}><RefreshCw/>Làm mới</button></div>{history.isLoading?<p>Đang tải lịch sử…</p>:history.isError?<p className="text-rose-700">Không tải được lịch sử.</p>:history.data?.items.length?<div className="mt-2 divide-y rounded-xl border">{history.data.items.map(item=><div key={item.id} className="grid gap-1 p-3 text-sm md:grid-cols-[180px_160px_1fr]"><span>{new Date(item.occurredAtUtc).toLocaleString('vi-VN')}</span><strong>{item.transition}</strong><span>{item.actor} · {item.safeReason??'Không có ghi chú'}</span></div>)}</div>:<p className="mt-2 rounded-lg bg-slate-50 p-4 text-slate-500">Chưa có lịch sử tài khoản.</p>}</section>
    </div></Dialog>}
    {action&&selected&&<Dialog title={action==='lock'?'Khóa tài khoản':action==='unlock'?'Mở khóa tài khoản':'Đặt lại mật khẩu'} onClose={()=>{if(!busy){setAction(null);setReason('');}}}><p className="mb-3 text-sm text-slate-600">Tài khoản {selected.userName} · {selected.employeeName}. Thao tác sẽ ghi audit log.</p><label className="field-label">Lý do bắt buộc<textarea className="form-input mt-1 w-full" rows={3} maxLength={500} value={reason} onChange={e=>setReason(e.target.value)} placeholder="Nhập lý do cụ thể"/></label><div className="mt-4 flex justify-end gap-2"><button className="btn secondary" disabled={busy} onClick={()=>setAction(null)}>Hủy</button><button className="btn primary" disabled={!reason.trim()||busy} onClick={()=>void runAction()}>{busy?'Đang xử lý…':'Xác nhận'}</button></div></Dialog>}
  </main>;
}

export function AdminPermissionsPage(){
  const query=useQuery({queryKey:['hrm-api','permission-catalog'],queryFn:hrmApi.permissionCatalog});
  const contexts=useQuery({queryKey:['hrm-api','access-contexts'],queryFn:hrmApi.accessContexts});
  const accounts=useAccounts('', 'all');
  const accessCatalog=useAccessContextCatalog();
  const queryClient=useQueryClient();
  const currentAccountId=useSessionStore(state=>state.accountId);
  const [search,setSearch]=useState('');
  const [actorFilter,setActorFilter]=useState('all');
  const [selected,setSelected]=useState<AdminAccount|null>(null);
  const [editorActor,setEditorActor]=useState('Employee');
  const [editorScopeId,setEditorScopeId]=useState('');
  const [selectedProfileId,setSelectedProfileId]=useState('');
  const [editorNodeId,setEditorNodeId]=useState('');
  const [busy,setBusy]=useState(false);
  const catalogItems=query.data?.items??[];
  const activeCount=catalogItems.filter(item=>item.status.toLowerCase()==='active').length;
  const accountItems=accounts.data?.items??[];
  const contextsByIdentity=useMemo(()=>{
    const latest=new Map<string,NonNullable<typeof contexts.data>['items'][number]>();
    for(const context of [...(contexts.data?.items??[])].sort((a,b)=>b.revision-a.revision))
      if(!latest.has(context.identityId))latest.set(context.identityId,context);
    return latest;
  },[contexts.data?.items]);
  const profiles=accessCatalog.data?.profiles??[];
  const scopes=accessCatalog.data?.scopes??[];
  const effectiveScopeId=editorScopeId||scopes[0]?.id||'';
  const editorScope=scopes.find(item=>item.id===effectiveScopeId);
  const availableProfiles=profiles.filter(item=>item.actor===editorActor);
  const filtered=useMemo(()=>accountItems.filter(account=>{
    const context=contextsByIdentity.get(account.id);
    const matchesSearch=!search.trim()||`${account.employeeNumber} ${account.employeeName} ${account.userName} ${context?.actor??'chưa phân quyền'}`.toLowerCase().includes(search.trim().toLowerCase());
    return matchesSearch&&(actorFilter==='all'||(actorFilter==='unassigned'?!context:context?.actor===actorFilter));
  }),[accountItems,contextsByIdentity,search,actorFilter]);
  useEffect(()=>{
    const context=selected?contextsByIdentity.get(selected.id):undefined;
    const actor=context?.actor??(selected?.id===currentAccountId?'Admin':'Employee');
    const scopeId=context?.scopeVersionId??scopes[0]?.id??'';
    const activeScope=scopes.find(item=>item.id===scopeId);
    const actorProfiles=profiles.filter(item=>item.actor===actor);
    setEditorActor(actor);
    setEditorScopeId(scopeId);
    setSelectedProfileId(actorProfiles.some(item=>item.id===context?.profileVersionId)?context!.profileVersionId:actorProfiles[0]?.id??'');
    setEditorNodeId(activeScope?.nodes.some(item=>item.nodeId===context?.organizationNodeId)?context!.organizationNodeId:activeScope?.nodes[0]?.nodeId??'');
  },[selected?.id,currentAccountId,contextsByIdentity,scopes,profiles]);
  const refresh=()=>Promise.all([query.refetch(),contexts.refetch(),accounts.refetch(),accessCatalog.refetch()]);
  const saveAccess=async(event:FormEvent<HTMLFormElement>)=>{
    event.preventDefault();
    if(!selected)return;
    const form=new FormData(event.currentTarget);
    const actor=String(form.get('actor'));
    const profileVersionId=String(form.get('profileVersionId'));
    const scopeVersionId=String(form.get('scopeVersionId'));
    const organizationNodeId=String(form.get('organizationNodeId'));
    const current=contextsByIdentity.get(selected.id);
    if(!actor||!profileVersionId||!scopeVersionId||!organizationNodeId){toast.error('Chọn đầy đủ vai trò, bộ quyền, phạm vi và đơn vị gốc.');return;}
    if(selected.id===currentAccountId&&actor!=='Admin'){toast.error('Không thể tự gán Access Context nghiệp vụ cho tài khoản Admin hiện tại.');return;}
    setBusy(true);
    try{
      const configured=await hrmApi.configureAccessContext(selected.id,current?.revision??0,{actor,profileVersionId,organizationNodeId,scopeVersionId});
      await hrmApi.activateAccessContext(selected.id,configured.context.revision);
      await Promise.all([queryClient.invalidateQueries({queryKey:['hrm-api','access-contexts']}),queryClient.invalidateQueries({queryKey:['hrm-api','accounts']})]);
      await refresh();
      setSelected(null);
      toast.success('Đã tạo và kích hoạt phiên bản phân quyền mới. Thay đổi đã được ghi audit.');
    }catch(error){
      await Promise.all([contexts.refetch(),accounts.refetch()]);
      toast.error(error instanceof Error?error.message:'Không thể cập nhật phân quyền. Dữ liệu đã được làm mới để tránh ghi đè phiên bản mới.');
    }finally{setBusy(false);}
  };
  const loadError=query.isError||contexts.isError||accounts.isError||accessCatalog.isError;
  const loading=query.isLoading||contexts.isLoading||accounts.isLoading||accessCatalog.isLoading;
  const retry=()=>void refresh();
  const setSelectedAccount=(account:AdminAccount)=>setSelected(account);
  return <main className="page">
    <Heading title="Phân quyền và phạm vi truy cập" description="Gán vai trò bằng profile được phê duyệt, chọn phạm vi tổ chức, xem quyền hiệu lực và kích hoạt revision có audit. Không cấp quyền tùy ý."/>
    <section className="card p-4">
      <div className="mb-4 grid gap-3 sm:grid-cols-3">
        <div className="rounded-xl border bg-white p-4"><small className="text-slate-500">Tài khoản</small><p className="mt-1 text-2xl font-bold">{accountItems.length}</p></div>
        <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-4"><small className="text-emerald-800">Quyền đang hoạt động</small><p className="mt-1 text-2xl font-bold text-emerald-900">{activeCount}/{catalogItems.length}</p></div>
        <div className="rounded-xl border border-indigo-200 bg-indigo-50 p-4"><small className="text-indigo-800">Đã có Access Context</small><p className="mt-1 text-2xl font-bold text-indigo-900">{contextsByIdentity.size}</p></div>
      </div>
      <div className="mb-4 flex flex-wrap items-center gap-3">
        <input className="form-input min-w-[240px] flex-1" value={search} onChange={event=>setSearch(event.target.value)} placeholder="Tìm mã nhân viên, họ tên, username" aria-label="Tìm tài khoản để phân quyền"/>
        <select className="form-input min-w-[190px]" value={actorFilter} onChange={event=>setActorFilter(event.target.value)} aria-label="Lọc theo vai trò">
          <option value="all">Tất cả vai trò</option><option value="unassigned">Chưa phân quyền</option>{['Employee','Manager','HR','Director','Admin'].map(item=><option key={item} value={item}>{item}</option>)}
        </select>
        <button className="btn secondary" onClick={retry} disabled={loading||query.isFetching||contexts.isFetching||accounts.isFetching||accessCatalog.isFetching}><RefreshCw className={query.isFetching||contexts.isFetching||accounts.isFetching||accessCatalog.isFetching?'animate-spin':''}/>Làm mới</button>
      </div>
      {loading?<div className="py-12 text-center text-slate-500">Đang tải tài khoản, profile quyền và phạm vi…</div>:loadError?<div className="rounded-xl bg-rose-50 p-5 text-rose-800">Không tải được dữ liệu phân quyền. <button className="ml-1 font-semibold underline" onClick={retry}>Thử lại</button></div>:filtered.length===0?<div className="rounded-xl border border-dashed p-10 text-center text-slate-500">Không có tài khoản phù hợp. Hãy thử bỏ bộ lọc hoặc tìm từ khóa khác.</div>:<div className="table-wrap"><table><thead><tr><th>Tài khoản</th><th>Vai trò / profile</th><th>Phạm vi</th><th>Quyền hiệu lực</th><th>Revision</th><th>Trạng thái</th><th>Thao tác</th></tr></thead><tbody>{filtered.map(account=>{
        const context=contextsByIdentity.get(account.id);
        const profile=profiles.find(item=>item.id===context?.profileVersionId);
        const scope=scopes.find(item=>item.id===context?.scopeVersionId);
        const node=scope?.nodes.find(item=>item.nodeId===context?.organizationNodeId);
        return <tr key={account.id}>
          <td><strong>{account.employeeName}</strong><small className="block">{account.employeeNumber} · {account.userName}</small></td>
          <td>{context?<><strong>{context.actor}</strong><small className="block">{profile?`${profile.code} v${profile.profileVersion}`:`Profile ${context.profileVersionId}`}</small></>:<span className="text-amber-700">Chưa gán</span>}</td>
          <td>{context?<><strong>{scope?.code??`Scope ${context.scopeVersionId}`}</strong><small className="block">{node?.name??`Đơn vị ${context.organizationNodeId}`}</small></>:<span className="text-slate-400">—</span>}</td>
          <td>{profile?`${profile.permissions.length} quyền`:'—'}</td><td>{context?context.revision:'—'}</td>
          <td><StatusBadge status={!account.isActive?'Nhân viên ngừng hoạt động':account.isLocked?'Tài khoản bị khóa':context?.active?'Đang áp dụng':'Chưa kích hoạt'}/></td>
          <td><button className="btn secondary compact" onClick={()=>setSelectedAccount(account)} disabled={!account.isActive}>Cấu hình</button></td>
        </tr>;
      })}</tbody></table></div>}
      {!loading&&!loadError&&<p className="mt-3 text-sm text-slate-500">Hiển thị {filtered.length}/{accountItems.length} tài khoản. Profile là nguồn quyền duy nhất; thay đổi tạo revision mới và chỉ có hiệu lực sau khi kích hoạt.</p>}
      {!loading&&!loadError&&<details className="mt-5 rounded-xl border p-4"><summary className="cursor-pointer font-semibold">Danh mục quyền canonical ({catalogItems.length})</summary><div className="table-wrap mt-3"><table><thead><tr><th>Mã quyền</th><th>Capability</th><th>Catalog</th><th>Trạng thái</th></tr></thead><tbody>{catalogItems.map(item=><tr key={item.id}><td><code>{item.code}</code></td><td>{item.capabilityId}</td><td>{item.version}</td><td><StatusBadge status={item.status}/></td></tr>)}</tbody></table></div></details>}
    </section>
    {selected&&<Dialog title={`Cấu hình phân quyền · ${selected.employeeName}`} wide onClose={()=>{if(!busy)setSelected(null);}}>
      <p className="mb-4 rounded-xl bg-amber-50 p-3 text-sm text-amber-900">Lưu sẽ tạo revision mới rồi kích hoạt. Kiểm tra kỹ vai trò và phạm vi trước khi xác nhận. Tài khoản Admin hiện tại không thể tự chuyển sang vai trò nghiệp vụ.</p>
      <form onSubmit={saveAccess} className="grid gap-4 md:grid-cols-2">
        <label className="field-label">Vai trò<select name="actor" className="form-input mt-1 w-full" value={editorActor} onChange={event=>{const actor=event.target.value;setEditorActor(actor);setSelectedProfileId(profiles.find(item=>item.actor===actor)?.id??'');}} disabled={selected.id===currentAccountId} required>{['Employee','Manager','HR','Director','Admin'].map(item=><option key={item} value={item}>{item}</option>)}</select></label>
        <label className="field-label">Profile quyền<select name="profileVersionId" className="form-input mt-1 w-full" value={selectedProfileId} onChange={event=>setSelectedProfileId(event.target.value)} required><option value="" disabled>Chọn profile tương thích</option>{availableProfiles.map(item=><option key={item.id} value={item.id}>{item.code} · v{item.profileVersion}</option>)}</select></label>
        <label className="field-label">Phạm vi tổ chức<select name="scopeVersionId" className="form-input mt-1 w-full" value={effectiveScopeId} onChange={event=>{const scopeId=event.target.value;setEditorScopeId(scopeId);setEditorNodeId(scopes.find(item=>item.id===scopeId)?.nodes[0]?.nodeId??'');}} required><option value="">Chọn phạm vi</option>{scopes.map(item=><option key={item.id} value={item.id}>{item.code} · revision {item.revision}</option>)}</select></label>
        <label className="field-label">Đơn vị gốc trong phạm vi<select name="organizationNodeId" className="form-input mt-1 w-full" value={editorNodeId} onChange={event=>setEditorNodeId(event.target.value)} required><option value="">Chọn đơn vị</option>{(editorScope?.nodes??[]).map(item=><option key={item.nodeId} value={item.nodeId}>{item.name} · {item.code}</option>)}</select></label>
        <div className="md:col-span-2 rounded-xl border bg-slate-50 p-4"><strong>Quyền sẽ có hiệu lực theo profile</strong><div className="mt-2 flex flex-wrap gap-1">{(availableProfiles.find(item=>item.id===selectedProfileId)?.permissions??[]).map(code=><code key={code} className="rounded bg-white px-2 py-1 text-xs">{code}</code>)}</div><p className="mt-2 text-xs text-slate-500">Chọn profile để xem danh sách quyền. Profile không cùng vai trò sẽ không được lưu.</p></div>
        <div className="flex justify-end gap-2 md:col-span-2"><button type="button" className="btn secondary" onClick={()=>setSelected(null)} disabled={busy}>Hủy</button><button className="btn primary" type="submit" disabled={busy||availableProfiles.length===0||scopes.length===0}>{busy?'Đang lưu và kích hoạt…':'Tạo revision và kích hoạt'}</button></div>
      </form>
    </Dialog>}
  </main>;
}

export function AdminOrganizationPage(){
  const organization=useOrganizationNodes();
  const [search,setSearch]=useState('');
  const [nodeType,setNodeType]=useState('all');
  const [selectedId,setSelectedId]=useState('');
  const [expanded,setExpanded]=useState(true);
  const nodes=organization.data?.items??[];
  const nodeById=new Map(nodes.map(node=>[node.id,node]));
  const root=nodes.find(node=>node.nodeType==='Company'&&!node.parentId)??nodes.find(node=>!node.parentId);
  const query=search.trim().toLocaleLowerCase('vi-VN');
  const matches=(node:typeof nodes[number])=>(nodeType==='all'||node.nodeType===nodeType)&&(!query||`${node.code} ${node.name} ${node.nodeType}`.toLocaleLowerCase('vi-VN').includes(query));
  const visibleIds=new Set<string>();
  for(const node of nodes){if(matches(node)){visibleIds.add(node.id);let parent=node.parentId;const visited=new Set<string>();while(parent&&nodeById.has(parent)&&!visited.has(parent)){visibleIds.add(parent);visited.add(parent);parent=nodeById.get(parent)?.parentId??null;}}}
  const childrenByParent=new Map<string|null,typeof nodes>();
  for(const node of nodes){const children=childrenByParent.get(node.parentId)??[];children.push(node);childrenByParent.set(node.parentId,children);}
  const ordered:(typeof nodes[number]&{depth:number})[]=[];
  const visit=(parentId:string|null,depth:number,path:Set<string>)=>{for(const node of childrenByParent.get(parentId)??[]){if(path.has(node.id))continue;if(visibleIds.has(node.id))ordered.push({...node,depth});const next=new Set(path);next.add(node.id);visit(node.id,depth+1,next);}};
  visit(null,0,new Set());
  const selected=nodeById.get(selectedId)??root;
  const activeCount=nodes.filter(node=>!node.effectiveTo).length;
  const reload=()=>{void organization.refetch();};
  return <main className="page">
    <Heading title="Tổ chức" description="Cây đơn vị thật từ hệ thống. Admin được xem để quản trị kỹ thuật; các thay đổi cơ cấu và phân công do HR thực hiện."/>
    <div className="mb-4 flex flex-wrap items-center gap-2 rounded-xl border border-blue-200 bg-blue-50 p-3 text-sm text-blue-900"><Building2 className="h-5 w-5 shrink-0"/><span><strong>Chế độ chỉ xem.</strong> Màn hình này không cho Admin sửa đơn vị, nhân viên, trưởng/phó hoặc quản lý trực tiếp.</span></div>
    {organization.isError&&<div role="alert" className="mb-4 rounded-xl bg-rose-50 p-4 text-rose-800">Không tải được dữ liệu tổ chức từ API. <button className="underline" onClick={reload}>Thử lại</button></div>}
    <section className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
      <article className="card p-4"><div className="flex items-center gap-3 text-slate-600"><Building2/><span>Công ty</span></div><strong className="mt-2 block text-xl">{organization.isLoading?'Đang tải…':root?.name??'Chưa có dữ liệu'}</strong><small className="text-slate-500">{root?.code??'—'}</small></article>
      <article className="card p-4"><div className="flex items-center gap-3 text-slate-600"><Layers3/><span>Đơn vị đang hiệu lực</span></div><strong className="mt-2 block text-2xl">{organization.isLoading?'—':activeCount}</strong><small className="text-slate-500">Trong phạm vi được cấp cho tài khoản Admin</small></article>
      <article className="card p-4"><div className="flex items-center gap-3 text-slate-600"><Building2/><span>Khối</span></div><strong className="mt-2 block text-2xl">{nodes.filter(node=>node.nodeType==='Division').length}</strong><small className="text-slate-500">Đơn vị cấp Khối trong phạm vi</small></article>
      <article className="card p-4"><div className="flex items-center gap-3 text-slate-600"><UsersRound/><span>Nhân viên Active</span></div><strong className="mt-2 block text-2xl">{root?.employeeCount??0}</strong><small className="text-slate-500">Đếm theo nhánh tổ chức từ API</small></article>
    </section>
    <section className="mt-4 grid gap-4 xl:grid-cols-[minmax(0,1.7fr)_minmax(300px,0.8fr)]">
      <article className="card min-w-0 p-4">
        <div className="flex flex-wrap items-center justify-between gap-3"><div><h2 className="text-lg font-bold">Cây tổ chức hiện hành</h2><p className="text-sm text-slate-500">Tên, loại, đơn vị cha, số nhân viên và Trưởng đơn vị được lấy từ API tổ chức.</p></div><button className="btn secondary" onClick={reload} disabled={organization.isFetching}><RefreshCw className={organization.isFetching?'animate-spin':''}/>Làm mới</button></div>
        <div className="mt-4 grid gap-3 md:grid-cols-[minmax(220px,1fr)_200px_auto_auto]">
          <label className="relative"><Search className="absolute left-3 top-3 h-4 w-4 text-slate-400"/><input className="form-input w-full pl-9" value={search} onChange={event=>setSearch(event.target.value)} placeholder="Tìm mã hoặc tên đơn vị" aria-label="Tìm đơn vị"/></label>
          <select className="form-input" value={nodeType} onChange={event=>setNodeType(event.target.value)} aria-label="Lọc loại đơn vị"><option value="all">Tất cả loại đơn vị</option>{[['Company','Công ty'],['Division','Khối'],['Department','Phòng ban'],['Team','Tổ'],['Group','Nhóm']].map(([value,label])=><option key={value} value={value}>{label}</option>)}</select>
          <button className="btn secondary" onClick={()=>{setSearch('');setNodeType('all');}}>Xóa lọc</button>
          <button className="btn secondary" onClick={()=>setExpanded(value=>!value)}>{expanded?'Thu gọn cây':'Mở rộng cây'}</button>
        </div>
        <div className="table-wrap mt-4"><table><thead><tr><th>Đơn vị</th><th>Loại</th><th>Đơn vị cha</th><th>Nhân viên</th><th>Trưởng</th><th>Hiệu lực</th></tr></thead><tbody>
          {organization.isLoading?<tr><td colSpan={6} className="py-10 text-center">Đang tải cây tổ chức…</td></tr>:organization.isError?null:ordered.filter(node=>expanded||node.depth===0).map(node=>{const parent=node.parentId?nodeById.get(node.parentId):null;return <tr key={node.id} className={selected?.id===node.id?'bg-blue-50':''} onClick={()=>setSelectedId(node.id)}><td><button className="flex items-center gap-2 text-left" style={{paddingLeft:`${node.depth*20}px`}} onClick={event=>{event.stopPropagation();setSelectedId(node.id);}}><span className="text-slate-400">{node.depth===0?<Building2 className="h-4 w-4"/>:<ChevronRightIcon className="h-4 w-4"/>}</span><span><strong>{node.name}</strong><small className="block font-mono text-slate-500">{node.code}</small></span></button></td><td>{({Company:'Công ty',Division:'Khối',Department:'Phòng ban',Team:'Tổ',Group:'Nhóm'} as Record<string,string>)[node.nodeType]??node.nodeType}</td><td>{parent?.name??'—'}</td><td>{node.employeeCount}</td><td>{node.leaderName??'Chưa có chức vụ Trưởng'}</td><td><StatusBadge status={node.effectiveTo?'Ngừng hiệu lực':'Đang hiệu lực'}/></td></tr>;})}
          {!organization.isLoading&&!organization.isError&&ordered.length===0&&<tr><td colSpan={6} className="py-12 text-center text-slate-500">{nodes.length?'Không có đơn vị khớp bộ lọc.':'Chưa có đơn vị trong phạm vi được cấp.'}</td></tr>}
        </tbody></table></div>
        {!organization.isLoading&&!organization.isError&&<p className="mt-3 text-sm text-slate-500">Hiển thị {ordered.length}/{nodes.length} đơn vị trong phạm vi quyền hiện hành.</p>}
      </article>
      <aside className="card p-4"><h2 className="text-lg font-bold">Chi tiết đơn vị</h2>{organization.isLoading?<p className="mt-3 text-slate-500">Đang tải…</p>:selected?<div className="mt-3 space-y-3 text-sm"><div className="rounded-xl bg-slate-50 p-3"><p className="text-xs uppercase tracking-wide text-slate-500">{selected.nodeType==='Company'?'Công ty':selected.nodeType==='Division'?'Khối':selected.nodeType==='Department'?'Phòng ban':selected.nodeType==='Team'?'Tổ':'Nhóm'}</p><h3 className="mt-1 text-xl font-bold">{selected.name}</h3><p className="font-mono text-slate-600">{selected.code}</p></div><p><strong>Đơn vị cha:</strong> {selected.parentId?nodeById.get(selected.parentId)?.name??'Không có trong phạm vi': 'Không có — nút gốc'}</p><p><strong>Nhân viên Active trong nhánh:</strong> {selected.employeeCount}</p><p><strong>Hiệu lực từ:</strong> {selected.effectiveFrom}</p><p><strong>Trưởng:</strong> {selected.leaderName??'Chưa có chức vụ Trưởng'}</p><p><strong>Trạng thái:</strong> {selected.effectiveTo?`Kết thúc ${selected.effectiveTo}`:'Đang hiệu lực'}</p><p className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-amber-900">Chức vụ hiện hành quyết định Trưởng đơn vị. Direct Manager vẫn được quản lý riêng cho luồng phân quyền và phê duyệt.</p></div>:<p className="mt-3 text-slate-500">Chọn một đơn vị trong bảng để xem thông tin.</p>}
      </aside>
    </section>
  </main>;
}

function SettingValue({label,value,ok}:{label:string;value:ReactNode;ok?:boolean}){return <div className="rounded-xl border border-slate-200 bg-white p-4"><div className="flex items-center justify-between gap-3"><span className="text-sm text-slate-500">{label}</span>{ok===undefined?null:ok?<CheckCircle2 className="h-4 w-4 text-emerald-600"/>:<XCircle className="h-4 w-4 text-rose-500"/>}</div><strong className="mt-2 block text-base text-slate-900">{value}</strong></div>}

export function AdminSettingsPage(){
  const query=useQuery({queryKey:['hrm-api','system-settings'],queryFn:hrmApi.systemSettings});
  const value=query.data;
  const [locationCode,setLocationCode]=useState('');
  const [latitude,setLatitude]=useState('');
  const [longitude,setLongitude]=useState('');
  const [radius,setRadius]=useState('');
  const [wifiPrefixes,setWifiPrefixes]=useState('');
  const [saving,setSaving]=useState(false);
  useEffect(()=>{if(value){setLocationCode(value.attendance.officeLocationCode);setLatitude(String(value.attendance.officeLatitude));setLongitude(String(value.attendance.officeLongitude));setRadius(String(value.attendance.radiusMeters));setWifiPrefixes(value.attendance.trustedNetworkPrefixes.join('\n'));}},[value]);
  const save=async(event:FormEvent<HTMLFormElement>)=>{event.preventDefault();const prefixes=wifiPrefixes.split(/[\n,;]/).map(item=>item.trim()).filter(Boolean);const lat=Number(latitude),lon=Number(longitude),radiusValue=Number(radius);if(!locationCode.trim()||!Number.isFinite(lat)||!Number.isFinite(lon)||!Number.isFinite(radiusValue)||prefixes.length===0){toast.error('Nhập đủ mã địa điểm, GPS, bán kính và ít nhất một mạng Wi‑Fi/IP.');return;}setSaving(true);try{const result=await hrmApi.updateAttendanceRuntimeSettings({latitude:lat,longitude:lon,radiusMeters:radiusValue,locationCode:locationCode.trim(),trustedNetworkPrefixes:prefixes});toast.success(result.message);await query.refetch();}catch(error){toast.error(error instanceof Error?error.message:'Không thể lưu cấu hình chấm công.');}finally{setSaving(false);}};
  return <main className="page">
    <Heading title="Thiết lập chấm công" description="Cấu hình vị trí GPS và mạng Wi‑Fi/IP tin cậy của công ty để xác thực chấm công."/>
    <div className="mb-4 flex items-center justify-between gap-3 rounded-xl border border-blue-100 bg-blue-50 p-4 text-sm text-blue-900"><div><strong>Cấu hình vận hành</strong><p className="mt-1">Thay đổi sẽ lưu vào môi trường phát triển. Khởi động lại Hrm.Api trong Visual Studio để luồng chấm công dùng giá trị mới.</p></div><button className="btn secondary" onClick={()=>void query.refetch()} disabled={query.isFetching}><RefreshCw className="h-4 w-4"/>Làm mới</button></div>
    {query.isLoading&&<section className="card"><p className="text-slate-500">Đang tải cấu hình hệ thống…</p></section>}
    {query.isError&&<section className="card"><div className="empty-state-box"><h2>Không tải được cấu hình</h2><p>Máy chủ chưa trả về trạng thái kỹ thuật. Hãy thử làm mới.</p><button className="btn primary mt-4" onClick={()=>void query.refetch()}>Thử lại</button></div></section>}
    {value&&<div className="space-y-5"><form className="card space-y-5" onSubmit={(event)=>void save(event)}><div className="flex items-center justify-between"><div><h2 className="text-lg font-bold">Vị trí GPS công ty</h2><p className="text-sm text-slate-500">Nhập tọa độ trung tâm và bán kính cho phép nhân viên chấm công.</p></div><span className="status-badge status-active">{value.attendance.editable?'Có thể chỉnh sửa':'Chỉ xem'}</span></div><div className="grid gap-4 md:grid-cols-2"><label className="pol-field"><span>Mã địa điểm *</span><input value={locationCode} onChange={e=>setLocationCode(e.target.value)} disabled={!value.attendance.editable}/></label><label className="pol-field"><span>Bán kính GPS (mét) *</span><input type="number" min="10" max="100000" value={radius} onChange={e=>setRadius(e.target.value)} disabled={!value.attendance.editable}/></label><label className="pol-field"><span>Vĩ độ *</span><input type="number" step="0.000001" min="-90" max="90" value={latitude} onChange={e=>setLatitude(e.target.value)} disabled={!value.attendance.editable}/></label><label className="pol-field"><span>Kinh độ *</span><input type="number" step="0.000001" min="-180" max="180" value={longitude} onChange={e=>setLongitude(e.target.value)} disabled={!value.attendance.editable}/></label></div><div><h2 className="text-lg font-bold">Mạng Wi‑Fi/IP tin cậy</h2><p className="text-sm text-slate-500">Mỗi dòng một tiền tố mạng, ví dụ <code>192.168.2.</code> hoặc <code>10.0.0.</code>.</p><textarea className="mt-3 min-h-28 w-full rounded-xl border border-slate-200 p-3" value={wifiPrefixes} onChange={e=>setWifiPrefixes(e.target.value)} disabled={!value.attendance.editable}/></div><div className="flex justify-end"><button className="btn primary" type="submit" disabled={!value.attendance.editable||saving}>{saving?'Đang lưu…':'Lưu cấu hình chấm công'}</button></div></form><section className="card"><div className="grid gap-3 md:grid-cols-4"><SettingValue label="Database" value={value.application.database.connected?'Đã kết nối':'Không kết nối'} ok={value.application.database.connected}/><SettingValue label="Chế độ khuôn mặt" value={value.attendance.verificationMode}/><SettingValue label="Thời lượng phiên" value={`${value.attendance.sessionLifetimeMinutes} phút`}/><SettingValue label="Môi trường" value={value.environment}/></div></section></div>}
  </main>
}

export function AdminActivityPage(){
  const today=new Date().toLocaleDateString('sv-SE');
  const monthAgo=new Date(Date.now()-29*24*60*60*1000).toLocaleDateString('sv-SE');
  const [from,setFrom]=useState(monthAgo);
  const [to,setTo]=useState(today);
  const [actor,setActor]=useState('');
  const [operation,setOperation]=useState('');
  const [scopeId,setScopeId]=useState('');
  const [organizationNodeId,setOrganizationNodeId]=useState('');
  const [page,setPage]=useState(1);
  const catalog=useAccessContextCatalog();
  const audit=useQuery({queryKey:['hrm-api','iam-audit',{from,to,actor,operation,scopeId,organizationNodeId,page}],queryFn:()=>hrmApi.iamAudit({from,to,actor:actor||undefined,operation:operation||undefined,scopeId:scopeId||undefined,organizationNodeId:organizationNodeId||undefined,page,pageSize:25})});
  const nodes=catalog.data?.scopes.find(item=>item.id===scopeId)?.nodes??[];
  const reset=()=>{setFrom(monthAgo);setTo(today);setActor('');setOperation('');setScopeId('');setOrganizationNodeId('');setPage(1);};
  return <main className="page">
    <Heading title="Nhật ký phân quyền" description="Theo dõi ai đã thay đổi tài khoản, vai trò và phạm vi. Chỉ hiển thị dấu vết an toàn; không có mật khẩu hoặc dữ liệu bí mật."/>
    <section className="card p-4">
      <div className="grid gap-3 md:grid-cols-2 xl:grid-cols-6">
        <label className="field-label">Từ ngày<input type="date" className="form-input mt-1 w-full" value={from} max={to} onChange={event=>{setFrom(event.target.value);setPage(1);}}/></label>
        <label className="field-label">Đến ngày<input type="date" className="form-input mt-1 w-full" value={to} min={from} onChange={event=>{setTo(event.target.value);setPage(1);}}/></label>
        <label className="field-label">Người thao tác<select className="form-input mt-1 w-full" value={actor} onChange={event=>{setActor(event.target.value);setPage(1);}}><option value="">Tất cả vai trò</option>{['Admin','HR','Director','Manager','Employee'].map(item=><option key={item}>{item}</option>)}</select></label>
        <label className="field-label">Phạm vi<select className="form-input mt-1 w-full" value={scopeId} onChange={event=>{setScopeId(event.target.value);setOrganizationNodeId('');setPage(1);}}><option value="">Tất cả phạm vi</option>{(catalog.data?.scopes??[]).map(item=><option key={item.id} value={item.id}>{item.code} · phiên bản {item.revision}</option>)}</select></label>
        <label className="field-label">Đơn vị<select className="form-input mt-1 w-full" value={organizationNodeId} onChange={event=>{setOrganizationNodeId(event.target.value);setPage(1);}} disabled={!scopeId}><option value="">Toàn phạm vi</option>{nodes.map(item=><option key={item.nodeId} value={item.nodeId}>{item.name} · {item.code}</option>)}</select></label>
        <label className="field-label">Tìm thao tác<input className="form-input mt-1 w-full" value={operation} onChange={event=>{setOperation(event.target.value);setPage(1);}} placeholder="Ví dụ: Activated, Configured"/></label>
      </div>
      <div className="mt-4 flex flex-wrap gap-2">
        <button className="btn secondary" onClick={()=>void audit.refetch()} disabled={audit.isFetching}><RefreshCw className={audit.isFetching?'animate-spin':''}/>Làm mới</button>
        <button className="btn secondary" onClick={reset}>Xóa bộ lọc</button>
      </div>
      {catalog.isError&&<div className="mt-4 rounded-xl bg-amber-50 p-3 text-amber-900">Không tải được danh mục phạm vi. <button className="underline" onClick={()=>void catalog.refetch()}>Thử lại</button></div>}
      {audit.isError&&<div role="alert" className="mt-4 rounded-xl bg-rose-50 p-4 text-rose-800">Không tải được nhật ký phân quyền. <button className="underline" onClick={()=>void audit.refetch()}>Thử lại</button></div>}
      <div className="table-wrap mt-4"><table><thead><tr><th>Thời điểm</th><th>Người thao tác</th><th>Đối tượng</th><th>Thao tác</th><th>Lý do</th><th>Chi tiết</th></tr></thead><tbody>
        {audit.isLoading?<tr><td colSpan={6} className="py-8 text-center">Đang tải nhật ký…</td></tr>:audit.data?.items.length?audit.data.items.map(item=><tr key={item.id}><td className="whitespace-nowrap">{new Date(item.occurredAtUtc).toLocaleString('vi-VN')}</td><td><strong>{item.actor}</strong><small className="block">Quyền phiên bản {item.actorContextRevision}</small></td><td><span>{item.targetIdentityId?`Tài khoản ${item.targetIdentityId}`:item.aggregateType}</span><small className="block">{item.aggregateType} · v{auditSnapshotRevision(item.afterSnapshot)}</small></td><td><strong>{item.transition}</strong><small className="block">{item.capabilityId}</small></td><td>{item.safeReason||'—'}</td><td><details><summary className="cursor-pointer text-blue-700">Xem thay đổi</summary><div className="mt-2 min-w-64 space-y-2 text-xs"><p><strong>Trước:</strong> <code className="break-all">{item.beforeSnapshot||'Không có phiên bản trước'}</code></p><p><strong>Sau:</strong> <code className="break-all">{item.afterSnapshot||'Không có dữ liệu'}</code></p><p className="text-slate-500">Operation {item.operationId} · Correlation {item.correlationId}</p></div></details></td></tr>):!audit.isError?<tr><td colSpan={6} className="py-12 text-center"><strong>Không có sự kiện trong khoảng đã chọn</strong><p className="mt-1 text-sm text-slate-500">Thử mở rộng ngày hoặc xóa bộ lọc.</p></td></tr>:null}
      </tbody></table></div>
      <div className="mt-4 flex items-center justify-between text-sm"><span>{audit.data?`${audit.data.totalCount} sự kiện · Trang ${audit.data.page}`:'Nhật ký phân quyền'}</span><div className="flex gap-2"><button className="btn secondary compact" aria-label="Trang trước" disabled={page<=1||audit.isFetching} onClick={()=>setPage(value=>Math.max(1,value-1))}><ChevronLeft/>Trước</button><button className="btn secondary compact" aria-label="Trang sau" disabled={!audit.data?.hasMore||audit.isFetching} onClick={()=>setPage(value=>value+1)}>Sau<ChevronRight/></button></div></div>
    </section>
  </main>;
}

function Dialog({title,onClose,children,wide=false}:{title:string;onClose:()=>void;children:React.ReactNode;wide?:boolean}){
  return <div className="fixed inset-0 z-[100] flex items-center justify-center bg-slate-950/50 p-3" role="presentation" onMouseDown={event=>{if(event.target===event.currentTarget)onClose();}}><section role="dialog" aria-modal="true" aria-label={title} className={`max-h-[92vh] w-full overflow-y-auto rounded-2xl bg-white p-5 shadow-2xl ${wide?'max-w-6xl':'max-w-xl'}`}><header className="mb-4 flex items-start justify-between gap-4"><div><h2 className="text-xl font-bold text-slate-900">{title}</h2></div><button type="button" aria-label="Đóng" className="btn secondary compact" onClick={onClose}><X/></button></header>{children}</section></div>;
}
