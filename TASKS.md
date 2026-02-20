# FitnessApp — Agent Task List

Instructions for agents:
- Check off tasks as you complete them: change `[ ]` to `[x]`
- Work top-to-bottom within a phase; do not skip phases
- If you stop mid-phase, leave incomplete tasks unchecked so the next agent knows where to resume
- Each task is atomic — one file, one endpoint, one config
- Read the plan at `.claude/plans/cozy-orbiting-puddle.md` for full context on any phase

---

## Phase 1 — Scaffold & Infrastructure ✅ COMPLETE

### .NET Solution
- [x] Run `dotnet new sln -n FitnessApp` inside `src/`
- [x] Run `dotnet new webapi -n FitnessApp.Api` and add to solution
- [x] Run `dotnet new classlib -n FitnessApp.Core` and add to solution
- [x] Run `dotnet new classlib -n FitnessApp.Infrastructure` and add to solution
- [x] Run `dotnet new console -n FitnessApp.Discord` and add to solution
- [x] Add project references: Api → Core, Api → Infrastructure, Infrastructure → Core, Discord → Core
- [x] Add `GET /health` endpoint to `FitnessApp.Api` returning `{ status: "ok" }`
- [x] Add a `Dockerfile` for `FitnessApp.Api`
- [x] Add a `Dockerfile` for `FitnessApp.Discord`

### Frontend
- [x] Run `npm create vite@latest frontend -- --template react-ts` from project root
- [x] Add `tailwindcss` + `postcss` + `autoprefixer` to frontend
- [x] Create `frontend/nginx.conf` that serves static files and proxies `/api/*` to `fitness-api:8080`
- [x] Add a `Dockerfile` for the frontend (build stage + nginx stage)

### Docker Compose
- [x] Create `docker-compose.yml` with services: `fitness-api`, `fitness-frontend`, `fitness-discord`, `postgres`, `redis`, `prometheus`, `grafana`, `cloudflared`
- [x] Add named volumes for: `postgres-data`, `redis-data`, `prometheus-data`, `grafana-data`
- [x] Add health checks to `postgres` (pg_isready), `redis` (redis-cli ping), `fitness-api` (/health)
- [x] Add `depends_on` with `condition: service_healthy` for api, discord, and frontend
- [x] Create `docker-compose.override.yml` with dev port bindings and source volume mounts
- [x] Create `.env.example` documenting: `POSTGRES_*`, `REDIS_*`, `STRAVA_CLIENT_ID`, `STRAVA_CLIENT_SECRET`, `STRAVA_REDIRECT_URI`, `DISCORD_BOT_TOKEN`, `DISCORD_CHANNEL_ID`, `CLOUDFLARE_TUNNEL_TOKEN`

### Kubernetes
- [x] Create `k8s/namespace.yaml` (namespace: `fitness-app`)
- [x] Create `k8s/configmap.yaml` for non-secret app config
- [x] Create `k8s/secrets.yaml.example` as a template (no real values)
- [x] Create `k8s/postgres/statefulset.yaml` + `service.yaml` + `pvc.yaml`
- [x] Create `k8s/redis/statefulset.yaml` + `service.yaml` + `pvc.yaml`
- [x] Create `k8s/api/deployment.yaml` + `service.yaml`
- [x] Create `k8s/frontend/deployment.yaml` + `service.yaml`
- [x] Create `k8s/discord/deployment.yaml`
- [x] Create `k8s/prometheus/deployment.yaml` + `service.yaml` + `pvc.yaml` + `configmap.yaml`
- [x] Create `k8s/grafana/deployment.yaml` + `service.yaml` + `pvc.yaml`
- [x] Create `k8s/cloudflared/deployment.yaml` (uses `cloudflare/cloudflared` image, mounts tunnel token from Secret)
- [x] Create `k8s/ingress.yaml` routing: `/api/*` and `/webhooks/*` → fitness-api, `/*` → fitness-frontend

### Observability Config
- [x] Create `prometheus/prometheus.yml` scraping `fitness-api:8080/metrics` every 15s
- [x] Create `grafana/provisioning/datasources/prometheus.yml` auto-provisioning Prometheus datasource
- [x] Create placeholder `grafana/provisioning/dashboards/fitness.json` (empty dashboard, panels added in Phase 7)

---

## Phase 2 — Data Layer ✅ COMPLETE

