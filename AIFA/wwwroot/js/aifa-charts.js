/* =========================================================
   AIFA - statistics charts (Chart.js)
   Every number comes from the JSON produced by StatisticsService,
   either embedded in the page or fetched from /api/StatisticsApi/summary.
========================================================= */
(function () {
    "use strict";

    var palette = {
        green: "#168354", darkGreen: "#103d2e", lime: "#8fd16a", mint: "#c1ed94",
        amber: "#f2a93b", red: "#d9534f", blue: "#3b82c4", violet: "#7c5cc4", grey: "#cfd8d2"
    };

    var charts = {};
    var currentSummary = null;

    function canvas(id) { return document.getElementById(id); }

    function upsert(id, config) {
        var el = canvas(id);
        if (!el || typeof Chart === "undefined") return;

        if (charts[id]) {
            charts[id].data = config.data;
            charts[id].update();
            return;
        }

        charts[id] = new Chart(el.getContext("2d"), config);
    }

    function baseOptions() {
        return {
            responsive: true,
            maintainAspectRatio: false,
            animation: { duration: 900, easing: "easeOutQuart" },
            plugins: { legend: { labels: { usePointStyle: true, boxWidth: 8 } } }
        };
    }

    function ratingScale() {
        return { min: 0, max: 5, ticks: { stepSize: 1 }, grid: { color: "#eef2ef" } };
    }

    function setEmpty(id, isEmpty) {
        var el = canvas(id);
        if (!el) return;
        var wrap = el.closest(".ax-chart-body");
        if (!wrap) return;
        wrap.classList.toggle("ax-chart-empty", isEmpty);
    }

    function renderCharts(s) {
        var hasData = s.totalFeedback > 0;

        // Sentiment doughnut
        setEmpty("chartSentiment", !hasData);
        upsert("chartSentiment", {
            type: "doughnut",
            data: {
                labels: ["Positive", "Neutral", "Negative"],
                datasets: [{
                    data: [s.positive, s.neutral, s.negative],
                    backgroundColor: [palette.green, palette.amber, palette.red],
                    borderWidth: 0, hoverOffset: 8
                }]
            },
            options: Object.assign(baseOptions(), {
                cutout: "66%",
                plugins: { legend: { position: "bottom", labels: { usePointStyle: true, boxWidth: 8 } } }
            })
        });

        // Weekly trend
        setEmpty("chartTrend", s.trend.length === 0);
        upsert("chartTrend", {
            type: "line",
            data: {
                labels: s.trend.map(function (t) { return t.label; }),
                datasets: [
                    {
                        label: "Average rating", yAxisID: "yRating",
                        data: s.trend.map(function (t) { return t.averageRating; }),
                        borderColor: palette.green, backgroundColor: "rgba(22,131,84,.12)",
                        fill: true, tension: .35, pointRadius: 4, pointBackgroundColor: "#fff",
                        pointBorderColor: palette.green, pointBorderWidth: 2
                    },
                    {
                        label: "Submissions", yAxisID: "yCount", type: "bar",
                        data: s.trend.map(function (t) { return t.count; }),
                        backgroundColor: "rgba(143,209,106,.45)", borderRadius: 6, maxBarThickness: 28
                    }
                ]
            },
            options: Object.assign(baseOptions(), {
                interaction: { mode: "index", intersect: false },
                scales: {
                    yRating: Object.assign(ratingScale(), { position: "left" }),
                    yCount: { position: "right", beginAtZero: true, grid: { display: false }, ticks: { precision: 0 } },
                    x: { grid: { display: false } }
                }
            })
        });

        // Category averages
        setEmpty("chartCategories", !hasData);
        upsert("chartCategories", {
            type: "radar",
            data: {
                labels: s.categories.map(function (c) { return c.name; }),
                datasets: [{
                    label: "Average rating",
                    data: s.categories.map(function (c) { return c.average; }),
                    backgroundColor: "rgba(22,131,84,.18)", borderColor: palette.green,
                    pointBackgroundColor: palette.green, borderWidth: 2
                }]
            },
            options: Object.assign(baseOptions(), {
                scales: { r: { min: 0, max: 5, ticks: { stepSize: 1, backdropColor: "transparent" } } },
                plugins: { legend: { display: false } }
            })
        });

        // Rating distribution
        setEmpty("chartDistribution", !hasData);
        upsert("chartDistribution", {
            type: "bar",
            data: {
                labels: s.ratingDistribution.map(function (b) { return b.rating + " \u2605"; }),
                datasets: [{
                    label: "Submissions",
                    data: s.ratingDistribution.map(function (b) { return b.count; }),
                    backgroundColor: [palette.red, "#e98a4d", palette.amber, palette.lime, palette.green],
                    borderRadius: 8
                }]
            },
            options: Object.assign(baseOptions(), {
                plugins: { legend: { display: false } },
                scales: { y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: "#eef2ef" } }, x: { grid: { display: false } } }
            })
        });

        // Course-wise average
        setEmpty("chartCourses", s.courses.length === 0);
        upsert("chartCourses", {
            type: "bar",
            data: {
                labels: s.courses.map(function (c) { return c.courseName; }),
                datasets: [{
                    label: "Average rating",
                    data: s.courses.map(function (c) { return c.averageRating; }),
                    backgroundColor: s.courses.map(function (c) {
                        return c.feedbackCount === 0 ? palette.grey
                            : c.averageRating >= 4 ? palette.green
                            : c.averageRating < 3 ? palette.red : palette.amber;
                    }),
                    borderRadius: 8, maxBarThickness: 44
                }]
            },
            options: Object.assign(baseOptions(), {
                indexAxis: "y",
                plugins: { legend: { display: false } },
                scales: { x: ratingScale(), y: { grid: { display: false } } }
            })
        });

        // Professor-wise (only present on the admin page)
        if (canvas("chartProfessors")) {
            setEmpty("chartProfessors", s.professors.length === 0);
            upsert("chartProfessors", {
                type: "bar",
                data: {
                    labels: s.professors.map(function (p) { return p.professorName; }),
                    datasets: [
                        { label: "Positive", data: s.professors.map(function (p) { return p.positive; }), backgroundColor: palette.green, borderRadius: 4 },
                        { label: "Neutral", data: s.professors.map(function (p) { return p.neutral; }), backgroundColor: palette.amber, borderRadius: 4 },
                        { label: "Negative", data: s.professors.map(function (p) { return p.negative; }), backgroundColor: palette.red, borderRadius: 4 }
                    ]
                },
                options: Object.assign(baseOptions(), {
                    scales: {
                        x: { stacked: true, grid: { display: false } },
                        y: { stacked: true, beginAtZero: true, ticks: { precision: 0 }, grid: { color: "#eef2ef" } }
                    }
                })
            });
        }
    }

    // [data-stat="averageRating"] [data-decimals="1"] [data-suffix=" / 5"]
    function updateStats(s) {
        document.querySelectorAll("[data-stat]").forEach(function (el) {
            var value = s[el.getAttribute("data-stat")];
            if (typeof value !== "number") return;

            el.setAttribute("data-count", value);
            window.AIFA.animateCounter(el);
        });

        document.querySelectorAll("[data-stat-bar]").forEach(function (el) {
            var value = s[el.getAttribute("data-stat-bar")];
            if (typeof value === "number") el.style.width = Math.max(0, Math.min(100, value)) + "%";
        });
    }

    function esc(value) {
        var div = document.createElement("div");
        div.textContent = value == null ? "" : String(value);
        return div.innerHTML;
    }

    function chip(avg, count) {
        if (!count) return '<span class="ax-chip ax-chip-muted">No feedback</span>';
        if (avg >= 4) return '<span class="ax-chip ax-chip-good">Strong</span>';
        if (avg < 3) return '<span class="ax-chip ax-chip-bad">Needs attention</span>';
        return '<span class="ax-chip ax-chip-mid">Moderate</span>';
    }

    function renderTables(s) {
        var courses = document.querySelector('[data-live-table="courses"] tbody');
        if (courses) {
            courses.innerHTML = s.courses.length === 0
                ? '<tr><td colspan="7" class="text-center text-muted">No courses yet.</td></tr>'
                : s.courses.map(function (c) {
                    return "<tr><td><strong>" + esc(c.courseName) + "</strong><br><small class=\"text-muted\">" + esc(c.courseCode) + "</small></td>" +
                        "<td>" + esc(c.professorName) + "</td><td>" + c.feedbackCount + "</td>" +
                        "<td>" + (c.feedbackCount ? c.averageRating.toFixed(2) + " / 5" : "&mdash;") + "</td>" +
                        "<td>" + c.positive + " / " + c.neutral + " / " + c.negative + "</td>" +
                        "<td>" + c.reExplanationRequests + "</td><td>" + chip(c.averageRating, c.feedbackCount) + "</td></tr>";
                }).join("");
        }

        var professors = document.querySelector('[data-live-table="professors"] tbody');
        if (professors) {
            professors.innerHTML = s.professors.length === 0
                ? '<tr><td colspan="6" class="text-center text-muted">No professors with courses yet.</td></tr>'
                : s.professors.map(function (p) {
                    return "<tr><td><strong>" + esc(p.professorName) + "</strong></td><td>" + p.courseCount + "</td>" +
                        "<td>" + p.feedbackCount + "</td><td>" + (p.feedbackCount ? p.averageRating.toFixed(2) + " / 5" : "&mdash;") + "</td>" +
                        "<td>" + p.positive + " / " + p.neutral + " / " + p.negative + "</td><td>" + chip(p.averageRating, p.feedbackCount) + "</td></tr>";
                }).join("");
        }

        var weakest = document.querySelector('[data-live-table="weakest"] tbody');
        if (weakest) {
            weakest.innerHTML = s.weakestLectures.length === 0
                ? '<tr><td colspan="4" class="text-center text-muted">Not enough feedback yet.</td></tr>'
                : s.weakestLectures.map(function (l) {
                    return "<tr><td><strong>" + esc(l.lectureTitle) + "</strong><br><small class=\"text-muted\">" + esc(l.courseName) + "</small></td>" +
                        "<td>" + l.feedbackCount + "</td><td>" + l.averageRating.toFixed(2) + " / 5</td><td>" + l.reExplanationRequests + "</td></tr>";
                }).join("");
        }
    }

    function apply(summary) {
        currentSummary = summary;
        renderCharts(summary);
        updateStats(summary);
        renderTables(summary);
    }

    function refresh(url) {
        var indicator = document.querySelector("[data-refresh-state]");
        if (indicator) indicator.classList.add("ax-spin");

        return fetch(url, { credentials: "same-origin", headers: { "Accept": "application/json" } })
            .then(function (response) {
                if (!response.ok) throw new Error("Statistics request failed (" + response.status + ")");
                return response.json();
            })
            .then(apply)
            .catch(function (error) { console.error(error); })
            .finally(function () { if (indicator) indicator.classList.remove("ax-spin"); });
    }

    function debounce(fn, wait) {
        var timer = null;
        return function () {
            window.clearTimeout(timer);
            timer = window.setTimeout(fn, wait);
        };
    }

    // Public API used by the statistics views.
    window.AIFACharts = {
        init: function (initialSummary, apiUrl) {
            if (typeof Chart !== "undefined") {
                Chart.defaults.font.family = '"Segoe UI", Arial, sans-serif';
                Chart.defaults.color = "#4d6157";
            }

            // First paint: charts only. Counters and tables are already rendered
            // by the server and are animated by site.js.
            currentSummary = initialSummary;
            renderCharts(initialSummary);

            var reload = debounce(function () { refresh(apiUrl); }, 500);
            document.addEventListener("aifa:feedback", reload);

            document.querySelectorAll("[data-refresh-stats]").forEach(function (b) {
                b.addEventListener("click", function () { refresh(apiUrl); });
            });
        },
        refresh: refresh
    };
})();
