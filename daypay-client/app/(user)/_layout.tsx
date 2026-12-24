import React from 'react';
import { Redirect, Stack } from 'expo-router';
import { useSession } from '@/lib/session';
import { Loading, Screen } from '@/ui/kit';
export default function UserLayout() { const { loading, me } = useSession(); if (loading) return <Screen><Loading /></Screen>; if (!me || me.status !== 1 || me.role !== 2 || me.mustChangePassword) return <Redirect href="/" />; return <Stack screenOptions={{ headerShown: true }}><Stack.Screen name="home" options={{ title: 'DayPay' }} /><Stack.Screen name="start" options={{ title: 'Bắt đầu đợt' }} /><Stack.Screen name="close" options={{ title: 'Chốt công' }} /><Stack.Screen name="history" options={{ title: 'Lịch sử' }} /><Stack.Screen name="period/[id]" options={{ title: 'Chi tiết đợt' }} /><Stack.Screen name="account" options={{ title: 'Tài khoản' }} /></Stack>; }
