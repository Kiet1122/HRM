import { BrowserRouter } from 'react-router-dom';
import { AppProviders } from './providers/AppProviders';
import { AppRouter } from './router/AppRouter';
import { useEffect, useState } from 'react';
import { initializeOidc, oidcEnabled } from '@/core/auth/oidc';
export function App(){
  const [ready,setReady]=useState(!oidcEnabled);
  useEffect(()=>{initializeOidc().finally(()=>setReady(true))},[]);
  if(!ready)return <main className="state"><strong>Đang xác thực…</strong></main>;
  return <AppProviders><BrowserRouter><AppRouter/></BrowserRouter></AppProviders>;
}
