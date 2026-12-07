// Animal Farm replay - the page: where the log comes from, the scene list, the controls.
// Frames come from frames.js, drawings from draw/, words from stages/.
(function () {
  "use strict";
  var $ = function (id) { return document.getElementById(id); };
  var replay = null, at = 0, timer = null;
  var STEP_MS = 900;

  var RESULT_WORDS = {
    "ok": "ok", "failed": "failed", "locked": "locked", "crashed": "crashed", "froze": "froze",
    "cut": "the log stops here", "not-played": "not played", "tester-error": "tester error"
  };

  // ---- getting a log -----------------------------------------------------------------------

  function show(text) {
    var built = FarmFrames.build(text);
    if (built.problem) return say(built.problem);
    if (!built.frames.length) return say("The log holds no scenes.");
    replay = built;
    $("empty").hidden = true;
    $("replay").hidden = false;
    setUp();
  }

  function say(message) {
    $("message").textContent = message;
    $("empty").hidden = false;
    $("replay").hidden = true;
  }

  function fromAddress() {
    var hash = location.hash;
    if (hash.length < 2) return;
    FarmFrames.unpack(hash).then(show, function (e) { say(e.message || "The link could not be read."); });
  }

  function fromFile(file) {
    if (!file) return;
    var reader = new FileReader();
    reader.onload = function () { show(String(reader.result)); };
    reader.onerror = function () { say("The file could not be read."); };
    reader.readAsText(file);
  }

  // Sample logs, when the page is served with them (samples/index.json). Not from a file.
  function offerSamples() {
    if (location.protocol === "file:") return;
    fetch("samples/index.json").then(function (r) { return r.ok ? r.json() : []; }).then(function (names) {
      if (!Array.isArray(names) || !names.length) return;
      names.forEach(function (name) {
        var li = document.createElement("li"), a = document.createElement("a");
        a.textContent = String(name);
        a.href = "#";
        a.addEventListener("click", function (e) {
          e.preventDefault();
          fetch("samples/" + encodeURIComponent(name) + ".jsonl").then(function (r) { return r.text(); }).then(show);
        });
        li.appendChild(a);
        $("sample-list").appendChild(li);
      });
      $("samples").hidden = false;
    }).catch(function () { });
  }

  // ---- words -----------------------------------------------------------------------------------

  function story() {
    return (window.FarmStories || {})[replay.stage] || { scenes: {} };
  }

  // The story's words for something the tester does itself; its name in the log otherwise.
  function words(op) {
    var entry = (story().doings || {})[op];
    return entry || op;
  }

  function sceneTitle(scene) {
    var entry = story().scenes[scene.id];
    return entry && entry.title ? entry.title : scene.id;
  }

  function verdict() {
    var needed = FarmFrames.required(replay), all = needed.length;
    var ok = needed.filter(function (s) { return s.result === "ok"; }).length;
    var text = ok === all ? "Every scene played to its end." : ok + " of " + all + " scenes ok.";
    var bonus = replay.scenes.filter(function (s) { return s.optional; });
    if (bonus.length) text += bonus.every(function (s) { return s.result === "ok"; }) ? " The bonus too." : " The bonus is not done.";
    if (replay.stopped === "time-limit") text += " The run was stopped at its time limit.";
    else if (replay.stopped === "died") text += " The run stopped before it finished.";
    else if (!replay.ended) text += " The log has no closing line: the run was cut off.";
    return text;
  }

  // What happened at a frame, in a sentence. Falls back to the raw call for anything unknown.
  function detail(frame, scene) {
    var a = frame.answer;
    switch (frame.status) {
      case "locked": return "Locked: needs " + frame.needs + ". " + cap(frame.why) + ".";
      case "crashed": return "Crashed here: " + frame.crash + ".";
      case "froze": return "Froze here: it did not come back within " + frame.seconds + " seconds. Look for a loop that never ends (in this operation, or in ToString, which is read after every call).";
      case "cut": return "The log stops here: the run was cut off in the middle.";
      case "tester-error": return "The tester itself went wrong here, not your code. Tell your teacher: " + frame.error;
    }
    if (frame.type === "scene") return "";
    if (frame.type === "scene-end") return endWords(scene);
    if (frame.type === "alias") return frame.text + " is another name for " + frame.on + ": the same structure, not a copy.";
    if (frame.type === "quiet")
      return frame.status === "interrupted" ? "Stopped part way: see the next step."
        : frame.calls + " calls, each one checked, in " + frame.ms + " ms.";
    if (frame.fail === "diverged") return "Yours and what it should be part here.";
    if (frame.fail === "answer") return "Should answer " + a.want + "; yours answered " + a.got + ".";
    if (a) return "Answered " + a.got + ".";
    return "";
  }

  function endWords(scene) {
    switch (scene.result) {
      case "ok": return "The scene played to its end.";
      case "failed": return "The scene failed.";
      case "locked": return "The scene is locked: it needs " + scene.needs + ".";
      case "crashed": return "The scene ended in a crash.";
      case "froze": return "The scene froze.";
      default: return "The scene ended: " + (RESULT_WORDS[scene.result] || scene.result) + ".";
    }
  }

  function cap(text) {
    text = String(text || "");
    return text.charAt(0).toUpperCase() + text.slice(1);
  }

  // ---- drawing a frame ---------------------------------------------------------------------------

  function setUp() {
    stop();
    var name = story().title;
    $("stage-name").textContent = "stage " + replay.stage + (name ? ": " + name : "");
    document.title = "Animal Farm, stage " + replay.stage;
    $("verdict").textContent = verdict();
    $("verdict").className = FarmFrames.required(replay).every(function (s) { return s.result === "ok"; }) && replay.ended ? "all-ok" : "";

    var nav = $("scenes");
    nav.textContent = "";
    replay.scenes.forEach(function (scene) {
      var button = document.createElement("button");
      var title = document.createElement("span");
      title.textContent = (scene.index + 1) + ". " + sceneTitle(scene) + (scene.optional ? " (bonus)" : "");
      var result = document.createElement("span");
      result.className = "result r-" + scene.result;
      result.textContent = (RESULT_WORDS[scene.result] || scene.result) + (scene.result === "locked" ? ": needs " + scene.needs : "");
      button.appendChild(title);
      button.appendChild(result);
      button.disabled = scene.first < 0;
      button.addEventListener("click", function () { stop(); go(scene.problem >= 0 ? scene.problem : scene.first); });
      nav.appendChild(button);
    });

    $("scrubber").max = replay.frames.length - 1;
    // Start where there is something to see: the first problem, or the beginning.
    var first = replay.scenes.filter(function (s) { return s.problem >= 0; })[0];
    go(first ? first.problem : 0);
  }

  function go(index) {
    at = Math.max(0, Math.min(replay.frames.length - 1, index));
    var frame = replay.frames[at];
    var scene = replay.scenes[frame.scene];

    $("scene-title").textContent = (scene.index + 1) + ". " + sceneTitle(scene);
    var entry = story().scenes[scene.id];
    $("scene-words").textContent = entry && entry.words ? entry.words : "";

    var yard = $("yard");
    yard.textContent = "";
    frame.structures.forEach(function (s) {
      var box = document.createElement("div");
      box.className = "structure";
      var h = document.createElement("h3");
      h.textContent = s.name + (s.aliases.length ? " (also called " + s.aliases.join(", ") + ")" : "") + " ";
      var small = document.createElement("small");
      small.textContent = s.kind + (s.of ? " of " + s.of : "");
      h.appendChild(small);
      box.appendChild(h);
      var drawer = (window.FarmDraw || {})[s.kind] || window.FarmDraw.unknown;
      box.appendChild(drawer(s, scene.cast));
      yard.appendChild(box);
    });
    if (!frame.structures.length) {
      var p = document.createElement("p");
      p.className = "note";
      p.textContent = frame.status === "locked" ? "Nothing to show yet." : "The scene begins.";
      yard.appendChild(p);
    }

    var call = frame.text;
    // A call is written as the code that made it: the structure's own operation, farm.AddLast(x),
    // or someone else's that was handed the structure, jessie.JoinLine(line). A call with an
    // empty "by" is the tester's own doing and is said in words.
    if (frame.type === "call" && frame.by === "") call = frame.on + ": " + words(frame.op);
    else if (frame.type === "call" && frame.by) call = frame.by + "." + call;
    else if (frame.on && (frame.type === "call" || frame.type === "new")) call = frame.on + (frame.type === "new" ? " = " : ".") + call;
    if (frame.type === "check") call = frame.text + ": should be " + frame.answer.want + ", is " + frame.answer.got;
    if (frame.type === "scene" || frame.type === "scene-end") call = "";
    $("caption-call").textContent = call;
    $("caption-detail").textContent = detail(frame, scene);
    $("caption").className = "s-" + frame.status + (frame.type === "scene-end" ? " end" : "");

    $("scrubber").value = at;
    $("position").textContent = (at + 1) + " / " + replay.frames.length;
    Array.prototype.forEach.call($("scenes").children, function (button, i) {
      button.setAttribute("aria-current", i === scene.index ? "true" : "false");
      if (i === scene.index && button.scrollIntoView) button.scrollIntoView({ block: "nearest", inline: "nearest" });
    });
  }

  // ---- the controls --------------------------------------------------------------------------------

  function play() {
    if (timer) return stop();
    if (at >= replay.frames.length - 1) go(0);
    $("play").textContent = "⏸";
    $("play").setAttribute("aria-label", "Pause");
    timer = setInterval(function () {
      if (at >= replay.frames.length - 1) return stop();
      go(at + 1);
      var frame = replay.frames[at];
      // Stop on the frame the student needs: the first thing that went wrong in a scene.
      if (frame.status !== "ok" && frame.type !== "scene-end") stop();
    }, STEP_MS);
  }

  function stop() {
    if (timer) clearInterval(timer);
    timer = null;
    $("play").textContent = "▶";
    $("play").setAttribute("aria-label", "Play");
  }

  function sceneStep(by) {
    var index = replay.frames[at].scene + by;
    if (by < 0 && at > replay.scenes[replay.frames[at].scene].first) index++;
    while (index >= 0 && index < replay.scenes.length && replay.scenes[index].first < 0) index += by;
    if (index >= 0 && index < replay.scenes.length) go(replay.scenes[index].first);
  }

  $("play").addEventListener("click", play);
  $("back").addEventListener("click", function () { stop(); go(at - 1); });
  $("forward").addEventListener("click", function () { stop(); go(at + 1); });
  $("prev-scene").addEventListener("click", function () { stop(); sceneStep(-1); });
  $("next-scene").addEventListener("click", function () { stop(); sceneStep(1); });
  $("scrubber").addEventListener("input", function () { stop(); go(Number(this.value)); });
  $("file").addEventListener("change", function () { fromFile(this.files[0]); });

  document.addEventListener("keydown", function (e) {
    if (!replay || e.target.tagName === "INPUT") return;
    if (e.key === " ") { e.preventDefault(); play(); }
    else if (e.key === "ArrowRight") { stop(); go(at + 1); }
    else if (e.key === "ArrowLeft") { stop(); go(at - 1); }
  });

  document.addEventListener("dragover", function (e) { e.preventDefault(); document.body.classList.add("dropping"); });
  document.addEventListener("dragleave", function () { document.body.classList.remove("dropping"); });
  document.addEventListener("drop", function (e) {
    e.preventDefault();
    document.body.classList.remove("dropping");
    fromFile(e.dataTransfer.files[0]);
  });

  window.addEventListener("hashchange", fromAddress);
  fromAddress();
  offerSamples();
})();
