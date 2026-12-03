#!/usr/bin/env bash
# Starts the Clean Architecture sample's Web API from its build output and checks that it answers like a real app:
# the health endpoints, the endpoints found by scanning, Result responses, validation, problem responses and the OpenAPI document. Catches
# what the in-memory test server can't: startup, configuration, and the packages working together in the sample.
#
# Usage: .github/scripts/smoke-test-sample.sh [configuration]   (default Release; build the solution first)
# The API listens on SMOKE_TEST_PORT (default 5199), not the launch profile's 5180, so a running sample doesn't clash.
set -euo pipefail

configuration="${1:-Release}"
project_dir="samples/CleanArchitecture/CleanArchitecture.WebApi"
dll="bin/$configuration/net11.0/CleanArchitecture.WebApi.dll"
base_url="http://localhost:${SMOKE_TEST_PORT:-5199}"
work="$(mktemp -d)"
log="$work/api.log"
body="$work/body"

if [ ! -f "$project_dir/$dll" ]; then
  echo "::error::$project_dir/$dll not found. Build the solution in $configuration first."
  exit 1
fi

# Development maps the OpenAPI document. The OTLP export has no collector to reach and fails quietly.
(cd "$project_dir" && ASPNETCORE_ENVIRONMENT=Development exec dotnet "$dll" --urls "$base_url") >"$log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; rm -rf "$work"' EXIT

show_log() {
  echo "--- API log ---"
  cat "$log"
}

# Wait until the API answers, for at most 60 seconds.
for _ in $(seq 1 120); do
  if ! kill -0 "$pid" 2>/dev/null; then
    echo "::error::The sample API exited during startup."
    show_log
    exit 1
  fi
  if curl -s -o /dev/null "$base_url/openapi/v1.json"; then
    break
  fi
  sleep 0.5
done

failures=0

# check <method> <path> <expected status> [json body]
check() {
  local method="$1" path="$2" expected="$3" json="${4:-}"
  local args=(-s -o "$body" -w '%{http_code}' -X "$method")
  if [ -n "$json" ]; then
    args+=(-H 'Content-Type: application/json' --data "$json")
  fi

  local status
  status="$(curl "${args[@]}" "$base_url$path" || true)"
  if [ "$status" = "$expected" ]; then
    echo "ok    $method $path -> $status"
  else
    echo "::error::$method $path returned ${status:-no response}, expected $expected."
    cat "$body" 2>/dev/null || true
    echo
    failures=$((failures + 1))
  fi
}

check GET  "/openapi/v1.json" 200
check GET  "/health" 200
check GET  "/alive" 200
check GET  "/v1/products?take=10" 200
check POST "/v1/products" 200 '{ "name": "Webcam", "price": 79.90 }'
check POST "/v1/products" 400 '{ "name": "", "price": 0 }'
check POST "/v1/products" 409 '{ "name": "Keyboard", "price": 10 }'
check GET  "/v1/products/00000000-0000-0000-0000-000000000001" 404

if [ "$failures" -ne 0 ]; then
  show_log
  exit 1
fi

echo "The sample API answered every request as expected."
