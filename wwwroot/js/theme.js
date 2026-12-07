// Theme Management (Zero-Flash Dark / Light / System)
(function () {
    const STORAGE_KEY = 'portfolio-theme-preference';

    function getPreferredTheme() {
        const stored = localStorage.getItem(STORAGE_KEY);
        if (stored) return stored;
        return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    }

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
        localStorage.setItem(STORAGE_KEY, theme);
        
        // Update all toggle button icons
        document.querySelectorAll('.theme-toggle-icon').forEach(icon => {
            if (theme === 'dark') {
                icon.className = 'theme-toggle-icon fa-solid fa-moon';
            } else {
                icon.className = 'theme-toggle-icon fa-solid fa-sun';
            }
        });
    }

    // Toggle function
    window.toggleTheme = function () {
        const current = document.documentElement.getAttribute('data-theme') || 'dark';
        const next = current === 'dark' ? 'light' : 'dark';
        applyTheme(next);
    };

    // Listen for OS theme changes
    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', e => {
        if (!localStorage.getItem(STORAGE_KEY)) {
            applyTheme(e.matches ? 'dark' : 'light');
        }
    });

    // Initial check on DOMContentLoaded
    document.addEventListener('DOMContentLoaded', () => {
        applyTheme(getPreferredTheme());
    });
})();
