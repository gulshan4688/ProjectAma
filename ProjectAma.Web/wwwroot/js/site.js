// ProjectAma: site-wide scripts

// Theme toggle: switch between dark and light, remember the choice,
// and keep Bootstrap's own theme attribute (data-bs-theme) in step.
(function () {
    const root = document.documentElement;
    const button = document.getElementById('themeToggle');
    if (!button) return;

    function apply(theme) {
        root.dataset.theme = theme;
        root.dataset.bsTheme = theme;
        button.setAttribute('aria-label', theme === 'light' ? 'Switch to dark theme' : 'Switch to light theme');
    }

    apply(root.dataset.theme === 'light' ? 'light' : 'dark');

    button.addEventListener('click', () => {
        const next = root.dataset.theme === 'light' ? 'dark' : 'light';
        apply(next);
        try { localStorage.setItem('dsa-theme', next); } catch (e) { }
    });
})();