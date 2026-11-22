#!/usr/bin/env bash
# Check 3: the farm builds, runs, and its last line is "All ok."
if ! dotnet build AnimalFarm/AnimalFarm.csproj --nologo -v quiet -clp:NoSummary; then
  echo
  echo "PROBLEM: the farm does not build. The errors above say what is missing or wrong."
  exit 1
fi
out=$(mktemp)
timeout 120 dotnet run --project AnimalFarm/AnimalFarm.csproj --no-build < /dev/null > "$out" 2>&1
code=$?
cat "$out"
echo
if [ "$code" -eq 124 ]; then
  echo "PROBLEM: the farm ran for more than two minutes and was stopped. Look for a loop that never ends."
  exit 1
fi
last=$(tr -d '\r' < "$out" | grep -v '^[[:space:]]*$' | tail -1)
if [ "$last" = "All ok." ]; then
  echo "The farm runs: All ok."
  exit 0
fi
if [ "$code" -ne 0 ]; then
  echo "PROBLEM: the farm crashed before it finished. The lines above show where."
else
  echo "PROBLEM: the last line is '$last', not 'All ok.'. Look for the FAIL lines above."
fi
exit 1
