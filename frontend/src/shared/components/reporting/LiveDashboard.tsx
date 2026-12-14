import { useEffect, useState } from 'react';
import { RefreshCw } from 'lucide-react';
import { hrmApi, type DashboardResult } from '@/core/api/hrm-api';

const units:Record<string,string>={people:' người',percent:'%',items:'',hours:' giờ',VND:' ₫',accounts:' tài khoản'};
const display=(value:number|null,unit:string,reason:string|null)=>reason?reason==='MINIMUM_COHORT'?'Đã ẩn':reason==='PERMISSION_REQUIRED'?'Không có quyền':'Chưa có dữ liệu':value===null?'—':unit==='VND'?`${value.toLocaleString('vi-VN')} ₫`:`${value.toLocaleString('vi-VN')}${units[unit]??` ${unit}`}`;

export function LiveDashboard({role,title,description}:{role:'me'|'manager'|'hr'|'director'|'admin';title:string;description:string}){
  const [data,setData]=useState<DashboardResult|null>(null);const [loading,setLoading]=useState(true);const [error,setError]=useState('');
  const load=async()=>{setLoading(true);setError('');try{setData(await hrmApi.dashboard(role))}catch(e){setError(e instanceof Error?e.message:'Không tải được dashboard')}finally{setLoading(false)}};
  useEffect(()=>{void load()},[role]);
  return <main className="page"><header className="page-header"><div><span className="eyebrow">DASHBOARD · DỮ LIỆU THẬT</span><h1>{title}</h1><p>{description}</p></div><button className="btn secondary" disabled={loading} onClick={()=>void load()}><RefreshCw/>{loading?'Đang tải...':'Làm mới'}</button></header>{error&&<section className="card"><div className="inline-alert danger"><div><strong>Không tải được dữ liệu</strong><p>{error}</p><button className="btn secondary" onClick={()=>void load()}>Thử lại</button></div></div></section>}{!error&&loading&&!data&&<section className="card"><p>Đang tổng hợp dữ liệu từ hệ thống...</p></section>}{data&&<><section className="metrics-grid">{data.metrics.map(metric=><article className="metric-card" key={metric.metricCode}><span>{metric.name}</span><strong>{display(metric.value,metric.unit,metric.suppressionReason)}</strong><small>{metric.source} · định nghĩa v{metric.definitionVersion}</small></article>)}</section><section className="card"><p>Dữ liệu đến lúc <strong>{new Date(data.asOf).toLocaleString('vi-VN')}</strong> · phạm vi <strong>{data.scope}</strong> · trạng thái <strong>{data.freshness}</strong>.</p></section></>}</main>;
}
