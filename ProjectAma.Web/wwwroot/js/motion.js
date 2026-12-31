// ProjectAma: animations. GSAP (gsap.com) drives the numbers, bars and the roadmap, CSS the rest.
// Rules: only transform, opacity and filters move, so nothing on the page jumps. What is on the screen
// at the start is never hidden. People who ask their device for less motion get none of this.
(function () {
    if (!window.gsap || matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    // Runs once for each element, when it comes into view.
    function onView(selector, run, options) {
        const observer = new IntersectionObserver(entries => entries.forEach(entry => {
            if (!entry.isIntersecting) return;
            observer.unobserve(entry.target);
            run(entry.target);
        }), options);
        document.querySelectorAll(selector).forEach(el => observer.observe(el));
    }

    const isBelow = el => el.getBoundingClientRect().top > innerHeight * 0.9;

    // Blocks rise into place while the page scrolls. Only blocks below the screen start hidden.
    document.querySelectorAll('[data-reveal]').forEach(el => { if (isBelow(el)) el.classList.add('is-waiting'); });
    onView('[data-reveal]', el => {
        el.classList.remove('is-waiting');
        // Later hover effects shouldn't wait for the stagger.
        setTimeout(() => el.removeAttribute('data-reveal'), 1500);
    }, { threshold: 0.12 });

    // Morph: a heading condenses out of a blur. The filter blurs the letters and then cuts the blur
    // to a hard edge, which makes them look liquid until the blur is gone.
    const headings = [...document.querySelectorAll('[data-morph]')].filter(isBelow);
    if (headings.length) {
        document.body.insertAdjacentHTML('beforeend',
            `<svg width="0" height="0" style="position:absolute" aria-hidden="true">
                <filter id="morph" x="-5%" y="-20%" width="110%" height="140%">
                    <feGaussianBlur in="SourceGraphic" stdDeviation="0" result="blur" />
                    <feColorMatrix in="blur" values="1 0 0 0 0  0 1 0 0 0  0 0 1 0 0  0 0 0 18 -6" />
                </filter>
            </svg>`);
        const blur = document.querySelector('#morph feGaussianBlur');

        headings.forEach(el => el.classList.add('is-waiting'));
        onView('[data-morph].is-waiting', el => {
            el.classList.remove('is-waiting');
            const state = { blur: 11 };
            el.style.filter = 'url(#morph)';
            gsap.fromTo(el, { opacity: 0 }, { opacity: 1, duration: 0.5, clearProps: 'opacity' });
            gsap.to(state, {
                blur: 0, duration: 1, ease: 'power3.out',
                onUpdate: () => blur.setAttribute('stdDeviation', state.blur.toFixed(2)),
                onComplete: () => { el.style.filter = ''; }
            });
        }, { threshold: 0.4 });
    }

    // Pictures appear tile by tile, in a random order.
    document.querySelectorAll('[data-tiles]').forEach(shot => {
        if (!isBelow(shot)) return;
        const tiles = document.createElement('div');
        tiles.className = 'tiles';
        tiles.innerHTML = '<i></i>'.repeat(40);
        shot.append(tiles);
    });
    onView('.tiles', tiles => {
        gsap.to(tiles.children, {
            opacity: 0, duration: 0.45, ease: 'power1.inOut', delay: 0.25,
            stagger: { amount: 0.9, from: 'random' }, onComplete: () => tiles.remove()
        });
    }, { threshold: 0.25 });

    // Scramble: letters run through other letters and settle from left to right.
    const letters = 'abcdefghijklmnopqrstuvwxyz0123456789';
    function scramble(el, text = el.textContent) {
        clearInterval(el.scrambling);
        let frame = 0;
        const last = Math.max(8, text.length);
        el.scrambling = setInterval(() => {
            const done = Math.floor(++frame / last * text.length);
            el.textContent = text.slice(0, done) + [...text.slice(done)]
                .map(c => c === ' ' ? c : letters[Math.floor(Math.random() * letters.length)]).join('');
            if (frame >= last) {
                clearInterval(el.scrambling);
                el.textContent = text;
            }
        }, 26);
    }

    document.querySelectorAll('[data-scramble]').forEach(link => {
        const text = link.textContent;
        link.setAttribute('aria-label', text);
        link.addEventListener('pointerenter', () => scramble(link, text));
    });
    document.querySelectorAll('[data-scramble-in]').forEach(el => scramble(el));

    // The reflection on a metal button only travels while the button is on the screen.
    const metal = new IntersectionObserver(entries => entries.forEach(entry => {
        entry.target.classList.toggle('is-live', entry.isIntersecting);
    }));
    document.querySelectorAll('.btn-metal').forEach(button => metal.observe(button));

    // Progress bars grow from the left, and numbers count up to their value.
    onView('.bar i', bar => gsap.fromTo(bar, { scaleX: 0 }, { scaleX: 1, duration: 0.9, ease: 'power3.out' }), { threshold: 0.4 });

    document.querySelectorAll('[data-count]').forEach(el => {
        const end = Number(el.textContent);
        if (!end) return;
        const value = { n: 0 };
        gsap.to(value, { n: end, duration: 0.9, ease: 'power3.out', onUpdate: () => { el.textContent = Math.round(value.n); } });
    });

    // The 90 marks of the dashboard stand up one after another.
    onView('.rail', rail => gsap.from(rail.children, {
        scaleY: 0, transformOrigin: '50% 100%', duration: 0.5, ease: 'power3.out', stagger: 0.006
    }));

    // Roadmap: the line draws itself down through the stops.
    onView('.road', road => gsap.fromTo(road, { '--line-scale': 0 }, { '--line-scale': 1, duration: 1.4, ease: 'power2.inOut' }));

    // The text of a dropdown slides in while it opens.
    document.addEventListener('toggle', event => {
        const body = event.target.open && event.target.matches('.fold') && event.target.lastElementChild;
        if (body) gsap.fromTo(body, { y: -8, opacity: 0 }, { y: 0, opacity: 1, duration: 0.35, ease: 'power3.out', clearProps: 'all' });
    }, true);

    // Light rays lean a few degrees towards the pointer.
    const rays = document.querySelector('.rays');
    if (rays && matchMedia('(pointer: fine)').matches) {
        const lean = gsap.quickTo({ v: 0 }, 'v', {
            duration: 1.4, ease: 'power3.out',
            onUpdate() { rays.style.setProperty('--lean', `${this.targets()[0].v.toFixed(2)}deg`); }
        });
        addEventListener('pointermove', event => {
            if (scrollY < innerHeight) lean((event.clientX / innerWidth - 0.5) * 7);
        }, { passive: true });
    }

    // Hero dial: it walks through the 90 days by itself, and follows the pointer when it is on the dial.
    const dial = document.getElementById('dial');
    if (dial) {
        const marks = [...dial.querySelectorAll('line')];
        const [day, topic, role] = ['day', 'topic', 'role'].map(name => dial.querySelector(`.dial-face [data-${name}]`));
        let current = marks.findIndex(mark => mark.classList.contains('is-on'));
        let held = false;
        let onScreen = true;

        function show(index) {
            const mark = marks[index];
            const sameTopic = mark.dataset.topic === marks[current].dataset.topic;
            marks[current].classList.remove('is-on');
            mark.classList.add('is-on');
            current = index;
            day.textContent = index + 1;
            role.textContent = mark.dataset.role;
            if (sameTopic) return;
            scramble(topic, mark.dataset.topic);
            lightTopic();
        }

        // All days of the same topic are brighter.
        function lightTopic() {
            marks.forEach(mark => mark.classList.toggle('is-topic', mark.dataset.topic === marks[current].dataset.topic));
        }

        lightTopic();
        gsap.from(marks, { opacity: 0, duration: 0.5, stagger: 0.008, clearProps: 'opacity' });

        new IntersectionObserver(([entry]) => { onScreen = entry.isIntersecting; }).observe(dial);
        setInterval(() => { if (!held && onScreen && !document.hidden) show((current + 1) % marks.length); }, 1100);

        dial.addEventListener('pointermove', event => {
            const box = dial.getBoundingClientRect();
            const angle = Math.atan2(event.clientX - box.left - box.width / 2, -(event.clientY - box.top - box.height / 2));
            const index = Math.round(((angle * 180 / Math.PI + 360) % 360) / 4) % marks.length;
            held = true;
            if (index !== current) show(index);
        });
        dial.addEventListener('pointerleave', () => { held = false; });
    }
})();
