import React from 'react';
import { router } from 'expo-router';
import { Body, Button, Card, Screen } from '@/ui/kit';
export default function Pending() { return <Screen title="Đang chờ duyệt"><Card><Body>Tài khoản Facebook mới cần Admin xác nhận trước khi sử dụng. Vui lòng liên hệ Admin rồi đăng nhập lại.</Body><Button title="Về đăng nhập" onPress={() => router.replace('/(auth)/login')} /></Card></Screen>; }
