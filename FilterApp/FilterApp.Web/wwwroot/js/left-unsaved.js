// settings_left_unsaved (openspec/changes/filter-analytics, task 5.4.0): when the settings form was changed and its tab
// closes without saving, tell the app once. The beacon carries the form's antiforgery token; the store comes from the
// session. Nothing here may break the form: every failure is ignored.
(function () {
    var form = document.querySelector("form[data-left-unsaved]");
    if (!form || !navigator.sendBeacon || !window.FormData) return;
    var dirty = false, told = false;
    var mark = function () { dirty = true; };
    form.addEventListener("input", mark);
    form.addEventListener("change", mark);
    form.addEventListener("submit", function () { dirty = false; });
    window.addEventListener("pagehide", function () {
        if (!dirty || told) return;
        told = true;
        try {
            var data = new FormData();
            var token = form.querySelector("input[name='__RequestVerificationToken']");
            if (token) data.append(token.name, token.value);
            navigator.sendBeacon(form.getAttribute("data-left-unsaved"), data);
        } catch (e) { /* the admin never fails because of analytics */ }
    });
})();
