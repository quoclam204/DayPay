# DayPay backend

ASP.NET Core Web API (.NET 10), EF Core/Npgsql and PostgreSQL. The Web startup now maps the DayPay routes from SRS v1.2: `/api/auth`, `/api/periods`, `/api/admin`. The old Todo/Weather/Identity template endpoints are not mapped. The five DayPay tables are managed by the initial EF Core migration under `src/Infrastructure/DayPay/Migrations`.

## Required configuration

Supply secrets through environment variables or a secret store, never `appsettings.json` or Git:

| Setting | Purpose |
|---|---|
| `ConnectionStrings__DayPayDb` | Npgsql connection string |
| `Jwt__SigningKey` | Random secret of at least 32 UTF-8 bytes |
| `Bootstrap__Username`, `Bootstrap__Password` | Used once when no Admin exists; password follows NFR-08 |
| `Cors__AllowedOrigins__0` (and more indexes) | Exact HTTPS Web origins |
| `Database__AutoMigrate` | Defaults to `false`; set `true` only for a controlled local/test startup |
| `Security__KnownProxies__0` (and more indexes) | Trusted reverse-proxy IPs for HTTPS scheme and per-IP login limits |

The app will refuse to start without a DB connection. On an empty database it also requires bootstrap Admin credentials. Remove bootstrap credentials after the first Admin has been created. A partial unique index permits only one Admin account.

For a controlled migration, provide `DAYPAY_MIGRATION_CONNECTION`, restore the pinned EF Core 10 tool, then apply the migration from this directory:

```powershell
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/Infrastructure/Infrastructure.csproj --startup-project src/Web/Web.csproj --context DayPayDbContext --msbuildprojectextensionspath artifacts/obj/Infrastructure
```

The design-time factory reads `DAYPAY_MIGRATION_CONNECTION`. Do not run the legacy template initializer: it deletes data. The DayPay Web startup does not call it.

## Routes and security

- `/api/auth/login|me|change-password|logout|logout-all`: JWT User 30 days, Admin 12 hours, temporary-password session 15 minutes. Every protected handler checks signature, issuer, audience, role, account status and token_version against DB. Logout on this device is client-side token/cache deletion; logout-all invalidates server tokens.
- `/api/periods`: one Open period per User, attendance PUT/DELETE, server totals, close with expectedVersion, cancel only empty Open period, immutable Closed history. User ownership comes from the validated token; Admin cannot write periods.
- `/api/admin`: Admin-only account creation, listing, approval, lock/unlock, reset, dashboard, read-only period views and append-only audit. Temporary passwords appear only in create/reset responses. All account writes and their audit record share a transaction.
- `/api/auth/facebook/start|callback|complete` and Admin unlink: implemented but `Facebook__Enabled=false` by default. To enable, configure `Facebook__AppId`, `Facebook__AppSecret`, `Facebook__CallbackUrl`, `Facebook__ClientCompleteUrl` and exact `Facebook__AllowedClientRedirects__0`, then test with Meta before release. HTTPS URLs are required. OAuth state and completion codes are one-time and in-memory; a restart requires a new login. Graph API version is configurable with `Facebook__GraphVersion`.

The CORS allowlist is empty until configured. OpenAPI/Scalar are exposed only in Development. API dates are `YYYY-MM-DD` in Asia/Ho_Chi_Minh; money is integral VND.

## Build and tests

```powershell
dotnet build src/Web/Web.csproj
dotnet build src/DbMaintenance/DayPay.Backup.csproj
```

`tests/backend_smoke.py` exercises auth, rate limits, roles, 21 attendance days spanning months, idempotency/concurrency, close/cancel, Admin/audit and logout-all against an isolated local PostgreSQL server at `127.0.0.1:55432`. It expects a trust-authenticated local test cluster with role `daypay_test`; it creates and drops its own uniquely named database. Set `DAYPAY_TEST_PG_BIN` if PostgreSQL CLI tools are not at the Windows default path. This test uses generated ephemeral credentials and never writes them to Git. Live Facebook tests require a configured Meta app and remain a release gate.

## Encrypted backup

`src/DbMaintenance` runs `pg_dump` and encrypts each streamed chunk with AES-256-GCM before writing a `.dpb` file. It retains the newest 14 files in its configured directory. Set `PGHOST`, `PGPORT`, `PGUSER`, `PGDATABASE` and a secure PostgreSQL authentication source, plus `DAYPAY_BACKUP_KEY` (base64 32-byte key) and `DAYPAY_BACKUP_DIRECTORY`. Run `dotnet run --project src/DbMaintenance -- backup` from a daily private scheduler. Keep the encryption key outside Git and separate from the backups.

To test recovery, create an empty database whose name ends `_restore_test`, set `DAYPAY_RESTORE_TEST_DB` to that name, then run `dotnet run --project src/DbMaintenance -- restore-test <encrypted-file>`. The restore command refuses a target that does not end `_restore_test` or equals `PGDATABASE`. Verify the restored business data; repeat before release and quarterly. Choosing a private storage destination and enabling a daily scheduler remain deployment tasks.
