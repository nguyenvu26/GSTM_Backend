window.setCookie = function (name, value, days) {
    let expires = "";
    if (days) {
        const date = new Date();
        date.setTime(date.getTime() + (days * 24 * 60 * 60 * 1000));
        expires = "; expires=" + date.toUTCString();
    }
    document.cookie = name + "=" + (value || "") + expires + "; path=/; secure; samesite=strict";
};

window.checkMainTab = function () {
    const tabId = Math.random().toString(36).substr(2, 9);
    let mainTabId = localStorage.getItem('mainTabId');

    if (!mainTabId) {
        localStorage.setItem('mainTabId', tabId);
        console.log(`[JS] Set main tab with ID: ${tabId}, Time: ${new Date().toLocaleString()}`);
        window.addEventListener('beforeunload', clearMainTab);
        window.addEventListener('unload', clearMainTab);
        return true;
    } else {
        console.log(`[JS] Not main tab, current main tab ID: ${mainTabId}, Time: ${new Date().toLocaleString()}`);
        return false;
    }
};

window.clearMainTab = function () {
    const currentTabId = localStorage.getItem('mainTabId');
    const tabId = document.body.dataset.tabId || currentTabId;
    if (currentTabId === tabId) {
        localStorage.removeItem('mainTabId');
        console.log(`[JS] Cleared mainTabId: ${tabId}, Time: ${new Date().toLocaleString()}`);
    }
};

// Lưu tabId vào body để sử dụng trong clearMainTab
document.body.dataset.tabId = Math.random().toString(36).substr(2, 9);