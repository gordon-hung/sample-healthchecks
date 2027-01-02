# sample-healthchecks

[![Build & Test](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/build.yml/badge.svg)](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/build.yml) [![Ask DeepWiki](https://img.shields.io/badge/Ask-DeepWiki-blue)](https://deepwiki.com/gordon-hung/sample-healthchecks) [![codecov](https://codecov.io/github/gordon-hung/sample-healthchecks/graph/badge.svg)](https://codecov.io/github/gordon-hung/sample-healthchecks) [![Quality gate status](https://sonarcloud.io/api/project_badges/measure?project=gordon-hung_sample-healthchecks&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=gordon-hung_sample-healthchecks) [![OSV-Scanner](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/osv-scanner.yml/badge.svg)](https://github.com/gordon-hung/sample-healthchecks/actions/workflows/osv-scanner.yml)

[English](README.md) | **繁體中文**

回報自身與相依服務健康狀態的 ASP.NET Core Web API，使用 [AspNetCore.Diagnostics.HealthChecks](https://github.com/Xabaril/AspNetCore.Diagnostics.HealthChecks) 建置，並提供儀表板顯示目前狀態與近期紀錄。

## 健康檢查

| 檢查 | 檢查內容 | 失敗時 |
|---|---|---|
| `healthcheck-example-memory` | 應用程式配置的 managed 記憶體不超過 500 MB | `Unhealthy` |
| `healthcheck-example-postgres` | PostgreSQL 能回應查詢 | `Unhealthy` |
| `healthcheck-example-redis` | Redis 能回應 ping | `Unhealthy` |
| `healthcheck-example-mongodb` | MongoDB 在 5 秒內回應 | `Unhealthy` |
| `healthcheck-example-external-url` | `ExternalUrl` 設定的網站在 5 秒內回應 | `Degraded`：該網站不在應用程式控制範圍內 |

`/health` 在 `Healthy` 與 `Degraded` 時回傳 `200`，`Unhealthy` 時回傳 `503`。

## 端點

| 路徑 | 說明 |
|---|---|
| `/health` | 所有檢查的結果（JSON） |
| `/healthui` | 儀表板，每 5 秒更新 |
| `/api/info` | 主機、環境、版本與用戶端位址 |
| `/swagger` | API 文件（僅 Development） |

## 快速開始

需求：[.NET 11 SDK](https://dotnet.microsoft.com/download) 與 Docker。

1. 設定本機密碼。`.env` 已被 git 忽略；請只使用英文字母與數字。

   ```bash
   cp .env.example .env
   ```

2. 啟動 PostgreSQL、MongoDB 與 Redis（`5432`、`27017`、`6379` 連接埠須未被佔用）。

   ```bash
   docker compose up -d
   ```

3. 透過 [user secrets](https://learn.microsoft.com/zh-tw/aspnet/core/security/app-secrets) 將相同的密碼提供給應用程式，這些內容儲存在儲存庫之外。

   ```bash
   cd src/SampleHealthChecks.WebApi
   dotnet user-secrets set "ConnectionStrings:postgres" "Server=localhost;Database=root;User Id=root;Password=<POSTGRES_PASSWORD>"
   dotnet user-secrets set "ConnectionStrings:mongodb" "mongodb://root:<MONGO_PASSWORD>@localhost:27017/?authSource=admin"
   dotnet user-secrets set "ConnectionStrings:redis" "localhost,password=<REDIS_PASSWORD>,abortConnect=false,connectTimeout=3000"
   ```

4. 執行應用程式並開啟 `https://localhost:5001/healthui`。停掉任一容器即可看到對應的檢查失敗。

   ```bash
   dotnet run --launch-profile SampleHealthChecks.WebApi
   ```

沒有設定密碼時應用程式仍可啟動，三個資料庫檢查會回報 `Unhealthy`。

## 測試

```bash
dotnet test
```

執行測試不需要資料庫或網路：應用程式在記憶體內執行，資料庫檢查使用替身，外部網站則使用 stub。

## 給 AI agent

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
