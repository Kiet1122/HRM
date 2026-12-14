import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useSessionStore } from '@/app/store/session.store';
export function AuthGuard(){const authenticated=useSessionStore((s)=>s.isAuthenticated&&Boolean(s.accessToken));const location=useLocation();return authenticated?<Outlet/>:<Navigate to="/login" replace state={{from:location.pathname}}/>;}
