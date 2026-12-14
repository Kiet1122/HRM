import { useCallback, useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import { ArrowLeft, Calculator, Download, FileCheck2, LockKeyhole, MessageCircle, Printer, RefreshCw, ShieldCheck, WalletCards } from 'lucide-react';
import { StatusBadge } from '@/shared/components/ui/StatusBadge';
import { hrmApi, type PayrollEmployeeDetail, type PayrollEmployeeRow, type PayrollPeriodDetail, type PayrollPeriodSummary } from '@/core/api/hrm-api';

const money = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 0 });
const errorText = (error: unknown) => error instanceof Error ? error.message : 'Không thể xử lý yêu cầu.';
const nextLabel = (status: PayrollPeriodSummary['status']) => status === 'Open' ? 'Đi tới đồng bộ' : status === 'Synchronized' ? 'Đi tới tính lương' : status === 'Calculated' ? 'Đi tới đối soát' : status === 'Finalized' ? 'Xem & xuất phiếu' : 'Đi tới phát hành';
type PayrollEmployeeLineItem = PayrollEmployeeDetail['lineItems'][number];
type PayrollComponentColumn = Pick<PayrollEmployeeLineItem, 'componentCode' | 'displayName' | 'category' | 'displayOrder'> & { source: string };
const isDeductionLine = (item: PayrollEmployeeLineItem) => ['deduction', 'khautrừ', 'khấu trừ'].includes(item.category.trim().toLowerCase());
const payrollColumnSource = (item: PayrollEmployeeLineItem) => item.componentCode === 'BASE_SALARY'
  ? 'Lương cơ bản'
  : item.appliedPolicyVersionId
    ? 'Chính sách'
    : item.formulaVersionId
      ? 'Công thức'
      : 'Khoản định kỳ';
const payrollTraceLabel = (item: PayrollEmployeeLineItem) => item.appliedPolicyVersionId
  ? `Policy${item.policy ? ` · ${item.policy.code} v${item.policy.versionNumber}` : ''}`
  : item.formulaVersionId ? 'Formula' : 'Hồ sơ lương';
function PayrollTotalFormula({ detail }: { detail: PayrollEmployeeDetail }) {
  if (!detail.calculation) return null;
  const earnings = detail.lineItems.filter(item => !isDeductionLine(item));
  const deductions = detail.lineItems.filter(isDeductionLine);
  const earningsTotal = earnings.reduce((sum, item) => sum + item.amount, 0);
  const deductionsTotal = deductions.reduce((sum, item) => sum + item.amount, 0);
  const netTotal = earningsTotal - deductionsTotal;
  const matchesStored = earningsTotal === detail.calculation.grossAmount
    && deductionsTotal === detail.calculation.deductions
    && netTotal === detail.calculation.netAmount;
  const expression = (items: PayrollEmployeeLineItem[]) => items.length
    ? items.map(item => item.componentCode).join(' + ')
    : '0';
  return <section className="payroll-formula-card" aria-label="Công thức tính tổng lương">
    <div className="card-head"><div><span className="eyebrow">PAYROLL CALCULATION</span><h2>Công thức tính lương tổng</h2><p>Tính từ các dòng lương đã lưu trong kỳ, không tính lại từ dữ liệu ngoài.</p></div><span className={matchesStored ? 'formula-match' : 'formula-mismatch'}>{matchesStored ? '✓ Khớp dữ liệu đã lưu' : '⚠ Cần đối soát'}</span></div>
    <div className="payroll-formula-equations">
      <div><span>Tổng thu nhập</span><strong>{expression(earnings)} = {money.format(earningsTotal)}</strong></div>
      <div><span>Khấu trừ</span><strong>{expression(deductions)} = {money.format(deductionsTotal)}</strong></div>
      <div className="payroll-formula-net"><span>Thực nhận</span><strong>Tổng thu nhập − Khấu trừ = {money.format(netTotal)}</strong></div>
    </div>
    <div className="payroll-formula-lines"><div><strong>Các khoản cộng</strong>{earnings.length ? earnings.map(item => <span key={item.id}>{item.componentCode} · {item.displayName}: {money.format(item.amount)}</span>) : <span>Không có</span>}</div><div><strong>Các khoản trừ</strong>{deductions.length ? deductions.map(item => <span key={item.id}>{item.componentCode} · {item.displayName}: {money.format(item.amount)}</span>) : <span>Không có</span>}</div></div>
  </section>;
}
function Heading({title,description}:{title:string;description:string}){return <header className="page-header"><div><span className="eyebrow">PAYROLL · DỮ LIỆU THẬT</span><h1>{title}</h1><p>{description}</p></div></header>}
function Loading(){return <section className="card"><p>Đang tải dữ liệu...</p></section>}
function PeriodError({message,retry}:{message:string;retry:()=>void}){return message?<section className="inline-alert danger"><div><strong>Không tải được dữ liệu</strong><p>{message}</p><button className="btn secondary" onClick={retry}>Thử lại</button></div></section>:null}
async function downloadPayrollFile(periodId:string,format:'XLSX'|'PDF'){const file=await hrmApi.payrollExport(periodId,format);const url=URL.createObjectURL(file);const anchor=document.createElement('a');anchor.href=url;anchor.download=`phieu-luong-${periodId}.${format.toLowerCase()}`;document.body.appendChild(anchor);anchor.click();anchor.remove();URL.revokeObjectURL(url);}
async function openPayrollFile(periodId:string,format:'PDF'|'XLSX'){const file=await hrmApi.payrollExport(periodId,format);const url=URL.createObjectURL(file);const popup=window.open(url,'_blank','noopener,noreferrer');if(!popup){const anchor=document.createElement('a');anchor.href=url;anchor.download=`phieu-luong-${periodId}.${format.toLowerCase()}`;document.body.appendChild(anchor);anchor.click();anchor.remove();}window.setTimeout(()=>URL.revokeObjectURL(url),60000);}
async function downloadEmployeePayrollFile(periodId:string,employeeId:string,format:'PDF'|'XLSX'){const file=await hrmApi.payrollEmployeeExport(periodId,employeeId,format);const url=URL.createObjectURL(file);const anchor=document.createElement('a');anchor.href=url;anchor.download=`phieu-luong-${employeeId}.${format.toLowerCase()}`;document.body.appendChild(anchor);anchor.click();anchor.remove();window.setTimeout(()=>URL.revokeObjectURL(url),60000);}
async function openEmployeePayrollFile(periodId:string,employeeId:string){
  const popup=window.open('about:blank','_blank','noopener,noreferrer');
  try{const file=await hrmApi.payrollEmployeeExport(periodId,employeeId,'PDF');const url=URL.createObjectURL(file);if(popup)popup.location.href=url;else{const anchor=document.createElement('a');anchor.href=url;anchor.download=`phieu-luong-${employeeId}.pdf`;document.body.appendChild(anchor);anchor.click();anchor.remove();}window.setTimeout(()=>URL.revokeObjectURL(url),60000)}catch(error){popup?.close();throw error}
}
async function shareEmployeePayrollFile(periodId:string,employeeId:string,employeeNumber:string,employeeName:string){const blob=await hrmApi.payrollEmployeeExport(periodId,employeeId,'PDF');const file=new File([blob],`phieu-luong-${employeeNumber}.pdf`,{type:'application/pdf'});const shareData={files:[file],title:`Phiếu lương ${employeeNumber}`,text:`Phiếu lương ${employeeName} · ${employeeNumber}`};if(typeof navigator.share==='function'&&(!navigator.canShare||navigator.canShare({files:[file]}))){await navigator.share(shareData);return 'shared';}const url=URL.createObjectURL(blob);const anchor=document.createElement('a');anchor.href=url;anchor.download=file.name;document.body.appendChild(anchor);anchor.click();anchor.remove();window.setTimeout(()=>URL.revokeObjectURL(url),60000);window.open('https://chat.zalo.me','_blank','noopener,noreferrer');return 'prepared';}
async function runPayslipAction(action:()=>Promise<unknown>,success:string){try{await action();toast.success(success);}catch(error){toast.error(errorText(error));}}

