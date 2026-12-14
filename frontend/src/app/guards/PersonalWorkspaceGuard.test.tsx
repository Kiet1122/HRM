import { beforeEach,describe,expect,it,vi } from 'vitest';
import { render,screen,waitFor } from '@testing-library/react';
import { MemoryRouter,Route,Routes } from 'react-router-dom';
import { useSessionStore } from '@/app/store/session.store';
import { PersonalWorkspaceGuard } from './WorkspaceGuard';
import { RoutePermissionGuard } from './RoutePermissionGuard';

describe('personal workspace access',()=>{
  beforeEach(()=>{
    sessionStorage.clear();
    useSessionStore.getState().logout();
    vi.stubGlobal('matchMedia',()=>({
      matches:true,
      media:'(max-width: 767px)',
      onchange:null,
      addEventListener:vi.fn(),
      removeEventListener:vi.fn(),
      addListener:vi.fn(),
      removeListener:vi.fn(),
      dispatchEvent:vi.fn(),
    }));
  });

  it('opens self-service routes for an employee with an HR role when the active workspace was HR',async()=>{
    useSessionStore.setState({
      account:{id:'account-nv-201',employeeCode:'NV-201',name:'Mai Hoàng',title:'Nhân viên + Nhân sự',roles:['employee','hr']},
      accountId:'account-nv-201',
      accessToken:'test-token',
      actor:'hr',
      workspace:'hr',
      isAuthenticated:true,
      scope:{rootNodeId:'ROOT',permittedNodeIds:['ROOT']},
    });

    render(<MemoryRouter initialEntries={['/personal/dashboard']}>
      <Routes><Route path="/personal" element={<PersonalWorkspaceGuard/>}>
        <Route path="dashboard" element={<RoutePermissionGuard permission="dashboard.view_self"><p>Dashboard cá nhân</p></RoutePermissionGuard>}/>
      </Route></Routes>
    </MemoryRouter>);

    expect(await screen.findByText('Dashboard cá nhân')).toBeTruthy();
    await waitFor(()=>expect(useSessionStore.getState()).toMatchObject({workspace:'personal',actor:'employee'}));
  });

  it('does not grant personal workspace to an account without an employee identity',async()=>{
    useSessionStore.setState({
      account:{id:'account-admin',employeeCode:'',name:'Admin',title:'Quản trị',roles:['admin']},
      accountId:'account-admin',
      accessToken:'test-token',
      actor:'admin',
      workspace:'admin',
      isAuthenticated:true,
      scope:{rootNodeId:'ROOT',permittedNodeIds:['ROOT']},
    });

    render(<MemoryRouter initialEntries={['/personal/dashboard']}>
      <Routes><Route path="/personal" element={<PersonalWorkspaceGuard/>}>
        <Route path="dashboard" element={<RoutePermissionGuard permission="dashboard.view_self"><p>Dashboard cá nhân</p></RoutePermissionGuard>}/>
      </Route></Routes>
    </MemoryRouter>);

    expect(await screen.findByText('Không có quyền truy cập')).toBeTruthy();
    expect(screen.queryByText('Dashboard cá nhân')).toBeNull();
  });
});
