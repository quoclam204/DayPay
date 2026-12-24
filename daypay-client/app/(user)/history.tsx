import React, { useCallback } from 'react';
import { router, useFocusEffect } from 'expo-router';
import { useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { dateVN, money } from '@/lib/date';
import { Body, Button, Card, ErrorRetry, Loading, Screen } from '@/ui/kit';
export default function History() { const history = useQuery({ queryKey: ['history'], queryFn: api.history }); useFocusEffect(useCallback(() => { void history.refetch(); }, [])); if (history.isLoading) return <Screen><Loading /></Screen>; return <Screen title="Lịch sử đợt công" subtitle="Các đợt đã chốt chỉ có thể xem.">{history.error ? <ErrorRetry message={history.error.message} retry={() => { void history.refetch(); }} /> : history.data?.length ? history.data.map(p => <Card key={p.id}><Body>Từ {dateVN(p.startDate)} đến {dateVN(p.endDate)}</Body><Body>{p.dayCount} ngày · {money(p.totalAmount)}</Body><Button title="Xem chi tiết" variant="secondary" onPress={() => router.push({ pathname: '/period/[id]', params: { id: p.id } })} /></Card>) : <Card><Body>Chưa có đợt đã chốt.</Body></Card>}</Screen>; }
