#!/usr/bin/env bash
# Runs the tests with coverage and sends the analysis to SonarQube.
# Needs SONAR_HOST_URL and SONAR_TOKEN.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)

(cd "$root/frontend" && npm ci && npm run coverage)

cd "$root/backend"
rm -rf TestResults
dotnet tool restore
dotnet sonarscanner begin /k:cohort-10-dotnet-20926-ali /n:"Task Management Tool" \
  /d:sonar.host.url="$SONAR_HOST_URL" /d:sonar.token="$SONAR_TOKEN" \
  /d:sonar.projectBaseDir="$root" \
  /d:sonar.exclusions="**/node_modules/**,**/dist/**,**/coverage/**,**/Migrations/**,docs/**" \
  /d:sonar.test.inclusions="**/*.test.js,**/*.test.jsx,frontend/e2e/**" \
  /d:sonar.javascript.lcov.reportPaths="$root/frontend/coverage/lcov.info" \
  /d:sonar.cs.opencover.reportsPaths="$root/backend/TestResults/**/coverage.opencover.xml"
dotnet build TaskManagement.sln --no-incremental
dotnet test TaskManagement.sln --no-build --results-directory TestResults \
  --collect:"XPlat Code Coverage;Format=opencover"
dotnet sonarscanner end /d:sonar.token="$SONAR_TOKEN"
