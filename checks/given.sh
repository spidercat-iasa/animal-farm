#!/usr/bin/env bash
# Check 2: AnimalFarm/given is exactly the given folder of one of the stages.
# Line endings are ignored. FARM_CENTRAL points at a checkout of the central repository.
central="${FARM_CENTRAL:?FARM_CENTRAL is not set}"
closest=""; fewest=999999
for stage in "$central"/given/stage-*/; do
  name=$(basename "$stage")
  if diff -r --strip-trailing-cr -q "$stage" AnimalFarm/given > /dev/null 2>&1; then
    echo "The given folder is untouched: it is $name."
    exit 0
  fi
  n=$(diff -r --strip-trailing-cr -q "$stage" AnimalFarm/given 2>/dev/null | wc -l)
  if [ "$n" -lt "$fewest" ]; then fewest=$n; closest=$name; fi
done
echo "PROBLEM: AnimalFarm/given does not match the given folder of any stage."
echo "The closest is $closest. What differs:"
diff -r --strip-trailing-cr -q "$central/given/$closest" AnimalFarm/given \
  | sed -e "s#$central/given/$closest#the original#g" -e 's#^#  #'
echo "Files in given are never edited, added or removed. Copy the folder again from the stage."
exit 1
