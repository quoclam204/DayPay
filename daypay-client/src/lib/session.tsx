import React, { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { Platform } from 'react-native';
import * as SecureStore from 'expo-secure-store';
import { useQueryClient } from '@tanstack/react-query';
import { api, ApiError, configureApi } from './api';
import type { LoginResult, Me } from './types';

const key = 'daypay.session';
async function readToken() { return Platform.OS === 'web' ? localStorage.getItem(key) : SecureStore.getItemAsync(key); }
async function saveToken(value: string | null) {
  if (Platform.OS === 'web') { if (value) localStorage.setItem(key, value); else localStorage.removeItem(key); }
  else if (value) await SecureStore.setItemAsync(key, value); else await SecureStore.deleteItemAsync(key);
}
type Session = { loading: boolean; me: Me | null; token: string | null; startupError: string; signIn: (username: string, password: string) => Promise<void>; acceptToken: (result: LoginResult) => Promise<void>; refreshMe: () => Promise<void>; signOut: (all?: boolean) => Promise<void> };
const Context = createContext<Session | null>(null);
export function SessionProvider({ children }: { children: React.ReactNode }) {
  const query = useQueryClient();
  const [loading, setLoading] = useState(true);
  const [token, setToken] = useState<string | null>(null);
  const [me, setMe] = useState<Me | null>(null);
  const [startupError, setStartupError] = useState('');
  const clear = useCallback(async () => { configureApi(null); setToken(null); setMe(null); query.clear(); await saveToken(null); }, [query]);
  useEffect(() => { let alive = true; (async () => {
    try { const stored = await readToken(); if (stored) { configureApi(stored, () => { void clear(); }); if (alive) setToken(stored); const account = await api.me(); if (alive) setMe(account); } }
    catch (error) { if (error instanceof ApiError && error.status === 0) setStartupError(error.message); else await clear(); }
    finally { if (alive) setLoading(false); }
  })(); return () => { alive = false; }; }, [clear]);
  const acceptToken = useCallback(async (result: LoginResult) => { configureApi(result.accessToken, () => { void clear(); }); await saveToken(result.accessToken); setToken(result.accessToken); try { setMe(await api.me()); query.clear(); } catch (error) { await clear(); throw error; } }, [clear, query]);
  const signIn = useCallback(async (username: string, password: string) => acceptToken(await api.login(username.trim().toLowerCase(), password)), [acceptToken]);
  const refreshMe = useCallback(async () => { const account = await api.me(); setMe(account); setStartupError(''); }, []);
  const signOut = useCallback(async (all = false) => { if (all) await api.logoutAll(); await clear(); }, [clear]);
  const value = useMemo(() => ({ loading, me, token, startupError, signIn, acceptToken, refreshMe, signOut }), [loading, me, token, startupError, signIn, acceptToken, refreshMe, signOut]);
  return <Context.Provider value={value}>{children}</Context.Provider>;
}
export function useSession() { const session = useContext(Context); if (!session) throw new Error('SessionProvider missing'); return session; }
