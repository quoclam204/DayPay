import React, { useState } from 'react';
import { router } from 'expo-router';
import { Platform } from 'react-native';
import { api } from '@/lib/api';
import { useSession } from '@/lib/session';
import { Body, Button, Card, Confirm, Field, Notice, Screen, useAction } from './kit';
const facebook = process.env.EXPO_PUBLIC_FACEBOOK_ENABLED === 'true' && Platform.OS === 'web';
export function AccountScreen({ admin = false }: { admin?: boolean }) {
  const { me, signOut } = useSession(); const [confirm, setConfirm] = useState(false); const [password, setPassword] = useState(''); const action = useAction();
  const all = () => void action.run(async () => { await signOut(true); setConfirm(false); router.replace('/'); });
  const link = () => void action.run(async () => { const flow = await api.facebookStart('link', password); sessionStorage.setItem('daypay.facebook.proof', flow.sessionProof); window.location.assign(flow.authorizationUrl); });
  return <Screen title="Tài khoản"><Card><Body>Tên: {me?.displayName}</Body><Body>Tên đăng nhập: {me?.username || 'Chưa có'}</Body><Body>Vai trò: {admin ? 'Admin' : 'User'}</Body></Card>{me?.hasPassword ? <Button title="Đổi mật khẩu" variant="secondary" onPress={() => router.push('/(auth)/change-password')} /> : null}{facebook && !admin && me?.hasPassword ? <Card><Body>Liên kết Facebook cần xác thực lại mật khẩu.</Body><Field label="Mật khẩu hiện tại" value={password} onChangeText={setPassword} secureTextEntry /><Button title="Liên kết Facebook" variant="secondary" onPress={link} disabled={!password} busy={action.busy} /></Card> : null}<Card><Button title="Đăng xuất thiết bị này" variant="secondary" onPress={() => { void signOut().then(() => router.replace('/')); }} /><Button title="Đăng xuất mọi thiết bị" variant="danger" onPress={() => setConfirm(true)} /></Card><Notice message={action.error} /><Confirm visible={confirm} title="Đăng xuất mọi thiết bị?" message="Mọi phiên hiện tại sẽ hết hiệu lực. Bạn cần đăng nhập lại trên từng thiết bị." action="Đăng xuất tất cả" danger busy={action.busy} onCancel={() => setConfirm(false)} onConfirm={all} /></Screen>;
}
