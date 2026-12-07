# The farm log

What the tester writes and the replay page reads. One JSON object per line, UTF-8. This file owns
the format; the tester (`core/FarmCore.cs`) and the page (`site/frames.js`) follow it.

## Rules

- **The first line carries the format's number**, `"farm"`. This document describes format 1.
- **Fields and kinds of line are only ever added.** A reader ignores a field or a line it does not
  know. A change that an older reader would misread gets a new format number, and the page keeps
  reading every format ever published: a link handed out once must open for ever.
- **The tester judges, the page shows.** A line says whether a step failed (`"fail"`); the page
  never compares for itself.
- **Names and facts only.** No sentences for the reader: words belong to the page's story files.
- **Values are text.** An animal goes by its id, which is its name (a second animal of the same
  name in one scene is `Napoleon-2`). Anything else is printed as C# would print it, with `true`
  and `false` in lower case.
- **Every line is on disk before the next call starts.** A log may therefore stop anywhere, even
  inside a line; a reader skips a line that is not JSON.

## Lines, in the order they appear

```
{"farm":1,"stage":1,"scenes":["EmptyFarm","AnimalsArrive"]}
```
The header: format, stage, and every scene that will be played, so a log that stops early still
knows what never ran. It may carry `"optional":["TheCows"]`: the scenes that are a bonus. They are
played and logged like any other, and the run is not judged by their result.

```
{"scene":"AnimalsArrive"}
...
{"scene-end":"AnimalsArrive","result":"ok"}
```
A scene. `result` is `ok`, `failed`, `locked`, `crashed`, `froze` or `tester-error`. A scene with
no `scene-end` was cut off.

```
{"cast":{"id":"Boxer","name":"Boxer","is":"Horse","color":"brown","weight":950}}
```
An animal, the first time the scene meets it.

```
{"new":"farm","kind":"line","class":"NodeList","of":"Animal"}
{"after":"new","on":"farm","want":[],"got":[]}
```
A structure: the name the scene gives it, its kind (which decides how it is drawn), its class,
and the type it holds. In stage 1 it is the student's own. From stage 2 it may be the tester's,
handed to the student's code: the feeding line is a queue of the tester's that their animals
join, and `got` is then read from it directly, not through a `ToString`.

```
{"call":"AddFirst","on":"farm","args":["Napoleon"]}
{"after":"AddFirst","on":"farm","want":["Napoleon","Boxer"],"got":["Boxer","Napoleon"],"fail":"diverged"}
```
A call. `call` is written before the student's code runs and `after` when it has returned, so a
`call` with nothing after it is where the run stopped.

- `by`: who makes the call, when it is not an operation of the structure itself. An animal
  joining the feeding line is `{"call":"JoinLine","by":"Jessie","on":"line","args":["line"]}`,
  which reads `Jessie.JoinLine(line)`. An empty `by` marks something the tester does itself and
  not the student's code, such as emptying the line between two mornings.
- `want`: what the structure should hold, front first, as ids.
- `got`: what theirs holds, read through their own `ToString`. Absent while `ToString` is not
  written. When what it prints is not of the shape `[a, b]`, `gotText` carries it raw instead.
- `size` and `front` replace `want` and `got` for a structure too long to draw: how many, and the
  first three.
- `answer`: `{"want":"2","got":"3"}`, for a call that returns something.
- `fail`: `diverged` (the structure is not as it should be) or `answer` (the wrong answer). The
  scene ends at the first failure.

```
{"check":"TotalLegs","want":"10","got":"10"}
```
An answer the scene worked out from several calls. May carry `"fail":"answer"`.

```
{"alias":"animalFarm","of":"manor"}
```
A second variable for the same structure.

```
{"quiet":"50000 x AddLast"}
{"quiet-end":"50000 x AddLast","calls":50000,"ms":3}
```
Many calls, each checked, none logged. One that goes wrong is logged in full, as `call` and
`after`, and there is then no `quiet-end`.

How a scene ends early, each following the `call` or `new` it happened in:

```
{"locked":"AddFirst","why":"NodeList has no method AddFirst"}
{"crash":"NullReferenceException","in":"RemoveLast()"}
{"froze":10}
{"died":134}
{"tester-error":"TesterBug: ..."}
```
`locked`: an operation or a class is missing or has another shape. `crash`: their code threw; a
stack overflow is reported the same way. `froze`: the scene did not finish within that many
seconds and was stopped. `died`: the process ended some other way, with that exit code.
`tester-error`: the tester is wrong, not the student.

```
{"end":true,"ok":7,"failed":1,"locked":0,"crashed":1,"froze":0}
```
The closing line. A log without it was cut off; CI may then add `{"stopped":"time-limit"}` or
`{"stopped":"died"}`.

## The link

`<page>#v1.<the log, gzipped, then base64url without padding>`. The number after `v` is the
link's own format. What follows `#` never leaves the browser.
