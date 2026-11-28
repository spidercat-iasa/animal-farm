#!/usr/bin/env bash
# Plays the tester against every fixture and compares the log with the one expected.
#   tools/fixtures.sh              all fixtures
#   tools/fixtures.sh half freeze  only these
#   tools/fixtures.sh --update     rewrite the expected logs from what the tester writes now
# A fixture is a small farm, right or wrong in a known way. Here, in fixtures/stage-N/<name>/, are
# only what it is (about.txt) and the log it must produce (expected.jsonl). Its code is a solution
# to the stage, so it is kept out of this public repository: FARM_FIXTURE_SOURCES names a folder
# with the same layout holding the students' files of each fixture (default: fixtures/ in a
# checkout of the private test repository beside this one).
# This runs checks/replay.sh itself, so the script CI uses is tested too. With FARM_KEEP set to a
# folder, what each run printed is kept there.
cd "$(dirname "$0")/.." || exit 1
export FARM_CENTRAL="$PWD"
sources="${FARM_FIXTURE_SOURCES:-$PWD/../farm-check-test/fixtures}"
if [ ! -d "$sources" ]; then
  echo "There is no folder $sources. Set FARM_FIXTURE_SOURCES to where the fixtures' code is."
  exit 1
fi
export FARM_FIXED_TIMES=1 DOTNET_ROLL_FORWARD=Major DOTNET_NOLOGO=true DOTNET_CLI_TELEMETRY_OPTOUT=1
update=0; only=()
for arg in "$@"; do
  if [ "$arg" = "--update" ]; then update=1; else only+=("$arg"); fi
done
bad=0
for fixture in fixtures/stage-*/*/; do
  name=$(basename "$fixture"); stage=$(basename "$(dirname "$fixture")")
  if [ "${#only[@]}" -gt 0 ] && [[ ! " ${only[*]} " == *" $name "* ]]; then continue; fi
  work=$(mktemp -d)
  mkdir -p "$work/AnimalFarm"
  cp fixtures/project/AnimalFarm.csproj "$work/AnimalFarm/"
  cp -R "given/$stage" "$work/AnimalFarm/given"
  if [ ! -d "$sources/$stage/$name" ]; then
    echo "FAIL  $stage/$name: its code is not in $sources"; bad=1; continue
  fi
  cp "$sources/$stage/$name"/*.cs "$work/AnimalFarm/" 2>/dev/null
  (cd "$work" && FARM_OUT="$work/out" bash "$FARM_CENTRAL/checks/replay.sh") > "$work/console.txt" 2>&1
  log="$work/out/farm-log.jsonl"
  [ -n "$FARM_KEEP" ] && mkdir -p "$FARM_KEEP" && cp "$work/console.txt" "$FARM_KEEP/$stage-$name.txt"
  if [ ! -f "$log" ]; then
    echo "FAIL  $stage/$name: no log was written"; sed 's/^/      /' "$work/console.txt" | tail -15; bad=1
  elif [ "$update" -eq 1 ]; then
    cp "$log" "$fixture/expected.jsonl"; echo "wrote $stage/$name: $(tail -1 "$log")"
  elif diff -q "$log" "$fixture/expected.jsonl" > /dev/null 2>&1; then
    echo "ok    $stage/$name"
  else
    echo "FAIL  $stage/$name: the log differs from expected.jsonl"; diff "$fixture/expected.jsonl" "$log" | head -10; bad=1
  fi
  rm -rf "$work"
done
exit $bad
