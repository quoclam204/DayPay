import React from 'react';
import { useLocalSearchParams } from 'expo-router';
import { useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { dateVN, money } from '@/lib/date';
import { Body, Card, ErrorRetry, Loading, Screen } from '@/ui/kit';
export default function PeriodDetail() { const { id } = useLocalSearchParams<{ id: string }>(); const period = useQuery({ queryKey: ['period', id], queryFn: () => api.period(id), enabled: !!id }); const days = useQuery({ queryKey: ['period-days', id], queryFn: () => api.attendances(id), enabled: !!id }); if (period.isLoading || days.isLoading) return <Screen><Loading /></Screen>; if (period.error || days.error) return <Screen title="Chi tiết đợt"><ErrorRetry message="Không tải được đợt công." retry={() => { void period.refetch(); void days.refetch(); }} /></Screen>; const p = period.data!; return <Screen title="Chi tiết đợt" subtitle="Đợt đã chốt · Chỉ đọc"><Card><Body>Từ {dateVN(p.startDate)} đến {dateVN(p.endDate)}</Body><Body>{p.dayCount} ngày công</Body><Body>Đơn giá: {money(p.dailyRate)}/ngày</Body><Body>Tổng tiền: {money(p.totalAmount)}</Body></Card><Card><Body>Ngày đã làm</Body>{days.data?.map(d => <Body key={d}>✓ {dateVN(d)}</Body>)}</Card></Screen>; }
