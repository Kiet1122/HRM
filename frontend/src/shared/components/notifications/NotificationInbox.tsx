import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Bell, CalendarDays, CheckCheck, CircleAlert, RefreshCw, Search, Send, ShieldCheck, X } from 'lucide-react';
import { toast } from 'sonner';
import { hrmApi } from '@/core/api/hrm-api';
import type { PersonalNotification } from '@/core/api/contracts';

interface Props { title:string; description:string; allowBroadcast?:boolean; audienceActor?:'Employee'|'Manager'|'HR'|'Director'|'Admin'; }
interface BroadcastDraft { title:string; body:string; }

function getSender(item:PersonalNotification) {
  if (item.sourceType !== 'CompanyAnnouncement') return null;
  try {
    const parameters = JSON.parse(item.routeParametersJson || '{}') as { senderName?:string };
    return parameters.senderName ?? 'Nhân sự';
  } catch { return 'Nhân sự'; }
}

function sourceLabel(sourceType:string) {
  return ({ Leave:'Nghỉ phép', Overtime:'Tăng ca', AttendanceAdjustment:'Chấm công',
    Payroll:'Tiền lương', Policy:'Chính sách', CompanyAnnouncement:'Thông báo công ty' } as Record<string,string>)[sourceType] ?? sourceType;
}