export function HrPayrollDashboardPage(){
  const navigate=useNavigate(); const now=new Date(); const [year,setYear]=useState(now.getFullYear()); const [month,setMonth]=useState(now.getMonth()+1); const [items,setItems]=useState<PayrollPeriodSummary[]>([]); const [details,setDetails]=useState<Record<string,PayrollPeriodDetail>>({}); const [detailsLoading,setDetailsLoading]=useState(false); const [selectedPeriodId,setSelectedPeriodId]=useState(''); const [selectedRows,setSelectedRows]=useState<PayrollEmployeeRow[]>([]); const [selectedDetails,setSelectedDetails]=useState<Record<string,PayrollEmployeeDetail>>({}); const [employeesLoading,setEmployeesLoading]=useState(false); const [busy,setBusy]=useState(false); const [error,setError]=useState('');
  const load=useCallback(async()=>{try{setError('');setDetails({});const result=await hrmApi.payrollPeriods();setItems(result.items);setDetailsLoading(true);const loaded=await Promise.all(result.items.map(async item=>{try{return [item.id,await hrmApi.payrollPeriod(item.id)] as const}catch{return null}}));setDetails(Object.fromEntries(loaded.filter((item):item is readonly [string,PayrollPeriodDetail]=>item!==null)));}catch(e){setError(errorText(e))}finally{setDetailsLoading(false)}},[]); useEffect(()=>{void load()},[load]);
  const open=async()=>{try{setBusy(true);const result=await hrmApi.openPayrollPeriod(year,month);toast.success('Đã mở kỳ lương từ kỳ công Closed.');await load();navigate(`/manage/hr/payroll/periods/${result.period.id}/synchronize`)}catch(e){toast.error(errorText(e))}finally{setBusy(false)}};
  const next=(p:PayrollPeriodSummary)=>p.status==='Open'?'synchronize':p.status==='Synchronized'?'calculate':p.status==='Calculated'?'review':'finalize';
  const selectPeriod=useCallback(async(periodId:string)=>{setSelectedPeriodId(periodId);setSelectedRows([]);setSelectedDetails({});setEmployeesLoading(true);try{const result=await hrmApi.payrollEmployees(periodId);setSelectedRows(result.items);const loaded=await Promise.all(result.items.map(async row=>{try{return [row.employeeId,await hrmApi.payrollEmployee(periodId,row.employeeId)] as const}catch{return null}}));setSelectedDetails(Object.fromEntries(loaded.filter((item):item is readonly [string,PayrollEmployeeDetail]=>item!==null)));}catch(e){toast.error(errorText(e))}finally{setEmployeesLoading(false)}},[]);
  useEffect(()=>{if(items.length>0&&!selectedPeriodId)void selectPeriod(items[0].id)},[items,selectedPeriodId,selectPeriod]);
  const selectedPeriod=items.find(item=>item.id===selectedPeriodId); const componentMap=new Map<string,PayrollComponentColumn>();Object.values(selectedDetails).forEach(detail=>detail.lineItems.forEach(item=>{if(!componentMap.has(item.componentCode))componentMap.set(item.componentCode,{componentCode:item.componentCode,displayName:item.displayName,category:item.category,displayOrder:item.displayOrder,source:payrollColumnSource(item)})}));const componentColumns=[...componentMap.values()].sort((a,b)=>a.displayOrder-b.displayOrder||a.componentCode.localeCompare(b.componentCode));
  return <main className="page"><Heading title="Trung tâm tiền lương" description="Theo dõi toàn bộ kỳ lương, dữ liệu nguồn và kết quả tính trên một bảng tổng hợp."/><section className="card form-card"><div className="card-head"><div><h2>Mở kỳ lương</h2><p>Chỉ mở được khi kỳ công cùng tháng đã Closed.</p></div><button className="btn secondary" onClick={()=>void load()}><RefreshCw/>Làm mới</button></div><div className="form-grid"><label className="field">Năm<input type="number" min="2000" max="2100" value={year} onChange={e=>setYear(Number(e.target.value))}/></label><label className="field">Tháng<select value={month} onChange={e=>setMonth(Number(e.target.value))}>{Array.from({length:12},(_,i)=><option key={i+1} value={i+1}>Tháng {i+1}</option>)}</select></label></div><button className="btn primary" disabled={busy} onClick={()=>void open()}><WalletCards/>{busy?'Đang mở...':'Mở kỳ lương'}</button></section><PeriodError message={error} retry={()=>void load()}/><section className="card data-card payroll-overview-table"><div className="card-head"><div><h2>Tổng hợp kỳ lương</h2><p>Mỗi dòng là một kỳ/revision; các số liệu được lấy từ API và database thật.</p></div><span className="table-caption">{items.length} kỳ</span></div>{items.length===0&&!error?<div className="payroll-table-empty"><WalletCards/><strong>Chưa có kỳ lương</strong><span>Hãy đóng kỳ công rồi mở kỳ lương tương ứng.</span></div>:<div className="table-wrap"><table><thead><tr><th>Kỳ lương</th><th>Kỳ công nguồn</th><th>Trạng thái</th><th>Snapshot</th><th>Đã tính</th><th>Blocker</th><th>Cảnh báo</th><th>Thao tác</th></tr></thead><tbody>{items.map(p=>{const detail=details[p.id];return <tr key={p.id} className={selectedPeriodId===p.id?'payroll-period-row-selected':''}><td><button className="payroll-period-select" aria-expanded={selectedPeriodId===p.id} onClick={()=>void selectPeriod(p.id)}><span className="payroll-period-cell"><strong>Tháng {String(p.month).padStart(2,'0')}/{p.year}</strong><small>{selectedPeriodId===p.id?'Đang xem danh sách nhân viên':'Chọn để xem danh sách nhân viên'}</small><small>Revision {p.revision} · v{p.version}</small></span></button></td><td><code>{p.attendancePeriodId.slice(0,8)}…</code><small>{p.periodStart} → {p.periodEnd}</small></td><td><StatusBadge status={p.status}/></td><td className="tabular">{detailsLoading&&!detail?'…':detail?.employees??'—'}</td><td className="tabular">{detailsLoading&&!detail?'…':detail?.calculations??'—'}</td><td><span className={detail?.hardBlockers?'table-number danger':'table-number'}>{detailsLoading&&!detail?'…':detail?.hardBlockers??'—'}</span></td><td><span className={detail?.warnings?'table-number warning':'table-number'}>{detailsLoading&&!detail?'…':detail?.warnings??'—'}</span></td><td><button className="btn primary compact" onClick={()=>navigate(`/manage/hr/payroll/periods/${p.id}/${next(p)}`)}>{nextLabel(p.status)}</button></td></tr>})}</tbody></table></div>}</section>{selectedPeriod&&<section className="card data-card payroll-employee-breakdown"><div className="card-head"><div><h2>Chi tiết kỳ lương tháng {String(selectedPeriod.month).padStart(2,'0')}/{selectedPeriod.year}</h2><p>{selectedRows.length} nhân viên · Các khoản định kỳ, chính sách và công thức được hiển thị thành từng cột; không áp dụng sẽ là 0 VND.</p></div></div>{employeesLoading?<div className="payroll-table-empty"><RefreshCw className="spin"/><span>Đang tải danh sách nhân viên và các khoản lương...</span></div>:selectedRows.length===0?<div className="payroll-table-empty"><WalletCards/><strong>Chưa có dữ liệu nhân viên</strong><span>Kỳ này chưa có snapshot tính lương.</span></div>:<div className="table-wrap"><table><thead><tr><th>Nhân viên</th><th>Ngày công</th><th>OT phút</th>{componentColumns.map(column=><th key={column.componentCode}>{column.displayName}<small>{column.componentCode} · {column.source}</small></th>)}<th>Tổng thu nhập</th><th>Khấu trừ</th><th>Thực nhận</th><th></th></tr></thead><tbody>{selectedRows.map(row=>{const detail=selectedDetails[row.employeeId];const lineItems=new Map((detail?.lineItems??[]).map(item=>[item.componentCode,item]));return <tr key={row.employeeId}><td><strong>{row.employeeNumber}</strong><small>{row.employeeName}</small></td><td className="tabular">{row.payableDays}/{row.standardDays}</td><td className="tabular">{detail?.snapshot.overtimeMinutes??'—'}</td>{componentColumns.map(column=>{const item=lineItems.get(column.componentCode);return <td className="tabular" key={column.componentCode}>{money.format(item?.amount??0)}</td>})}<td className="tabular"><strong>{row.grossAmount===null?'—':money.format(row.grossAmount)}</strong></td><td className="tabular">{row.deductions===null?'—':money.format(row.deductions)}</td><td className="tabular"><strong>{row.netAmount===null?'—':money.format(row.netAmount)}</strong></td><td><button className="btn secondary compact" onClick={()=>navigate(`/manage/hr/payroll/periods/${selectedPeriod.id}/employees/${row.employeeId}`)}>Chi tiết</button></td></tr>})}</tbody></table></div>}</section>}</main>;
}

