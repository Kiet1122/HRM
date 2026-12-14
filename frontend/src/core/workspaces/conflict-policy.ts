import type { ManagementRole } from '@/app/store/session.store';

export type ApprovalStage='MANAGER_REVIEW'|'HR_FINAL_REVIEW';
export interface ApprovalContext {
  currentAccountId:string;
  requesterAccountId:string;
  role:ManagementRole;
  stage:ApprovalStage;
  managerApproved:boolean;
  inAssignedScope:boolean;
  isCurrentDirectManager:boolean;
}

export type ApprovalDecision={allowed:true}|{allowed:false;reason:'SELF_APPROVAL'|'ROLE_MISMATCH'|'OUT_OF_SCOPE'|'DIRECT_MANAGER_REQUIRED'|'MANAGER_APPROVAL_REQUIRED'};

export function canApproveLeave(context:ApprovalContext):ApprovalDecision{
  if(context.currentAccountId===context.requesterAccountId)return{allowed:false,reason:'SELF_APPROVAL'};
  if(!context.inAssignedScope)return{allowed:false,reason:'OUT_OF_SCOPE'};
  if(context.stage==='MANAGER_REVIEW'){
    if(context.role!=='manager')return{allowed:false,reason:'ROLE_MISMATCH'};
    if(!context.isCurrentDirectManager)return{allowed:false,reason:'DIRECT_MANAGER_REQUIRED'};
    return{allowed:true};
  }
  if(context.role!=='hr')return{allowed:false,reason:'ROLE_MISMATCH'};
  if(!context.managerApproved)return{allowed:false,reason:'MANAGER_APPROVAL_REQUIRED'};
  return{allowed:true};
}
