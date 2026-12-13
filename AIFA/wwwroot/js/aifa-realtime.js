/* =========================================================
   AIFA - SignalR client (professors and administrators)
   Receives "ReceiveFeedbackNotification" from /hubs/feedback,
   shows a toast and raises a DOM event so statistics pages
   can refresh themselves.
========================================================= */
(function () {
    "use strict";

    if (typeof signalR === "undefined") {
        console.error("SignalR client library failed to load.");
        return;
    }

    var stack = document.getElementById("aifa-notification-stack");

    function showToast(notification) {
        if (!stack) return;

        var toast = document.createElement("div");
        toast.className = "ax-toast";
        toast.setAttribute("role", "status");

        var icon = document.createElement("i");
        icon.className = "fa-solid fa-bell";

        var body = document.createElement("div");

        var heading = document.createElement("strong");
        heading.textContent = notification.message || "New feedback received.";

        var details = document.createElement("span");
        details.textContent = (notification.courseName || "Course") + " \u2014 " +
            (notification.lectureTitle || "Lecture");

        body.appendChild(heading);
        body.appendChild(details);
        toast.appendChild(icon);
        toast.appendChild(body);
        stack.prepend(toast);

        window.setTimeout(function () {
            toast.classList.add("ax-toast-hide");
            window.setTimeout(function () { toast.remove(); }, 300);
        }, 7000);
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/feedback")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveFeedbackNotification", function (notification) {
        showToast(notification);
        document.dispatchEvent(new CustomEvent("aifa:feedback", { detail: notification }));
    });

    function setLiveState(state) {
        document.querySelectorAll("[data-live-indicator]").forEach(function (el) {
            el.setAttribute("data-state", state);
            var label = el.querySelector("[data-live-label]");
            if (label) label.textContent = state === "online" ? "Live updates on" : "Reconnecting...";
        });
    }

    connection.onreconnecting(function () { setLiveState("offline"); });
    connection.onreconnected(function () { setLiveState("online"); });

    function start() {
        connection.start()
            .then(function () { setLiveState("online"); })
            .catch(function (error) {
                console.error("SignalR connection failed:", error);
                setLiveState("offline");
                window.setTimeout(start, 5000);
            });
    }

    start();
})();