export function NotificationInbox({title,description,allowBroadcast=false,audienceActor}:Props){
  const navigate=useNavigate();
  const [items,setItems]=useState<PersonalNotification[]>([]);
  const [loading,setLoading]=useState(true);
  const [error,setError]=useState<string|null>(null);
  const [search,setSearch]=useState('');
  const [readState,setReadState]=useState('');
  const [severity,setSeverity]=useState('');
  const [sourceType,setSourceType]=useState('');
  const [from,setFrom]=useState('');
  const [to,setTo]=useState('');
  const [busy,setBusy]=useState<string|null>(null);
  const [draft,setDraft]=useState<BroadcastDraft>({title:'',body:''});
  const [confirmOpen,setConfirmOpen]=useState(false);
  const [broadcastResult,setBroadcastResult]=useState<{recipientCount:number;queuedAtUtc:string}|null>(null);
  const broadcastKey=useRef<string|null>(null);
  const broadcastLock=useRef(false);
  const load=useCallback(async()=>{
    try {
      setLoading(true); setError(null);
      const result=await hrmApi.ownNotifications({readState:readState||undefined,severity:severity||undefined,sourceType:sourceType||undefined,search:search.trim()||undefined,from:from||undefined,to:to||undefined,audienceActor});
      setItems(result.items.filter(item=>{
        // Backward compatibility for an API process that has not yet been
        // restarted with role-scoped notification filtering.
        if(audienceActor==='Employee'&&item.routeKey==='ApprovalInbox')return false;
        return !audienceActor||!item.audienceActor||item.audienceActor===audienceActor;
      }));
    } catch(e) { setError(e instanceof Error?e.message:'Không tải được thông báo.'); }
    finally { setLoading(false); }
  },[readState,severity,sourceType,search,from,to,audienceActor]);
  useEffect(()=>{const timer=globalThis.setTimeout(()=>void load(),250);return()=>globalThis.clearTimeout(timer)},[load]);
  const unread=useMemo(()=>items.filter(x=>!x.isRead).length,[items]);
  const open=async(item:PersonalNotification)=>{
    try {
      if(!item.isRead){setBusy(item.id);await hrmApi.markNotificationRead(item.id,audienceActor);setItems(rows=>rows.map(x=>x.id===item.id?{...x,isRead:true}:x));}
      const parameters=JSON.parse(item.routeParametersJson||'{}') as {sourceId?:string};
      const id=parameters.sourceId??item.sourceId;
      const managementBase = audienceActor === 'Manager' ? '/manage/manager' : audienceActor === 'HR' ? '/manage/hr' : null;
      const route = item.routeKey === 'ApprovalInbox'
        ? managementBase ? `${managementBase}/approvals` : '/personal/leave'
        : item.routeKey === 'LeaveRequest'
          ? audienceActor === 'Manager' ? `${managementBase}/approvals/${id}` : audienceActor === 'HR' ? `${managementBase}/leave/${id}` : `/personal/leave/${id}`
          : item.routeKey === 'OvertimeRequest'
            ? audienceActor === 'Manager' ? `${managementBase}/overtime` : `${managementBase ?? '/manage/hr'}/overtime/${id}`
            : item.routeKey === 'AttendanceException'
              ? `${managementBase ?? '/manage/hr'}/attendance/exceptions`
              : null;
      if(route)navigate(route);
    } catch(e) { toast.error(e instanceof Error?e.message:'Không mở được thông báo.'); }
    finally { setBusy(null); }
  };
  const toggle=async(item:PersonalNotification)=>{
    try {setBusy(item.id);if(item.isRead)await hrmApi.markNotificationUnread(item.id,audienceActor);else await hrmApi.markNotificationRead(item.id,audienceActor);setItems(rows=>rows.map(x=>x.id===item.id?{...x,isRead:!item.isRead}:x));}
    catch(e){toast.error(e instanceof Error?e.message:'Không cập nhật được thông báo.');}finally{setBusy(null);}
  };
  const readAll=async()=>{
    try {
      setBusy('all');
      if(audienceActor==='Employee'){
        const unreadItems=items.filter(item=>!item.isRead&&item.routeKey!=='ApprovalInbox');
        await Promise.all(unreadItems.map(item=>hrmApi.markNotificationRead(item.id,audienceActor)));
        setItems(rows=>rows.map(item=>item.routeKey==='ApprovalInbox'?item:{...item,isRead:true}));
        toast.success(`Đã đánh dấu ${unreadItems.length} thông báo cá nhân là đã đọc.`);
      }else{
        const result=await hrmApi.markAllNotificationsRead(audienceActor);
        setItems(rows=>rows.map(x=>({...x,isRead:true})));
        toast.success(`Đã đánh dấu ${result.updated} thông báo là đã đọc.`);
      }
    }
    catch(e){toast.error(e instanceof Error?e.message:'Không cập nhật được thông báo.');}finally{setBusy(null);}
  };
  const reset=()=>{setSearch('');setReadState('');setSeverity('');setSourceType('');setFrom('');setTo('');};
  const sendBroadcast=async()=>{
    if (broadcastLock.current) return;
    broadcastLock.current=true;
    try {
      setBusy('broadcast');
      const key=broadcastKey.current??globalThis.crypto?.randomUUID?.()??`company-notice-${Date.now()}-${Math.random().toString(36).slice(2)}`;
      broadcastKey.current=key;
      const result=await hrmApi.broadcastNotification(draft,key);
      setBroadcastResult({recipientCount:result.recipientCount,queuedAtUtc:result.queuedAtUtc});
      broadcastKey.current=null;
      setDraft({title:'',body:''});setConfirmOpen(false);
      toast.success(`Đã xếp hàng gửi thông báo đến ${result.recipientCount} nhân viên.`);
      await load();
    } catch(e) { toast.error(e instanceof Error?e.message:'Không gửi được thông báo.'); }
    finally { setBusy(null); broadcastLock.current=false; }
  };
  const filtersActive=Boolean(search||readState||severity||sourceType||from||to);

  return <main className="page notification-center-page">
    <header className="notification-center-hero">
      <div><span className="notification-center-eyebrow"><Bell/> HỘP THƯ NỘI BỘ</span><h1>{title}</h1><p>{description}</p>
        <div className="notification-center-summary"><span className="notification-center-unread"><i/>{unread} chưa đọc trong kết quả</span><span>Thông báo chỉ hiển thị cho tài khoản của bạn</span></div>
      </div>
      <div className="notification-center-hero-icon"><Bell/><span>{unread > 99 ? '99+' : unread}</span></div>
    </header>

    {allowBroadcast&&<section className="notification-broadcast-card">
      <div className="notification-broadcast-heading"><span><Send/></span><div><small>THÔNG BÁO CHỦ ĐỘNG</small><h2>Gửi thông báo cho nhân viên</h2><p>Gửi tin in-app đến tất cả nhân viên Active có tài khoản khả dụng. Nội dung này tách riêng với thông báo tự động từ chính sách và quy trình.</p><small className="notification-broadcast-privacy">Không đưa lương, lý do nghỉ nhạy cảm, dữ liệu sinh trắc học hoặc thông tin cá nhân không cần thiết vào thông báo.</small></div></div>
      <div className="notification-broadcast-form">
        <label className="field">Tiêu đề <span>{draft.title.length}/180</span><input maxLength={180} value={draft.title} onChange={e=>{broadcastKey.current=null;setDraft(value=>({...value,title:e.target.value}));}} placeholder="Ví dụ: Lịch nghỉ lễ Quốc khánh"/></label>
        <label className="field">Nội dung <span>{draft.body.length}/500</span><textarea maxLength={500} rows={3} value={draft.body} onChange={e=>{broadcastKey.current=null;setDraft(value=>({...value,body:e.target.value}));}} placeholder="Viết thông tin cần thông báo bằng ngôn ngữ rõ ràng, dễ hiểu."/></label>
        <div className="notification-broadcast-footer"><span><ShieldCheck/> Gửi ngay trong ứng dụng · Lưu người gửi, thời điểm và nhật ký · Không thể sửa hoặc thu hồi sau khi gửi</span><button className="btn primary" disabled={!draft.title.trim()||!draft.body.trim()||busy!==null} onClick={()=>setConfirmOpen(true)}><Send/>Gửi thông báo</button></div>
      </div>
      {broadcastResult&&<div className="notification-broadcast-success"><CheckCheck/> Đã xếp hàng gửi cho {broadcastResult.recipientCount} nhân viên · {new Date(broadcastResult.queuedAtUtc).toLocaleString('vi-VN')}</div>}
    </section>}

    <section className="notification-inbox-card">
      <div className="notification-inbox-title"><div><span className="notification-center-eyebrow">CẬP NHẬT NGHIỆP VỤ</span><h2>Hộp thư thông báo</h2><p>Tìm và lọc thông báo theo nội dung, loại và ngày nhận.</p></div><div className="notification-inbox-actions"><button className="btn secondary" onClick={()=>void load()} disabled={loading}><RefreshCw className={loading?'notification-spin':''}/>Làm mới</button><button className="btn primary" onClick={()=>void readAll()} disabled={busy!==null||unread===0}><CheckCheck/>Đọc tất cả ({unread})</button></div></div>
      <div className="notification-filters">
        <label className="notification-search"><Search/><input value={search} onChange={e=>setSearch(e.target.value)} placeholder="Tìm tiêu đề hoặc nội dung..."/></label>
        <label className="field">Trạng thái<select value={readState} onChange={e=>setReadState(e.target.value)}><option value="">Tất cả</option><option value="unread">Chưa đọc</option><option value="read">Đã đọc</option></select></label>
        <label className="field">Mức độ<select value={severity} onChange={e=>setSeverity(e.target.value)}><option value="">Tất cả</option><option value="ActionRequired">Cần hành động</option><option value="Warning">Cảnh báo</option><option value="Info">Thông tin</option><option value="Security">Bảo mật</option></select></label>
        <label className="field">Loại thông báo<select value={sourceType} onChange={e=>setSourceType(e.target.value)}><option value="">Tất cả loại</option><option value="CompanyAnnouncement">Thông báo công ty</option><option value="Leave">Nghỉ phép</option><option value="Overtime">Tăng ca</option><option value="AttendanceAdjustment">Chấm công</option><option value="Policy">Chính sách</option><option value="Payroll">Tiền lương</option></select></label>
        <label className="field notification-date-field"><span><CalendarDays/>Từ ngày</span><input type="date" value={from} max={to||undefined} onChange={e=>setFrom(e.target.value)}/></label>
        <label className="field notification-date-field"><span><CalendarDays/>Đến ngày</span><input type="date" value={to} min={from||undefined} onChange={e=>setTo(e.target.value)}/></label>
        <button className="btn secondary notification-reset" type="button" onClick={reset} disabled={!filtersActive}>Xóa bộ lọc</button>
      </div>
      {loading?<div className="notification-state"><RefreshCw className="notification-spin"/><strong>Đang tải thông báo...</strong></div>:error?<div className="notification-state is-error"><CircleAlert/><strong>Không tải được thông báo</strong><p>{error}</p><button className="btn secondary" onClick={()=>void load()}>Thử lại</button></div>:items.length===0?<div className="notification-state"><Bell/><strong>Chưa có thông báo phù hợp</strong><p>{filtersActive?'Thử đổi khoảng ngày hoặc xóa bớt bộ lọc.':'Thông báo mới sẽ xuất hiện tại đây khi có cập nhật phù hợp với tài khoản của bạn.'}</p></div>:<div className="notification-list">{items.map(item=><article key={item.id} className={`notification-row ${item.isRead?'is-read':'is-unread'} ${item.sourceType==='CompanyAnnouncement'?'is-announcement':''}`}>
        <button type="button" className="notification-row-main" onClick={()=>void open(item)} disabled={busy===item.id}><span className="notification-row-icon"><Bell/></span><span className="notification-row-copy"><span className="notification-row-tags"><strong>{sourceLabel(item.sourceType)}</strong><i className={`severity-${item.severity.toLowerCase()}`}>{item.severity==='ActionRequired'?'Cần xử lý':item.severity==='Warning'?'Cảnh báo':item.severity==='Security'?'Bảo mật':'Thông tin'}</i>{!item.isRead&&<em>Chưa đọc</em>}</span><b>{item.title}</b><span>{item.body}</span><small>{getSender(item)&&<>Người gửi: {getSender(item)} · </>}{new Date(item.createdAt).toLocaleString('vi-VN')}</small></span></button>
        <button className="btn secondary notification-read-toggle" onClick={()=>void toggle(item)} disabled={busy!==null}>{item.isRead?'Đánh dấu chưa đọc':'Đánh dấu đã đọc'}</button>
      </article>)}</div>}
    </section>

    {confirmOpen&&<div className="notification-confirm-backdrop" role="presentation" onMouseDown={e=>{if(e.target===e.currentTarget)setConfirmOpen(false)}}><section className="notification-confirm-modal" role="dialog" aria-modal="true" aria-labelledby="notification-confirm-title"><button className="notification-confirm-close" aria-label="Đóng" onClick={()=>setConfirmOpen(false)}><X/></button><span className="notification-confirm-icon"><Send/></span><h2 id="notification-confirm-title">Gửi đến toàn thể nhân viên?</h2><p>Thông báo sẽ được gửi trong ứng dụng đến toàn bộ nhân viên đang Active và có tài khoản khả dụng. Sau khi gửi, nội dung không thể sửa hoặc thu hồi.</p><div className="notification-confirm-preview"><strong>{draft.title}</strong><span>{draft.body}</span></div><div className="notification-confirm-actions"><button className="btn secondary" onClick={()=>setConfirmOpen(false)} disabled={busy!==null}>Quay lại</button><button className="btn primary" onClick={()=>void sendBroadcast()} disabled={busy!==null}>{busy==='broadcast'?'Đang gửi...':'Xác nhận gửi'}</button></div></section></div>}
  </main>;
}