function usePayrollPeriod(){const {periodId=''}=useParams();const [data,setData]=useState<PayrollPeriodDetail|null>(null);const [error,setError]=useState('');const load=useCallback(async()=>{if(!periodId)return;try{setError('');setData(await hrmApi.payrollPeriod(periodId))}catch(e){setError(errorText(e))}},[periodId]);useEffect(()=>{void load()},[load]);return{periodId,data,error,load}}

export function HrPayrollSynchronizePage(){
  const navigate=useNavigate();
  const {periodId,data,error,load}=usePayrollPeriod();
  const [busy,setBusy]=useState(false);
  const run=async()=>{if(!data)return;try{setBusy(true);const next=await hrmApi.synchronizePayroll(periodId,data.period.version);toast.success('Đã chụp snapshot nguồn tính lương.');navigate(`/manage/hr/payroll/periods/${next.period.id}/calculate`)}catch(e){toast.error(errorText(e));await load()}finally{setBusy(false)}};
  return <main className="page payroll-sync-page">
    <Heading title="Đồng bộ nguồn tính lương" description="Kiểm tra và chụp cố định dữ liệu đầu vào trước khi chạy tính lương."/>
    <PeriodError message={error} retry={()=>void load()}/>
    {!data?<Loading/>:<>
      <section className="payroll-sync-hero">
        <div className="payroll-sync-hero-main">
          <span className="payroll-hero-badge"><ShieldCheck className="w-3.5 h-3.5"/> BƯỚC 1 · KHÓA NGUỒN</span>
          <h2>Chuẩn bị dữ liệu cho kỳ lương</h2>
          <p>Hệ thống sẽ lấy dữ liệu từ kỳ công, hồ sơ lương và nhân viên đủ điều kiện. Không có dữ liệu thay thế tự động.</p>
        </div>
        <div className={`payroll-sync-status ${data.period.status.toLowerCase()}`}><span className="payroll-sync-status-dot"/><strong>{data.period.status}</strong><small>Trạng thái kỳ lương</small></div>
      </section>

      <section className="payroll-sync-layout">
        <article className="payroll-sync-card payroll-sync-card-main">
          <div className="payroll-sync-card-head"><div><span className="eyebrow">THÔNG TIN KỲ LƯƠNG</span><h2>Tháng {String(data.period.month).padStart(2,'0')}/{data.period.year}</h2><p>Revision {data.period.revision} · Dữ liệu sẽ được chụp theo phiên bản hiện tại.</p></div><FileCheck2 className="payroll-sync-card-icon"/></div>
          <div className="payroll-sync-facts">
            <div><span>Kỳ công nguồn</span><strong>{data.period.attendancePeriodId}</strong><small>{data.period.periodStart} → {data.period.periodEnd}</small></div>
            <div><span>Nhân viên đủ điều kiện</span><strong>{data.employees}</strong><small>Hồ sơ lương và dữ liệu nhân sự</small></div>
            <div><span>Manifest nguồn</span><strong>{data.manifests.length}</strong><small>Phiên bản dữ liệu được ghi nhận</small></div>
          </div>
          <div className="payroll-sync-flow"><div className="payroll-sync-flow-step active"><b>1</b><span>Đồng bộ nguồn</span></div><span className="payroll-sync-flow-line"/><div className="payroll-sync-flow-step"><b>2</b><span>Tính lương</span></div><span className="payroll-sync-flow-line"/><div className="payroll-sync-flow-step"><b>3</b><span>Đối soát</span></div></div>
          <button className="btn primary payroll-sync-action" disabled={busy||data.period.status!=='Open'} onClick={()=>void run()}><RefreshCw className={busy?'spin':''}/>{busy?'Đang đồng bộ...':data.period.status==='Open'?'Đồng bộ snapshot':'Không thể đồng bộ ở trạng thái này'}</button>
        </article>
        <aside className="payroll-sync-card payroll-sync-source-card">
          <div className="payroll-sync-card-head"><div><span className="eyebrow">KIỂM SOÁT NGUỒN</span><h2>Không dùng fallback</h2></div><LockKeyhole className="payroll-sync-card-icon warning"/></div>
          <p className="payroll-sync-source-lead">Dữ liệu thiếu sẽ dừng quy trình để HR xử lý đúng nguồn.</p>
          <ul className="payroll-sync-checklist"><li><ShieldCheck/> Kỳ công phải ở trạng thái <strong>Closed</strong></li><li><ShieldCheck/> Nhân viên phải có hồ sơ lương hợp lệ</li><li><ShieldCheck/> Lịch cần công phải đầy đủ</li><li><ShieldCheck/> Không tự điền số 0 cho dữ liệu bị thiếu</li></ul>
          <div className="payroll-sync-note"><strong>Vì sao cần đồng bộ?</strong><span>Snapshot giúp kết quả tính lương không thay đổi khi dữ liệu nguồn được cập nhật sau đó.</span></div>
        </aside>
      </section>
    </>}
  </main>
}

