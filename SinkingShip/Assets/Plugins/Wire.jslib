// The line to the other player on the home Wi-Fi, through the PC that serves this page (tools/battle/battle_server.py). Used by Wire.cs.
mergeInto(LibraryManager.library, {
  $wire: { s: null, q: [], state: 0 },
  WireOpen__deps: ["$wire"],
  WireOpen: function (port) {
    if (wire.s) { wire.s.onclose = wire.s.onmessage = wire.s.onopen = null; wire.s.close(); } wire.q = []; wire.state = 1; var s;
    try { s = wire.s = new WebSocket("ws://" + (location.hostname || "localhost") + ":" + port); } catch (e) { wire.s = null; wire.state = 3; return; }
    s.onopen = function () { wire.state = 2; }; s.onclose = function () { wire.state = 3; wire.s = null; }; s.onmessage = function (e) { if (wire.q.length < 500) wire.q.push(String(e.data)); };
  },
  WireState__deps: ["$wire"],
  WireState: function () { return wire.state; },
  WireSend__deps: ["$wire"],
  WireSend: function (t) { if (wire.s && wire.s.readyState === 1 && wire.s.bufferedAmount < 65536) wire.s.send(UTF8ToString(t)); },
  WireNext__deps: ["$wire"],
  WireNext: function () { var t = wire.q.length ? wire.q.shift() : "", n = lengthBytesUTF8(t) + 1, p = _malloc(n); stringToUTF8(t, p, n); return p; },
  WireClose__deps: ["$wire"],
  WireClose: function () { var s = wire.s; wire.s = null; wire.q = []; wire.state = 0; if (s) { s.onclose = s.onmessage = s.onopen = null; s.close(); } }
});
