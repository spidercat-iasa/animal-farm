# Shared by the checks. FARM_CENTRAL points at a checkout of the central repository.

# Prints the name of the stage whose given folder AnimalFarm/given is, or nothing.
farm_stage() {
  local stage
  for stage in "$FARM_CENTRAL"/given/stage-*/; do
    if diff -r --strip-trailing-cr -q "$stage" AnimalFarm/given > /dev/null 2>&1; then
      basename "$stage"
      return 0
    fi
  done
  return 1
}