export function HrPayrollCalculatePage(){const navigate=useNavigate();const {periodId,data,error,load}=usePayrollPeriod();const [busy,setBusy]=useState(false);const [issues,setIssues]=useState<Array<{id:string;code:string;message:string;severity:string;isResolved:boolean}>>([]);useEffect(()=>{if(periodId)void hrmApi.payrollIssues(periodId).then(result=>setIssues(result.items)).catch(()=>setIssues([]));},[periodId,data?.period.version]);const run=async()=>{if(!data)return;try{setBusy(true);const next=await hrmApi.calculatePayroll(periodId,data.period.version);toast.success('Đã tính và lưu các dòng lương.');navigate(`/manage/hr/payroll/periods/${next.period.id}/review`)}catch(e){toast.error(errorText(e));await load()}finally{setBusy(false)}};const canCalculate=Boolean(data&&data.period.status==='Synchronized'&&data.hardBlockers===0);const buttonLabel=!data?'Chạy tính lương':data.period.status!=='Synchronized'?'Chạy tính lương (chưa đồng bộ)':data.hardBlockers>0?'Chạy tính lương (đang bị chặn)':'Chạy tính lương';return <main className="page"><Heading title="Tính lương" description="Tính từ snapshot đã khóa và tạo line item động theo payroll component."/><PeriodError message={error} retry={()=>void load()}/>{!data?<Loading/>:<section className="card form-card"><div className="request-summary"><div><span>Nhân viên snapshot</span><strong>{data.employees}</strong></div><div><span>Lỗi chặn cứng</span><strong>{data.hardBlockers}</strong></div><div><span>Cảnh báo</span><strong>{data.warnings}</strong></div><div><span>Trạng thái</span><strong>{data.period.status}</strong></div></div>{data.hardBlockers>0&&<><div className="inline-alert danger"><div><strong>Chưa đủ điều kiện chạy tính lương</strong><p>{data.hardBlockers} lỗi chặn cứng phải được xử lý ở dữ liệu nguồn hoặc hồ sơ lương; không được tự thay bằng 0.</p><button className="btn secondary" onClick={()=>navigate(`/manage/hr/payroll/periods/${periodId}/synchronize`)}>Quay lại đồng bộ</button></div></div><div className="payroll-blocker-list"><h2>Chi tiết lỗi chặn</h2>{issues.length===0?<p>Đang tải danh sách lỗi hoặc chưa có chi tiết.</p>:issues.slice(0,20).map(issue=><div className="payroll-blocker-row" key={issue.id}><strong>{issue.code}</strong><span>{issue.message}</span></div>)}{issues.length>20&&<small>Còn {issues.length-20} lỗi khác. Hãy xử lý theo từng nhân viên rồi đồng bộ lại.</small>}</div></>}{data.period.status!=='Synchronized'&&<div className="inline-alert locked"><div><strong>Chưa đến bước tính lương</strong><p>Trạng thái hiện tại là {data.period.status}. Hãy hoàn tất bước đồng bộ snapshot trước.</p></div></div>}<button className="btn primary" disabled={busy||!canCalculate} onClick={()=>void run()}><Calculator/>{busy?'Đang tính...':buttonLabel}</button></section>}</main>}

