document.addEventListener('DOMContentLoaded', function () {
    if (window.Blazor && window.Blazor._internal) {
        window.Blazor._internal.reconnect = function () {
            console.log("Blazor reconnect attempt blocked.");
            return Promise.resolve(false);
        };

        window.Blazor._internal.showReconnect = function () {
            console.log("Reconnect UI suppressed.");
            return false;
        };
    } else {
        console.warn("Blazor._internal not available. Retrying in 100ms...");
        setTimeout(arguments.callee, 100); // Thử lại sau 100ms nếu Blazor chưa sẵn sàng
    }
});