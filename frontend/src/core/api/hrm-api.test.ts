import { afterEach, describe, expect, it, vi } from 'vitest';
import { hrmApi } from './hrm-api';

const jsonResponse = (body: unknown) => new Response(JSON.stringify(body), {
  status: 200,
  headers: {'Content-Type':'application/json'},
});

afterEach(()=>vi.unstubAllGlobals());

describe('hrmApi adapters',()=>{
  it('encodes the scoped leave status filter',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({items:[],hasMore:false}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.scopedLeaveRequests('ManagerApproved');

    expect(fetchMock.mock.calls[0][0]).toContain(
      '/leave/requests?pageSize=100&status=ManagerApproved',
    );
  });

  it('sends HR decisions with optimistic concurrency',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({
      request:{},
      receipt:{},
    }));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.decideLeave('hr','request-id',4,'Approve','Đủ điều kiện');

    expect(fetchMock.mock.calls[0][0]).toContain(
      '/leave/requests/request-id/hr-decision',
    );
    const options=fetchMock.mock.calls[0][1] as RequestInit;
    expect(options.method).toBe('POST');
    expect((options.headers as Headers).get('If-Match')).toBe('"4"');
    expect(JSON.parse(options.body as string)).toEqual({
      action:'Approve',
      comment:'Đủ điều kiện',
    });
  });

  it('requests attendance only inside the selected date range',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({items:[],hasMore:false}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.scopedAttendance('2026-07-01','2026-07-31');

    expect(fetchMock.mock.calls[0][0]).toContain(
      '/attendance/records?from=2026-07-01&to=2026-07-31&pageSize=100',
    );
  });

  it('submits attendance log processing with the selected record version',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({exception:{},receipt:{}}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.submitAttendanceLogProcessingRequest('record-id',7,{
      requestType:'Thiếu lượt vào hoặc ra',
      explanation:'Tôi đã chấm công nhưng lượt vào chưa được ghi nhận.',
    });

    const options=fetchMock.mock.calls[0][1] as RequestInit;
    expect(options.method).toBe('POST');
    expect((options.headers as Headers).get('If-Match')).toBe('"7"');
    expect(JSON.parse(options.body as string)).toEqual({
      requestType:'Thiếu lượt vào hoặc ra',
      explanation:'Tôi đã chấm công nhưng lượt vào chưa được ghi nhận.',
    });
  });

  it('starts attendance through a verification session',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({id:'session-1'}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.startAttendanceVerification('CheckIn');

    expect(fetchMock.mock.calls[0][0]).toContain('/attendance/me/verification-sessions');
    expect(JSON.parse(fetchMock.mock.calls[0][1].body as string).action).toBe('CheckIn');
  });

  it('updates an employee with a stale-write guard',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({employee:{},receipt:{}}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.updateEmployee('employee-id',8,{
      preferredName:'Minh',
      displayName:'Minh Trần',
      workEmail:'minh@example.test',
      workPhone:null,
      jobTitle:'Kỹ sư',
      employmentType:'FullTime',
      workLocation:'Bangkok',
      employmentStartDate:'2024-08-12',
      employmentStatus:'Active',
    });

    const options=fetchMock.mock.calls[0][1] as RequestInit;
    expect(options.method).toBe('PATCH');
    expect((options.headers as Headers).get('If-Match')).toBe('"8"');
  });

  it('adjusts attendance with reason and record version',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({record:{},receipt:{}}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.adjustAttendance('record-id',3,{
      correctedCheckInAt:'2026-07-24T01:05:00.000Z',
      correctedCheckOutAt:'2026-07-24T10:30:00.000Z',
      reason:'Đối soát dữ liệu',
    });

    const options=fetchMock.mock.calls[0][1] as RequestInit;
    expect((options.headers as Headers).get('If-Match')).toBe('"3"');
    expect(JSON.parse(options.body as string).reason).toBe('Đối soát dữ liệu');
  });

  it('discovers authoritative attendance periods',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({items:[],hasMore:false}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.scopedAttendancePeriods();

    expect(fetchMock.mock.calls[0][0]).toContain(
      '/attendance/periods?pageSize=100',
    );
  });

  it('loads only the current employee leave balances',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(jsonResponse({items:[],hasMore:false}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.ownLeaveBalances();

    expect(fetchMock.mock.calls[0][0]).toContain('/leave/me/balances');
  });

  it('closes and reopens a period using the latest version',async()=>{
    const fetchMock=vi.fn()
      .mockResolvedValueOnce(jsonResponse({period:{},receipt:{}}))
      .mockResolvedValueOnce(jsonResponse({period:{},receipt:{}}));
    vi.stubGlobal('fetch',fetchMock);

    await hrmApi.closeAttendancePeriod('period-id',5);
    await hrmApi.reopenAttendancePeriod('period-id',6,'Bổ sung đối soát');

    const closeHeaders=fetchMock.mock.calls[0][1].headers as Headers;
    const reopenOptions=fetchMock.mock.calls[1][1] as RequestInit;
    expect(closeHeaders.get('If-Match')).toBe('"5"');
    expect((reopenOptions.headers as Headers).get('If-Match')).toBe('"6"');
    expect(JSON.parse(reopenOptions.body as string).reason).toBe('Bổ sung đối soát');
  });
});
