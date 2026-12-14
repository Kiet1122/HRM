import type { ReactNode } from 'react';
import { PermissionDeniedState } from '@/shared/components/feedback/FeedbackStates';
import { useSessionStore } from '@/app/store/session.store';
import { validatePermissionAssignment, type CanonicalPermissionId } from '@/core/permissions/catalog';
import type { Actor as CanonicalActor } from '@/core/access-context/types';
import type { Actor } from '@/core/permissions/authorization';

const canonicalActor:Record<Actor,CanonicalActor> = {
  employee: 'Employee',
  manager: 'Manager',
  hr: 'HR',
  director: 'Director',
  admin: 'Admin',
} as const satisfies Record<string, CanonicalActor>;

export function RoutePermissionGuard({permission,children}:{permission:CanonicalPermissionId;children:ReactNode}){
  const workspace=useSessionStore((state)=>state.workspace);
  const account=useSessionStore((state)=>state.account);
  const storedActor=useSessionStore((state)=>state.actor);
  const actor:Actor|null=workspace==='personal'
    ? account?.roles.includes('employee')?'employee':null
    : workspace??storedActor;
  if(!actor)return <PermissionDeniedState/>;
  return validatePermissionAssignment(permission,canonicalActor[actor]).accepted
    ? children
    : <PermissionDeniedState/>;
}
