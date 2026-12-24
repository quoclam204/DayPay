const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const { chromium } = require('playwright');

const root = path.resolve(__dirname, '.web-smoke-dist');
const build = spawnSync(process.execPath, [path.resolve(__dirname, '../node_modules/expo/bin/cli'), 'export', '--platform', 'web', '--output-dir', root], { cwd: path.resolve(__dirname, '..'), env: { ...process.env, EXPO_PUBLIC_API_URL: 'http://127.0.0.1:4173', EXPO_PUBLIC_FACEBOOK_ENABLED: 'false' }, stdio: 'inherit' });
if (build.status !== 0) process.exit(build.status || 1);
const today = new Intl.DateTimeFormat('en-US', { timeZone: 'Asia/Ho_Chi_Minh', year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date());
const part = type => today.find(item => item.type === type).value;
const date = `${part('year')}-${part('month')}-${part('day')}`;
const period = { id: '11111111-1111-1111-1111-111111111111', startDate: date, endDate: null, dailyRate: 300000, status: 0, dayCount: 0, totalAmount: 0, closedAt: null, version: 0 };
const state = { current: { ...period }, days: [], history: [], users: [] };
const send = (res, status, body) => { res.writeHead(status, { 'Content-Type': 'application/json; charset=utf-8' }); res.end(body === undefined ? '' : JSON.stringify(body)); };
function api(req, res, url) {
  const role = req.headers.authorization === 'Bearer admin-token' ? 1 : req.headers.authorization === 'Bearer user-token' ? 2 : 0;
  if (url.pathname === '/api/auth/login' && req.method === 'POST') { let raw = ''; req.on('data', chunk => { raw += chunk; }); req.on('end', () => { const { username } = JSON.parse(raw); send(res, 200, { accessToken: username === 'admin' ? 'admin-token' : 'user-token', tokenType: 'Bearer', role: username === 'admin' ? 1 : 2, status: 1, mustChangePassword: false }); }); return; }
  if (!role) return send(res, 401, { detail: 'Unauthorized.' });
  if (url.pathname === '/api/auth/me') return send(res, 200, { id: role === 1 ? 'admin-id' : 'user-id', username: role === 1 ? 'admin' : 'user', displayName: role === 1 ? 'Quản trị' : 'Người dùng', role, status: 1, mustChangePassword: false, hasPassword: true });
  if (url.pathname === '/api/periods/current' && role === 2) return send(res, 200, state.current);
  if (url.pathname === '/api/periods' && role === 2) return send(res, 200, state.history);
  if (url.pathname === `/api/periods/${period.id}/attendances` && role === 2) return send(res, 200, state.days);
  if (url.pathname === `/api/periods/${period.id}/attendances/${date}` && role === 2 && req.method === 'PUT') { if (!state.days.includes(date)) { state.days.push(date); state.current.dayCount++; state.current.totalAmount += 300000; state.current.version++; } return send(res, 200, state.current); }
  if (url.pathname === `/api/periods/${period.id}/close` && role === 2 && req.method === 'POST') { const closed = { ...state.current, status: 1, endDate: date, closedAt: new Date().toISOString(), version: state.current.version + 1 }; state.history.unshift(closed); state.current = null; return send(res, 200, closed); }
  if (url.pathname === '/api/admin/dashboard' && role === 1) { res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' }); res.end(`{"userCount":${state.users.length},"pending":0,"active":${state.users.length},"locked":0,"openPeriods":1,"totalDays":1,"totalAmount":9007199254740993}`); return; }
  if (url.pathname === '/api/admin/users' && role === 1 && req.method === 'GET') return send(res, 200, { total: state.users.length, page: 1, pageSize: 20, items: state.users });
  if (url.pathname === '/api/admin/users' && role === 1 && req.method === 'POST') { let raw = ''; req.on('data', chunk => { raw += chunk; }); req.on('end', () => { const data = JSON.parse(raw); const user = { id: '22222222-2222-2222-2222-222222222222', username: data.username, displayName: data.displayName, role: 2, status: 1, hasPassword: true, hasFacebook: false }; state.users.push(user); send(res, 201, { user, temporaryPassword: 'one-time-test-password' }); }); return; }
  send(res, 404, { detail: 'Not found.' });
}
const mime = { '.html': 'text/html', '.js': 'application/javascript', '.json': 'application/json', '.webmanifest': 'application/manifest+json', '.svg': 'image/svg+xml', '.css': 'text/css', '.png': 'image/png' };
const server = http.createServer((req, res) => { const url = new URL(req.url, 'http://127.0.0.1:4173'); if (url.pathname.startsWith('/api/')) return api(req, res, url); const requested = path.resolve(root, `.${decodeURIComponent(url.pathname)}`); const file = requested.startsWith(root + path.sep) && fs.existsSync(requested) && fs.statSync(requested).isFile() ? requested : path.join(root, 'index.html'); res.writeHead(200, { 'Content-Type': `${mime[path.extname(file)] || 'application/octet-stream'}; charset=utf-8` }); fs.createReadStream(file).pipe(res); });
(async () => {
  await new Promise(resolve => server.listen(4173, '127.0.0.1', resolve));
  const browser = await chromium.launch({ executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe', headless: true });
  try {
    const page = await browser.newPage();
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    await page.goto('http://127.0.0.1:4173/');
    await page.getByRole('textbox', { name: 'Tên đăng nhập' }).fill('user');
    await page.getByRole('textbox', { name: 'Mật khẩu' }).fill('password');
    await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
    await page.getByText('Ngày công của tôi').waitFor();
    await page.goto('http://127.0.0.1:4173/admin');
    await page.getByText('Ngày công của tôi').waitFor();
    await page.getByRole('button', { name: 'Chấm công hôm nay' }).click();
    await page.getByText('300.000 đ').first().waitFor();
    await page.getByRole('button', { name: 'Chốt công' }).click();
    await page.getByRole('button', { name: 'Xem lại và chốt công' }).click();
    await page.getByRole('button', { name: 'Đã nhận đủ, chốt công' }).click();
    await page.getByText('Lịch sử đợt công').waitFor();
    await page.goto('http://127.0.0.1:4173/account');
    await page.getByRole('button', { name: 'Đăng xuất thiết bị này' }).click();
    await page.getByRole('textbox', { name: 'Tên đăng nhập' }).fill('admin');
    await page.getByRole('textbox', { name: 'Mật khẩu' }).fill('password');
    await page.getByRole('button', { name: 'Đăng nhập', exact: true }).click();
    await page.getByText('Tổng quan').waitFor();
    await page.getByText('9.007.199.254.740.993 đ').waitFor();
    await page.getByRole('button', { name: 'Quản lý User' }).click();
    await page.getByRole('button', { name: 'Tạo User' }).click();
    await page.getByRole('textbox', { name: 'Tên hiển thị' }).fill('Lan');
    await page.getByRole('textbox', { name: 'Tên đăng nhập' }).last().fill('lan');
    await page.getByRole('button', { name: 'Tạo và sinh mật khẩu tạm' }).click();
    await page.getByText('one-time-test-password').waitFor();
    const mobile = await browser.newPage({ viewport: { width: 390, height: 844 } });
    await mobile.goto('http://127.0.0.1:4173/');
    await mobile.getByRole('button', { name: 'Đăng nhập', exact: true }).waitFor();
    const overflow = await mobile.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
    if (overflow) throw new Error('Login page overflows a 390px mobile viewport.');
    if (errors.length) throw new Error(`Browser errors: ${errors.join('; ')}`);
    console.log('PASS: User login, route guard, attendance, close, logout; Admin login and create User; mobile login layout.');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; }).finally(() => { server.close(); if (root !== path.resolve(__dirname, '.web-smoke-dist')) throw new Error('Unexpected build path'); fs.rmSync(root, { recursive: true, force: true }); });
