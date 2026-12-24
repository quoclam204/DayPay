import React from 'react';
import { Stack } from 'expo-router';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { SafeAreaProvider } from 'react-native-safe-area-context';
import { SessionProvider } from '@/lib/session';
import { colors } from '@/ui/theme';
const query = new QueryClient({ defaultOptions: { queries: { staleTime: 10000, retry: 1, refetchOnMount: 'always' } } });
export default function Layout() { return <SafeAreaProvider><QueryClientProvider client={query}><SessionProvider><Stack screenOptions={{ headerStyle: { backgroundColor: colors.canvas }, headerTintColor: colors.ink, headerTitleStyle: { fontWeight: '700' }, contentStyle: { backgroundColor: colors.canvas } }}><Stack.Screen name="index" options={{ headerShown: false }} /><Stack.Screen name="(auth)" options={{ headerShown: false }} /><Stack.Screen name="(user)" options={{ headerShown: false }} /><Stack.Screen name="(admin)" options={{ headerShown: false }} /></Stack></SessionProvider></QueryClientProvider></SafeAreaProvider>; }
