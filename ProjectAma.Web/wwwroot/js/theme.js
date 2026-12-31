// Sets the theme before the first paint, so the page never flashes:
// the saved choice, or on the first visit what the device asks for.
// A file of its own, because the browser is told to run no script that stands in the HTML (Protection.cs).
(function () {
    let saved = null;
    try { saved = localStorage.getItem('dsa-theme'); } catch (e) { }
    const light = saved ? saved === 'light' : matchMedia('(prefers-color-scheme: light)').matches;
    document.documentElement.dataset.theme = light ? 'light' : 'dark';
    if (light) document.querySelector('meta[name="theme-color"]').content = '#fcfcfc';
})();
