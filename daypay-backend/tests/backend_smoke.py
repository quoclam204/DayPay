"""Local DayPay API smoke test. Uses an isolated PostgreSQL server on port 55432."""
import json
from datetime import date, timedelta
from concurrent.futures import ThreadPoolExecutor
import os
import secrets
import subprocess
import time
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASE = "http://127.0.0.1:55433"
ADMIN = "bootstrap-admin"
ADMIN_PASSWORD = secrets.token_urlsafe(24)
KEY = secrets.token_urlsafe(48)
DB = "daypay_smoke_" + secrets.token_hex(4)
PG_BIN = Path(os.environ.get("DAYPAY_TEST_PG_BIN", r"C:\Program Files\PostgreSQL\17\bin"))
subprocess.run([str(PG_BIN / "createdb.exe"), "-h", "127.0.0.1", "-p", "55432", "-U", "daypay_test", DB], check=True)


def request(method, path, body=None, token=None, expected=200):
    data = None if body is None else json.dumps(body).encode()
    headers = {"Content-Type": "application/json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    req = urllib.request.Request(BASE + path, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=5) as response:
            status = response.status
            payload = response.read()
    except urllib.error.HTTPError as error:
        status = error.code
        payload = error.read()
    if status != expected:
        raise AssertionError(f"{method} {path}: expected {expected}, got {status}: {payload[:500]!r}")
    return json.loads(payload) if payload else None


env = os.environ.copy()
env.update({
    "ConnectionStrings__DayPayDb": "Host=127.0.0.1;Port=55432;Database=" + DB + ";Username=daypay_test",
    "Jwt__SigningKey": KEY,
    "Database__AutoMigrate": "true",
    "Bootstrap__Username": ADMIN,
    "Bootstrap__Password": ADMIN_PASSWORD,
    "ASPNETCORE_URLS": BASE,
    "ASPNETCORE_ENVIRONMENT": "Development",
})
log_file = open(ROOT / ".tmp-api.log", "w+", encoding="utf-8")
app = subprocess.Popen(
    ["dotnet", str(ROOT / "artifacts/bin/Web/debug/DayPay.Web.dll")],
    cwd=ROOT,
    env=env,
    stdout=log_file,
    stderr=subprocess.STDOUT,
    text=True,
)
try:
    ready = False
    for _ in range(60):
        if app.poll() is not None:
            log_file.flush(); raise RuntimeError("API exited during startup: " + (ROOT / ".tmp-api.log").read_text(encoding="utf-8")[-3000:])
        try:
            request("POST", "/api/auth/login", {"username": ADMIN, "password": ADMIN_PASSWORD})
            ready = True
            break
        except (ConnectionError, urllib.error.URLError):
            time.sleep(0.5)
    if not ready:
        raise RuntimeError("API did not start")
    admin = request("POST", "/api/auth/login", {"username": ADMIN, "password": ADMIN_PASSWORD})["accessToken"]
    for _ in range(5):
        request("POST", "/api/auth/login", {"username": "missing-user", "password": "wrong-password"}, expected=401)
    request("POST", "/api/auth/login", {"username": "missing-user", "password": "wrong-password"}, expected=429)
    request("POST", "/api/auth/facebook/start", {"mode": "login"}, expected=503)
    me = request("GET", "/api/auth/me", token=admin)
    assert me["role"] == 1
    created = request("POST", "/api/admin/users", {"displayName": "Worker", "username": "worker1"}, admin, 201)
    temp = created["temporaryPassword"]
    limited = request("POST", "/api/auth/login", {"username": "worker1", "password": temp})
    assert limited["mustChangePassword"]
    temp_token = limited["accessToken"]
    request("GET", "/api/periods/current", token=temp_token, expected=403)
    new_password = secrets.token_urlsafe(20)
    request("POST", "/api/auth/change-password", {"currentPassword": temp, "newPassword": new_password}, temp_token, 204)
    request("GET", "/api/auth/me", token=temp_token, expected=401)
    user = request("POST", "/api/auth/login", {"username": "worker1", "password": new_password})["accessToken"]
    started = time.perf_counter()
    with ThreadPoolExecutor(max_workers=5) as executor:
        list(executor.map(lambda _: request("GET", "/api/periods/current", token=user), range(5)))
    assert time.perf_counter() - started < 2.0, "Warm API exceeded the SRS two-second target for five concurrent users"
    period = request("POST", "/api/periods", {"startDate": "2026-11-15", "dailyRate": 300000}, user, 201)
    pid = period["id"]
    request("POST", "/api/periods", {"startDate": "2026-11-15", "dailyRate": 300000}, user, 409)
    first = request("PUT", f"/api/periods/{pid}/attendances/2026-11-15", token=user)
    second = request("PUT", f"/api/periods/{pid}/attendances/2026-11-15", token=user)
    assert first["dayCount"] == second["dayCount"] == 1
    assert first["totalAmount"] == second["totalAmount"] == 300000
    assert first["version"] == second["version"]
    latest = second
    for offset in range(1, 21):
        work_day = (date(2026, 11, 15) + timedelta(days=offset)).isoformat()
        latest = request("PUT", f"/api/periods/{pid}/attendances/{work_day}", token=user)
    assert latest["dayCount"] == 21 and latest["totalAmount"] == 6300000
    request("PUT", f"/api/periods/{pid}/attendances/2026-11-14", token=user, expected=400)
    request("PUT", f"/api/periods/{pid}/attendances/2099-01-01", token=user, expected=400)
    request("POST", "/api/periods", {"startDate": "2026-11-15", "dailyRate": 300000}, admin, 403)
    request("POST", f"/api/periods/{pid}/close", {"expectedVersion": 0}, user, 409)
    closed = request("POST", f"/api/periods/{pid}/close", {"expectedVersion": latest["version"]}, user)
    assert closed["status"] == 1 and closed["endDate"] == "2026-12-05" and closed["dayCount"] == 21 and closed["totalAmount"] == 6300000
    request("PUT", f"/api/periods/{pid}/attendances/2026-12-02", token=user, expected=409)
    admin_period = request("GET", f"/api/admin/users/{created['user']['id']}/periods/{pid}", token=admin)
    assert admin_period["period"]["totalAmount"] == 6300000
    request("GET", "/api/admin/dashboard", token=user, expected=403)
    logs = request("GET", "/api/admin/audit-logs", token=admin)
    assert logs["total"] == 1
    duplicate = {"displayName": "Duplicate", "username": "worker1"}
    request("POST", "/api/admin/users", duplicate, admin, 409)
    empty = request("POST", "/api/periods", {"startDate": "2026-12-06", "dailyRate": 200000}, user, 201)
    request("DELETE", f"/api/periods/{empty['id']}", token=user, expected=204)
    again = request("POST", "/api/periods", {"startDate": "2026-12-06", "dailyRate": 200000}, user, 201)
    with ThreadPoolExecutor(max_workers=2) as executor:
        concurrent = list(executor.map(lambda _: request("PUT", f"/api/periods/{again['id']}/attendances/2026-12-06", token=user), range(2)))
    assert all(item["dayCount"] == 1 for item in concurrent)
    def conflict_outcome(action):
        try:
            action()
            return 200
        except AssertionError as exc:
            if "got 409" in str(exc):
                return 409
            raise
    current_version = concurrent[-1]["version"]
    with ThreadPoolExecutor(max_workers=2) as executor:
        close_future = executor.submit(conflict_outcome, lambda: request("POST", f"/api/periods/{again['id']}/close", {"expectedVersion": current_version}, user))
        put_future = executor.submit(conflict_outcome, lambda: request("PUT", f"/api/periods/{again['id']}/attendances/2026-12-07", token=user))
        outcomes = sorted([close_future.result(), put_future.result()])
    assert outcomes == [200, 409], outcomes
    raced = request("GET", f"/api/periods/{again['id']}", token=user)
    assert (raced["status"], raced["dayCount"]) in [(1, 1), (0, 2)]
    second_user = request("POST", "/api/admin/users", {"displayName": "Other", "username": "worker2"}, admin, 201)
    second_temp = request("POST", "/api/auth/login", {"username": "worker2", "password": second_user["temporaryPassword"]})["accessToken"]
    second_password = secrets.token_urlsafe(20)
    request("POST", "/api/auth/change-password", {"currentPassword": second_user["temporaryPassword"], "newPassword": second_password}, second_temp, 204)
    other_token = request("POST", "/api/auth/login", {"username": "worker2", "password": second_password})["accessToken"]
    request("GET", f"/api/periods/{pid}", token=other_token, expected=404)
    request("DELETE", f"/api/periods/{again['id']}", token=user, expected=409)
    uid = created["user"]["id"]
    request("POST", f"/api/admin/users/{uid}/lock", token=admin)
    request("GET", "/api/auth/me", token=user, expected=401)
    request("POST", f"/api/admin/users/{uid}/unlock", token=admin)
    user = request("POST", "/api/auth/login", {"username": "worker1", "password": new_password})["accessToken"]
    started = time.perf_counter()
    with ThreadPoolExecutor(max_workers=5) as executor:
        list(executor.map(lambda _: request("GET", "/api/periods/current", token=user), range(5)))
    assert time.perf_counter() - started < 2.0, "Warm API exceeded the SRS two-second target for five concurrent users"
    request("POST", f"/api/admin/users/{me['id']}/lock", token=admin, expected=403)
    logs = request("GET", "/api/admin/audit-logs", token=admin)
    assert logs["total"] == 4
    reset = request("POST", f"/api/admin/users/{second_user['user']['id']}/reset-password", {}, admin)
    request("GET", "/api/auth/me", token=other_token, expected=401)
    reset_login = request("POST", "/api/auth/login", {"username": "worker2", "password": reset["temporaryPassword"]})
    assert reset_login["mustChangePassword"]
    user_list = request("GET", "/api/admin/users", token=admin)
    assert "passwordHash" not in json.dumps(user_list) and "tokenVersion" not in json.dumps(user_list)
    request("POST", "/api/auth/logout-all", token=user, expected=204)
    request("GET", "/api/auth/me", token=user, expected=401)
    print("PASS: auth/rate limit/reset, roles/ownership, 21 cross-month days, concurrent idempotency, close/cancel, Admin/audit, logout-all, Facebook disabled")
finally:
    app.terminate()
    try:
        app.wait(timeout=5)
    except subprocess.TimeoutExpired:
        app.kill()
        app.wait()
    log_file.close()
    subprocess.run([str(PG_BIN / "dropdb.exe"), "-h", "127.0.0.1", "-p", "55432", "-U", "daypay_test", "--if-exists", "--force", DB], check=True)

