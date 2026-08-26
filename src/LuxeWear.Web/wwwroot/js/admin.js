(function () {
    const STORAGE_KEY = 'luxewear.admin.sidebarCollapsed';
    const mqDesktop = window.matchMedia('(min-width: 992px)');

    function isDesktop() {
        return mqDesktop.matches;
    }

    function setCollapsed(collapsed) {
        document.body.classList.toggle('sidebar-collapsed', collapsed && isDesktop());
        try {
            localStorage.setItem(STORAGE_KEY, collapsed ? '1' : '0');
        } catch (_) { /* ignore */ }

        document.querySelectorAll('[data-sidebar-collapse-icon]').forEach(function (icon) {
            icon.className = collapsed ? 'bi bi-chevron-double-right' : 'bi bi-chevron-double-left';
        });

        document.querySelectorAll('[data-sidebar-collapse-label]').forEach(function (label) {
            label.textContent = collapsed ? 'Expand' : 'Collapse';
        });

        const toggle = document.getElementById('adminMenuToggle');
        if (toggle) {
            const icon = toggle.querySelector('i');
            if (icon && isDesktop()) {
                icon.className = collapsed ? 'bi bi-layout-sidebar-inset' : 'bi bi-layout-sidebar';
            }
        }
    }

    function getStoredCollapsed() {
        try {
            return localStorage.getItem(STORAGE_KEY) === '1';
        } catch (_) {
            return false;
        }
    }

    document.addEventListener('DOMContentLoaded', function () {
        const sidebar = document.getElementById('adminSidebar');
        const overlay = document.getElementById('adminOverlay');
        const menuToggle = document.getElementById('adminMenuToggle');
        const collapseBtns = document.querySelectorAll('[data-sidebar-collapse]');

        setCollapsed(getStoredCollapsed());

        menuToggle?.addEventListener('click', function () {
            if (isDesktop()) {
                setCollapsed(!document.body.classList.contains('sidebar-collapsed'));
            } else {
                sidebar?.classList.toggle('open');
                overlay?.classList.toggle('show');
            }
        });

        collapseBtns.forEach(function (btn) {
            btn.addEventListener('click', function () {
                setCollapsed(!document.body.classList.contains('sidebar-collapsed'));
            });
        });

        overlay?.addEventListener('click', function () {
            sidebar?.classList.remove('open');
            overlay.classList.remove('show');
        });

        mqDesktop.addEventListener('change', function () {
            if (!isDesktop()) {
                document.body.classList.remove('sidebar-collapsed');
                const icon = menuToggle?.querySelector('i');
                if (icon) icon.className = 'bi bi-list';
            } else {
                sidebar?.classList.remove('open');
                overlay?.classList.remove('show');
                setCollapsed(getStoredCollapsed());
            }
        });

        document.querySelectorAll('.admin-alert').forEach(function (alert) {
            setTimeout(function () {
                alert.style.opacity = '0';
                alert.style.transition = 'opacity 0.3s';
                setTimeout(function () { alert.remove(); }, 300);
            }, 5000);
        });

        function setCatalogPreview(key, html) {
            document.querySelectorAll('[data-catalog-preview-box="' + key + '"]').forEach(function (box) {
                box.innerHTML = html || '';
                box.classList.toggle('has-media', !!html);
            });
        }

        document.querySelectorAll('[data-catalog-preview]').forEach(function (input) {
            input.addEventListener('change', function () {
                var file = input.files && input.files[0];
                var key = input.getAttribute('data-catalog-preview');
                if (!file || !key) return;
                var url = URL.createObjectURL(file);
                setCatalogPreview(key, '<img src="' + url + '" alt="Preview" />');
            });
        });

        document.querySelectorAll('[data-catalog-url]').forEach(function (input) {
            input.addEventListener('input', function () {
                var key = input.getAttribute('data-catalog-url');
                var val = (input.value || '').trim();
                setCatalogPreview(key, val ? '<img src="' + val + '" alt="Preview" />' : '');
            });
        });
    });
})();
