// Tests the page's frame builder against every fixture's expected log. Run: node tools/test-frames.js
// No dependencies. It proves three things: every log this repository can produce is read without
// an error; what the page concludes about each scene is what the tester concluded; and a log cut
// off at any line (a run that froze or was stopped) is still read.
"use strict";
const fs = require("fs");
const path = require("path");
const zlib = require("zlib");
const frames = require("../site/frames.js");

let failed = 0;
function check(what, ok) {
  if (!ok) { failed++; console.log("FAIL  " + what); }
}

const root = path.join(__dirname, "..", "fixtures");
const logs = [];
for (const stage of fs.readdirSync(root).filter(d => d.startsWith("stage-")))
  for (const name of fs.readdirSync(path.join(root, stage))) {
    const file = path.join(root, stage, name, "expected.jsonl");
    if (fs.existsSync(file)) logs.push({ name: stage + "/" + name, text: fs.readFileSync(file, "utf8") });
  }
check("there are fixtures", logs.length > 0);

for (const log of logs) {
  const lines = frames.parseLines(log.text);
  const replay = frames.build(log.text);
  check(log.name + ": read without a problem", replay.problem === null && replay.ended);

  // The tester's own verdict per scene, straight from the log.
  const verdicts = {};
  for (const line of lines) if (line["scene-end"]) verdicts[line["scene-end"]] = line.result;
  check(log.name + ": every scene of the header is there", replay.scenes.length === lines[0].scenes.length);
  for (const scene of replay.scenes) {
    check(log.name + "/" + scene.id + ": result " + verdicts[scene.id], scene.result === verdicts[scene.id]);
    check(log.name + "/" + scene.id + ": has frames", scene.first >= 0 && scene.last >= scene.first);
    const troubled = scene.result !== "ok";
    check(log.name + "/" + scene.id + ": a problem frame exactly when not ok", troubled === (scene.problem >= 0));
    if (scene.result === "locked") check(log.name + "/" + scene.id + ": names what it needs", !!scene.needs);
  }
  const end = lines[lines.length - 1];
  for (const result of ["ok", "failed", "locked", "crashed", "froze"])
    check(log.name + ": " + result + " count", frames.count(replay, result) === end[result]);
  for (const frame of replay.frames)
    check(log.name + ": no frame left pending", frame.status !== "pending");

  // Cut off after any line, and in the middle of any line.
  const raw = log.text.split("\n");
  for (let n = 0; n <= raw.length; n++) {
    for (const cut of [raw.slice(0, n).join("\n"), raw.slice(0, n).join("\n").slice(0, -7)]) {
      try {
        const partial = frames.build(cut);
        if (partial.problem === null && !partial.ended && partial.frames.length)
          check(log.name + ": cut at line " + n + " shows where it stopped",
                partial.scenes.some(s => s.result === "cut" || s.result === "not-played") ||
                partial.scenes.every(s => s.result !== "running"));    // only the closing line is missing
      } catch (e) {
        check(log.name + ": cut at line " + n + " threw " + e.message, false);
      }
    }
  }
}

// Things that are not logs.
for (const junk of ["", "hello", "[]", "{}", '{"farm":"x"}', '{"farm":99,"stage":1}', "null\n7\n"])
  check("junk is refused politely: " + JSON.stringify(junk), frames.build(junk).problem !== null);

// The link: gzip, base64url, and back. With --link, a real link printed by the tester.
(async () => {
  const sample = logs[0].text;
  const packed = "v1." + zlib.gzipSync(sample).toString("base64url");
  check("a packed log unpacks to itself", (await frames.unpack(packed)) === sample);
  const at = process.argv.indexOf("--link");
  if (at > 0) {
    const [linkFile, logFile] = [process.argv[at + 1], process.argv[at + 2]];
    const link = /Watch your farm: (\S+)/.exec(fs.readFileSync(linkFile, "utf8"));
    check("the tester printed a link", !!link);
    if (link) {
      const text = await frames.unpack(link[1].slice(link[1].indexOf("#")));
      check("the tester's link unpacks to its log", text === fs.readFileSync(logFile, "utf8"));
    }
  }
  // With GITHUB_STEP_SUMMARY set (in CI), a link for every fixture's log: the samples, one click away.
  if (process.env.GITHUB_STEP_SUMMARY) {
    const page = "https://spidercat-iasa.github.io/animal-farm/";
    let md = "## Sample replays\n\nOne link per fixture, made the way the tester makes them.\n\n";
    for (const log of logs)
      md += "- [" + log.name + "](" + page + "#v1." + zlib.gzipSync(log.text).toString("base64url") + ")\n";
    fs.appendFileSync(process.env.GITHUB_STEP_SUMMARY, md);
  }
  await frames.unpack("v1.!!!").then(() => check("a broken link is refused", false), () => {});
  console.log(failed ? failed + " FAILED." : "frames: all ok (" + logs.length + " logs).");
  process.exit(failed ? 1 : 0);
})();
