// ProjectAma: site-wide scripts. Everything here works without motion.js.

const calm = matchMedia('(prefers-reduced-motion: reduce)');

// Theme button: switch between dark and light and remember the choice. The new theme grows
// from the button as a circle where the browser can do that, and changes at once elsewhere.
(function () {
    const root = document.documentElement;
    const button = document.getElementById('themeToggle');

    function apply(theme) {
        root.dataset.theme = theme;
        button.setAttribute('aria-label', theme === 'light' ? 'Switch to dark theme' : 'Switch to light theme');
        document.querySelector('meta[name="theme-color"]').content = theme === 'light' ? '#fcfcfc' : '#0a0a0a';
    }

    apply(root.dataset.theme);

    button.addEventListener('click', () => {
        const next = root.dataset.theme === 'light' ? 'dark' : 'light';
        try { localStorage.setItem('dsa-theme', next); } catch (e) { }

        if (!document.startViewTransition || calm.matches) return apply(next);

        const box = button.getBoundingClientRect();
        const x = box.left + box.width / 2;
        const y = box.top + box.height / 2;
        root.style.setProperty('--x', `${x}px`);
        root.style.setProperty('--y', `${y}px`);
        root.style.setProperty('--r', `${Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y))}px`);

        root.classList.add('theme-swap');
        document.startViewTransition(() => apply(next)).finished.finally(() => root.classList.remove('theme-swap'));
    });

    // No choice saved yet: follow the device when it changes.
    matchMedia('(prefers-color-scheme: light)').addEventListener('change', event => {
        let saved = null;
        try { saved = localStorage.getItem('dsa-theme'); } catch (e) { }
        if (!saved) apply(event.matches ? 'light' : 'dark');
    });
})();

// Floating navigation: one pill sits behind the active item and moves to the item under the pointer.
// The labels change width while they open, so the pill follows its item for as long as that takes.
(function () {
    const bar = document.querySelector('.nav-bar');
    const pill = bar.querySelector('.nav-pill');
    let target = null;
    let until = 0;
    let running = false;
    let box = null; // where the pill is now

    function step(now) {
        let arrived = true;
        if (target) {
            const x = target.offsetLeft;
            const w = target.offsetWidth;
            const speed = calm.matches || !box ? 1 : 0.24;
            box = box ? { x: box.x + (x - box.x) * speed, w: box.w + (w - box.w) * speed } : { x, w };
            arrived = Math.abs(x - box.x) + Math.abs(w - box.w) < 0.3;
            pill.style.transform = `translateX(${box.x}px)`;
            pill.style.width = `${box.w}px`;
        }
        running = now < until || !arrived;
        if (running) requestAnimationFrame(step);
    }

    function follow(item) {
        target = item ? item.parentElement : null;
        if (!target) box = null;
        pill.style.opacity = target ? 1 : 0;
        until = performance.now() + 900;
        if (!running) {
            running = true;
            requestAnimationFrame(step);
        }
    }

    const active = () => bar.querySelector('[aria-current]');

    bar.classList.add('has-pill');
    bar.addEventListener('pointerover', event => {
        if (event.pointerType === 'mouse') follow(event.target.closest('.nav-item') || target?.firstElementChild);
    });
    bar.addEventListener('focusin', event => follow(event.target.closest('.nav-item')));
    bar.addEventListener('pointerleave', () => follow(active()));
    bar.addEventListener('focusout', () => follow(active()));
    addEventListener('resize', () => follow(active()));
    document.addEventListener('section-change', () => { if (!bar.matches(':hover')) follow(active()); });
    document.fonts.ready.then(() => follow(active()));
})();

