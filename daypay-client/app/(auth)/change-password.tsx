import React, { useState } from 'react';
import { router } from 'expo-router';
import { api } from '@/lib/api';
import { useSession } from '@/lib/session';
import { Button, Card, Field, Notice, Screen, useAction } from '@/ui/kit';
export default function ChangePassword() {
  const { me, refreshMe, signOut } = useSession(); const [current, setCurrent] = useState(''); const [next, setNext] = useState(''); const [again, setAgain] = useState(''); const action = useAction();
  const submit = () => void action.run(async () => { if (next !== again) throw new Error('Mật khẩu nhập lại không khớp.'); if (next.length < 8 || next.length > 128) throw new Error('Mật khẩu mới cần 8–128 ký tự.'); await api.changePassword(current, next); await signOut(); router.replace('/(auth)/login'); });
  return <Screen title={me?.mustChangePassword ? 'Đổi mật khẩu tạm' : 'Đổi mật khẩu'} subtitle="Sau khi đổi mật khẩu, hãy đăng nhập lại bằng mật khẩu mới."><Card><Field label="Mật khẩu hiện tại" value={current} onChangeText={setCurrent} secureTextEntry /><Field label="Mật khẩu mới" value={next} onChangeText={setNext} secureTextEntry /><Field label="Nhập lại mật khẩu mới" value={again} onChangeText={setAgain} secureTextEntry /><Notice message={action.error} /><Button title="Đổi mật khẩu" onPress={submit} busy={action.busy} disabled={!current || !next || !again} /></Card><Button title="Đăng xuất" variant="ghost" onPress={() => { void signOut().then(() => router.replace('/')); }} /></Screen>;
}
