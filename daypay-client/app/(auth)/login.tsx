import React, { useState } from 'react';
import { Redirect, router } from 'expo-router';
import { Platform, Text, View } from 'react-native';
import { api } from '@/lib/api';
import { useSession } from '@/lib/session';
import { Body, Button, Card, Field, Notice, Screen, useAction } from '@/ui/kit';
import { colors } from '@/ui/theme';
const facebook = process.env.EXPO_PUBLIC_FACEBOOK_ENABLED === 'true' && Platform.OS === 'web';
export default function Login() {
  const { signIn, me } = useSession(); const [username, setUsername] = useState(''); const [password, setPassword] = useState(''); const action = useAction();
  if (me) return <Redirect href="/" />;
  const submit = () => void action.run(async () => { await signIn(username, password); router.replace('/'); });
  const beginFacebook = () => void action.run(async () => { const flow = await api.facebookStart('login'); sessionStorage.setItem('daypay.facebook.proof', flow.sessionProof); window.location.assign(flow.authorizationUrl); });
  return <Screen title="DayPay" subtitle="Ghi ngày công và theo dõi tiền công của bạn."><Card><Text style={{ fontSize: 22, fontWeight: '700', color: colors.ink }}>Đăng nhập</Text><Field label="Tên đăng nhập" value={username} onChangeText={setUsername} autoCapitalize="none" /><Field label="Mật khẩu" value={password} onChangeText={setPassword} secureTextEntry /><Notice message={action.error} /><Button title="Đăng nhập" onPress={submit} busy={action.busy} disabled={!username.trim() || !password} />{facebook ? <Button title="Đăng nhập bằng Facebook" variant="secondary" onPress={beginFacebook} busy={action.busy} /> : null}</Card><Body muted>Tài khoản được cấp bởi người quản trị. Nếu chưa có hoặc không đăng nhập được, hãy liên hệ Admin.</Body></Screen>;
}
