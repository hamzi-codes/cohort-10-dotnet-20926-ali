#!/usr/bin/env bash
# Starts the API and walks through sign-up, login and the dashboard. Run from backend/.
set -euo pipefail

base=http://localhost:5014
dotnet run --no-build --project src/TaskManagement.Api &
api=$!
trap 'kill $api' EXIT

for _ in $(seq 30); do
  curl -sf "$base/health" >/dev/null && break
  sleep 2
done

user='{"fullName":"Smoke Test","email":"smoke@example.com","password":"Passw0rd!"}'
curl -sf -H 'Content-Type: application/json' -d "$user" "$base/api/auth/register" >/dev/null
token=$(curl -sf -H 'Content-Type: application/json' -d "$user" "$base/api/auth/login" | jq -r .token)
curl -sf -H "Authorization: Bearer $token" "$base/api/tasks/summary" | jq -e '.total == 0'
