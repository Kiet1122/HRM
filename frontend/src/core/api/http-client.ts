import { useSessionStore } from '@/app/store/session.store';
import { apiConfig } from './config';

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  errors?: Record<string, string[]>;
  code?: string;
  correlationId?: string;
  noDataSaved?: boolean;
}

export class ApiProblem extends Error {
  readonly status: number;
  readonly problem: ProblemDetails;

  constructor(
    status: number,
    problem: ProblemDetails,
  ) {
    super(problem.detail ?? problem.title ?? `HTTP ${status}`);
    this.name = 'ApiProblem';
    this.status = status;
    this.problem = problem;
  }
}

type AccessTokenProvider = () => Promise<string | null>;
let accessTokenProvider: AccessTokenProvider = async () => null;

export const setAccessTokenProvider = (provider: AccessTokenProvider) => {
  accessTokenProvider = provider;
};

const createIdempotencyKey = () => {
  if (typeof globalThis.crypto?.randomUUID === 'function')
    return globalThis.crypto.randomUUID();
  return `lan-${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}-${Math.random().toString(36).slice(2)}`;
};

export interface ApiRequestOptions extends Omit<RequestInit, 'body'> {
  body?: unknown;
  version?: number;
  idempotencyKey?: string;
  timeoutMs?: number;
}

async function fetchWithTimeout(
  url: string,
  options: RequestInit,
  timeoutMs: number,
): Promise<Response> {
  if (options.signal) return fetch(url, options);
  const controller = new AbortController();
  const timeout = globalThis.setTimeout(() => controller.abort(), timeoutMs);
  try {
    return await fetch(url, { ...options, signal: controller.signal });
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError')
      throw new Error('Máy chủ không phản hồi trong thời gian cho phép. Vui lòng thử lại.');
    throw error;
  } finally {
    globalThis.clearTimeout(timeout);
  }
}

export async function apiRequest<T>(
  path: string,
  options: ApiRequestOptions = {},
): Promise<T> {
  const headers = new Headers(options.headers);
  headers.set('Accept', 'application/json');
  if (options.body !== undefined) headers.set('Content-Type', 'application/json');
  if (options.version !== undefined) headers.set('If-Match', `"${options.version}"`);
  if (options.method && options.method !== 'GET' && options.method !== 'HEAD')
    headers.set('Idempotency-Key', options.idempotencyKey ?? createIdempotencyKey());

  const token = useSessionStore.getState().accessToken ?? await accessTokenProvider();
  if (token) headers.set('Authorization', `Bearer ${token}`);

  const response = await fetchWithTimeout(`${apiConfig.baseUrl}${path}`, {
    ...options,
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  }, options.timeoutMs ?? (options.method && options.method !== 'GET' ? 60000 : 20000));
  if (!response.ok) {
    if (response.status === 401) {
      useSessionStore.getState().logout();
    }
    const problem = await response.json().catch(() => ({})) as ProblemDetails;
    throw new ApiProblem(response.status, problem);
  }
  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}

async function authorizedFetch(path: string, options: RequestInit = {}, timeoutMs = 20000) {
  const headers = new Headers(options.headers);
  headers.set('Accept', 'application/json');
  const token = useSessionStore.getState().accessToken ?? await accessTokenProvider();
  if (token) headers.set('Authorization', `Bearer ${token}`);
  const response = await fetchWithTimeout(`${apiConfig.baseUrl}${path}`, { ...options, headers }, timeoutMs);
  if (!response.ok) {
    if (response.status === 401) useSessionStore.getState().logout();
    const problem = await response.json().catch(() => ({})) as ProblemDetails;
    throw new ApiProblem(response.status, problem);
  }
  return response;
}

export async function apiDownload(path: string): Promise<Blob> {
  return (await authorizedFetch(path)).blob();
}

export async function apiDownloadRequest(path: string, options: { method: string; body?: unknown } = { method: 'GET' }): Promise<Blob> {
  const headers = new Headers({ Accept: 'application/octet-stream' });
  if (options.body !== undefined) headers.set('Content-Type', 'application/json');
  headers.set('Idempotency-Key', createIdempotencyKey());
  const token = useSessionStore.getState().accessToken ?? await accessTokenProvider();
  if (token) headers.set('Authorization', `Bearer ${token}`);
  const response = await fetchWithTimeout(`${apiConfig.baseUrl}${path}`, {
    method: options.method,
    headers,
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  }, 60000);
  if (!response.ok) {
    const problem = await response.json().catch(() => ({})) as ProblemDetails;
    throw new ApiProblem(response.status, problem);
  }
  return response.blob();
}

export async function apiUpload<T>(path: string, file: File): Promise<T> {
  const form = new FormData();
  form.append('file', file);
  const response = await authorizedFetch(path, {
    method: 'POST',
    body: form,
    headers: { 'Idempotency-Key': globalThis.crypto?.randomUUID?.() ?? `upload-${Date.now()}` },
  });
  return response.json() as Promise<T>;
}
