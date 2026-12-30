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

// Forms with data-confirm ask before they are sent.
document.addEventListener('submit', event => {
    const question = event.target.dataset.confirm;
    if (question && !confirm(question)) event.preventDefault();
});

// "Ask Claude" on the question page: show the answer while it is being written.
(function () {
    const form = document.getElementById('aiForm');
    if (!form) return;

    const answer = document.getElementById('aiAnswer');
    const buttons = form.querySelectorAll('button');

    form.addEventListener('submit', async event => {
        event.preventDefault();
        buttons.forEach(b => { b.disabled = true; });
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
        }
    });
})();