### Domain Entities (`FitnessApp.Core/Entities/`)
- [x] Create `User.cs` — Id (Guid), DiscordId (string, nullable, unique), Email, DisplayName, CreatedAt
- [x] Create `StravaToken.cs` — Id, UserId (FK), AccessToken, RefreshToken, ExpiresAt
- [x] Create `Workout.cs` — Id, UserId (FK), Source (enum), Type (enum), StartDate, DurationSeconds, DistanceMeters, ElevationGainMeters, ExternalId, CreatedAt
- [x] Create `ActivityPoint.cs` — Id, WorkoutId (FK), Latitude, Longitude, AltitudeMeters, Timestamp
- [x] Create `WorkoutSource.cs` enum — Strava, AppleHealth, GPX, CSV
- [x] Create `WorkoutType.cs` enum — Run, Ride, Swim, Walk, Hike, Other
- [x] Create `DiscordChannelMapping.cs` — Id, UserId (FK), GuildId (string), ChannelId (string), CreatedAt

### Database (`FitnessApp.Infrastructure/Data/`)
- [x] Install NuGet: `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Design`
- [x] Create `AppDbContext.cs` with DbSets for all entities, configure relationships and indexes
- [x] Create `DesignTimeDbContextFactory.cs` for EF tooling without needing running services
- [x] Register EF Core + Npgsql in `FitnessApp.Api/Program.cs` using connection string from env
- [x] Run `dotnet ef migrations add InitialCreate` to generate the initial migration
- [x] Add migration auto-run on startup: `await db.Database.MigrateAsync()` in `Program.cs`

### Redis (`FitnessApp.Infrastructure/Redis/`)
- [x] Install NuGet: `StackExchange.Redis`
- [x] Create `IRedisService.cs` interface — GetAsync, SetAsync (with TTL), PublishAsync, SubscribeAsync
- [x] Create `RedisService.cs` implementing the interface, wrapping `IConnectionMultiplexer`
- [x] Register `IConnectionMultiplexer` + `IRedisService` as singletons in `Program.cs`

---

## Phase 3 — Strava Integration ✅ COMPLETE

### OAuth Flow (`FitnessApp.Api/Controllers/AuthController.cs`)
- [x] `GET /auth/strava/authorize` — builds Strava OAuth URL and redirects (supports `?discordId=` for account linking)
- [x] `GET /auth/strava/callback` — exchanges code for tokens via Strava API, stores in `StravaToken` table, caches access token in Redis with TTL

### Strava API Client (`FitnessApp.Infrastructure/Strava/`)
- [x] Create `IStravaApiClient.cs` interface — ExchangeCodeAsync, RefreshTokenAsync, GetAthleteAsync, GetActivitiesAsync, GetActivityAsync, GetActivityStreamsAsync
- [x] Create `StravaApiClient.cs` as a typed `HttpClient` with automatic token refresh logic + Redis caching
- [x] Create Strava response models (StravaActivity, StravaAthlete, StravaTokenResponse, StravaWebhookEvent, etc.)
- [x] Register `StravaApiClient` as a typed HttpClient in DI

### Activity Sync (`FitnessApp.Api/Controllers/ActivitiesController.cs`)
- [x] `POST /api/activities/sync` — fetches recent activities from Strava, maps via ActivityTypeMapper, creates Workout + WorkoutSummary + ActivityPoints + HeartRatePoints
- [x] `GET /api/activities` — list workouts with optional category filter and pagination
- [x] `GET /api/activities/{id}` — single workout with summary, activity points, and heart rate points
- [x] Add `PolylineDecoder.cs` in Core to convert encoded polylines to lat/lng lists
- [x] Fetch detailed Strava streams (heartrate, latlng, altitude, time) for richer data

### Webhook (`FitnessApp.Api/Controllers/WebhooksController.cs`)
- [x] `GET /webhooks/strava` — responds to Strava's hub.challenge verification request
- [x] `POST /webhooks/strava` — handles create/delete events, fetches new activity, upserts it, publishes to Redis `new-workout`
- [x] Create `NewWorkoutMessage.cs` DTO with resolved channel targets

### Discord Bot API (`FitnessApp.Api/Controllers/DiscordController.cs`)
- [x] `POST /api/discord/users` — create or get user by Discord ID
- [x] `GET /api/discord/oauth-url` — generate Strava OAuth URL for a Discord user
- [x] `POST /api/discord/channel-mappings` — add a channel mapping
- [x] `GET /api/discord/channel-mappings` — list mappings for a Discord user
- [x] `DELETE /api/discord/channel-mappings/{id}` — remove a mapping
- [x] `DELETE /api/discord/users/{discordId}` — delete user and all data (cascade)

