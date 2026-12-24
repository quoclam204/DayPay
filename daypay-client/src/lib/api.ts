import type { Audit, Dashboard, LoginResult, Me, Page, Period, PeriodDetail, User } from './types';
import { isLosslessNumber, parse } from 'lossless-json';

const base = (process.env.EXPO_PUBLIC_API_URL || '').replace(/\/$/, '');
let token: string | null = null;
let unauthorized: (() => void) | null = null;
export const configureApi = (value: string | null, onUnauthorized?: () => void) => { token = value; if (onUnauthorized) unauthorized = onUnauthorized; };
export class ApiError extends Error { constructor(public status: number, message: string) { super(message); } }
export async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  if (!base) throw new ApiError(0, 'Chưa cấu hình EXPO_PUBLIC_API_URL.');
  let response: Response;
  try {
    response = await fetch(`${base}${path}`, { ...options, headers: { Accept: 'application/json', ...(options.body ? { 'Content-Type': 'application/json' } : {}), ...(token ? { Authorization: `Bearer ${token}` } : {}), ...options.headers } });
  } catch { throw new ApiError(0, 'Không kết nối được máy chủ. Hãy kiểm tra mạng và tải lại dữ liệu.'); }
  if (response.status === 401 && token) unauthorized?.();
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    const detail = typeof body.detail === 'string' ? body.detail : undefined;
    const fallback: Record<number, string> = { 400: 'Dữ liệu chưa hợp lệ.', 401: 'Phiên đã hết hạn. Vui lòng đăng nhập lại.', 403: 'Bạn không có quyền thực hiện thao tác này.', 404: 'Không tìm thấy dữ liệu.', 409: 'Dữ liệu đã thay đổi. Hãy tải lại và kiểm tra.', 429: 'Thử quá nhiều lần. Vui lòng đợi rồi thử lại.' };
    throw new ApiError(response.status, fallback[response.status] || detail || 'Máy chủ gặp lỗi. Vui lòng thử lại.');
  }
  if (response.status === 204) return undefined as T;
  const body = await response.text();
  return parse(body, (key, value) => {
    if (!isLosslessNumber(value)) return value;
    return key === 'totalAmount' || key === 'dailyRate' ? value.toString() : value.valueOf();
  }) as T;
}
const json = (body: object) => JSON.stringify(body);
export const api = {
  login: (username: string, password: string) => request<LoginResult>('/api/auth/login', { method: 'POST', body: json({ username, password }) }),
  me: () => request<Me>('/api/auth/me'),
  changePassword: (currentPassword: string, newPassword: string) => request<void>('/api/auth/change-password', { method: 'POST', body: json({ currentPassword, newPassword }) }),
  logoutAll: () => request<void>('/api/auth/logout-all', { method: 'POST' }),
  current: () => request<Period | null>('/api/periods/current'),
  history: () => request<Period[]>('/api/periods?status=closed'),
  period: (id: string) => request<Period>(`/api/periods/${id}`),
  attendances: (id: string, from?: string, to?: string) => request<string[]>(`/api/periods/${id}/attendances${from && to ? `?from=${from}&to=${to}` : ''}`),
  createPeriod: (startDate: string, dailyRate: number) => request<Period>('/api/periods', { method: 'POST', body: json({ startDate, dailyRate }) }),
  setAttendance: (id: string, date: string, add: boolean) => request<Period>(`/api/periods/${id}/attendances/${date}`, { method: add ? 'PUT' : 'DELETE' }),
  cancelPeriod: (id: string) => request<void>(`/api/periods/${id}`, { method: 'DELETE' }),
  closePeriod: (id: string, expectedVersion: number) => request<Period>(`/api/periods/${id}/close`, { method: 'POST', body: json({ expectedVersion }) }),
  dashboard: () => request<Dashboard>('/api/admin/dashboard'),
  users: (search: string, status: string, page: number) => request<Page<User>>(`/api/admin/users?search=${encodeURIComponent(search)}${status ? `&status=${status}` : ''}&page=${page}&pageSize=20`),
  user: (id: string) => request<User>(`/api/admin/users/${id}`),
  createUser: (displayName: string, username: string) => request<{ user: User; temporaryPassword: string }>('/api/admin/users', { method: 'POST', body: json({ displayName, username }) }),
  userAction: (id: string, action: 'approve' | 'lock' | 'unlock') => request<User>(`/api/admin/users/${id}/${action}`, { method: 'POST' }),
  resetPassword: (id: string, username?: string) => request<{ user: User; temporaryPassword: string }>(`/api/admin/users/${id}/reset-password`, { method: 'POST', body: json({ username: username || null, temporaryPassword: null }) }),
  unlinkFacebook: (id: string) => request<void>(`/api/admin/users/${id}/unlink-facebook`, { method: 'POST' }),
  userPeriods: (id: string) => request<Period[]>(`/api/admin/users/${id}/periods`),
  userPeriod: (id: string, periodId: string) => request<PeriodDetail>(`/api/admin/users/${id}/periods/${periodId}`),
  audits: (page: number, userId?: string) => request<Page<Audit>>(`/api/admin/audit-logs?page=${page}&pageSize=20${userId ? `&userId=${userId}` : ''}`),
  facebookStart: (mode: 'login' | 'link', password?: string) => request<{ authorizationUrl: string; sessionProof: string }>('/api/auth/facebook/start', { method: 'POST', body: json({ mode, password: password || null }) }),
  facebookComplete: (code: string, sessionProof: string) => request<LoginResult | { status: 'Pending' | 'Locked' } | { linked: true; userId: string }>('/api/auth/facebook/complete', { method: 'POST', body: json({ code, sessionProof }) })
};