// Landing page: mark the section on screen in the navigation and in the lines at the left edge.
(function () {
    const links = [...document.querySelectorAll('[data-spy]')];
    const parts = [...new Set(links.map(link => link.dataset.spy))].map(id => document.getElementById(id)).filter(Boolean);
    if (!parts.length) return;

    let current = null;
    const seen = new IntersectionObserver(entries => {
        entries.forEach(entry => { entry.target.onScreen = entry.isIntersecting; });
        const now = parts.find(part => part.onScreen)?.id ?? current;
        if (now === current) return;
        current = now;
        links.forEach(link => {
            if (link.dataset.spy === now) link.setAttribute('aria-current', 'true');
            else link.removeAttribute('aria-current');
        });
        document.dispatchEvent(new Event('section-change'));
    }, { rootMargin: '-35% 0px -60% 0px' });
    parts.forEach(part => seen.observe(part));
})();

// Account menu: close it with Escape or a click next to it.
(function () {
    const menu = document.querySelector('.menu');
    if (!menu) return;

    document.addEventListener('click', event => { if (!menu.contains(event.target)) menu.open = false; });
    document.addEventListener('keydown', event => {
        if (event.key !== 'Escape' || !menu.open) return;
        menu.open = false;
        menu.querySelector('summary').focus();
    });
})();

// Accordion: one row is open at a time. With data-accordion="click" a click opens and closes a row,
// otherwise pointing at a row or reaching it with Tab is enough.
document.querySelectorAll('[data-accordion]').forEach(list => {
    const rows = [...list.querySelectorAll('.acc-row')];

    function open(row) {
        rows.forEach(other => {
            other.classList.toggle('is-open', other === row);
            other.querySelector('button').setAttribute('aria-expanded', other === row);
        });
    }

    rows.forEach(row => {
        const button = row.querySelector('button');
        if (list.dataset.accordion === 'click') {
            button.addEventListener('click', () => open(row.classList.contains('is-open') ? null : row));
        } else {
            row.addEventListener('pointerenter', event => { if (event.pointerType === 'mouse') open(row); });
            button.addEventListener('focus', () => open(row));
            button.addEventListener('click', () => open(row));
        }
    });
});

// Landing page: try the two buttons of the revision page on one question. Same rule as RevisionSchedule.cs.
(function () {
    const box = document.querySelector('[data-try]');
    if (!box) return;

    const steps = [...box.querySelectorAll('[data-days]')];
    let now = steps.findIndex(step => step.classList.contains('is-now'));

    function show(next) {
        now = next;
        steps.forEach((step, i) => {
            step.classList.toggle('is-past', i < now);
            step.classList.toggle('is-now', i === now);
        });
        const days = steps[now].dataset.days;
        box.querySelector('[data-try-text]').textContent = days === '1' ? 'Back tomorrow' : `Back in ${days} days`;
    }

    box.querySelector('[data-try-revised]').addEventListener('click', () => show(Math.min(now + 1, steps.length - 1)));
    box.querySelector('[data-try-forgot]').addEventListener('click', () => show(0));
})();

// Tell the server which time zone "today" is in (read by UserClock.cs).
(function () {
    const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    if (zone) document.cookie = `tz=${zone}; path=/; max-age=31536000; samesite=lax`;
})();

// POST a form with the antiforgery token from the <meta> tag in _Layout.
function postForm(url, fields) {
    const token = document.querySelector('meta[name="csrf-token"]');
    return fetch(url, {
        method: 'POST',
        headers: { 'RequestVerificationToken': token ? token.content : '' },
        body: new URLSearchParams(fields)
    });
}

// Shows a short message at the bottom of the screen, in words.
function say(text) {
    const line = document.getElementById('toast');
    line.textContent = text;
    line.classList.add('is-shown');
    clearTimeout(line.timer);
    line.timer = setTimeout(() => line.classList.remove('is-shown'), 5000);
}

