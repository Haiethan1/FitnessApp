# FitnessApp

A self-hosted fitness tracking application. Ingests workout data from Strava, Apple Health, GPX, and CSV, stores it in PostgreSQL, displays it in a React dashboard, sends Discord notifications on new workouts, and exposes a Prometheus + Grafana observability stack.

## Architecture

| Service | Role |
|---|---|
| `fitness-api` | ASP.NET Core 10 Web API — data, OAuth, webhooks, imports |
| `fitness-frontend` | React + Vite SPA served by nginx |
| `fitness-discord` | Discord.Net bot — slash commands + workout notifications |
| `postgres` | Primary data store |
| `redis` | Strava token cache + pub/sub bus (`new-workout` channel) |
| `prometheus` | Metrics scraper |
| `grafana` | Metrics dashboard |
| `cloudflared` | Cloudflare Tunnel — stable public URL for OAuth callbacks |

---

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (includes Docker Compose)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) — for local development
- [Node.js 20+](https://nodejs.org/) — for local frontend development
- A [Cloudflare account](https://cloudflare.com) (free tier is fine)
- A [Strava developer account](https://developers.strava.com)
- A [Discord developer account](https://discord.com/developers/applications)

---

## First-time Setup

### 1. Cloudflare Tunnel

A stable public URL is required so Strava can call your OAuth callback and webhook.

```bash
# Install cloudflared
# macOS: brew install cloudflare/cloudflare/cloudflared
# Windows: winget install Cloudflare.cloudflared
# Linux: see https://developers.cloudflare.com/cloudflare-one/connections/connect-networks/downloads/

# Authenticate (opens browser)
cloudflared tunnel login

# Create a tunnel and note the tunnel ID
cloudflared tunnel create fitness-app

# Add a DNS route (replace <tunnel-id> and <your-domain>)
cloudflared tunnel route dns <tunnel-id> fitness.<your-domain>
```

Copy the tunnel token from the output (or run `cloudflared tunnel token fitness-app`) — this goes in `CLOUDFLARE_TUNNEL_TOKEN`.

Your public URL will be `https://fitness.<your-domain>`.

### 2. Strava App

1. Go to [developers.strava.com](https://developers.strava.com) → **My API Application**
2. Set **Authorization Callback Domain** to your tunnel domain (e.g. `fitness.example.com`)
3. Note your **Client ID** and **Client Secret**
4. Set `STRAVA_REDIRECT_URI` to `https://fitness.<your-domain>/auth/strava/callback`
5. Choose a random string for `STRAVA_WEBHOOK_VERIFY_TOKEN` — you'll use it when registering the webhook

**Register the Strava webhook** (after the app is running):
```bash
curl -X POST https://www.strava.com/api/v3/push_subscriptions \
  -F client_id=<STRAVA_CLIENT_ID> \
  -F client_secret=<STRAVA_CLIENT_SECRET> \
  -F callback_url=https://fitness.<your-domain>/webhooks/strava \
  -F verify_token=<STRAVA_WEBHOOK_VERIFY_TOKEN>
```

### 3. Discord Bot

1. Go to [discord.com/developers/applications](https://discord.com/developers/applications) → **New Application**
2. Under **Bot**: enable **Server Members Intent** and **Message Content Intent**
3. Copy the **Bot Token** → `DISCORD_BOT_TOKEN`
4. Under **OAuth2 → URL Generator**: select scopes `bot` + `applications.commands`, permissions: `Send Messages`, `View Channels`
5. Copy the generated URL and invite the bot to your server

---

## Running with Docker Compose (recommended for dev)

```bash
# 1. Copy and fill in env vars
cp .env.example .env
# Edit .env with your real values

# 2. Start all services
docker compose up --build

# Services:
#   Frontend:   http://localhost:5173
#   API:        http://localhost:8080
#   Grafana:    http://localhost:3000  (admin / your GRAFANA_ADMIN_PASSWORD)
#   Prometheus: http://localhost:9090
#   Redis:      localhost:6379
#   Postgres:   localhost:5432
```

The API auto-runs EF Core migrations on startup, so no manual migration step is needed.

---

## Running with Kubernetes (minikube)

```bash
# 1. Start minikube with ingress
minikube start
minikube addons enable ingress

# 2. Create the namespace
kubectl apply -f k8s/namespace.yaml

# 3. Create secrets from your values
cp k8s/secrets.yaml.example k8s/secrets.yaml
# Edit k8s/secrets.yaml — base64-encode each value:
#   echo -n "your_value" | base64
kubectl apply -f k8s/secrets.yaml

# 4. Apply all manifests
kubectl apply -f k8s/configmap.yaml
kubectl apply -f k8s/postgres/
kubectl apply -f k8s/redis/
kubectl apply -f k8s/api/
kubectl apply -f k8s/frontend/
kubectl apply -f k8s/discord/
kubectl apply -f k8s/prometheus/
kubectl apply -f k8s/grafana/
kubectl apply -f k8s/cloudflared/
kubectl apply -f k8s/ingress.yaml

# 5. Watch pods come up
kubectl get pods -n fitness-app -w

# 6. Access via minikube tunnel (or your Cloudflare Tunnel URL)
minikube tunnel
```

---

## Environment Variables

| Variable | Required | Description |
|---|---|---|
| `POSTGRES_DB` | Yes | PostgreSQL database name |
| `POSTGRES_USER` | Yes | PostgreSQL username |
| `POSTGRES_PASSWORD` | Yes | PostgreSQL password |
| `REDIS_PASSWORD` | Yes | Redis password |
| `ASPNETCORE_ENVIRONMENT` | Yes | `Development` or `Production` |
| `STRAVA_CLIENT_ID` | Yes | Strava OAuth app client ID |
| `STRAVA_CLIENT_SECRET` | Yes | Strava OAuth app client secret |
| `STRAVA_REDIRECT_URI` | Yes | Full callback URL (must match Strava app settings) |
| `STRAVA_WEBHOOK_VERIFY_TOKEN` | Yes | Random token used when subscribing the Strava webhook |
| `DISCORD_BOT_TOKEN` | Yes | Discord bot token |
| `CLOUDFLARE_TUNNEL_TOKEN` | Yes | Cloudflare Tunnel token |
| `GRAFANA_ADMIN_PASSWORD` | Yes | Grafana admin password |
| `Cors__AllowedOrigins__0` | No | Allowed CORS origin (defaults to `http://localhost:5173`) |

All variables are documented in `.env.example`.

---

## Key Endpoints

| Endpoint | Description |
|---|---|
| `GET /health` | Health check |
| `GET /metrics` | Prometheus metrics |
| `GET /auth/strava/authorize` | Start Strava OAuth flow |
| `GET /auth/strava/callback` | Strava OAuth callback |
| `POST /api/activities/sync` | Manually sync from Strava |
| `GET /api/activities` | List workouts (pagination + category filter) |
| `GET /api/activities/:id` | Workout detail with GPS + HR data |
| `POST /api/import/apple-health` | Import Apple Health XML |
| `POST /api/import/gpx` | Import GPX file |
| `POST /api/import/csv` | Import CSV file |
| `GET /webhooks/strava` | Strava webhook verification |
| `POST /webhooks/strava` | Strava webhook events |
| `POST /api/discord/users` | Create or get user by Discord ID |
| `GET /api/discord/oauth-url` | Get Strava OAuth URL for a Discord user |
| `POST /api/discord/channel-mappings` | Add a notification channel |
| `GET /api/discord/channel-mappings` | List notification channels |
| `DELETE /api/discord/channel-mappings/:id` | Remove a notification channel |
| `DELETE /api/discord/users/:discordId` | Delete a user and all their data |

---

## Discord Slash Commands

| Command | Description |
|---|---|
| `/connect` | Get a Strava OAuth link to connect your account |
| `/channels add #channel` | Add a channel to receive workout notifications |
| `/channels remove #channel` | Remove a notification channel |
| `/channels list` | List your active notification channels |
| `/delete-account` | Delete your account and all associated data |
