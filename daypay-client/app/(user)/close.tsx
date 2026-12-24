import React, { useCallback, useState } from 'react';
import { Redirect, router, useFocusEffect } from 'expo-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '@/lib/api';
import { dateVN, money, todayVN } from '@/lib/date';
import { Body, Button, Card, Confirm, Divider, ErrorRetry, Loading, Notice, Screen, useAction } from '@/ui/kit';
export default function Close() {
  const query = useQueryClient(); const current = useQuery({ queryKey: ['current'], queryFn: api.current }); const period = current.data; const days = useQuery({ queryKey: ['days', period?.id], queryFn: () => api.attendances(period!.id), enabled: !!period }); const [confirm, setConfirm] = useState(false); const action = useAction();
  useFocusEffect(useCallback(() => { void current.refetch(); void days.refetch(); }, []));
  if (current.isLoading || days.isLoading) return <Screen><Loading /></Screen>;
  if (current.error || days.error) return <Screen title="Chốt công"><ErrorRetry message="Không tải được số liệu để chốt." retry={() => { void current.refetch(); void days.refetch(); }} /></Screen>;
  if (!period) return <Redirect href="/history" />;
  const last = [...(days.data || [])].sort().at(-1); const todayMarked = days.data?.includes(todayVN());
  const submit = () => void action.run(async () => { setConfirm(false); try { await api.closePeriod(period.id, period.version); await query.invalidateQueries({ queryKey: ['current'] }); await query.invalidateQueries({ queryKey: ['history'] }); router.replace('/history'); } catch (e) { const fresh = await current.refetch(); if (fresh.isError) throw new Error('Chưa rõ kết quả chốt. Hãy tải lại dữ liệu trước khi thử tiếp.'); if (!fresh.data) { await query.invalidateQueries({ queryKey: ['history'] }); router.replace('/history'); return; } await days.refetch(); if (e instanceof ApiError && e.status === 409) throw new Error('Dữ liệu đã thay đổi. Hãy xem lại số công và tổng tiền trước khi chốt tiếp.'); throw e; } });
  return <Screen title="Chốt công" subtitle="Chỉ chốt sau khi bạn đã nhận đủ tiền cho toàn bộ đợt."><Card><Body>Ngày bắt đầu: {dateVN(period.startDate)}</Body><Body>Ngày công cuối: {dateVN(last)}</Body><Body>Số ngày công: {period.dayCount}</Body><Body>Đơn giá: {money(period.dailyRate)}/ngày</Body><Divider /><Body>Tổng tiền đã nhận: {money(period.totalAmount)}</Body>{!todayMarked ? <Notice kind="info" message="Hôm nay chưa chấm công. Kiểm tra lại trước khi chốt." /> : null}<Notice kind="info" message="Chốt công xác nhận bạn đã nhận đủ tiền. Đợt đã chốt chỉ có thể xem lại." /><Notice message={action.error} /><Button title="Xem lại và chốt công" onPress={() => setConfirm(true)} disabled={!period.dayCount || action.busy} busy={action.busy} /></Card><Confirm visible={confirm} title="Xác nhận đã nhận đủ tiền?" message={`Chốt ${period.dayCount} ngày công, tổng ${money(period.totalAmount)}. Đợt này sẽ chỉ đọc sau khi chốt.`} action="Đã nhận đủ, chốt công" onCancel={() => setConfirm(false)} onConfirm={submit} busy={action.busy} /></Screen>;
}
