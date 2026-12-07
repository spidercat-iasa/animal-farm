#!/usr/bin/env bash
# Builds what GitHub Pages serves:  tools/build-site.sh <folder> [--check]
#   the page itself (site/), copied as it is;
#   samples/        every fixture's expected log, for the page's "watch a sample" list;
#   tester/stage-N/FarmTester.cs   the core and that stage's scenes as one file, for a student
#                   who wants to run the scenes on their own computer.
# With --check, each one-file tester is also compiled against its stage's given folder.
cd "$(dirname "$0")/.." || exit 1
out="${1:?usage: tools/build-site.sh <folder> [--check]}"
rm -rf "$out"
mkdir -p "$out/samples"
cp -R site/. "$out/"

names=()
for log in fixtures/stage-*/*/expected.jsonl; do
  name="$(basename "$(dirname "$(dirname "$log")")")-$(basename "$(dirname "$log")")"
  cp "$log" "$out/samples/$name.jsonl"
  names+=("\"$name\"")
done
(IFS=,; echo "[${names[*]}]") > "$out/samples/index.json"

for stage in tester/stage-*/; do
  name=$(basename "$stage")
  mkdir -p "$out/tester/$name"
  one="$out/tester/$name/FarmTester.cs"
  {
    echo "// Animal Farm - the tester of $name, as one file. Put it beside your own files and add one"
    echo "// line to your Main:   FarmTester.Run();"
    echo "// Do not commit it, and do not change it: the checks on GitHub bring their own copy."
    echo
    cat tester/core/*.cs
    for scenes in "$stage"*.cs; do
      echo
      grep -v '^#nullable disable' "$scenes"
    done
  } > "$one"
  if [ "$2" = "--check" ]; then
    work=$(mktemp -d)
    cp fixtures/project/AnimalFarm.csproj "$work/"
    cp -R "given/$name" "$work/given"
    cp "$one" "$work/"
    printf 'public class Program\n{\n    public static void Main()\n    {\n        FarmTester.Run();\n    }\n}\n' > "$work/Program.cs"
    if ! DOTNET_ROLL_FORWARD=Major dotnet build "$work/AnimalFarm.csproj" --nologo -v quiet -clp:NoSummary; then
      echo "PROBLEM: the one-file tester of $name does not compile."
      exit 1
    fi
    (cd "$work" && DOTNET_ROLL_FORWARD=Major FARM_LOG="$work/log.jsonl" dotnet run --no-build > "$work/console.txt" 2>&1)
    # With only the given folder there, the first class a scene needs is missing: a scene is locked.
    if ! grep -q '"locked":' "$work/log.jsonl"; then
      echo "PROBLEM: the one-file tester of $name did not run as expected."; tail -5 "$work/console.txt"
      exit 1
    fi
    echo "The one-file tester of $name compiles and runs."
    rm -rf "$work"
  fi
done
echo "Site built in $out."
