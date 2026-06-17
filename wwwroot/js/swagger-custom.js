(function () {
    const applyTheme = () => {
        const savedTheme = localStorage.getItem("theme") || "theme-light";
        document.body.classList.remove("theme-light", "theme-dark");
        document.body.classList.add(savedTheme);
    };

    // Run immediately when script loads to prevent flicker in Swagger
    applyTheme();

    // Run again when DOM is ready to make sure body is parsed
    document.addEventListener("DOMContentLoaded", applyTheme);

    // Dynamic sync if user toggles theme in another tab
    window.addEventListener("storage", function (e) {
        if (e.key === "theme") {
            applyTheme();
        }
    });
})();
