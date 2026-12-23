// A real text box over the game, so that the iPad opens its own keyboard. Used by VoyageName.cs. Its keys are kept away from Unity in WebGLTemplates/Ship/index.html.
mergeInto(LibraryManager.library, {
  NameBoxOpen: function (text, longest) {
    var old = document.getElementById("name-box"); if (old) old.remove();
    var i = document.createElement("input"); i.id = "name-box"; i.type = "text"; i.maxLength = longest; i.value = UTF8ToString(text);
    i.setAttribute("autocomplete", "off"); i.setAttribute("autocorrect", "off"); i.setAttribute("autocapitalize", "words"); i.setAttribute("spellcheck", "false"); i.setAttribute("enterkeyhint", "done"); i.setAttribute("aria-label", "Your name");
    i.style.cssText = "position:fixed;z-index:10;box-sizing:border-box;margin:0;padding:0 .7em;border:0;outline:none;border-radius:12px;background:#fff;color:#18262c;font:600 24px -apple-system,'Segoe UI',sans-serif;-webkit-user-select:text;user-select:text;-webkit-appearance:none;appearance:none";
    ["keydown", "keyup", "keypress", "touchstart", "touchend", "mousedown", "mouseup"].forEach(function (k) { i.addEventListener(k, function (e) { e.stopPropagation(); if (k === "keydown" && e.key === "Enter") { i.dataset.enter = "1"; i.blur(); } }); });
    i.addEventListener("blur", function () { window.scrollTo(0, 0); });
    document.body.appendChild(i); if (!navigator.maxTouchPoints) i.focus();      // on a touch screen the keyboard only comes after a tap
  },
  NameBoxPlace: function (x, y, w, h) {
    var i = document.getElementById("name-box"); if (!i) return; var r = Module.canvas.getBoundingClientRect(), s = i.style;
    s.left = (r.left + x * r.width) + "px"; s.top = (r.top + y * r.height) + "px"; s.width = (w * r.width) + "px"; s.height = (h * r.height) + "px"; s.fontSize = Math.max(16, h * r.height * .42) + "px";
  },
  NameBoxText: function () { var i = document.getElementById("name-box"), t = i ? i.value : "", n = lengthBytesUTF8(t) + 1, p = _malloc(n); stringToUTF8(t, p, n); return p; },
  NameBoxEnter: function () { var i = document.getElementById("name-box"); return i && i.dataset.enter ? 1 : 0; },
  NameBoxClose: function () { var i = document.getElementById("name-box"); if (i) { i.blur(); i.remove(); } window.scrollTo(0, 0); }
});