'use strict';

// ── Active nav link highlight ────────────────────────────────
document.addEventListener('DOMContentLoaded', function () {
    const path = window.location.pathname.toLowerCase();
    document.querySelectorAll('.sidebar-link').forEach(function (link) {
        const href = (link.getAttribute('href') || '').toLowerCase();
        if (href && path.startsWith(href) && href !== '/') {
            link.classList.add('active');
        }
    });
});

// ── Auto-dismiss alerts ──────────────────────────────────────
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('.alert-success, .alert-danger').forEach(function (el) {
        setTimeout(function () {
            const a = bootstrap.Alert.getOrCreateInstance(el);
            if (a) a.close();
        }, 5000);
    });
});

// ── Mobile sidebar toggle ────────────────────────────────────
document.addEventListener('DOMContentLoaded', function () {
    const toggleBtn = document.getElementById('sidebarToggleTop');
    const sidebar   = document.getElementById('sidebar');
    if (toggleBtn && sidebar) {
        toggleBtn.addEventListener('click', function () {
            sidebar.classList.toggle('show');
        });
    }
    // Close on outside click (mobile)
    document.addEventListener('click', function (e) {
        if (sidebar && sidebar.classList.contains('show') &&
            !sidebar.contains(e.target) && e.target !== toggleBtn) {
            sidebar.classList.remove('show');
        }
    });
});

// ── Tooltips ─────────────────────────────────────────────────
document.addEventListener('DOMContentLoaded', function () {
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(function (el) {
        new bootstrap.Tooltip(el);
    });
});
