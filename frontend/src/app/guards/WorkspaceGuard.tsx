import { useEffect, useState } from 'react';
import { Navigate, Outlet } from 'react-router-dom';
import { DesktopRequiredState, MobileRequiredState, PermissionDeniedState } from '@/shared/components/feedback/FeedbackStates';
import { useSessionStore, type ManagementRole } from '@/app/store/session.store';

const mobileQuery='(max-width: 767px)';
function useMobileViewport(){
  const [mobile,setMobile]=useState(()=>typeof window!=='undefined'&&window.matchMedia(mobileQuery).matches);
  useEffect(()=>{
    const query=window.matchMedia(mobileQuery);
    const update=()=>setMobile(query.matches);
    query.addEventListener('change',update);
    return()=>query.removeEventListener('change',update);
  },[]);
  return mobile;
}

export function PersonalWorkspaceGuard(){
  const {account,isAuthenticated,workspace,switchWorkspace}=useSessionStore();
  const mobile=useMobileViewport();
  const hasPersonalIdentity=Boolean(account?.roles.includes('employee'));
  useEffect(()=>{
    if(isAuthenticated&&hasPersonalIdentity&&workspace!=='personal')switchWorkspace('personal');
  },[hasPersonalIdentity,isAuthenticated,switchWorkspace,workspace]);
  if(!isAuthenticated)return <Navigate to="/login" replace/>;
  if(!mobile)return <MobileRequiredState/>;
  if(!hasPersonalIdentity)return <PermissionDeniedState/>;
  if(workspace!=='personal')return <main className="state"><span className="eyebrow">KHÔNG GIAN LÀM VIỆC</span><h1>Đang chuyển không gian…</h1><p>Đang mở dữ liệu cá nhân trong phạm vi của bạn.</p></main>;
  return <Outlet/>;
}

export function ManagementWorkspaceGuard({role}:{role:ManagementRole}){
  const {account,isAuthenticated,workspace,switchWorkspace}=useSessionStore();
  const mobile=useMobileViewport();
  const hasRole = Boolean(account?.roles.includes(role));
  useEffect(()=>{
    if(hasRole && workspace!==role) switchWorkspace(role);
  },[hasRole, role, switchWorkspace, workspace]);
  if(!isAuthenticated)return <Navigate to="/login" replace/>;
  if(!hasRole)return <PermissionDeniedState/>;
  // A user can open a management URL directly while another assigned
  // workspace is active. Switch to the requested role before rendering the
  // protected page instead of showing a misleading permission error.
  if(workspace!==role)return <main className="state"><span className="eyebrow">KHÔNG GIAN LÀM VIỆC</span><h1>Đang chuyển không gian…</h1><p>Đang xác lập quyền truy cập cho vai trò {role.toUpperCase()}.</p></main>;
  if(mobile&&role!=='manager')return <DesktopRequiredState/>;
  return <Outlet/>;
}
