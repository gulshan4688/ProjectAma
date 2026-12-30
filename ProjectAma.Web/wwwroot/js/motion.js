// ProjectAma: animations, with GSAP (gsap.com).
// Rules: only transform and opacity move, so nothing on the page jumps. Text is never hidden
// to be shown later. People who ask their device for less motion get none of this.
(function () {
    if (!window.gsap || matchMedia('(prefers-reduced-motion: reduce)').matches) return;

    // Progress bars grow from the left when they come into view.
    const bars = new IntersectionObserver(entries => {
        const visible = entries.filter(e => e.isIntersecting).map(e => e.target);
        if (!visible.length) return;
        visible.forEach(bar => bars.unobserve(bar));
        gsap.fromTo(visible, { scaleX: 0 }, { scaleX: 1, duration: 0.8, ease: 'power3.out', stagger: 0.03 });
    }, { threshold: 0.4 });
    document.querySelectorAll('.bar i').forEach(bar => bars.observe(bar));

    // Dashboard numbers count up to their value.
    document.querySelectorAll('[data-count]').forEach(el => {
        const end = Number(el.textContent);
        if (!end) return;
        const value = { n: 0 };
        gsap.to(value, { n: end, duration: 0.7, ease: 'power2.out', onUpdate: () => { el.textContent = Math.round(value.n); } });
    });

    // Roadmap: the line draws itself down through the stops.
    const road = document.querySelector('.road');
    if (road) {
        gsap.fromTo(road, { '--line': 0 }, { '--line': 1, duration: 1.1, ease: 'power2.inOut' });
        gsap.from(road.children, { x: -8, duration: 0.5, ease: 'power3.out', stagger: 0.035 });
    }

    // A small pop on the box that was just ticked.
    document.addEventListener('change', event => {
        if (event.target.matches('input[data-stage]') && event.target.checked)
            gsap.fromTo(event.target, { scale: 0.7 }, { scale: 1, duration: 0.45, ease: 'back.out(3)' });
    });

    // The text of a dropdown slides in while it opens.
    document.addEventListener('toggle', event => {
        const body = event.target.open && event.target.querySelector('.practice-body');
        if (body) gsap.fromTo(body, { y: -6 }, { y: 0, duration: 0.3, ease: 'power3.out' });
    }, true);
})();