---

## Phase 4 — File Ingestion ✅ COMPLETE

### Import Infrastructure
- [x] Install NuGet: `CsvHelper`
- [x] Create `IImportService.cs` interface with `Task<ImportResult> ImportAsync(Stream fileStream, Guid userId)`
- [x] Create `ImportResult.cs` and `ImportJob.cs` DTOs
- [x] Set up a bounded `Channel<ImportJob>` (capacity 100) in DI
- [x] Create `ImportBackgroundService.cs` (BackgroundService) that reads from the channel, routes to correct parser, publishes notifications
- [x] Register background service and channel in `Program.cs`

### Parsers (`FitnessApp.Infrastructure/Import/`)
- [x] Create `AppleHealthImportService.cs` — parses XML, extracts Workout + WorkoutRoute + HeartRateRecord + WorkoutStatistics, maps via ActivityTypeMapper
- [x] Create `GpxImportService.cs` — parses GPX XML, extracts trkpt → ActivityPoints, calculates distance (Haversine) and elevation gain
- [x] Create `CsvImportService.cs` — flexible column matching (date, type, duration_minutes, distance_km, elevation, calories, avg_hr, max_hr, notes)

### Import Endpoints (`FitnessApp.Api/Controllers/ImportController.cs`)
- [x] `POST /api/import/apple-health` — multipart upload, enqueues job, returns 202 (200MB limit)
- [x] `POST /api/import/gpx` — same pattern (50MB limit)
- [x] `POST /api/import/csv` — same pattern (10MB limit)
- [x] Background service publishes to Redis `new-workout` with resolved channel targets on completion

---

## Phase 5 — Discord Bot ✅ COMPLETE

### Bot Setup (`FitnessApp.Discord/`)
- [x] Install NuGet: `Discord.Net`
- [x] Configure `DiscordSocketClient` in `Program.cs` with bot token from env var (needs GuildMembers + MessageContent intents)
- [x] Add connection + ready event logging
- [x] Set up typed `HttpClient` for calling the fitness-api (`Api__BaseUrl` from env)

### Slash Commands
- [x] Register slash commands on bot ready: `/connect`, `/channels`, `/delete-account`
- [x] `/connect` — calls API to generate Strava OAuth URL for the invoking Discord user, responds with an ephemeral link
- [x] `/channels add` — lets user pick a channel in the current guild, calls `POST /api/discord/channel-mappings` on the API
- [x] `/channels remove` — lists user's mappings in this guild, calls `DELETE /api/discord/channel-mappings/:id` on the API
- [x] `/channels list` — calls `GET /api/discord/channel-mappings` on the API, shows user's active channel mappings
- [x] `/delete-account` — confirmation prompt, then calls `DELETE /api/users/me` on the API (Discord user ID passed as header/query)

### API Endpoints for Discord Bot (`FitnessApp.Api/Controllers/DiscordController.cs`)
- [x] `POST /api/discord/users` — create or get user by Discord ID + username, return userId
- [x] `GET /api/discord/oauth-url?discordId=...` — generate a Strava OAuth URL tied to a Discord user
- [x] `POST /api/discord/channel-mappings` — body: { discordUserId, guildId, channelId } → create mapping
- [x] `GET /api/discord/channel-mappings?discordUserId=...` — list mappings for a Discord user
- [x] `DELETE /api/discord/channel-mappings/:id` — remove a mapping
- [x] `DELETE /api/discord/users/:discordId` — delete user and all their data

### Redis Subscriber
- [x] Inject `IConnectionMultiplexer` (connect to Redis from env)
- [x] Subscribe to Redis `new-workout` channel on bot ready
- [x] On message received, deserialize `NewWorkoutMessage` JSON (includes target channels list)

### Notification
- [x] For each channel target in the message: validate guild exists, bot is member, channel exists, bot has send permission
- [x] Build Discord embed — title: workout type + source, fields: distance, duration, elevation, date
- [x] Send embed to each valid channel, log/skip invalid ones
- [x] Log success/failure per channel

---

## Phase 6 — React Frontend ✅ COMPLETE

