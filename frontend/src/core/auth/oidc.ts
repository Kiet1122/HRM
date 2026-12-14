import { UserManager, WebStorageStateStore } from 'oidc-client-ts';
import { useSessionStore } from '@/app/store/session.store';
import { setAccessTokenProvider } from '@/core/api/http-client';

export const oidcEnabled=import.meta.env.VITE_AUTH_MODE==='oidc';

const manager=oidcEnabled?new UserManager({
  authority:import.meta.env.VITE_OIDC_AUTHORITY??'https://hrm.local/auth/realms/final-hrm',
  client_id:import.meta.env.VITE_OIDC_CLIENT_ID??'hrm-web',
  redirect_uri:`${window.location.origin}/login`,
  post_logout_redirect_uri:`${window.location.origin}/login`,
  response_type:'code',
  scope:'openid profile email',
  userStore:new WebStorageStateStore({store:window.sessionStorage}),
}):null;

const applyUser=(profile:Record<string,unknown>)=>{
  const username=String(profile.preferred_username??'employee').toLowerCase();
  const role=(username==='hr'?'hr':username==='manager'?'manager':username==='director'?'director':username==='admin'?'admin':'employee') as any;
  useSessionStore.getState().login({id:String(profile.sub??username),employeeCode:'',name:String(profile.name??username),title:role,roles:['employee',role]}, String(profile.access_token??''));
};

export async function initializeOidc(){
  if(!manager)return;
  if(window.location.pathname==='/login'&&window.location.search.includes('code=')){
    const user=await manager.signinRedirectCallback();
    applyUser(user.profile as Record<string,unknown>);
    window.history.replaceState({},'', '/personal/dashboard');
  }
  const user=await manager.getUser();
  if(user&&!user.expired)applyUser(user.profile as Record<string,unknown>);
  setAccessTokenProvider(async()=>{
    const current=await manager.getUser();
    return current&&!current.expired?current.access_token:null;
  });
  manager.events.addUserLoaded(user=>applyUser(user.profile as Record<string,unknown>));
  manager.events.addUserSignedOut(()=>useSessionStore.getState().logout());
}

export const signInWithOidc=()=>manager?.signinRedirect();
export const signOutWithOidc=()=>manager?.signoutRedirect();
