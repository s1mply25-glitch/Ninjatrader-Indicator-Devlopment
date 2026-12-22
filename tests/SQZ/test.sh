#!/bin/sh
set -eu
cd "$(dirname "$0")/../.."
d=$(mktemp -d)
trap 'rm -f "$d/test.exe" "$d/bars.csv" "$d/default.csv" "$d/alternate.csv"; rmdir "$d"' EXIT
"${MCS:-mcs}" -out:"$d/test.exe" src/Core/ArtemisEngine.cs src/Core/ArtemisFeed.cs tests/SQZ/EngineTests.cs
python3 tests/SQZ/parity.py generate "$d/bars.csv"
"${MONO:-mono}" "$d/test.exe" "$d/bars.csv" "$d/default.csv" "$d/alternate.csv"
python3 tests/SQZ/parity.py check "$d/bars.csv" "$d/default.csv" "$d/alternate.csv"