### Setup
- [x] Install npm packages: `react-router-dom`, `axios`, `leaflet`, `react-leaflet`, `recharts`, `@types/leaflet`
- [x] Create `src/lib/api.ts` — axios instance with base URL from `VITE_API_URL` env var
- [x] Set up routing in `src/App.tsx` using `react-router-dom` with all routes

### Pages
- [x] Create `src/pages/Dashboard.tsx` — fetch recent workouts, show weekly distance bar chart (recharts), list of workout cards
- [x] Create `src/pages/WorkoutDetail.tsx` — fetch single workout + activity points, render Leaflet map with polyline route
- [x] Create `src/pages/Import.tsx` — file upload forms for each type (Apple Health, GPX, CSV), show success/error feedback
- [x] Create `src/pages/Settings.tsx` — "Connect Strava" button linking to `/auth/strava/authorize`, status indicator, Discord channel mapping management (add/remove channels)
- [x] Create `src/pages/Metrics.tsx` — link or iframe embedding Grafana dashboard

### Components
- [x] Create `src/components/WorkoutCard.tsx` — displays type icon, distance, duration, date
- [x] Create `src/components/WeeklyChart.tsx` — recharts bar chart of daily distance for last 7 days
- [x] Create `src/components/RouteMap.tsx` — react-leaflet map component accepting array of ActivityPoints

---

## Phase 7 — Metrics & Observability ✅ COMPLETE

### API Instrumentation
- [x] Install NuGet: `prometheus-net.AspNetCore`
- [x] Add `UseHttpMetrics()` middleware in `Program.cs`
- [x] Add `MapMetrics()` to expose `GET /metrics` endpoint

### Custom Metrics (`FitnessApp.Infrastructure/Metrics/`)
- [x] Create `AppMetrics.cs` defining static metric instances:
  - `strava_api_calls_total` (Counter)
  - `strava_webhook_events_total` (Counter, label: `event_type`)
  - `workouts_imported_total` (Counter, label: `source`)
  - `discord_messages_sent_total` (Counter)
  - `import_processing_duration_seconds` (Histogram)
- [x] Increment `strava_api_calls_total` in `StravaApiClient`
- [x] Increment `strava_webhook_events_total` in `WebhooksController`
- [x] Increment `workouts_imported_total` in `ImportBackgroundService` (all import sources) and `WebhooksController` (Strava)
- [x] Increment `discord_messages_sent_total` in `ImportBackgroundService` and `WebhooksController` when publishing to Redis

### Grafana Dashboard
- [x] Build Grafana dashboard JSON with panels: HTTP request rate, HTTP error rate, p99 latency, workouts imported by source, Strava API calls, Discord messages sent, import p95 duration
- [x] Save finalized JSON to `grafana/provisioning/dashboards/fitness.json`
- [x] Add `grafana/provisioning/dashboards/dashboards.yaml` provider config so Grafana auto-loads it
- [x] Mirror prometheus configmap in K8s: `k8s/prometheus/configmap.yaml` already has final scrape config
- [x] Add Grafana dashboard ConfigMap to K8s: `k8s/grafana/dashboard-configmap.yaml`

---

## Phase 8 — Polish & Hardening ✅ COMPLETE

### Logging & Error Handling
- [x] Install NuGet: `Serilog.AspNetCore`, `Serilog.Sinks.Console`
- [x] Replace default logging with Serilog in `Program.cs` (JSON console output in Production, human-readable in Development)
- [x] Add global exception handling middleware returning RFC 7807 `ProblemDetails`

### CORS & Security
- [x] Configure CORS in `Program.cs`: allow `Cors:AllowedOrigins` from config in prod, `localhost:5173` as dev fallback
- [x] All secrets come from env vars — no hardcoded values anywhere

### Kubernetes Hardening
- [x] All deployments have `livenessProbe` + `readinessProbe` (HTTP for api/frontend/prometheus/grafana/cloudflared; exec for discord which has no HTTP server)
- [x] All pods have `resources.requests` and `resources.limits`
- [x] Added `imagePullPolicy: Always` to prometheus and grafana (api/frontend/discord/cloudflared already had it)

### Documentation
- [x] Write `README.md` with sections: Prerequisites, First-time Setup (Cloudflare Tunnel, Strava app, Discord bot), Running with Docker Compose, Running with Kubernetes, Environment Variables reference, Key Endpoints, Discord Slash Commands
- [x] `.env.example` covers all variables used across all services
