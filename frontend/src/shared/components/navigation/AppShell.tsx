import { Bell, LogOut, Menu, Search, X } from 'lucide-react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useEffect, useId, useState } from 'react';
import { ACTOR_LABELS, type Actor } from '@/core/permissions/authorization';
import { routesForActor } from '@/app/router/route-config';
import { availableWorkspaces, preferredWorkspaceForLogin, useSessionStore, workspaceHome, type Workspace } from '@/app/store/session.store';

const workspaceLabels:Record<Workspace,string>={
  personal:'Không gian Cá nhân',manager:'Không gian Quản lý',hr:'Không gian HR',director:'Không gian Giám đốc',admin:'Không gian Quản trị',
};

export function AppShell({actor}:{actor:Actor}){
  const [isOpen,setOpen]=useState(false);
  const navigationId=useId();
  const {account,workspace,logout,switchWorkspace}=useSessionStore();
  const navigate=useNavigate();
  const location=useLocation();
  const activeWorkspace=workspace??'personal';
  const navActor=activeWorkspace==='personal'?'employee':activeWorkspace;
  const hrNavigationOrder=[
    'dashboard',
    'employees','import-export','job-positions','organization',
    'shifts','calendar','policies',
    'attendance','leave','overtime','approvals',
    'compensation','formulas','payroll',
    'workflows','reports','ai-insights',
    'notifications','activity',
  ];
  const routes=routesForActor(navActor)
    .filter((item) => !(activeWorkspace==='personal' && item.slug==='attendance/history'))
    .sort((a,b) => activeWorkspace==='hr'
      ? (hrNavigationOrder.indexOf(a.slug)-hrNavigationOrder.indexOf(b.slug))
      : 0);
  const personalBottomOrder=['dashboard','attendance','shifts','leave','payslips'];
  const bottomRoutes=activeWorkspace==='personal'
    ? personalBottomOrder.flatMap((slug)=>{const item=routes.find((route)=>route.slug===slug);return item?[item]:[]})
    : routes.slice(0,5);
  const isMobile=activeWorkspace==='personal'||activeWorkspace==='manager';
  const routePrefix=activeWorkspace==='personal'?'/personal':`/manage/${activeWorkspace}`;
  const workspaces=account?availableWorkspaces(account):(['personal'] as const);
  const isPhone=typeof window!=='undefined' && (window.matchMedia?.('(max-width: 767px)').matches || window.innerWidth<=767);
  const preferredWorkspace=account?preferredWorkspaceForLogin(account,false):'personal';
  const managementRole=preferredWorkspace==='personal'?null:preferredWorkspace;
  const notificationPath=activeWorkspace==='personal'||activeWorkspace==='manager'||activeWorkspace==='hr'||activeWorkspace==='director'
    ? `${routePrefix}/notifications`
    : null;
  const profilePath=activeWorkspace==='personal'||activeWorkspace==='manager'||activeWorkspace==='director'
    ? `${routePrefix}/profile`
    : null;
  // On desktop, expose every workspace assigned to a multi-role account so
  // users such as Manager + HR can switch context without a permission error.
  // Personal space remains phone-only.
  const deviceWorkspaces=isPhone ? (['personal'] as const) : workspaces;
  const canSwitchWorkspace=deviceWorkspaces.length>1;
  const signOut=()=>{logout();navigate('/login',{replace:true})};
  const changeWorkspace=(next:Workspace)=>{
    if(switchWorkspace(next)){setOpen(false);navigate(workspaceHome(next))}
  };
  useEffect(()=>{
    if(account&&managementRole&&!isPhone&&activeWorkspace==='personal'){
      switchWorkspace(managementRole);
      navigate(workspaceHome(managementRole));
      return;
    }
    if(!isOpen)return;
    const previousOverflow=document.body.style.overflow;
    document.body.style.overflow='hidden';
    const closeOnEscape=(event:KeyboardEvent)=>{if(event.key==='Escape')setOpen(false)};
    window.addEventListener('keydown',closeOnEscape);
    return ()=>{
      document.body.style.overflow=previousOverflow;
      window.removeEventListener('keydown',closeOnEscape);
    };
  },[account, activeWorkspace, isOpen, isPhone, managementRole, navigate, switchWorkspace]);
  return <div className={`app-shell workspace-${activeWorkspace} ${isMobile?'mobile-actor':''}`}>
    <aside id={navigationId} className={`sidebar ${isOpen?'open':''}`} aria-label="Điều hướng chính">
      <div className="brand"><div className="brand-mark">K</div><div><strong>Kinetic HRM</strong><span>{workspaceLabels[activeWorkspace]}</span></div><button className="icon-btn close-nav" aria-label="Đóng menu" onClick={()=>setOpen(false)}><X/></button></div>
      {canSwitchWorkspace&&<label className="workspace-select"><span>Không gian làm việc</span><select aria-label="Chuyển không gian làm việc" value={activeWorkspace} onChange={(event)=>changeWorkspace(event.target.value as Workspace)}>{deviceWorkspaces.map((item)=><option key={item} value={item}>{workspaceLabels[item]}</option>)}</select></label>}
      <nav>{routes.map((item)=>{
        if(activeWorkspace==='hr' && item.slug==='employees') {
          const isList = location.pathname === `${routePrefix}/employees` || (location.pathname.startsWith(`${routePrefix}/employees/`) && !location.pathname.includes('/org-tree'));
          const isTree = location.pathname.includes('/employees/org-tree');
          return <details className="nav-group" key={item.slug} open={location.pathname.includes('/employees')}>
            <summary><item.icon/><span>{item.label}</span><span className="nav-group-chevron">⌄</span></summary>
            <NavLink to={`${routePrefix}/employees`} className={() => (isList ? 'active' : '')} onClick={()=>setOpen(false)}>Danh sách nhân viên</NavLink>
            <NavLink to={`${routePrefix}/employees/org-tree`} className={() => (isTree ? 'active' : '')} onClick={()=>setOpen(false)}>Cây nhân viên</NavLink>
          </details>;
        }
        if(activeWorkspace==='hr' && item.slug==='employees/org-tree') return null;
        if(activeWorkspace==='hr' && item.slug==='attendance') {
          const isRecords = location.pathname === `${routePrefix}/attendance` || location.pathname.startsWith(`${routePrefix}/attendance/records`);
          const isExceptions = location.pathname.startsWith(`${routePrefix}/attendance/exceptions`);
          const isAudit = location.pathname.startsWith(`${routePrefix}/attendance/audit`);
          return <details className="nav-group" key={item.slug} open={location.pathname.includes('/attendance')}>
            <summary><item.icon/><span>{item.label}</span><span className="nav-group-chevron">⌄</span></summary>
            <NavLink to={`${routePrefix}/attendance/records`} className={() => (isRecords ? 'active' : '')} onClick={()=>setOpen(false)}>Bảng ghi chấm công</NavLink>
            <NavLink to={`${routePrefix}/attendance/exceptions`} className={() => (isExceptions ? 'active' : '')} onClick={()=>setOpen(false)}>Ngoại lệ & giải trình</NavLink>
            <NavLink to={`${routePrefix}/attendance/audit`} className={() => (isAudit ? 'active' : '')} onClick={()=>setOpen(false)}>Lịch sử thao tác</NavLink>
          </details>;
        }
        if(activeWorkspace==='hr' && item.slug==='shifts') {
          const isShifts = location.pathname.startsWith(`${routePrefix}/shifts`);
          const isCatalog = isShifts && location.search.includes('view=catalog');
          const isSchedule = isShifts && location.search.includes('view=schedule');
          return <details className="nav-group" key={item.slug} open={location.pathname.includes('/shifts')}>
            <summary><item.icon/><span>{item.label}</span><span className="nav-group-chevron">⌄</span></summary>
            <NavLink to={`${routePrefix}/shifts?view=catalog`} className={() => (isCatalog || (isShifts && !isSchedule) ? 'active' : '')} onClick={()=>setOpen(false)}>Danh mục ca/kíp</NavLink>
            <NavLink to={`${routePrefix}/shifts?view=schedule`} className={() => (isSchedule ? 'active' : '')} onClick={()=>setOpen(false)}>Lịch ca theo phạm vi</NavLink>
          </details>;
        }
        if(activeWorkspace==='hr' && item.slug==='leave') {
          const isLeave = location.pathname.startsWith(`${routePrefix}/leave`);
          const isOvertime = location.pathname.startsWith(`${routePrefix}/overtime`);
          const isApprovals = location.pathname.startsWith(`${routePrefix}/approvals`);
          return <details className="nav-group" key="requests-approvals" open={isLeave || isOvertime || isApprovals}>
            <summary><item.icon/><span>Yêu cầu &amp; phê duyệt</span><span className="nav-group-chevron">⌄</span></summary>
            <NavLink to={`${routePrefix}/leave`} className={() => (isLeave ? 'active' : '')} onClick={()=>setOpen(false)}>Nghỉ phép</NavLink>
            <NavLink to={`${routePrefix}/overtime`} className={() => (isOvertime ? 'active' : '')} onClick={()=>setOpen(false)}>Tăng ca</NavLink>
            <NavLink to={`${routePrefix}/approvals`} className={() => (isApprovals ? 'active' : '')} onClick={()=>setOpen(false)}>Hàng đợi phê duyệt</NavLink>
          </details>;
        }
        if(activeWorkspace==='hr' && (item.slug==='overtime' || item.slug==='approvals')) return null;
        // Quy trình vẫn được giữ nguyên route/API để không làm mất chức năng,
        // nhưng ẩn khỏi menu vận hành của công ty cụ thể ở giai đoạn hiện tại.
        if(activeWorkspace==='hr' && item.slug==='workflows') return null;
        if(activeWorkspace==='hr' && item.slug==='compensation') {
          const isCompensation = location.pathname.startsWith(`${routePrefix}/compensation`);
          const isFormula = location.pathname.startsWith(`${routePrefix}/formulas`);
          const isPayroll = location.pathname.startsWith(`${routePrefix}/payroll`);
          return <details className="nav-group" key="payroll-configuration" open={isCompensation || isFormula || isPayroll}>
            <summary><item.icon/><span>Thiết lập &amp; tính lương</span><span className="nav-group-chevron">⌄</span></summary>
            <NavLink to={`${routePrefix}/compensation`} className={() => (isCompensation ? 'active' : '')} onClick={()=>setOpen(false)}>Hồ sơ lương</NavLink>
            <NavLink to={`${routePrefix}/formulas`} className={() => (isFormula ? 'active' : '')} onClick={()=>setOpen(false)}>Công thức</NavLink>
            <NavLink to={`${routePrefix}/payroll`} className={() => (isPayroll ? 'active' : '')} onClick={()=>setOpen(false)}>Tiền lương</NavLink>
          </details>;
        }
        if(activeWorkspace==='hr' && (item.slug==='formulas' || item.slug==='payroll')) return null;
        return <NavLink end={item.slug==='attendance'} key={item.slug} to={`${routePrefix}/${item.slug}`} onClick={()=>setOpen(false)}><item.icon/><span>{item.label}</span></NavLink>;
      })}</nav>
      <div className="sidebar-foot"><span className="actor-chip">{workspaceLabels[activeWorkspace]}</span><small>{activeWorkspace==='personal'?'Dữ liệu cá nhân của chính bạn':'Phạm vi quản lý đã xác minh'}</small></div>
      <button type="button" className="sidebar-logout" onClick={signOut}><LogOut/><span>Đăng xuất</span></button>
    </aside>
    {isOpen&&<button className="scrim" aria-label="Đóng menu" onClick={()=>setOpen(false)}/>}
    <div className="shell-main">
      <header className="topbar">
        <button className="icon-btn menu-btn" aria-label={isOpen?'Đóng menu':'Mở menu'} aria-controls={navigationId} aria-expanded={isOpen} onClick={()=>setOpen((open)=>!open)}>
          <Menu/>
        </button>
        <div className="workspace-title">
          <strong>{workspaceLabels[activeWorkspace]}</strong>
          <small>{activeWorkspace==='personal'?'Tự phục vụ nhân viên':ACTOR_LABELS[actor]}</small>
        </div>
        <div className="global-search">
          <Search/>
          <input aria-label="Tìm kiếm trong không gian" placeholder="Tìm kiếm nhanh…"/>
        </div>
        <div className="top-actions">
          {notificationPath&&<button
            type="button"
            className="icon-btn"
            aria-label="Thông báo"
            title="Trung tâm thông báo"
            onClick={() => navigate(notificationPath)}
          >
            <Bell/>
            <span className="notification-dot"/>
          </button>}
          {profilePath?<button
            type="button"
            className="profile-menu"
            title="Xem hồ sơ cá nhân"
            onClick={() => navigate(profilePath)}
          >
            <span className="avatar">
              {account?.name.split(' ').slice(-2).map((part)=>part[0]).join('')??'NV'}
            </span>
            <span>
              <strong>{account?.name??'Tài khoản mẫu'}</strong>
              <small>{account?.title??workspaceLabels[activeWorkspace]}</small>
            </span>
          </button>:<div className="profile-menu" aria-label="Tài khoản hiện tại">
            <span className="avatar">{account?.name.split(' ').slice(-2).map((part)=>part[0]).join('')??'NV'}</span>
            <span><strong>{account?.name??'Tài khoản'}</strong><small>{account?.title??workspaceLabels[activeWorkspace]}</small></span>
          </div>}
          <button
            type="button"
            className="icon-btn logout"
            aria-label="Đăng xuất"
            title="Đăng xuất"
            onClick={signOut}
          >
            <LogOut/>
          </button>
        </div>
      </header>
      <Outlet/>
    </div>
    {isMobile&&<nav className="bottom-nav" aria-label="Điều hướng di động">{bottomRoutes.map((item)=><NavLink end={item.slug==='attendance'} key={item.slug} to={`${routePrefix}/${item.slug}`}><item.icon/><span>{item.label}</span></NavLink>)}</nav>}
  </div>;
}
