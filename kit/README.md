# Animal Farm

One solution that grows, stage by stage.

## What is where

```
AnimalFarm.sln
AnimalFarm/
  AnimalFarm.csproj
  given/         given to you, replaced each stage. Never edit it.
  Program.cs     yours: your own Main, to try your code
  NodeList.cs    yours
  ...            yours: every other file in this folder
```

Also not yours to edit: `.gitignore`, `.gitattributes`, `.github/`.

## What happens when you push

Every push plays the stage's **scenes** against your classes: short stories, each a few calls on
your code. Your `Main` is not used for this. Each scene ends in one of these ways:

| | |
|---|---|
| ok | it played to its end |
| failed | your farm did something different from what it should |
| locked | it needs an operation you have not written yet, or one with another name or shape |
| crashed | your code crashed in the middle |
| froze | your code did not come back, probably a loop that never ends |

Half-written code is fine: the scenes that can play do, and the rest stay locked until the
operation they need exists.

Open the run (the green or red mark beside your commit) and its **Summary**. It lists the scenes
and has a link, **Watch your farm**, that replays what your code did, step by step.

## How a stage is submitted

1. Create a branch named for the stage, for example `stage-1`.
2. Write your code. Commit and push as often as you like.
3. When every scene is ok the mark is green.
4. Open a pull request from your branch into `main`.
5. Read the review comments, fix, push again. Same branch, same pull request.
6. The teacher merges it. That is the stage accepted.
7. Hand in the pull request's link in Classroom.

## How the next stage arrives

As a pull request from the teacher, with a new `given/` folder. Merge it, then start your branch.
It is red when it arrives: the new scenes need code you have not written yet.

## Playing the scenes on your own computer

Optional. Download `FarmTester.cs` for your stage from
<https://spidercat-iasa.github.io/animal-farm/tester/stage-1/FarmTester.cs>, put it beside your
files, and add one line to your `Main`: `FarmTester.Run();`. Do not commit that file.

## If the mark is red and there is no list of scenes

Then an earlier check stopped the run. Open it and read the last lines: each check says in one
sentence what is wrong.
