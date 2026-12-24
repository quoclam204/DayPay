import React, { useEffect, useState } from 'react';
import { router, useLocalSearchParams } from 'expo-router';
import { Platform } from 'react-native';
import { api } from '@/lib/api';
import { useSession } from '@/lib/session';
import { Button, Card, Loading, Notice, Screen } from '@/ui/kit';
export default function FacebookComplete() {
  const { code } = useLocalSearchParams<{ code?: string }>(); const { acceptToken } = useSession(); const [error, setError] = useState('');
  useEffect(() => { if (Platform.OS !== 'web' || !code) { setError('Thiếu mã xác thực Facebook.'); return; } const proof = sessionStorage.getItem('daypay.facebook.proof'); sessionStorage.removeItem('daypay.facebook.proof'); if (!proof) { setError('Phiên xác thực đã hết hạn.'); return; }
    void (async () => { try { const result = await api.facebookComplete(code, proof); if ('accessToken' in result) { await acceptToken(result); router.replace('/'); } else if ('linked' in result) router.replace('/account'); else if (result.status === 'Pending') router.replace('/(auth)/pending'); else setError('Tài khoản đang bị khóa. Vui lòng liên hệ Admin.'); } catch (e) { setError(e instanceof Error ? e.message : 'Không thể hoàn tất đăng nhập Facebook.'); } })();
  }, [code, acceptToken]);
  return <Screen title="Xác thực Facebook">{error ? <Card><Notice message={error} /><Button title="Về đăng nhập" onPress={() => router.replace('/(auth)/login')} /></Card> : <Loading />}</Screen>;
}
