# animal-farm

The shared side of the Animal Farm project: what every student's farm is built from, checked by
and replayed with. Student code is not here. Each student's farm lives in a repository of their own.

| | |
|---|---|
| `kit/` | copied once into the root of a student's repository |
| `given/stage-N/` | the given folder of each stage; in a student's repository it is `AnimalFarm/given/` |
| `checks/`, `.github/workflows/check.yml` | what every push to a student's repository runs |
| `tester/` | plays a stage's scenes against a student's classes and writes the log |
| `tester/LOG.md` | the log's format: the contract between the tester and the page |
| `site/` | the replay page, served at <https://spidercat-iasa.github.io/animal-farm/> |
| `fixtures/` | small farms, right and wrong in known ways: what each one is and the log it must produce. Their code is a solution, so it lives in the private test repository |
| `tools/` | running the fixtures, testing the page's frame builder, building the site |

## Changing anything here

Every student's checks run the `main` branch of this repository, and every link ever handed out
must keep opening. So:

```
tools/fixtures.sh            # the tester against every fixture (needs the fixtures' code)
node tools/test-frames.js    # the page's frame builder against every log
```

The second runs here on every push (`selftest`); the first runs in the private test repository. When the tester's output changes on purpose, rewrite the
expected logs with `tools/fixtures.sh --update` and read the diff before committing it.

## Adding a stage

1. `given/stage-N/`: the given folder.
2. `tester/stage-N/Scenes.cs`: a class `FarmKit.StageN` with the scenes. A new kind of structure
   (a pile, a tree) also needs a model class beside `LineModel` in `tester/core/FarmCore.cs`.
3. `fixtures/stage-N/`: a correct farm and a few broken ones, their code in the private test repository.
4. `site/stages/stage-N.js`: the words. A new kind of structure also needs a drawing function in
   `site/draw/`, and a `<script>` line for each new file in `site/index.html`.
