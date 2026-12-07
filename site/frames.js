// Animal Farm replay - from a log to frames. No drawing here, so it also runs under node, where
// the tests use it. The log's format is tester/LOG.md.
(function (root) {
  "use strict";

  var READS = [1];    // every log format this page can read; old links must keep working

  // Text of a log -> a list of objects. A line that is not JSON (a run stopped mid-line) is skipped.
  function parseLines(text) {
    var lines = [];
    String(text).split(/\r?\n/).forEach(function (raw) {
      if (!raw.trim()) return;
      try {
        var line = JSON.parse(raw);
        if (line && typeof line === "object" && !Array.isArray(line)) lines.push(line);
      } catch (e) { /* skipped */ }
    });
    return lines;
  }

  function list(value) {
    return Array.isArray(value) ? value.map(String) : null;
  }

  function copyStructures(structures) {
    return structures.map(function (s) {
      return {
        name: s.name, kind: s.kind, of: s.of, className: s.className, aliases: s.aliases.slice(),
        want: s.want, got: s.got, gotText: s.gotText, size: s.size, front: s.front, touched: false
      };
    });
  }

  // Text of a log -> { format, stage, scenes, frames, ended, stopped, problem }.
  function build(text) {
    var lines = parseLines(text);
    var replay = { format: null, stage: null, scenes: [], frames: [], ended: false, stopped: null, problem: null };
    if (!lines.length || typeof lines[0].farm !== "number") {
      replay.problem = "This is not a farm log.";
      return replay;
    }
    replay.format = lines[0].farm;
    replay.stage = lines[0].stage;
    if (READS.indexOf(replay.format) < 0) {
      replay.problem = "This log is in a newer format (" + replay.format + ") than this page reads. Reload the page.";
      return replay;
    }
    var byId = {};
    (list(lines[0].scenes) || []).forEach(function (id) { addScene(id); });
    // A bonus scene is played and shown, and whatever its result the run is not judged by it.
    (list(lines[0].optional) || []).forEach(function (id) { if (byId[id]) byId[id].optional = true; });

    var scene = null;         // the scene being played
    var structures = [];      // its structures, as of the last line read
    var pending = null;       // a frame whose call has started and not yet returned

    function addScene(id) {
      if (byId[id]) return byId[id];
      var s = { id: id, index: replay.scenes.length, result: "not-played", first: -1, last: -1,
                problem: -1, needs: null, why: null, cast: {}, optional: false };
      byId[id] = s;
      replay.scenes.push(s);
      return s;
    }

    function addFrame(type, fields) {
      var frame = { index: replay.frames.length, scene: scene ? scene.index : -1, type: type,
                    status: "ok", text: "", on: null, answer: null, fail: null,
                    structures: copyStructures(structures) };
      for (var key in fields) frame[key] = fields[key];
      replay.frames.push(frame);
      if (scene) {
        if (scene.first < 0) scene.first = frame.index;
        scene.last = frame.index;
      }
      return frame;
    }

    function find(name) {
      for (var i = 0; i < structures.length; i++) if (structures[i].name === name) return structures[i];
      return null;
    }

    function trouble(frame, status) {
      frame.status = status;
      if (scene && scene.problem < 0) scene.problem = frame.index;
    }

    // Takes what a line says about a structure's contents, and refreshes the frame's snapshot.
    function settle(frame, line) {
      var s = find(line.on);
      if (s) {
        s.want = list(line.want);
        s.got = list(line.got);
        s.gotText = typeof line.gotText === "string" ? line.gotText : null;
        s.size = typeof line.size === "number" ? line.size : null;
        s.front = list(line.front);
      }
      frame.structures = copyStructures(structures);
      frame.structures.forEach(function (c) { c.touched = c.name === line.on; });
      if (line.answer && typeof line.answer === "object")
        frame.answer = { want: String(line.answer.want), got: String(line.answer.got) };
      if (line.fail) { frame.fail = String(line.fail); trouble(frame, "failed"); }
      else frame.status = "ok";
    }

    for (var i = 1; i < lines.length; i++) {
      var line = lines[i];

      if (typeof line.scene === "string") {
        scene = addScene(line.scene);
        scene.result = "running";
        structures = [];
        pending = null;
        addFrame("scene", { text: scene.id });
      } else if (line.end === true) {
        replay.ended = true;
      } else if (typeof line.stopped === "string") {
        replay.stopped = line.stopped;
      } else if (!scene) {
        continue;      // nothing else means anything outside a scene
      } else if (line.cast && typeof line.cast === "object") {
        scene.cast[String(line.cast.id)] = line.cast;
      } else if (typeof line["new"] === "string") {
        structures.push({ name: line["new"], kind: String(line.kind || "?"), of: line.of || null,
                          className: line["class"] || null, aliases: [], want: null, got: null,
                          gotText: null, size: null, front: null });
        pending = addFrame("new", { status: "pending", on: line["new"],
                                    text: "new " + (line["class"] || "") + (line.of ? "<" + line.of + ">" : "") + "()" });
      } else if (typeof line.call === "string") {
        if (pending && pending.type === "quiet") pending.status = "interrupted";
        pending = addFrame("call", { status: "pending", on: line.on || null, op: line.call,
                                     by: typeof line.by === "string" ? line.by : null,
                                     args: list(line.args) || [],
                                     text: line.call + "(" + (list(line.args) || []).join(", ") + ")" });
      } else if (typeof line.after === "string") {
        if (pending && (pending.type === "call" || pending.type === "new")) settle(pending, line);
        else settle(addFrame("call", { on: line.on || null, op: line.after, text: line.after }), line);
        pending = null;
      } else if (typeof line.check === "string") {
        var check = addFrame("check", { text: line.check,
                                        answer: { want: String(line.want), got: String(line.got) } });
        if (line.fail) { check.fail = String(line.fail); trouble(check, "failed"); }
      } else if (typeof line.quiet === "string") {
        pending = addFrame("quiet", { status: "pending", text: line.quiet });
      } else if (typeof line["quiet-end"] === "string") {
        var quiet = pending && pending.type === "quiet" ? pending : addFrame("quiet", { text: line["quiet-end"] });
        quiet.status = "ok";
        quiet.calls = line.calls;
        quiet.ms = line.ms;
        pending = null;
      } else if (typeof line.alias === "string") {
        var target = find(line.of);
        if (target) target.aliases.push(line.alias);
        addFrame("alias", { text: line.alias, on: line.of });
      } else if (typeof line.locked === "string") {
        var locked = pending || addFrame("locked", { text: line.locked });
        trouble(locked, "locked");
        locked.needs = line.locked;
        locked.why = line.why || "";
        scene.needs = line.locked;
        scene.why = line.why || "";
        pending = null;
      } else if (typeof line.crash === "string") {
        var crashed = pending || addFrame("crash", { text: line["in"] || "" });
        trouble(crashed, "crashed");
        crashed.crash = line.crash;
        pending = null;
      } else if (typeof line.died === "number") {
        var died = pending || addFrame("crash", { text: "" });
        trouble(died, "crashed");
        died.crash = "the program stopped (exit code " + line.died + ")";
        pending = null;
      } else if (typeof line.froze === "number") {
        var froze = pending || addFrame("froze", { text: "" });
        trouble(froze, "froze");
        froze.seconds = line.froze;
        pending = null;
      } else if (typeof line["tester-error"] === "string") {
        var broken = pending || addFrame("tester-error", { text: "" });
        trouble(broken, "tester-error");
        broken.error = line["tester-error"];
        pending = null;
      } else if (typeof line["scene-end"] === "string") {
        scene.result = String(line.result || "ok");
        addFrame("scene-end", { text: scene.id, status: scene.result });
        scene = null;
        pending = null;
      }
      // anything else: a field or a line from a later tester. Ignored.
    }

    // A log that stops in the middle of a scene: the run was cut off there.
    if (scene && scene.result === "running") {
      scene.result = "cut";
      if (pending) trouble(pending, "cut");
      else trouble(addFrame("cut", { text: "" }), "cut");
    }
    return replay;
  }

  function count(replay, result) {
    return replay.scenes.filter(function (s) { return s.result === result; }).length;
  }

  // The scenes the run is judged by: all but the bonus ones.
  function required(replay) {
    return replay.scenes.filter(function (s) { return !s.optional; });
  }

  // "v1.<gzip, base64url>" -> a promise of the log's text.
  function unpack(fragment) {
    var match = /^#?v(\d+)\.([A-Za-z0-9_-]+)$/.exec(fragment);
    if (!match) return Promise.reject(new Error("The address does not hold a farm log."));
    var b64 = match[2].replace(/-/g, "+").replace(/_/g, "/");
    while (b64.length % 4) b64 += "=";
    var binary = atob(b64);
    var bytes = new Uint8Array(binary.length);
    for (var i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
    if (typeof DecompressionStream === "undefined")
      return Promise.reject(new Error("This browser cannot unpack the link. Use a current browser, or drop the log file on the page."));
    var stream = new Blob([bytes]).stream().pipeThrough(new DecompressionStream("gzip"));
    return new Response(stream).text();
  }

  var api = { build: build, parseLines: parseLines, unpack: unpack, count: count, required: required, READS: READS };
  if (typeof module !== "undefined" && module.exports) module.exports = api;
  else root.FarmFrames = api;
})(typeof window !== "undefined" ? window : this);
