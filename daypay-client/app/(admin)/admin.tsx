import React, { useCallback } from 'react';
import { router, useFocusEffect } from 'expo-router';
import { useQuery } from '@tanstack/react-query';
import { Text } from 'react-native';
import { api } from '@/lib/api';
import { money } from '@/lib/date';
import { Body, Button, Card, ErrorRetry, Loading, Screen } from '@/ui/kit';
import { colors } from '@/ui/theme';
export default function Admin() { const dashboard = useQuery({ queryKey: ['dashboard'], queryFn: api.dashboard }); useFocusEffect(useCallback(() => { void dashboard.refetch(); }, [])); if (dashboard.isLoading) return <Screen><Loading /></Screen>; const d = dashboard.data; return <Screen title="Tổng quan" subtitle="Số liệu đợt đang mở của tất cả User.">{dashboard.error ? <ErrorRetry message={dashboard.error.message} retry={() => { void dashboard.refetch(); }} /> : d ? <><Card><Body>Tài khoản User</Body><Text style={{ color: colors.ink, fontSize: 32, fontWeight: '800' }}>{d.userCount}</Text><Body>Chờ duyệt: {d.pending} · Hoạt động: {d.active} · Đã khóa: {d.locked}</Body></Card><Card><Body>Đợt đang mở: {d.openPeriods}</Body><Body>Tổng ngày công: {d.totalDays}</Body><Text style={{ color: colors.green, fontSize: 28, fontWeight: '800' }}>{money(d.totalAmount)}</Text></Card></> : null}<Button title="Quản lý User" onPress={() => router.push('/users')} /><Button title="Nhật ký thao tác" variant="secondary" onPress={() => router.push('/audits')} /><Button title="Tài khoản Admin" variant="ghost" onPress={() => router.push('/admin/account')} /></Screen>; }
