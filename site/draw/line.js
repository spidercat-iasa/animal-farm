// Animal Farm replay - how a line is drawn: a row of boxes, the front on the left.
// One function per kind of structure, registered on FarmDraw by the kind's name. It gets the
// structure as a frame holds it and the scene's cast, and returns an element. The log is not
// trusted: its text only ever goes into text nodes.
(function () {
  "use strict";
  var draw = window.FarmDraw = window.FarmDraw || {};
  var SVG = "http://www.w3.org/2000/svg";

  function el(name, attrs, text) {
    var node = document.createElementNS(SVG, name);
    for (var key in attrs) node.setAttribute(key, attrs[key]);
    if (text !== undefined) node.textContent = text;
    return node;
  }

  function note(text) {
    var p = document.createElement("p");
    p.className = "note";
    p.textContent = text;
    return p;
  }

  var W = 92, H = 44, GAP = 18, LABEL = 76;

  // One row of boxes. other: the row it is compared with, to mark where they differ.
  function row(svg, y, label, items, other, cast) {
    svg.appendChild(el("text", { x: 0, y: y + H / 2 + 4, "class": "row-label" }, label));
    if (!items.length) {
      svg.appendChild(el("text", { x: LABEL, y: y + H / 2 + 4, "class": "empty" }, "empty"));
      return;
    }
    items.forEach(function (item, i) {
      var x = LABEL + i * (W + GAP);
      var differs = other && other[i] !== plain(item, cast);
      svg.appendChild(el("rect", { x: x, y: y, width: W, height: H, rx: 6, "class": differs ? "box differs" : "box" }));
      var who = cast[item];
      svg.appendChild(el("text", { x: x + W / 2, y: y + (who ? 19 : 27), "text-anchor": "middle" }, shorten(who ? who.name : item)));
      if (who) svg.appendChild(el("text", { x: x + W / 2, y: y + 35, "text-anchor": "middle", "class": "kind" }, String(who.is || "")));
      if (i < items.length - 1)
        svg.appendChild(el("path", { d: "M" + (x + W + 2) + " " + (y + H / 2) + " h" + (GAP - 6) + " m-5 -4 l5 4 l-5 4", "class": "arrow" }));
    });
  }

  // What their ToString prints for an item: the animal's name, not its id in the log.
  function plain(item, cast) {
    return cast[item] ? String(cast[item].name) : item;
  }

  function shorten(text) {
    text = String(text);
    return text.length > 12 ? text.slice(0, 11) + "…" : text;
  }

  draw.line = function (structure, cast) {
    var box = document.createElement("div");
    if (structure.size != null) {
      box.appendChild(note(structure.size + " in the line. It starts: " + (structure.front || []).join(", ") + ", …"));
      return box;
    }
    if (!structure.want) {
      box.appendChild(note("Not built yet."));
      return box;
    }
    var want = structure.want, got = structure.got;
    var wantPlain = want.map(function (item) { return plain(item, cast); });
    var same = got && got.length === wantPlain.length && got.every(function (g, i) { return g === wantPlain[i]; });
    var longest = Math.max(want.length, got ? got.length : 0, 1);
    var rows = got && !same ? 2 : 1;
    var svg = el("svg", { width: LABEL + longest * (W + GAP), height: rows * (H + 12), role: "img" });
    if (got && !same) {
      row(svg, 2, "should be", want, got, cast);
      row(svg, H + 14, "yours", got, wantPlain, cast);
    } else {
      row(svg, 2, got ? "" : "should be", want, null, cast);
    }
    box.appendChild(svg);
    if (structure.gotText != null)
      box.appendChild(note("Yours cannot be read: ToString printed " + structure.gotText));
    else if (!got)
      box.appendChild(note("Yours cannot be read until ToString is written."));
    return box;
  };

  // A kind this page does not know yet: said in words, so a newer log still shows something.
  draw.unknown = function (structure) {
    var box = document.createElement("div");
    var want = structure.want ? "[" + structure.want.join(", ") + "]" : "?";
    box.appendChild(note("should be " + want + (structure.got ? ", yours is [" + structure.got.join(", ") + "]" : "")));
    return box;
  };
})();
