import React from 'react';
import { Redirect } from 'expo-router';
import { useSession } from '@/lib/session';
import { ErrorRetry, Loading, Screen } from '@/ui/kit';
export default function Index() { const { loading, me, token, startupError, refreshMe } = useSession(); if (loading) return <Screen><Loading /></Screen>; if (token && startupError) return <Screen title="Chưa kết nối được"><ErrorRetry message={startupError} retry={() => { void refreshMe(); }} /></Screen>; if (!me) return <Redirect href="/(auth)/login" />; if (me.mustChangePassword) return <Redirect href="/(auth)/change-password" />; return <Redirect href={me.role === 1 ? '/admin' : '/home'} />; }
