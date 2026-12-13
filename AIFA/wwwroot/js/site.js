/* =========================================================
   AIFA - shared front-end behaviour
   Animations never block navigation or form submission:
   - everything is progressive (the page works without this file)
   - transitions are CSS only and respect prefers-reduced-motion
========================================================= */
(function () {
    "use strict";

    var root = document.documentElement;
    var reduceMotion = window.matchMedia &&
        window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    root.classList.add("ax-js");

    // ------------------------------------------------------------
    // Reveal on scroll (fade / slide in)
    // ------------------------------------------------------------
    var revealSelector = [
        ".ax-reveal", ".organic-banner", ".dashboard-card", ".stat-card", ".content-card",
        ".prof-welcome", ".prof-hero", ".prof-stat-card", ".prof-panel",
        ".student-welcome", ".student-hero", ".reference-stat-card", ".reference-panel",
        ".reference-course-card", ".admin-panel", ".admin-stat", ".admin-welcome",
        ".manage-heading", ".manage-stat-card", ".manage-panel", ".course-management-card",
        ".feedback-form-card", ".ax-card", ".ax-stat", ".ax-hero", ".ax-chart-card"
    ].join(",");

    function setupReveal() {
        var items = Array.prototype.slice.call(document.querySelectorAll(revealSelector));

        if (!items.length) return;

        if (reduceMotion || !("IntersectionObserver" in window)) {
            items.forEach(function (el) { el.classList.add("ax-in"); });
            return;
        }

        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) return;
                var target = entry.target;
                target.classList.add("ax-in");
                observer.unobserve(target);

                // Remove the helper classes once the animation is over so the
                // element's own hover transitions are not slowed down.
                window.setTimeout(function () {
                    target.classList.remove("ax-pending", "ax-in");
                    target.style.transitionDelay = "";
                }, 1000);
            });
        }, { threshold: 0.08, rootMargin: "0px 0px -30px 0px" });

        items.forEach(function (el, index) {
            // small stagger between siblings, capped so nothing feels slow
            var siblingIndex = Array.prototype.indexOf.call(el.parentNode.children, el);
            el.style.transitionDelay = Math.min(siblingIndex, 6) * 60 + "ms";
            el.classList.add("ax-pending");
            observer.observe(el);
        });
    }

    // ------------------------------------------------------------
    // Animated counters:  <h2 data-count="42" data-decimals="1" data-suffix=" / 5">
    // ------------------------------------------------------------
    function formatNumber(value, decimals) {
        return Number(value).toLocaleString(undefined, {
            minimumFractionDigits: decimals,
            maximumFractionDigits: decimals
        });
    }

    function animateCounter(el) {
        var target = parseFloat(el.getAttribute("data-count"));
        if (isNaN(target)) return;

        var decimals = parseInt(el.getAttribute("data-decimals") || "0", 10);
        var suffix = el.getAttribute("data-suffix") || "";

        if (reduceMotion || target === 0) {
            el.textContent = formatNumber(target, decimals) + suffix;
            return;
        }

        var duration = 900;
        var start = null;

        function step(timestamp) {
            if (start === null) start = timestamp;
            var progress = Math.min((timestamp - start) / duration, 1);
            var eased = 1 - Math.pow(1 - progress, 3);
            el.textContent = formatNumber(target * eased, decimals) + suffix;
            if (progress < 1) window.requestAnimationFrame(step);
        }

        window.requestAnimationFrame(step);
    }

    function setupCounters() {
        var counters = document.querySelectorAll("[data-count]");

        if (!counters.length) return;

        if (!("IntersectionObserver" in window)) {
            counters.forEach(animateCounter);
            return;
        }

        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) return;
                animateCounter(entry.target);
                observer.unobserve(entry.target);
            });
        }, { threshold: 0.3 });

        counters.forEach(function (el) { observer.observe(el); });
    }

    window.AIFA = window.AIFA || {};
    window.AIFA.animateCounter = animateCounter;
    window.AIFA.formatNumber = formatNumber;

    // ------------------------------------------------------------
    // Sidebar (mobile off-canvas)
    // ------------------------------------------------------------
    function setupSidebar() {
        var button = document.getElementById("aifaMenuBtn");
        var backdrop = document.getElementById("aifaBackdrop");

        if (!button) return;

        function close() { document.body.classList.remove("ax-sidebar-open"); }

        button.addEventListener("click", function () {
            document.body.classList.toggle("ax-sidebar-open");
        });

        if (backdrop) backdrop.addEventListener("click", close);

        document.addEventListener("keydown", function (e) {
            if (e.key === "Escape") close();
        });
    }

    // ------------------------------------------------------------
    // Alerts: dismiss button + auto hide for success messages
    // ------------------------------------------------------------
    function dismiss(alertEl) {
        alertEl.classList.add("ax-alert-hide");
        window.setTimeout(function () {
            if (alertEl.parentNode) alertEl.parentNode.removeChild(alertEl);
        }, 300);
    }

    function setupAlerts() {
        document.addEventListener("click", function (e) {
            var close = e.target.closest ? e.target.closest(".ax-alert-close") : null;
            if (close) dismiss(close.closest(".ax-alert"));
        });

        document.querySelectorAll(".ax-alert-success").forEach(function (el) {
            window.setTimeout(function () { dismiss(el); }, 8000);
        });
    }

    // ------------------------------------------------------------
    // Confirmation dialog:  <form data-confirm="Delete this?" data-confirm-ok="Delete">
    // ------------------------------------------------------------
    var pendingConfirm = null;

    function showConfirm(options, onOk) {
        var modalEl = document.getElementById("aifaConfirmModal");

        if (!modalEl || !window.bootstrap || !window.bootstrap.Modal) {
            if (window.confirm(options.text)) onOk();
            return;
        }

        document.getElementById("aifaConfirmTitle").textContent = options.title || "Are you sure?";
        document.getElementById("aifaConfirmText").textContent = options.text || "";
        document.getElementById("aifaConfirmOkText").textContent = options.okText || "Yes, continue";

        var okButton = document.getElementById("aifaConfirmOk");
        okButton.className = "ax-btn " + (options.danger === false ? "ax-btn-primary" : "ax-btn-danger");

        var modal = window.bootstrap.Modal.getOrCreateInstance(modalEl);
        pendingConfirm = onOk;
        modal.show();
    }

    function setupConfirm() {
        var okButton = document.getElementById("aifaConfirmOk");

        if (okButton) {
            okButton.addEventListener("click", function () {
                var action = pendingConfirm;
                pendingConfirm = null;

                var modalEl = document.getElementById("aifaConfirmModal");
                var modal = window.bootstrap.Modal.getInstance(modalEl);
                if (modal) modal.hide();

                if (action) action();
            });
        }

        document.addEventListener("submit", function (e) {
            var form = e.target;

            if (!(form instanceof HTMLFormElement)) return;

            var message = form.getAttribute("data-confirm");

            if (!message || form.getAttribute("data-confirmed") === "1") return;

            e.preventDefault();
            e.stopImmediatePropagation();

            showConfirm({
                title: form.getAttribute("data-confirm-title"),
                text: message,
                okText: form.getAttribute("data-confirm-ok"),
                danger: form.getAttribute("data-confirm-danger") !== "false"
            }, function () {
                form.setAttribute("data-confirmed", "1");
                if (form.requestSubmit) form.requestSubmit(); else form.submit();
            });
        }, true);
    }

    // ------------------------------------------------------------
    // Loading state for submit buttons (never cancels the submit)
    // ------------------------------------------------------------
    function setLoading(button) {
        if (button.classList.contains("is-loading")) return;
        button.classList.add("is-loading");
        button.disabled = true;
    }

    function setupLoadingButtons() {
        document.addEventListener("submit", function (e) {
            var form = e.target;

            if (!(form instanceof HTMLFormElement) || form.hasAttribute("data-no-loading")) return;

            // Run after every other handler (validation may cancel the submit).
            window.setTimeout(function () {
                if (e.defaultPrevented) return;

                form.querySelectorAll("button[type=submit], input[type=submit]")
                    .forEach(function (b) {
                        if (!b.hasAttribute("data-no-loading")) setLoading(b);
                    });
            }, 0);
        });

        // Coming back with the browser Back button must not leave buttons disabled.
        window.addEventListener("pageshow", function (e) {
            if (!e.persisted) return;

            document.querySelectorAll(".is-loading").forEach(function (b) {
                b.classList.remove("is-loading");
                b.disabled = false;
            });
        });
    }

    // ------------------------------------------------------------
    // Page transition: fade out on internal link clicks.
    // Navigation is never delayed or prevented.
    // ------------------------------------------------------------
    function setupPageTransitions() {
        if (reduceMotion) return;

        document.addEventListener("click", function (e) {
            var link = e.target.closest ? e.target.closest("a[href]") : null;

            if (!link || e.defaultPrevented) return;
            if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey || e.button !== 0) return;
            if (link.target && link.target !== "_self") return;
            if (link.hasAttribute("download") || link.hasAttribute("data-bs-toggle")) return;

            var href = link.getAttribute("href");

            if (!href || href.charAt(0) === "#" || href.indexOf("javascript:") === 0) return;
            if (link.origin !== window.location.origin) return;
            if (link.pathname === window.location.pathname &&
                link.search === window.location.search) return;

            document.body.classList.add("ax-leaving");
        });

        window.addEventListener("pageshow", function () {
            document.body.classList.remove("ax-leaving");
        });
    }

    // ------------------------------------------------------------
    // Password visibility toggle:  <button data-toggle-password="#password">
    // ------------------------------------------------------------
    function setupPasswordToggle() {
        document.addEventListener("click", function (e) {
            var button = e.target.closest ? e.target.closest("[data-toggle-password]") : null;
            if (!button) return;

            var input = document.querySelector(button.getAttribute("data-toggle-password"));
            if (!input) return;

            var show = input.type === "password";
            input.type = show ? "text" : "password";

            var icon = button.querySelector("i");
            if (icon) icon.className = show ? "fa-regular fa-eye-slash" : "fa-regular fa-eye";
        });
    }

    // ------------------------------------------------------------
    document.addEventListener("DOMContentLoaded", function () {
        document.body.classList.add("ax-ready");

        setupReveal();
        setupCounters();
        setupSidebar();
        setupAlerts();
        setupConfirm();
        setupLoadingButtons();
        setupPageTransitions();
        setupPasswordToggle();
    });
})();
