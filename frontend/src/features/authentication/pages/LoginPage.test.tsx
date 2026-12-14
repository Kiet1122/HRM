import { afterEach,beforeEach,describe,expect,it,vi } from 'vitest';
import { cleanup,render,screen,waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { LoginPage } from './LoginPage';
import { useSessionStore } from '@/app/store/session.store';

describe('server login',()=>{beforeEach(()=>{cleanup();vi.unstubAllGlobals();sessionStorage.clear();useSessionStore.getState().logout()});afterEach(()=>cleanup());
 const setupViewport=(mobile:boolean)=>vi.stubGlobal('matchMedia',vi.fn().mockImplementation((query:string)=>({matches:mobile&&query.includes('767px'),media:query,onchange:null,addEventListener:vi.fn(),removeEventListener:vi.fn(),addListener:vi.fn(),removeListener:vi.fn(),dispatchEvent:vi.fn()})));
 const mockManagerLogin=()=>vi.stubGlobal('fetch',vi.fn().mockResolvedValue(new Response(JSON.stringify({accessToken:'jwt',accountId:'account-manager',name:'Quang Lê',employeeCode:'NV-101',roles:['employee','manager']}),{status:200,headers:{'Content-Type':'application/json'}})));
 const submitLogin=async()=>{render(<MemoryRouter><LoginPage/></MemoryRouter>);await userEvent.type(screen.getByLabelText(/Tên đăng nhập/),'manager');await userEvent.type(screen.getByLabelText(/Mật khẩu/),'secret');await userEvent.click(screen.getByRole('button',{name:'Đăng nhập / Vào không gian'}));};
 it('opens personal workspace on a phone for a manager account',async()=>{setupViewport(true);mockManagerLogin();await submitLogin();await waitFor(()=>expect(useSessionStore.getState()).toMatchObject({accountId:'account-manager',workspace:'personal',actor:'employee',accessToken:'jwt'}));});
 it('opens the management workspace on a desktop',async()=>{setupViewport(false);mockManagerLogin();await submitLogin();await waitFor(()=>expect(useSessionStore.getState()).toMatchObject({accountId:'account-manager',workspace:'manager',actor:'manager',accessToken:'jwt'}));});
});
