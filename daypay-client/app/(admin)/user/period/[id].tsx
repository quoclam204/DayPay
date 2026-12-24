import React from 'react';
import { useLocalSearchParams } from 'expo-router';
import { useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { dateVN, money } from '@/lib/date';
import { Body, Card, ErrorRetry, Loading, Screen } from '@/ui/kit';
export default function AdminPeriod() { const { id, userId } = useLocalSearchParams<{ id: string; userId: string }>(); const detail = useQuery({ queryKey: ['admin-period', userId, id], queryFn: () => api.userPeriod(userId, id), enabled: !!id && !!userId }); if (detail.isLoading) return <Screen><Loading /></Screen>; if (detail.error) return <Screen title="Công của User"><ErrorRetry message={detail.error.message} retry={() => { void detail.refetch(); }} /></Screen>; const p = detail.data!.period; return <Screen title="Công của User" subtitle="Thông tin chỉ đọc"><Card><Body>Trạng thái: {p.status === 0 ? 'Đang mở' : 'Đã chốt'}</Body><Body>Ngày bắt đầu: {dateVN(p.startDate)}</Body>{p.endDate ? <Body>Ngày công cuối: {dateVN(p.endDate)}</Body> : null}<Body>Số công: {p.dayCount}</Body><Body>Đơn giá: {money(p.dailyRate)}/ngày</Body><Body>Tổng tiền: {money(p.totalAmount)}</Body></Card><Card><Body>Ngày đã làm</Body>{detail.data!.attendances.length ? detail.data!.attendances.map(d => <Body key={d}>✓ {dateVN(d)}</Body>) : <Body>Chưa có ngày công.</Body>}</Card></Screen>; }
