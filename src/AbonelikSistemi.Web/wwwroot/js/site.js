(function () {
    'use strict';

    function resetSubmitButtons(form) {
        delete form.dataset.submitting;
        var buttons = form.querySelectorAll('button:not([type]), button[type="submit"], input[type="submit"]');
        buttons.forEach(function (btn) {
            btn.disabled = false;
            btn.removeAttribute('aria-busy');
        });
    }

    document.addEventListener('submit', function (event) {
        var form = event.target;
        if (!(form instanceof HTMLFormElement)) {
            return;
        }

        var confirmMsg = form.dataset.confirm;
        if (confirmMsg && !window.confirm(confirmMsg)) {
            event.preventDefault();
            return;
        }

        if (event.defaultPrevented) {
            return;
        }

        var method = (form.getAttribute('method') || 'get').toLowerCase();
        if (method !== 'post') {
            return;
        }

        if (typeof window.jQuery !== 'undefined' && typeof window.jQuery(form).valid === 'function') {
            if (!window.jQuery(form).valid()) {
                return;
            }
        }

        if (form.dataset.submitting === 'true') {
            event.preventDefault();
            return;
        }

        form.dataset.submitting = 'true';
        var buttons = form.querySelectorAll('button:not([type]), button[type="submit"], input[type="submit"]');
        buttons.forEach(function (btn) {
            btn.disabled = true;
            btn.setAttribute('aria-busy', 'true');
        });

        window.setTimeout(function () {
            resetSubmitButtons(form);
        }, 4000);
    });

    window.addEventListener('pageshow', function () {
        document.querySelectorAll('form[data-submitting="true"]').forEach(resetSubmitButtons);
    });

    function syncMobileNav() {
        var mobileNavs = document.querySelectorAll('details.mobile-nav');
        if (mobileNavs.length === 0) {
            return;
        }
        var isMobile = window.matchMedia('(max-width: 960px)').matches;
        mobileNavs.forEach(function (nav) {
            if (!isMobile) {
                nav.setAttribute('open', '');
            } else if (!nav.dataset.initialized) {
                nav.removeAttribute('open');
            }
            nav.dataset.initialized = 'true';
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', syncMobileNav);
    } else {
        syncMobileNav();
    }
    window.addEventListener('resize', syncMobileNav);
})();