export function HrPayrollReviewPage(){
  const navigate=useNavigate(); const {periodId,data,error,load}=usePayrollPeriod(); const [rows,setRows]=useState<PayrollEmployeeRow[]>([]); const [busy,setBusy]=useState(false);
  useEffect(()=>{if(periodId)void hrmApi.payrollEmployees(periodId).then(x=>setRows(x.items)).catch(e=>toast.error(errorText(e)))},[periodId,data]);
  const runPayslip=async(employeeId:string,employeeNumber:string,employeeName:string,action:'print'|'share')=>{try{if(action==='print')await openEmployeePayrollFile(periodId,employeeId);else await shareEmployeePayrollFile(periodId,employeeId,employeeNumber,employeeName);toast.success(action==='print'?`Đã mở phiếu lương ${employeeNumber} để in.`:`Đã chuẩn bị phiếu lương ${employeeNumber} để gửi qua Zalo.`)}catch(e){toast.error(errorText(e))}};
  const printAll=()=>void runPayslipAction(()=>openPayrollFile(periodId,'PDF'),'Đã mở toàn bộ phiếu lương để in.');
  const start=async()=>{if(!data)return;try{setBusy(true);const next=await hrmApi.startPayrollReview(periodId,data.period.version);toast.success('Đã chuyển kỳ sang đối soát.');navigate(`/manage/hr/payroll/periods/${next.period.id}/finalize`)}catch(e){toast.error(errorText(e));await load()}finally{setBusy(false)}};
  const canExport=data?.period.status==='Finalized';
  return <main className="page"><Heading title="Đối soát bảng lương" description="Kiểm tra kết quả từng nhân viên trước khi phát hành phiếu lương."/><PeriodError message={error} retry={()=>void load()}/><section className="card data-card"><div className="card-head"><div><span className="eyebrow">DANH SÁCH PHIẾU LƯƠNG</span><h2>{data?`Tháng ${String(data.period.month).padStart(2,'0')}/${data.period.year} · Revision ${data.period.revision}`:'Đang tải kỳ lương'}</h2><p>Mỗi nhân viên có thể xem chi tiết, in riêng hoặc chuẩn bị gửi qua Zalo sau khi kỳ đã chốt.</p></div>{canExport&&<button className="btn secondary" onClick={printAll}><Printer/>In tất cả phiếu</button>}</div><div className="table-wrap"><table><thead><tr><th>Nhân viên</th><th>Ngày trả/chuẩn</th><th>Tổng thu nhập</th><th>Khấu trừ</th><th>Thực nhận</th><th>Thao tác</th></tr></thead><tbody>{rows.map(r=><tr key={r.id}><td><strong>{r.employeeNumber}</strong><br/><small>{r.employeeName}</small></td><td>{r.payableDays}/{r.standardDays}</td><td>{r.grossAmount===null?'—':money.format(r.grossAmount)}</td><td>{r.deductions===null?'—':money.format(r.deductions)}</td><td><strong>{r.netAmount===null?'—':money.format(r.netAmount)}</strong></td><td><div className="payroll-row-actions"><button className="btn secondary compact" onClick={()=>navigate(`/manage/hr/payroll/periods/${periodId}/employees/${r.employeeId}`)}>Chi tiết</button><button className="btn secondary compact" disabled={!canExport} title={canExport?'Mở phiếu lương để in':'Chỉ in sau khi kỳ đã chốt'} onClick={()=>void runPayslip(r.employeeId,r.employeeNumber,r.employeeName,'print')}><Printer/>In phiếu</button><button className="btn secondary compact" disabled={!canExport} title={canExport?'Tải phiếu và mở Zalo để gửi thủ công':'Chỉ gửi sau khi kỳ đã chốt'} onClick={()=>void runPayslip(r.employeeId,r.employeeNumber,r.employeeName,'share')}><MessageCircle/>Zalo</button></div></td></tr>)}</tbody></table></div>{rows.length===0&&<p className="payroll-table-empty">Chưa có kết quả tính lương.</p>}{data?.period.status==='Calculated'&&<button className="btn primary" disabled={busy} onClick={()=>void start()}><FileCheck2/>{busy?'Đang chuyển...':'Bắt đầu đối soát'}</button>}</section></main>
}
export function HrPayrollFinalizePage() {
  const navigate = useNavigate();
  const { periodId, data, error, load } = usePayrollPeriod();
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [exporting, setExporting] = useState(false);
  const [rows, setRows] = useState<PayrollEmployeeRow[]>([]);
  const [query, setQuery] = useState('');

  useEffect(() => {
    if (periodId && data?.period.status === 'Finalized') {
      void hrmApi
        .payrollEmployees(periodId)
        .then((result) => setRows(result.items))
        .catch((e) => toast.error(errorText(e)));
    }
  }, [periodId, data?.period.status]);

  const action = async (kind: 'finalize' | 'reopen') => {
    if (!data) return;
    try {
      setBusy(true);
      if (kind === 'finalize') await hrmApi.finalizePayroll(periodId, data.period.version, reason);
      else await hrmApi.reopenPayroll(periodId, data.period.version, reason);
      toast.success(kind === 'finalize' ? 'Đã chốt kỳ và phát hành phiếu lương.' : 'Đã tạo revision kỳ lương mới.');
      setReason('');
      await load();
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setBusy(false);
    }
  };

  const exportFile = async (format: 'XLSX' | 'PDF') => {
    try {
      setExporting(true);
      await downloadPayrollFile(periodId, format);
      toast.success(`Đã tải phiếu lương ${format === 'XLSX' ? 'Excel' : 'PDF'}.`);
    } catch (e) {
      toast.error(errorText(e));
    } finally {
      setExporting(false);
    }
  };

  const printAll = () =>
    void runPayslipAction(() => openPayrollFile(periodId, 'PDF'), 'Đã mở toàn bộ phiếu lương để in.');

  const sendZalo = async (row: PayrollEmployeeRow) => {
    try {
      const result = await shareEmployeePayrollFile(
        periodId,
        row.employeeId,
        row.employeeNumber,
        row.employeeName
      );
      toast.success(
        result === 'shared'
          ? `Đã chia sẻ phiếu lương ${row.employeeNumber}.`
          : `Đã chuẩn bị phiếu lương ${row.employeeNumber}; hãy chọn người nhận trong Zalo.`
      );
    } catch (e) {
      toast.error(errorText(e));
    }
  };

  const filteredRows = rows.filter((r) =>
    `${r.employeeNumber} ${r.employeeName}`.toLowerCase().includes(query.toLowerCase())
  );

  return (
    <main className="payroll-page">
      {/* Executive Hero Banner */}
      <section className="payroll-hero-banner">
        <div className="payroll-hero-title-group">
          <div className="payroll-hero-badge">
            <ShieldCheck className="w-3.5 h-3.5" />
            QUẢN LÝ TIỀN LƯƠNG · PAYROLL FINALIZATION &amp; RELEASE
          </div>
          <h1>
            Chốt &amp; Phát Hành Kỳ Lương {data ? `Tháng ${data.period.month}/${data.period.year}` : ''}
          </h1>
          <p>
            Kiểm tra lần cuối kết quả tính lương, đối soát số liệu, xuất báo cáo tổng hợp và phát hành phiếu lương an toàn cho từng nhân viên.
          </p>
        </div>

        <div className="flex items-center gap-2.5 flex-wrap">
          <button
            className="cal-btn secondary text-xs"
            onClick={() => void load()}
            disabled={busy || exporting}
          >
            <RefreshCw className="w-4 h-4 text-slate-600" />
            Làm mới dữ liệu
          </button>
        </div>
      </section>

      <PeriodError message={error} retry={() => void load()} />

      {!data ? (
        <Loading />
      ) : (
        <>
          {/* KPI Stat Ribbon */}
          <section className="payroll-metrics-grid">
            <article className="payroll-metric-card">
              <div className="payroll-metric-icon" style={{ background: '#eff6ff', color: '#2563eb' }}>
                <WalletCards className="w-5 h-5" />
              </div>
              <div className="flex items-center gap-2">
                <StatusBadge status={data.period.status} />
              </div>
              <span className="payroll-metric-label">Trạng thái kỳ lương</span>
              <span className="payroll-metric-sub">
                Revision {data.period.revision} · Token v{data.period.version}
              </span>
            </article>

            <article className="payroll-metric-card">
              <div className="payroll-metric-icon" style={{ background: '#f0fdf4', color: '#16a34a' }}>
                <FileCheck2 className="w-5 h-5" />
              </div>
              <span className="payroll-metric-value">{data.calculations}</span>
              <span className="payroll-metric-label">Phiếu lương đã tính</span>
              <span className="payroll-metric-sub">Nhân viên có dữ liệu trong kỳ</span>
            </article>

            <article className="payroll-metric-card">
              <div
                className="payroll-metric-icon"
                style={{
                  background: data.hardBlockers > 0 ? '#fff1f2' : '#f0fdf4',
                  color: data.hardBlockers > 0 ? '#e11d48' : '#16a34a',
                }}
              >
                <ShieldCheck className="w-5 h-5" />
              </div>
              <span
                className="payroll-metric-value"
                style={{ color: data.hardBlockers > 0 ? '#e11d48' : '#16a34a' }}
              >
                {data.hardBlockers}
              </span>
              <span className="payroll-metric-label">Lỗi chặn cứng (Blockers)</span>
              <span className="payroll-metric-sub">
                {data.hardBlockers > 0 ? 'Cần xử lý trước khi chốt' : 'Không có lỗi chặn'}
              </span>
            </article>

            <article className="payroll-metric-card">
              <div className="payroll-metric-icon" style={{ background: '#fffbeb', color: '#d97706' }}>
                <RefreshCw className="w-5 h-5" />
              </div>
              <span className="payroll-metric-value">{data.warnings}</span>
              <span className="payroll-metric-label">Cảnh báo nghiệp vụ</span>
              <span className="payroll-metric-sub">Số lượng cảnh báo đối soát</span>
            </article>
          </section>

          {/* Core Decision & Guidance Split Grid */}
          <section className="payroll-split-grid">
            {/* Left Card: Core Decision & Actions */}
            <article className="payroll-card">
              <div className="payroll-card-head">
                <div className="payroll-card-title">
                  <span className="text-xs font-bold text-indigo-700 uppercase tracking-wider block">
                    KỲ LƯƠNG THÁNG {data.period.month}/{data.period.year}
                  </span>
                  <h2>Quyết định &amp; Xuất báo cáo</h2>
                  <p>
                    {data.period.status === 'Finalized'
                      ? 'Kỳ lương đã được khóa chính thức. Bạn có thể xuất file hoặc phát hành phiếu.'
                      : 'Kỳ lương đang trong bước đối soát. Nhập lý do để tiến hành chốt và phát hành.'}
                  </p>
                </div>
                <StatusBadge status={data.period.status} />
              </div>

              {/* Status Notice Alert */}
              <div
                className={`p-3.5 rounded-2xl border text-xs font-semibold flex items-center gap-2.5 ${
                  data.period.status === 'Finalized'
                    ? 'bg-emerald-50 border-emerald-200 text-emerald-900'
                    : 'bg-blue-50 border-blue-200 text-blue-900'
                }`}
              >
                {data.period.status === 'Finalized' ? (
                  <FileCheck2 className="w-4 h-4 flex-shrink-0 text-emerald-700" />
                ) : (
                  <LockKeyhole className="w-4 h-4 flex-shrink-0 text-blue-700" />
                )}
                <span>
                  {data.period.status === 'Finalized'
                    ? 'Kỳ lương đã chốt thành công. Dữ liệu bảng lương đã được niêm phong an toàn.'
                    : 'Sau khi chốt kỳ, hệ thống sẽ phát hành chính thức toàn bộ phiếu lương cho nhân viên.'}
                </span>
              </div>

              {/* Reason / Note Textarea */}
              <div className="space-y-1.5">
                <label className="text-xs font-bold text-slate-700 block">
                  {data.period.status === 'Finalized'
                    ? 'Lý do nếu cần mở lại kỳ lương (Reopen)'
                    : 'Lý do / Ghi chú xác nhận chốt kỳ'}{' '}
                  <span className="text-slate-400 font-normal">(ghi vào audit log)</span>
                </label>
                <textarea
                  rows={3}
                  className="w-full p-3 border border-slate-300 rounded-xl bg-slate-50 font-medium text-slate-900 focus:bg-white focus:border-indigo-600 outline-none transition text-xs"
                  value={reason}
                  onChange={(e) => setReason(e.target.value)}
                  placeholder={
                    data.period.status === 'Finalized'
                      ? 'Nhập lý do tạo revision mở lại kỳ lương...'
                      : 'Nhập lý do chốt và ban hành bảng lương...'
                  }
                />
              </div>

              {/* Action Buttons */}
              <div className="pt-2 border-t border-slate-100 flex flex-wrap items-center gap-2.5 justify-end">
                {data.period.status === 'UnderReview' && (
                  <button
                    className="cal-btn primary text-xs"
                    disabled={busy || !reason.trim() || data.hardBlockers > 0}
                    onClick={() => void action('finalize')}
                  >
                    <LockKeyhole className="w-4 h-4" />
                    {busy ? 'Đang chốt...' : 'Chốt và phát hành kỳ lương'}
                  </button>
                )}

                {data.period.status === 'Finalized' && (
                  <>
                    <button
                      className="cal-btn secondary text-xs"
                      disabled={busy || !reason.trim()}
                      onClick={() => void action('reopen')}
                      title="Tạo revision mới để chỉnh sửa nếu có sai sót"
                    >
                      <RefreshCw className="w-4 h-4 text-slate-600" />
                      Mở lại bằng revision mới
                    </button>

                    <button
                      className="cal-btn secondary text-xs"
                      style={{ color: '#047857', borderColor: '#a7f3d0' }}
                      disabled={exporting}
                      onClick={() => void exportFile('XLSX')}
                    >
                      <Download className="w-4 h-4 text-emerald-600" />
                      Xuất Excel (.xlsx)
                    </button>

                    <button
                      className="cal-btn secondary text-xs"
                      style={{ color: '#be123c', borderColor: '#fecdd3' }}
                      disabled={exporting}
                      onClick={() => void exportFile('PDF')}
                    >
                      <Download className="w-4 h-4 text-rose-600" />
                      Xuất PDF (.pdf)
                    </button>

                    <button
                      className="cal-btn primary text-xs"
                      disabled={exporting}
                      onClick={printAll}
                    >
                      <Printer className="w-4 h-4 text-white" />
                      In tất cả phiếu
                    </button>
                  </>
                )}
              </div>
            </article>

            {/* Right Card: Safety & Release Guidance */}
            <aside className="payroll-guidance-card">
              <div>
                <span className="text-[11px] font-bold text-blue-300 uppercase tracking-wider block mb-1">
                  PHÁT HÀNH BẢO MẬT · SECURITY &amp; COMPLIANCE
                </span>
                <h3>Quy Trình Phát Hành Phiếu Lương</h3>
                <p>
                  Mỗi phiếu lương được trích xuất trực tiếp từ bản chụp snapshot đã khóa. Hệ thống tuân thủ nghiêm ngặt tính bảo mật dữ liệu thu nhập cá nhân.
                </p>
              </div>

              <div className="payroll-checklist">
                <div className="payroll-check-item">
                  <ShieldCheck className="w-4 h-4" />
                  <span>Phiếu chỉ được mở tải &amp; chia sẻ sau khi kỳ đã chốt (Finalized).</span>
                </div>
                <div className="payroll-check-item">
                  <MessageCircle className="w-4 h-4" />
                  <span>
                    Gửi riêng từng người qua Zalo: Hệ thống chuẩn bị file PDF đích danh, HR chọn đúng người nhận.
                  </span>
                </div>
                <div className="payroll-check-item">
                  <FileCheck2 className="w-4 h-4" />
                  <span>Toàn bộ hành động mở, in và xuất phiếu đều ghi nhật ký bất biến.</span>
                </div>
              </div>
            </aside>
          </section>

          {/* Employee Dispatch Grid (Visible when Finalized) */}
          {data.period.status === 'Finalized' && (
            <section className="payroll-card">
              <div className="payroll-card-head">
                <div className="payroll-card-title">
                  <span className="text-xs font-bold text-indigo-700 uppercase tracking-wider block">
                    DANH SÁCH PHÁT HÀNH
                  </span>
                  <h2>Gửi phiếu lương từng nhân viên ({rows.length})</h2>
                  <p>Chọn nhân viên bên dưới để tải và gửi phiếu PDF qua Zalo hoặc in riêng.</p>
                </div>

                {/* Search Bar */}
                <div className="leave-search-input">
                  <input
                    value={query}
                    onChange={(e) => setQuery(e.target.value)}
                    placeholder="Tìm theo tên hoặc mã nhân viên..."
                  />
                </div>
              </div>

              {filteredRows.length === 0 ? (
                <div className="text-center py-8 space-y-1">
                  <p className="text-sm font-bold text-slate-700">Không tìm thấy nhân viên phù hợp</p>
                  <p className="text-xs text-slate-500">Thử tìm bằng từ khóa khác.</p>
                </div>
              ) : (
                <div className="payroll-dispatch-grid">
                  {filteredRows.map((row) => (
                    <article className="payroll-dispatch-card" key={row.employeeId}>
                      <div className="payroll-avatar">
                        {row.employeeName.trim().slice(0, 1).toUpperCase()}
                      </div>

                      <div className="payroll-person-info">
                        <strong className="payroll-person-name">
                          {row.employeeNumber} · {row.employeeName}
                        </strong>
                        <div className="payroll-person-meta">
                          <span>
                            {row.payableDays}/{row.standardDays} công · Thực nhận:
                          </span>
                          <strong className="payroll-person-net">
                            {row.netAmount === null ? '—' : money.format(row.netAmount)}
                          </strong>
                        </div>
                      </div>

                      <div className="flex items-center gap-1.5 flex-shrink-0">
                        <button
                          className="cal-btn secondary text-xs h-9 px-2.5"
                          title="Xem chi tiết phiếu lương"
                          onClick={() =>
                            navigate(
                              `/manage/hr/payroll/periods/${periodId}/employees/${row.employeeId}`
                            )
                          }
                        >
                          Chi tiết
                        </button>
                        <button
                          className="btn-zalo"
                          title="Gửi phiếu lương PDF qua Zalo"
                          onClick={() => void sendZalo(row)}
                        >
                          <MessageCircle className="w-3.5 h-3.5" />
                          Gửi Zalo
                        </button>
                      </div>
                    </article>
                  ))}
                </div>
              )}
            </section>
          )}
        </>
      )}
    </main>
  );
}
export function HrPayrollEmployeeDetailPage(){
  const navigate=useNavigate(); const {periodId='',employeeId=''}=useParams(); const [data,setData]=useState<PayrollEmployeeDetail|null>(null); const [periodStatus,setPeriodStatus]=useState(''); const [error,setError]=useState('');
  const load=useCallback(async()=>{if(!periodId||!employeeId)return;try{setError('');const [employee,period]=await Promise.all([hrmApi.payrollEmployee(periodId,employeeId),hrmApi.payrollPeriod(periodId)]);setData(employee);setPeriodStatus(period.period.status)}catch(e){setError(errorText(e))}},[periodId,employeeId]); useEffect(()=>{void load()},[load]);
  const runAction=async(action:'print'|'download'|'share')=>{if(!data)return;try{if(action==='print')await openEmployeePayrollFile(periodId,employeeId);else if(action==='download')await downloadEmployeePayrollFile(periodId,employeeId,'PDF');else await shareEmployeePayrollFile(periodId,employeeId,data.snapshot.employeeNumber,data.snapshot.employeeName);toast.success(action==='print'?`Đã mở phiếu lương ${data.snapshot.employeeNumber} để in.`:action==='download'?`Đã tải phiếu lương ${data.snapshot.employeeNumber}.`:`Đã chuẩn bị phiếu lương ${data.snapshot.employeeNumber} để gửi qua Zalo.`)}catch(e){toast.error(errorText(e))}};
  const canExport=periodStatus==='Finalized';
  return <main className="page"><Heading title="Chi tiết phiếu lương" description="Xem đầy đủ các khoản lương đã tính và in/gửi phiếu cho từng nhân viên."/><PeriodError message={error} retry={()=>void load()}/>{!data?<Loading/>:<><section className="payslip-sheet card"><div className="card-head"><div><span className="eyebrow">PHIẾU LƯƠNG CÁ NHÂN</span><h2>{data.snapshot.employeeNumber} · {data.snapshot.employeeName}</h2><p>{data.snapshot.payableDays}/{data.snapshot.standardDays} ngày trả lương · Kỳ đang ở trạng thái {periodStatus||'đang tải'}</p></div><div className="payroll-export-actions"><button className="btn secondary" onClick={()=>navigate(`/manage/hr/payroll/periods/${periodId}/review`)}><ArrowLeft/>Quay lại</button><button className="btn secondary" disabled={!canExport} title={canExport?'Mở phiếu PDF để in':'Chỉ in sau khi kỳ đã chốt'} onClick={()=>void runAction('print')}><Printer/>In phiếu</button><button className="btn secondary" disabled={!canExport} onClick={()=>void runAction('download')}><Download/>Xuất PDF</button><button className="btn secondary" disabled={!canExport} title={canExport?'Tải phiếu và chia sẻ qua Zalo':'Chỉ gửi sau khi kỳ đã chốt'} onClick={()=>void runAction('share')}><MessageCircle/>Gửi Zalo</button></div></div><div className="table-wrap"><table><thead><tr><th>Mã khoản</th><th>Nội dung</th><th>Loại</th><th>Nguồn</th><th>Nhánh Policy</th><th>Số tiền</th><th>Trace</th></tr></thead><tbody>{data.lineItems.map(item=><tr key={item.id}><td>{item.componentCode}</td><td>{item.displayName}</td><td>{item.category}</td><td>{payrollTraceLabel(item)}</td><td>{item.policyBranchCode ?? '—'}</td><td><strong>{money.format(item.amount)}</strong></td><td>{item.evaluationTraceJson ? <details><summary>Xem</summary><pre className="payroll-trace">{item.evaluationTraceJson}</pre></details> : <span>—</span>}</td></tr>)}</tbody></table></div>{data.calculation&&<div className="request-summary"><div><span>Tổng thu nhập</span><strong>{money.format(data.calculation.grossAmount)}</strong></div><div><span>Khấu trừ</span><strong>{money.format(data.calculation.deductions)}</strong></div><div><span>Thực nhận</span><strong>{money.format(data.calculation.netAmount)}</strong></div></div>}{!canExport&&<div className="inline-alert locked"><div><strong>Phiếu chỉ được in hoặc gửi sau khi chốt kỳ lương</strong><p>Kỳ hiện tại chưa ở trạng thái Finalized.</p></div></div>}</section><PayrollTotalFormula detail={data}/></>}</main>
}
