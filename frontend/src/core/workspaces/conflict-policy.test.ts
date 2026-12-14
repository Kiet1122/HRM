import { describe,expect,it } from 'vitest';
import { canApproveLeave, type ApprovalContext } from './conflict-policy';

const base:ApprovalContext={currentAccountId:'approver',requesterAccountId:'requester',role:'manager',stage:'MANAGER_REVIEW',managerApproved:false,inAssignedScope:true,isCurrentDirectManager:true};
describe('leave conflict policy',()=>{
  it('prevents self approval',()=>expect(canApproveLeave({...base,currentAccountId:'requester'})).toEqual({allowed:false,reason:'SELF_APPROVAL'}));
  it('requires the current Direct Manager',()=>expect(canApproveLeave({...base,isCurrentDirectManager:false})).toEqual({allowed:false,reason:'DIRECT_MANAGER_REQUIRED'}));
  it('requires Manager approval before HR final approval',()=>expect(canApproveLeave({...base,role:'hr',stage:'HR_FINAL_REVIEW'})).toEqual({allowed:false,reason:'MANAGER_APPROVAL_REQUIRED'}));
  it('allows scoped HR final approval after Manager approval',()=>expect(canApproveLeave({...base,role:'hr',stage:'HR_FINAL_REVIEW',managerApproved:true})).toEqual({allowed:true}));
});
