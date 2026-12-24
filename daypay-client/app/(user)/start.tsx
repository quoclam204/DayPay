import React, { useState } from 'react';
import { Redirect, router } from 'expo-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { dateVN, money, todayVN } from '@/lib/date';
import { Button, Card, ErrorRetry, Field, Loading, Notice, Screen, useAction } from '@/ui/kit';
export default function Start() {
  const query = useQueryClient(); const current = useQuery({ queryKey: ['current'], queryFn: api.current }); const history = useQuery({ queryKey: ['history'], queryFn: api.history }); const [startDate, setStartDate] = useState(todayVN()); const [rate, setRate] = useState(''); const action = useAction();
  if (current.isLoading || history.isLoading) return <Screen><Loading /></Screen>;
  if (current.data) return <Redirect href="/home" />;
  const last = history.data?.map(p => p.endDate).filter((v): v is string => !!v).sort().at(-1);
  const submit = () => void action.run(async () => { const dailyRate = Number(rate); if (!/^\d{4}-\d{2}-\d{2}$/.test(startDate) || startDate > todayVN() || (last && startDate <= last)) throw new Error(`Ngày bắt đầu phải sau ${dateVN(last)} và không sau hôm nay.`); if (!Number.isSafeInteger(dailyRate) || dailyRate <= 0 || dailyRate > 999999999999) throw new Error('Đơn giá phải là số nguyên dương VND.'); await api.createPeriod(startDate, dailyRate); await query.invalidateQueries({ queryKey: ['current'] }); router.replace('/home'); });
  return <Screen title="Bắt đầu đợt công" subtitle="Nhập ngày bắt đầu và tiền công mỗi ngày. Bạn có thể hủy đợt khi chưa chấm công.">{current.error || history.error ? <ErrorRetry message="Không tải được dữ liệu đợt công." retry={() => { void current.refetch(); void history.refetch(); }} /> : null}<Card>{last ? <Notice kind="info" message={`Đợt gần nhất kết thúc ${dateVN(last)}. Ngày bắt đầu mới phải sau ngày này.`} /> : null}<Field label="Ngày bắt đầu (YYYY-MM-DD)" value={startDate} onChangeText={setStartDate} placeholder="2026-12-24" /><Field label="Tiền công mỗi ngày (VND)" value={rate} onChangeText={setRate} keyboardType="number-pad" placeholder="300000" />{rate && Number(rate) > 0 ? <Notice kind="info" message={money(Number(rate))} /> : null}<Notice message={action.error} /><Button title="Bắt đầu đợt" onPress={submit} busy={action.busy} disabled={!!current.error || !!history.error || !rate} /></Card></Screen>;
}
