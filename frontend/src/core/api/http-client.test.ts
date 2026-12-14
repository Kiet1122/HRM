import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiProblem, apiRequest, setAccessTokenProvider } from './http-client';
import { apiConfig } from './config';
import { useSessionStore } from '@/app/store/session.store';

afterEach(()=>{
  vi.unstubAllGlobals();
  setAccessTokenProvider(async()=>null);
});

describe('apiRequest',()=>{
  it('adds bearer, JSON and idempotency headers to mutations',async()=>{
    setAccessTokenProvider(async()=> 'test-token');
    useSessionStore.setState({actor:'employee'});
    const fetchMock=vi.fn().mockResolvedValue(new Response(
      JSON.stringify({ok:true}),
      {status:200,headers:{'Content-Type':'application/json'}},
    ));
    vi.stubGlobal('fetch',fetchMock);

    await apiRequest('/test',{method:'POST',body:{name:'Minh'}});

    const request=fetchMock.mock.calls[0][1] as RequestInit;
    const headers=request.headers as Headers;
    if(apiConfig.demoHeaderAuthentication){
      expect(headers.get('X-Demo-Actor')).toBe('Employee');
      expect(headers.get('Authorization')).toBeNull();
    }else{
      expect(headers.get('Authorization')).toBe('Bearer test-token');
    }
    expect(headers.get('Content-Type')).toBe('application/json');
    expect(headers.get('Idempotency-Key')).toBeTruthy();
    expect(request.body).toBe(JSON.stringify({name:'Minh'}));
  });

  it('sends the expected resource version as If-Match',async()=>{
    const fetchMock=vi.fn().mockResolvedValue(new Response(
      JSON.stringify({ok:true}),
      {status:200,headers:{'Content-Type':'application/json'}},
    ));
    vi.stubGlobal('fetch',fetchMock);

    await apiRequest('/test',{method:'PATCH',body:{},version:7});

    const headers=fetchMock.mock.calls[0][1].headers as Headers;
    expect(headers.get('If-Match')).toBe('"7"');
  });

  it('converts problem+json responses into ApiProblem',async()=>{
    vi.stubGlobal('fetch',vi.fn().mockResolvedValue(new Response(
      JSON.stringify({title:'Conflict',detail:'Version is stale'}),
      {status:409,headers:{'Content-Type':'application/problem+json'}},
    )));

    await expect(apiRequest('/test')).rejects.toMatchObject({
      status:409,
      message:'Version is stale',
    } satisfies Partial<ApiProblem>);
  });
});
