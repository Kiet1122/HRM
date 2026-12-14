import { create } from 'zustand';
import { createJSONStorage, persist } from 'zustand/middleware';
import type { Actor, OrganizationScope } from '@/core/permissions/authorization';

export type ManagementRole = Exclude<Actor, 'employee'>;
export type Workspace = 'personal' | ManagementRole;
export interface SessionAccount { id:string; employeeCode:string; name:string; title:string; roles: readonly Actor[]; }
const scopes: Record<Workspace, OrganizationScope> = { personal:{rootNodeId:'SELF',permittedNodeIds:['SELF']}, manager:{rootNodeId:'TECH',permittedNodeIds:['TECH','ENG','QA']}, hr:{rootNodeId:'ROOT',permittedNodeIds:['ROOT','TECH','ENG','QA','SALES','FIN','PEOPLE']}, director:{rootNodeId:'ROOT',permittedNodeIds:['ROOT']}, admin:{rootNodeId:'ROOT',permittedNodeIds:['ROOT','TECH','SALES','FIN','PEOPLE']} };
export const workspaceHome=(workspace:Workspace)=>workspace==='personal'?'/personal/dashboard':`/manage/${workspace}/dashboard`;
const managementRolePriority:readonly ManagementRole[]=['director','hr','manager','admin'];
export const preferredWorkspaceForLogin=(account:SessionAccount,mobile:boolean):Workspace=>{
 if(mobile&&account.roles.includes('employee'))return 'personal';
 return managementRolePriority.find(role=>account.roles.includes(role))??'personal';
};
export const availableWorkspaces=(account:SessionAccount):readonly Workspace[]=>['personal',...managementRolePriority.filter(role=>account.roles.includes(role))];
interface SessionState { accountId:string|null; account:SessionAccount|null; accessToken:string|null; actor:Actor|null; workspace:Workspace|null; isAuthenticated:boolean; scope:OrganizationScope|null; login:(account:SessionAccount,token:string,workspace?:Workspace)=>void; switchWorkspace:(workspace:Workspace)=>boolean; logout:()=>void; }
const KEY='configura-hrm-session-v4';
export const useSessionStore=create<SessionState>()(persist((set,get)=>({accountId:null,account:null,accessToken:null,actor:null,workspace:null,isAuthenticated:false,scope:null,
 login:(account,accessToken,requestedWorkspace)=>{const workspace=requestedWorkspace&&availableWorkspaces(account).includes(requestedWorkspace)?requestedWorkspace:preferredWorkspaceForLogin(account,false);set({accountId:account.id,account,accessToken,actor:workspace==='personal'?'employee':workspace,workspace,isAuthenticated:true,scope:scopes[workspace]})},
 switchWorkspace:(workspace)=>{const a=get().account;if(!a||!availableWorkspaces(a).includes(workspace)){return false}set({workspace,actor:workspace==='personal'?'employee':workspace,scope:scopes[workspace]});return true},
 logout:()=>{set({accountId:null,account:null,accessToken:null,actor:null,workspace:null,isAuthenticated:false,scope:null});if(typeof window!=='undefined')sessionStorage.removeItem(KEY)}
}),{name:KEY,storage:createJSONStorage(()=>sessionStorage),partialize:s=>({accountId:s.accountId,account:s.account,accessToken:s.accessToken,actor:s.actor,workspace:s.workspace,isAuthenticated:s.isAuthenticated,scope:s.scope})}));
export const selectCurrentAccount=(state:Pick<SessionState,'account'>)=>state.account;
