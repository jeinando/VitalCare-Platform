#!/usr/bin/env bash
# Writes one SQL file with every module's migrations and the audit log's (ADR-010).
# Each migration is skipped when the database already has it.
# Usage: build-migrations.sh <output.sql>. Needs `dotnet tool restore` and `dotnet restore` first.
set -euo pipefail

output=$(realpath "$1")
cd "$(dirname "$0")/../../backend"
script=$(mktemp)
trap 'rm -f "$script"' EXIT

: > "$output"
for project in src/Modules/*/*.Infrastructure src/Shared/VitalCare.Shared.Infrastructure; do
  if [ -d "$project/Persistence/Migrations" ]; then
    dotnet ef migrations script --idempotent --project "$project" --startup-project "$project" \
      --configuration Release --output "$script"
    # dotnet ef starts the file with a byte order mark, which is invalid in the middle of a file.
    sed '1s/^\xEF\xBB\xBF//' "$script" >> "$output"
  fi
done
