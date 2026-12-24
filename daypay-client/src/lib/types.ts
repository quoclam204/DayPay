export type Me = { id: string; username: string | null; displayName: string; role: 1 | 2; status: 0 | 1 | 2; mustChangePassword: boolean; hasPassword: boolean };
export type LoginResult = { accessToken: string; tokenType: string; role: 1 | 2; status: number; mustChangePassword?: boolean };
export type Period = { id: string; startDate: string; endDate: string | null; dailyRate: string; status: 0 | 1; dayCount: number; totalAmount: string; closedAt: string | null; version: number };
export type User = Me & { statusBeforeLock: number | null; hasFacebook: boolean; createdAt: string; updatedAt: string };
export type Page<T> = { total: number; page: number; pageSize: number; items: T[] };
export type Dashboard = { userCount: number; pending: number; active: number; locked: number; openPeriods: number; totalDays: number; totalAmount: string };
export type Audit = { id: string; actorUserId: string; targetUserId: string; action: string; createdAt: string };
export type PeriodDetail = { period: Period; attendances: string[] };
