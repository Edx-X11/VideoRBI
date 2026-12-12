// VideoRBI site: copy the VCC listing link, plus the theme button. (c) 2026 Maddie/Matta (E_DX), MIT.
(function () {
  var field = document.getElementById('vcc-url');
  var note = document.getElementById('copied');
  var copy = document.getElementById('copy-url');
  if (copy && field) copy.addEventListener('click', function () {
    field.select();
    var done = function () { note.textContent = 'Copied. In the Creator Companion: Settings, Packages, Add Repository.'; };
    if (navigator.clipboard) navigator.clipboard.writeText(field.value).then(done, function () { document.execCommand('copy'); done(); });
    else { document.execCommand('copy'); done(); }
  });
})();

// ---------------------------------------------------------------- the theme button: E_DX Rose (dark) or Rose Dawn (light)
// Follows the browser's light/dark setting until the visitor picks; picking the same as the browser goes back to following it.
(function () {
  var root = document.documentElement, KEY = 'edx-theme';
  var media = window.matchMedia ? window.matchMedia('(prefers-color-scheme: light)') : null;
  function system() { return media && media.matches ? 'light' : 'dark'; }
  function current() { return root.dataset.theme || system(); }
  function paint() {
    var light = current() === 'light';
    document.querySelectorAll('.theme-toggle').forEach(function (b) {
      b.classList.toggle('is-light', light);
      b.setAttribute('aria-label', light ? 'Switch to the dark theme' : 'Switch to the light theme');
      b.title = light ? 'Rose Dawn (light). Switch to dark' : 'E_DX Rose (dark). Switch to light';
    });
  }
  document.querySelectorAll('.theme-toggle').forEach(function (b) {
    b.addEventListener('click', function () {
      var next = current() === 'light' ? 'dark' : 'light';
      try {
        if (next === system()) { delete root.dataset.theme; localStorage.removeItem(KEY); }
        else { root.dataset.theme = next; localStorage.setItem(KEY, next); }
      } catch (e) { root.dataset.theme = next; }
      paint();
    });
  });
  if (media && media.addEventListener) media.addEventListener('change', paint);
  paint();
})();
