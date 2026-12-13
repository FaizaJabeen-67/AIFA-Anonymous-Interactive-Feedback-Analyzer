(function () {
    "use strict";

    var nav = document.getElementById("lpNav");
    var top = document.getElementById("lpTop");

    function onScroll() {
        var y = window.scrollY || document.documentElement.scrollTop;
        if (nav) nav.classList.toggle("is-visible", y > 420);
        if (top) top.classList.toggle("is-visible", y > 700);
    }

    window.addEventListener("scroll", onScroll, { passive: true });
    onScroll();

    var items = document.querySelectorAll(".lp-reveal");

    if (!("IntersectionObserver" in window)) {
        items.forEach(function (el) { el.classList.add("is-in"); });
        return;
    }

    document.documentElement.classList.add("lp-js");

    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (!entry.isIntersecting) return;
            entry.target.classList.add("is-in");
            observer.unobserve(entry.target);
        });
    }, { threshold: 0.12 });

    items.forEach(function (el) {
        var index = Array.prototype.indexOf.call(el.parentNode.children, el);
        el.style.transitionDelay = Math.min(index, 5) * 90 + "ms";
        observer.observe(el);
    });
})();
