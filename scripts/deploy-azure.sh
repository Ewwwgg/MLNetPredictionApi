#!/usr/bin/env bash
set -Eeuo pipefail
fail() { printf 'ERROR: %s\n' "$*" >&2; exit 1; }

[[ $# == 3 ]] || fail "Usage: $0 <subscription-id> <resource-group> <existing-web-app>"
[[ ${ALLOW_EOL_DOTNET8:-} == 1 ]] || fail ".NET 8 is out of support. Set ALLOW_EOL_DOTNET8=1 only for a short-lived classroom demo."
for tool in az dotnet zip unzip curl jq; do
  command -v "$tool" >/dev/null || fail "Missing dependency: $tool"
done

subscription=$1
group=$2
app=$3
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

plan_id="$(az webapp show --subscription "$subscription" -g "$group" -n "$app" --query serverFarmId -o tsv)"
[[ -n $plan_id ]] || fail 'Unable to identify the existing App Service plan.'
sku="$(az appservice plan show --ids "$plan_id" --query sku.name -o tsv)"
[[ $sku == F1 ]] || fail "Only Free F1 is permitted; actual plan SKU: ${sku:-unknown}"
linux="$(az appservice plan show --ids "$plan_id" --query reserved -o tsv)"
[[ $linux == true ]] || fail 'The App Service plan must be Linux.'
runtime="$(az webapp config show --subscription "$subscription" -g "$group" -n "$app" --query linuxFxVersion -o tsv)"
[[ $runtime == 'DOTNETCORE|8.0' ]] || fail "Expected App Service .NET 8 runtime; actual runtime: ${runtime:-unknown}"
host="$(az webapp show --subscription "$subscription" -g "$group" -n "$app" --query defaultHostName -o tsv)"
[[ $host =~ ^[a-zA-Z0-9][a-zA-Z0-9.-]+$ ]] || fail 'Unexpected Azure hostname.'

work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT
dotnet publish "$root/src/MLNetPrediction.Api/MLNetPrediction.Api.csproj" \
  --configuration Release --self-contained false --output "$work/publish"
[[ -s "$work/publish/MLNetPrediction.Api.dll" ]] || fail 'Published application DLL not found.'
if ! find "$work/publish" -type f -name MLModel.zip -size +0c -print -quit | grep -q .; then
  fail 'Trained MLModel.zip is missing from the build output.'
fi
(cd "$work/publish" && zip -q -r "$work/app.zip" .)
unzip -tq "$work/app.zip" >/dev/null

az webapp deploy --subscription "$subscription" -g "$group" -n "$app" \
  --src-path "$work/app.zip" --type zip --only-show-errors --output none

swagger="https://$host/swagger/index.html"
curl -fsS --max-time 20 --retry 6 --retry-delay 5 --retry-all-errors -o /dev/null "$swagger"
printf 'Swagger HTTP OK: %s\n' "$swagger"
prediction="$(curl -fsS --max-time 20 -H 'Content-Type: application/json' \
  --data-binary "@$root/data/example-request.json" "https://$host/predict")"
printf '%s\n' "$prediction" | jq -e '.predictedStrengthMpa | numbers' >/dev/null
printf 'Prediction HTTP OK: https://%s/predict\n' "$host"
printf '%s\n' "$prediction"
