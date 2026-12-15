#!/usr/bin/env bash
# Çekirdek oyun kurallarını Unity açmadan test eder (Mono gerekir: brew install mono).
set -e
cd "$(dirname "$0")/.."
OUT="${TMPDIR:-/tmp}/echoshift_tests.exe"
mcs -nologo -out:"$OUT" Assets/EchoShift/Scripts/Core/*.cs tests/LevelTests.cs
mono "$OUT"