// Starter questions: copy the visible code, and use the chosen language on the whole page.
(function () {
    function choose(language) {
        document.querySelectorAll(`[data-lang][value="${language}"]`).forEach(input => { input.checked = true; });
    }

    try { choose(localStorage.getItem('dsa-language') === 'java' ? 'java' : 'cpp'); } catch (e) { }

    document.addEventListener('change', event => {
        if (!event.target.matches('[data-lang]')) return;
        choose(event.target.value);
        try { localStorage.setItem('dsa-language', event.target.value); } catch (e) { }
    });

    document.addEventListener('click', async event => {
        const button = event.target.closest('[data-copy]');
        if (!button) return;

        const box = button.closest('.code-tabs');
        const language = box.querySelector('[data-lang]:checked').value;
        const code = box.querySelector(`[data-code="${language}"]`);

        let copied = true;
        try {
            await navigator.clipboard.writeText(code.textContent);
        } catch (e) {
            // The browser refused. Select the code and try the old way, or leave it selected for Ctrl+C.
            getSelection().selectAllChildren(code);
            copied = document.execCommand('copy');
        }

        say(copied
            ? `Copied the ${language === 'java' ? 'Java' : 'C++'} code. Paste it into your editor.`
            : 'The code is selected. Press Ctrl+C to copy it.');
    });
})();

// Progress boxes: save each tick without reloading the page.
(function () {
    let queue = Promise.resolve(); // one request at a time, so quick clicks are saved in order

    async function save(box) {
        const id = box.closest('[data-question]').dataset.question;
        const on = box.checked;

        try {
            const response = await postForm(box.dataset.url, { id, stage: box.dataset.stage, on });
            // A redirect means the login expired and we got the login page back.
            if (!response.ok || response.redirected) throw new Error('Not saved');

            const data = await response.json();
            if (data.next === undefined) return; // Topics page: nothing else to update

            document.querySelectorAll(`[data-question="${id}"]`).forEach(row => {
                row.querySelectorAll('[data-solved]').forEach(tag => { tag.hidden = !data.solved; });
                row.querySelectorAll('[data-next]').forEach(cell => {
                    cell.textContent = data.next;
                    cell.classList.remove('is-overdue', 'is-due', 'text-dim');
                    if (data.nextClass) cell.classList.add(data.nextClass);
                });
            });
        } catch (e) {
            box.checked = !on;
            say('Not saved: that tick did not reach the server. Reload the page and try again.');
        }
    }

    document.addEventListener('change', event => {
        if (event.target.matches('input[data-stage]')) queue = queue.then(() => save(event.target));
    });
})();

// Forms with data-confirm ask before they are sent, in the site's own dialog.
document.addEventListener('submit', event => {
    const form = event.target;
    if (!form.dataset.confirm || form.confirmed) return;

    event.preventDefault();
    const dialog = document.getElementById('confirmDialog');
    dialog.querySelector('[data-text]').textContent = form.dataset.confirm;
    dialog.returnValue = '';
    dialog.showModal();
    dialog.addEventListener('close', () => {
        if (dialog.returnValue !== 'yes') return;
        form.confirmed = true;
        form.requestSubmit();
    }, { once: true });
});

// "Ask Claude" on the question page: show the answer while it is being written.
(function () {
    const form = document.getElementById('aiForm');
    if (!form) return;

    const box = document.getElementById('ask');
    const answer = document.getElementById('aiAnswer');
    const buttons = form.querySelectorAll('button');

    form.addEventListener('submit', async event => {
        event.preventDefault();
        buttons.forEach(b => { b.disabled = true; });
        box.setAttribute('aria-busy', 'true');
        answer.hidden = false;
        answer.textContent = 'Thinking…';

        try {
            const response = await postForm(form.dataset.url, {
                questionId: form.dataset.questionId,
                mode: event.submitter.value,
                code: form.elements.code.value,
                message: form.elements.message.value
            });
            if (response.redirected) throw new Error('Login expired');

            const reader = response.body.pipeThrough(new TextDecoderStream()).getReader();
            let text = '';

            for (;;) {
                const { done, value } = await reader.read();
                if (done) break;
                text += value;
                answer.textContent = text; // textContent, never innerHTML: the answer is only text
            }

            if (!text) answer.textContent = 'No answer came back. Try again.';
        } catch (e) {
            answer.textContent = 'The answer could not be loaded. Reload the page and try again.';
        } finally {
            buttons.forEach(b => { b.disabled = false; });
            box.removeAttribute('aria-busy');
        }
    });
})();
