#!/usr/bin/env bash
# Check 1: the repository is laid out the way the farm expects. Run from the repository root.
problems=0
say() { echo "PROBLEM: $1"; problems=$((problems + 1)); }

if [ ! -f AnimalFarm.sln ] && [ ! -f AnimalFarm.slnx ]; then
  found=$(git ls-files | grep -E '(^|/)AnimalFarm\.slnx?$' | head -1)
  if [ -n "$found" ]; then
    say "The solution file is at '$found'. It should be at the top of the repository, not inside a folder."
  else
    say "There is no AnimalFarm.sln at the top of the repository."
  fi
fi
[ -f AnimalFarm/AnimalFarm.csproj ] || say "There is no AnimalFarm/AnimalFarm.csproj. The project folder should be named AnimalFarm and sit beside the solution file."
if [ ! -d AnimalFarm/given ]; then
  say "There is no AnimalFarm/given folder. Copy the given folder itself into the project folder, beside AnimalFarm.csproj."
elif [ -f AnimalFarm/given/Program.cs ]; then
  say "AnimalFarm/given/Program.cs should not exist: the tester is no longer inside given. Your own Main goes in AnimalFarm/Program.cs."
fi
[ -f AnimalFarm/FarmTester.cs ] && say "AnimalFarm/FarmTester.cs is committed. It is the tester's file, for running on your computer only: remove it from Git (git rm --cached AnimalFarm/FarmTester.cs)."
[ -f .gitignore ] || say "There is no .gitignore at the top of the repository. Copy it from the kit."
[ -f .gitattributes ] || say "There is no .gitattributes at the top of the repository. Copy it from the kit."

# The workflow file is the kit's. (Skipped when the checks themselves are being tested.)
if [ "${FARM_CENTRAL_REF:-main}" = "main" ] && [ -n "$FARM_CENTRAL" ]; then
  if ! diff -q --strip-trailing-cr "$FARM_CENTRAL/kit/.github/workflows/farm.yml" .github/workflows/farm.yml > /dev/null 2>&1; then
    say ".github/workflows/farm.yml is not the kit's. Copy it again from the kit and do not change it."
  fi
fi

built=$(git ls-files | grep -E '(^|/)(bin|obj|\.idea|\.vs)/' | grep -v '^\.farm-central/' | head -5)
if [ -n "$built" ]; then
  say "Build or editor files are committed, for example: $(echo "$built" | head -1). Remove the bin, obj and .idea folders from Git (git rm -r --cached), then commit."
fi

if [ "$problems" -gt 0 ]; then
  echo
  echo "Layout: $problems problem(s). Fix them and push again."
  exit 1
fi
echo "Layout ok."
