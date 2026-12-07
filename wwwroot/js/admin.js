// Admin Dashboard Scripts
document.addEventListener('DOMContentLoaded', () => {
    // 1. Mobile Drawer Navigation Toggle
    const sidebar = document.getElementById('adminSidebar');
    const sidebarToggle = document.getElementById('adminSidebarToggle');
    const sidebarClose = document.getElementById('adminSidebarClose');
    const backdrop = document.getElementById('adminBackdrop');

    function openAdminDrawer() {
        if (sidebar) sidebar.classList.add('open');
        if (backdrop) backdrop.classList.add('active');
        document.body.style.overflow = 'hidden'; // Prevent background scroll on mobile
    }

    function closeAdminDrawer() {
        if (sidebar) sidebar.classList.remove('open');
        if (backdrop) backdrop.classList.remove('active');
        document.body.style.overflow = '';
    }

    if (sidebarToggle) {
        sidebarToggle.addEventListener('click', (e) => {
            e.stopPropagation();
            if (sidebar && sidebar.classList.contains('open')) {
                closeAdminDrawer();
            } else {
                openAdminDrawer();
            }
        });
    }

    if (sidebarClose) {
        sidebarClose.addEventListener('click', closeAdminDrawer);
    }

    if (backdrop) {
        backdrop.addEventListener('click', closeAdminDrawer);
    }

    // Close on Escape key
    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape' && sidebar && sidebar.classList.contains('open')) {
            closeAdminDrawer();
        }
    });

    // Close drawer if screen resizes to desktop width (> 992px)
    window.addEventListener('resize', () => {
        if (window.innerWidth > 992 && sidebar && sidebar.classList.contains('open')) {
            closeAdminDrawer();
        }
    });

    // Auto-close drawer on mobile when clicking nav items
    const navLinks = document.querySelectorAll('.admin-nav-item');
    navLinks.forEach(link => {
        link.addEventListener('click', () => {
            if (window.innerWidth <= 992) {
                closeAdminDrawer();
            }
        });
    });

    // 2. Image Preview Helper for file inputs
    const imageInputs = document.querySelectorAll('.image-preview-input');
    imageInputs.forEach(input => {
        input.addEventListener('change', (e) => {
            const targetPreviewId = input.getAttribute('data-preview-target');
            const previewEl = document.getElementById(targetPreviewId);
            if (previewEl && input.files && input.files[0]) {
                const reader = new FileReader();
                reader.onload = (event) => {
                    previewEl.src = event.target.result;
                    previewEl.style.display = 'block';
                };
                reader.readAsDataURL(input.files[0]);
            }
        });
    });

    // Confirm Delete
    const deleteForms = document.querySelectorAll('.confirm-delete-form');
    deleteForms.forEach(form => {
        form.addEventListener('submit', (e) => {
            if (!confirm('Are you sure you want to permanently delete this item?')) {
                e.preventDefault();
            }
        });
    });
});
