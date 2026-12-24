import React from 'react';
import { Redirect, Stack } from 'expo-router';
import { useSession } from '@/lib/session';
import { Loading, Screen } from '@/ui/kit';
export default function AdminLayout() { const { loading, me } = useSession(); if (loading) return <Screen><Loading /></Screen>; if (!me || me.status !== 1 || me.role !== 1 || me.mustChangePassword) return <Redirect href="/" />; return <Stack><Stack.Screen name="admin" options={{ title: 'Quản trị DayPay' }} /><Stack.Screen name="users" options={{ title: 'Tài khoản User' }} /><Stack.Screen name="user/[id]" options={{ title: 'Chi tiết User' }} /><Stack.Screen name="user/period/[id]" options={{ title: 'Công của User' }} /><Stack.Screen name="audits" options={{ title: 'Nhật ký Admin' }} /><Stack.Screen name="admin/account" options={{ title: 'Tài khoản Admin' }} /></Stack>; }
