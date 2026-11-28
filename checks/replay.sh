#!/usr/bin/env bash
# Check 3: the farm builds, and the stage's scenes are played against it.
# Run from the root of a farm. FARM_CENTRAL points at a checkout of the central repository;
# FARM_OUT is a folder for the log and the summary (default: a temporary one).
central="${FARM_CENTRAL:?FARM_CENTRAL is not set}"
. "$central/checks/lib.sh"
out="${FARM_OUT:-$(mktemp -d)}"
mkdir -p "$out"
summary="${GITHUB_STEP_SUMMARY:-/dev/null}"

stage=$(farm_stage) || { echo "PROBLEM: AnimalFarm/given is not the given folder of any stage."; exit 1; }
if [ ! -d "$central/tester/$stage" ]; then
  echo "PROBLEM: there are no scenes for $stage yet. Tell your teacher."
  exit 1
fi

# The scenes are played on a copy, so the farm itself is left as it was. The tester brings its
# own Main, so yours is left out of the copy, and so is a copy of the tester if you downloaded one.
work="$out/work"
rm -rf "$work"
mkdir -p "$work"
cp -R AnimalFarm "$work/AnimalFarm"
rm -rf "$work/AnimalFarm/bin" "$work/AnimalFarm/obj" "$work/AnimalFarm/farm-tester"
rm -f "$work/AnimalFarm/Program.cs" "$work/AnimalFarm/FarmTester.cs"
mkdir "$work/AnimalFarm/farm-tester"
cp "$central"/tester/core/*.cs "$central/tester/$stage"/*.cs "$central/tester/CiMain.cs" "$work/AnimalFarm/farm-tester/"
project="$work/AnimalFarm/AnimalFarm.csproj"

if ! dotnet build "$project" --nologo -v quiet -clp:NoSummary -p:StartupObject=FarmCiMain > "$out/build.txt" 2>&1; then
  cat "$out/build.txt"
  errors=$(grep -E ': error ' "$out/build.txt" | sed -E -e 's# \[[^]]*\]$##' -e 's#^.*/AnimalFarm/##' | sort -u | head -12)
  {
    echo "## The farm does not build"
    echo
    echo "Nothing can be played until it does. The first errors:"
    echo
    echo '```'
    echo "$errors"
    echo '```'
  } >> "$summary"
  echo
  echo "PROBLEM: the farm does not build. The errors above say what is missing or wrong."
  if echo "$errors" | grep -q '^farm-tester/'; then
    echo "Some of them are inside farm-tester, which is the tester's code and not yours: tell your teacher."
  fi
  exit 1
fi

export FARM_LOG="$out/farm-log.jsonl"
export FARM_SUMMARY="$out/summary.md"
rm -f "$FARM_LOG" "$FARM_SUMMARY"
timeout 300 dotnet run --project "$project" --no-build < /dev/null
code=$?

if [ -f "$FARM_SUMMARY" ]; then
  cat "$FARM_SUMMARY" >> "$summary"
elif [ -f "$FARM_LOG" ]; then
  # The tester itself was stopped before it could finish the log.
  [ -n "$(tail -c 1 "$FARM_LOG")" ] && echo >> "$FARM_LOG"
  if [ "$code" -eq 124 ]; then echo '{"stopped":"time-limit"}' >> "$FARM_LOG"; else echo '{"stopped":"died"}' >> "$FARM_LOG"; fi
  {
    echo "## The run was stopped before it finished"
    echo
    echo "**Watch your farm:** download \`farm-log\` below, open https://spidercat-iasa.github.io/animal-farm/ and drop the file on the page."
  } >> "$summary"
fi

echo
if [ "$code" -eq 0 ]; then
  echo "The farm runs: every scene is ok."
  exit 0
fi
if [ "$code" -eq 124 ]; then
  echo "PROBLEM: the run took more than five minutes and was stopped."
elif [ ! -f "$FARM_SUMMARY" ]; then
  echo "PROBLEM: the run stopped before it finished (exit code $code)."
else
  echo "PROBLEM: not every scene is ok. The list above says which, and the link shows them."
fi
exit 1
