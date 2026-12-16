#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
for suite in engine conditions net; do
    echo "=== $suite build ==="
    dotnet build "tests/$suite" -c Release -t:Rebuild -v q -nologo
    echo "=== $suite run ==="
    dotnet run --project "tests/$suite" -c Release --no-build
done
