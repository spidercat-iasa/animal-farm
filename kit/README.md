# Animal Farm

One solution that grows, stage by stage.

## What is where

```
AnimalFarm.sln
AnimalFarm/
  AnimalFarm.csproj
  given/         given to you, replaced each stage. Never edit it.
  NodeList.cs    yours
  ...            yours: every other file in this folder
```

Also not yours to edit: `.gitignore`, `.gitattributes`, `.github/`.

## How a stage is submitted

1. Create a branch named for the stage, for example `stage-1`.
2. Write your code. Commit and push as often as you like.
3. Every push runs the checks. A green mark means the stage's tester ends with `All ok.`
4. Open a pull request from your branch into `main`.
5. Read the review comments, fix, push again. Same branch, same pull request.
6. The teacher merges it. That is the stage accepted.
7. Hand in the pull request's link in Classroom.

## How the next stage arrives

As a pull request from the teacher, with a new `given/` folder. Merge it, then start your branch.
It is red when it arrives: the new tester needs code you have not written yet.

## If the checks are red

Open the failed run and read the last lines. Each check says in one sentence what is wrong.
