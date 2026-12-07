// Public Portfolio Scripts:
// 1. Navbar Pill Indicator Tracking & Mobile Popup Menu
// 2. Interactive Grouped & Color-Shifting Animated Dots (Navbar + Hero Portrait)
// 3. Continuous Auto-Scrolling Carousels (Pause on Hover / Touch Swipe Support)
// 4. Skill & Project Category Filtering
// 5. Contact Form AJAX Submission

document.addEventListener('DOMContentLoaded', () => {
    // =========================================================
    // 1. NAVBAR ACTIVE PILL INDICATOR & MOBILE POPUP MENU
    // =========================================================
    const navPillWrapper = document.querySelector('.nav-pill-wrapper');
    const navIndicatorPill = document.getElementById('navIndicatorPill');
    const navIndicatorGlow = document.getElementById('navIndicatorGlow');
    const activeToggle = document.querySelector('.nav-toggle.active');

    function syncNavbarIndicators() {
        if (!navPillWrapper || !activeToggle || !navIndicatorPill || !navIndicatorGlow) return;
        const left = activeToggle.offsetLeft;
        const width = activeToggle.offsetWidth;
        const glowWidth = navIndicatorGlow.offsetWidth || 24;

        navIndicatorPill.style.width = width + 'px';
        navIndicatorPill.style.left = '0px';
        navIndicatorPill.style.transform = `translateX(${left}px)`;

        const glowX = left + (width / 2) - (glowWidth / 2);
        navIndicatorGlow.style.transform = `translateX(${glowX}px)`;
    }

    syncNavbarIndicators();
    window.addEventListener('resize', syncNavbarIndicators);

    const mobileBtn = document.getElementById('mobileMenuToggle');
    const mobilePopup = document.getElementById('mobilePopupMenu');
    const navBackdrop = document.getElementById('navBackdrop');

    function closeMobileMenu() {
        if (mobilePopup) {
            mobilePopup.classList.remove('open');
            mobilePopup.setAttribute('aria-hidden', 'true');
        }
        if (navBackdrop) navBackdrop.classList.remove('active');
        if (mobileBtn) {
            mobileBtn.setAttribute('aria-expanded', 'false');
            const icon = mobileBtn.querySelector('i');
            if (icon) {
                icon.classList.remove('fa-xmark');
                icon.classList.add('fa-bars');
            }
        }
    }

    function openMobileMenu() {
        if (mobilePopup) {
            mobilePopup.classList.add('open');
            mobilePopup.setAttribute('aria-hidden', 'false');
        }
        if (navBackdrop) navBackdrop.classList.add('active');
        if (mobileBtn) {
            mobileBtn.setAttribute('aria-expanded', 'true');
            const icon = mobileBtn.querySelector('i');
            if (icon) {
                icon.classList.remove('fa-bars');
                icon.classList.add('fa-xmark');
            }
        }
    }

    if (mobileBtn && mobilePopup) {
        mobileBtn.addEventListener('click', (e) => {
            e.stopPropagation();
            if (mobilePopup.classList.contains('open')) {
                closeMobileMenu();
            } else {
                openMobileMenu();
            }
        });

        if (navBackdrop) navBackdrop.addEventListener('click', closeMobileMenu);
        mobilePopup.querySelectorAll('a').forEach(link => link.addEventListener('click', closeMobileMenu));
        document.addEventListener('keydown', (e) => {
            if (e.key === 'Escape' && mobilePopup.classList.contains('open')) closeMobileMenu();
        });
        window.addEventListener('resize', () => {
            if (window.innerWidth > 991 && mobilePopup.classList.contains('open')) closeMobileMenu();
        });
    }

    // =========================================================
    // 2. INTERACTIVE ANIMATED DOTS (SCOPED TO NAVBAR & HERO PICTURE)
    // =========================================================
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function getDotPalettes() {
        const isLight = document.documentElement.getAttribute('data-theme') === 'light';
        if (isLight) {
            return [
                [[16, 16, 16], [59, 130, 246]],
                [[79, 70, 229], [14, 165, 233]],
                [[13, 148, 136], [16, 16, 16]],
                [[107, 114, 128], [99, 102, 241]]
            ];
        }
        return [
            [[242, 242, 242], [147, 197, 253]], // Pearl white <-> Ice blue
            [[103, 232, 249], [129, 140, 248]], // Soft cyan <-> Indigo
            [[196, 181, 253], [244, 114, 182]], // Lavender <-> Soft rose
            [[110, 231, 183], [253, 230, 138]]  // Mint emerald <-> Warm gold
        ];
    }

    function lerpColor(c1, c2, t) {
        const r = Math.round(c1[0] + (c2[0] - c1[0]) * t);
        const g = Math.round(c1[1] + (c2[1] - c1[1]) * t);
        const b = Math.round(c1[2] + (c2[2] - c1[2]) * t);
        return `${r}, ${g}, ${b}`;
    }

    function initDotsSystem(canvasId, mode) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;
        const ctx = canvas.getContext('2d');
        if (!ctx) return;

        let width = 0;
        let height = 0;
        let dpr = Math.min(window.devicePixelRatio || 1, 2);
        const pointer = { x: -9999, y: -9999, active: false };
        const dots = [];

        function resize() {
            const rect = canvas.getBoundingClientRect();
            width = Math.max(1, rect.width);
            height = Math.max(1, rect.height);
            dpr = Math.min(window.devicePixelRatio || 1, 2);
            canvas.width = Math.floor(width * dpr);
            canvas.height = Math.floor(height * dpr);
            ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        }

        function createDots() {
            dots.length = 0;
            if (mode === 'hero') {
                // 4 distinct groups clustered organically around the profile picture perimeter
                const groupCount = 4;
                const dotsPerGroup = width < 380 ? 11 : 16;
                for (let g = 0; g < groupCount; g++) {
                    const groupBaseAngle = (g * Math.PI * 2) / groupCount + 0.35;
                    for (let i = 0; i < dotsPerGroup; i++) {
                        dots.push({
                            group: g,
                            angleOffset: (Math.random() - 0.5) * 0.95,
                            baseAngle: groupBaseAngle,
                            radiusRatio: 0.34 + Math.random() * 0.16,
                            size: 1.6 + Math.random() * 2.4,
                            phase: Math.random() * Math.PI * 2,
                            orbitSpeed: (0.14 + Math.random() * 0.12) * (g % 2 === 0 ? 1 : -1),
                            driftSpeed: 0.5 + Math.random() * 0.8,
                            alphaBase: 0.35 + Math.random() * 0.45,
                            x: 0,
                            y: 0,
                            ox: 0,
                            oy: 0
                        });
                    }
                }
            } else {
                // Navbar dots: 3 subtle horizontal groups spanning behind the navbar
                const groupCount = 3;
                const dotsPerGroup = width < 640 ? 9 : 14;
                for (let g = 0; g < groupCount; g++) {
                    const clusterCenter = (g + 0.5) / groupCount;
                    for (let i = 0; i < dotsPerGroup; i++) {
                        dots.push({
                            group: g,
                            nx: Math.min(0.96, Math.max(0.04, clusterCenter + (Math.random() - 0.5) * 0.28)),
                            ny: 0.15 + Math.random() * 0.68,
                            size: 1.4 + Math.random() * 1.9,
                            phase: Math.random() * Math.PI * 2,
                            driftSpeed: 0.35 + Math.random() * 0.45,
                            alphaBase: 0.25 + Math.random() * 0.38,
                            x: 0,
                            y: 0,
                            ox: 0,
                            oy: 0
                        });
                    }
                }
            }
        }

        const listenTarget = mode === 'hero' ? (document.getElementById('heroVisual') || canvas) : document.getElementById('navbar');
        if (listenTarget) {
            listenTarget.addEventListener('pointermove', (e) => {
                const rect = canvas.getBoundingClientRect();
                pointer.x = e.clientX - rect.left;
                pointer.y = e.clientY - rect.top;
                pointer.active = true;
            });
            listenTarget.addEventListener('pointerleave', () => {
                pointer.active = false;
            });
        }

        resize();
        createDots();
        window.addEventListener('resize', () => {
            resize();
            createDots();
        });

        let time = 0;
        function render() {
            ctx.clearRect(0, 0, width, height);
            const palettes = getDotPalettes();
            if (!reducedMotion) {
                time += 0.014;
            }

            const minDim = Math.min(width, height);
            const cx = width / 2;
            const cy = height / 2;

            for (let i = 0; i < dots.length; i++) {
                const d = dots[i];
                const pal = palettes[d.group % palettes.length];
                // Gradual group color shift
                const colorT = 0.5 + 0.5 * Math.sin(time * 0.45 + d.group * 1.6);
                const rgb = lerpColor(pal[0], pal[1], colorT);

                let targetX, targetY;
                if (mode === 'hero') {
                    // Dynamic orbital & radial group redistribution around profile picture
                    const groupShift = Math.sin(time * 0.25 + d.group) * 0.22;
                    const angle = d.baseAngle + d.angleOffset + time * d.orbitSpeed * 0.3 + groupShift;
                    const radialPulse = Math.sin(time * d.driftSpeed + d.phase) * (minDim * 0.035);
                    const r = d.radiusRatio * minDim + radialPulse;
                    targetX = cx + Math.cos(angle) * r;
                    targetY = cy + Math.sin(angle) * r;
                } else {
                    // Dynamic drift behind navbar
                    const driftX = Math.sin(time * d.driftSpeed + d.phase) * 18;
                    const driftY = Math.cos(time * d.driftSpeed * 0.8 + d.phase) * 8;
                    targetX = d.nx * width + driftX;
                    targetY = d.ny * height + driftY;
                }

                // Interactive pointer repulsion
                let pushX = 0;
                let pushY = 0;
                let glowBoost = 0;
                if (pointer.active) {
                    const dx = targetX - pointer.x;
                    const dy = targetY - pointer.y;
                    const dist = Math.hypot(dx, dy);
                    const interactRadius = mode === 'hero' ? 110 : 85;
                    if (dist < interactRadius && dist > 0.1) {
                        const force = (1 - dist / interactRadius) * 26;
                        pushX = (dx / dist) * force;
                        pushY = (dy / dist) * force;
                        glowBoost = (1 - dist / interactRadius) * 0.35;
                    }
                }

                d.ox += (pushX - d.ox) * 0.12;
                d.oy += (pushY - d.oy) * 0.12;
                d.x = targetX + d.ox;
                d.y = targetY + d.oy;

                const alpha = Math.min(0.95, d.alphaBase + glowBoost);
                ctx.beginPath();
                ctx.arc(d.x, d.y, d.size, 0, Math.PI * 2);
                ctx.fillStyle = `rgba(${rgb}, ${alpha.toFixed(2)})`;
                ctx.fill();
            }

            if (!reducedMotion) {
                requestAnimationFrame(render);
            }
        }

        render();
    }

    initDotsSystem('navDotsCanvas', 'nav');
    initDotsSystem('heroDotsCanvas', 'hero');

    // =========================================================
    // 3. CONTINUOUS AUTO-SCROLLING CAROUSELS (Projects & Certificates)
    // =========================================================
    function setupAutoCarousel(viewportId, speedPxPerFrame) {
        const viewport = document.getElementById(viewportId);
        if (!viewport) return null;
        const track = viewport.querySelector('.carousel-track');
        if (!track) return null;

        let isHoverPaused = false;
        let isTouchPaused = false;
        let touchResumeTimer = null;
        let halfWidth = 0;
        let scrollAccumulator = 0;

        function rebuildClones() {
            // Remove existing clones
            track.querySelectorAll('[data-clone="true"]').forEach(el => el.remove());

            const originals = Array.from(track.querySelectorAll('[data-original="true"]'))
                .filter(el => el.style.display !== 'none');

            if (originals.length === 0) {
                halfWidth = 0;
                return;
            }

            // Ensure primary set fills at least viewport width + buffer before duplicating
            const baseBatch = [];
            let currentPrimaryWidth = 0;
            originals.forEach(el => {
                currentPrimaryWidth += el.getBoundingClientRect().width + 28;
            });

            const minNeeded = Math.max(viewport.clientWidth + 200, 800);
            const repeats = currentPrimaryWidth > 0 ? Math.max(1, Math.ceil(minNeeded / currentPrimaryWidth)) : 1;

            for (let r = 1; r < repeats; r++) {
                originals.forEach(el => {
                    const clone = el.cloneNode(true);
                    clone.removeAttribute('data-original');
                    clone.setAttribute('data-clone', 'true');
                    clone.setAttribute('aria-hidden', 'true');
                    track.appendChild(clone);
                    baseBatch.push(clone);
                });
            }

            // Duplicate the entire primary span once more for seamless 50% wrap
            const fullPrimaryItems = Array.from(track.children).filter(el => el.style.display !== 'none');
            fullPrimaryItems.forEach(el => {
                const clone = el.cloneNode(true);
                clone.removeAttribute('data-original');
                clone.setAttribute('data-clone', 'true');
                clone.setAttribute('aria-hidden', 'true');
                track.appendChild(clone);
            });

            // Compute exact loop boundary
            requestAnimationFrame(() => {
                const gap = parseFloat(getComputedStyle(track).columnGap || getComputedStyle(track).gap || '28') || 28;
                halfWidth = (track.scrollWidth + gap) / 2;
                viewport.scrollLeft = 0;
                scrollAccumulator = 0;
            });
        }

        rebuildClones();
        window.addEventListener('resize', rebuildClones);

        // Hover pause & resume
        viewport.addEventListener('mouseenter', () => {
            isHoverPaused = true;
        });
        viewport.addEventListener('mouseleave', () => {
            isHoverPaused = false;
            scrollAccumulator = viewport.scrollLeft;
        });

        // Touch swipe pause & auto-resume for mobile & tablet
        viewport.addEventListener('touchstart', () => {
            isTouchPaused = true;
            if (touchResumeTimer) clearTimeout(touchResumeTimer);
        }, { passive: true });

        viewport.addEventListener('touchend', () => {
            scrollAccumulator = viewport.scrollLeft;
            if (touchResumeTimer) clearTimeout(touchResumeTimer);
            touchResumeTimer = setTimeout(() => {
                scrollAccumulator = viewport.scrollLeft;
                isTouchPaused = false;
            }, 1200);
        }, { passive: true });

        // Support mouse drag scrolling without breaking hover pause
        let isDragging = false;
        let dragStartX = 0;
        let dragStartScroll = 0;

        viewport.addEventListener('mousedown', (e) => {
            if (e.target.closest('a, button')) return;
            isDragging = true;
            dragStartX = e.pageX - viewport.offsetLeft;
            dragStartScroll = viewport.scrollLeft;
        });
        window.addEventListener('mousemove', (e) => {
            if (!isDragging) return;
            const x = e.pageX - viewport.offsetLeft;
            const walk = (x - dragStartX) * 1.2;
            viewport.scrollLeft = dragStartScroll - walk;
            scrollAccumulator = viewport.scrollLeft;
        });
        window.addEventListener('mouseup', () => {
            isDragging = false;
        });

        function tick() {
            if (!reducedMotion && !isHoverPaused && !isTouchPaused && !isDragging && halfWidth > 0) {
                scrollAccumulator += speedPxPerFrame;
                if (scrollAccumulator >= halfWidth) {
                    scrollAccumulator -= halfWidth;
                }
                viewport.scrollLeft = scrollAccumulator;
            }
            requestAnimationFrame(tick);
        }

        requestAnimationFrame(tick);

        return { rebuildClones };
    }

    const projectsCarouselCtrl = setupAutoCarousel('projectsCarousel', 0.65);
    setupAutoCarousel('certificatesCarousel', 0.55);

    // =========================================================
    // 4. SKILL & PROJECT CATEGORY FILTERING
    // =========================================================
    const skillFilters = document.querySelectorAll('.skill-filter-btn');
    const skillCards = document.querySelectorAll('.skill-card');
    skillFilters.forEach(btn => {
        btn.addEventListener('click', () => {
            skillFilters.forEach(b => b.classList.remove('active'));
            btn.classList.add('active');
            const category = btn.getAttribute('data-filter');

            skillCards.forEach(card => {
                if (category === 'all' || card.getAttribute('data-category') === category) {
                    card.style.display = 'flex';
                } else {
                    card.style.display = 'none';
                }
            });
        });
    });

    const projectFilters = document.querySelectorAll('.project-filter-btn');
    const projectOriginalCards = document.querySelectorAll('.project-carousel-item[data-original="true"]');
    projectFilters.forEach(btn => {
        btn.addEventListener('click', () => {
            projectFilters.forEach(b => b.classList.remove('active'));
            btn.classList.add('active');
            const category = btn.getAttribute('data-filter');

            projectOriginalCards.forEach(card => {
                if (category === 'all' || card.getAttribute('data-category') === category) {
                    card.style.display = 'flex';
                } else {
                    card.style.display = 'none';
                }
            });

            if (projectsCarouselCtrl) {
                projectsCarouselCtrl.rebuildClones();
            }
        });
    });

    // =========================================================
    // 5. CONTACT FORM ASYNCHRONOUS SUBMISSION
    // =========================================================
    const contactForm = document.getElementById('contactForm');
    const contactFeedback = document.getElementById('contactFeedback');
    const submitBtn = document.getElementById('contactSubmitBtn');

    if (contactForm && contactFeedback) {
        contactForm.addEventListener('submit', async (e) => {
            e.preventDefault();

            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.innerHTML = '<i class="fa-solid fa-spinner fa-spin"></i> Sending...';
            }

            contactFeedback.style.display = 'none';
            contactFeedback.className = 'alert';

            try {
                const formData = new FormData(contactForm);
                const response = await fetch('/Home/SubmitContact', {
                    method: 'POST',
                    body: formData,
                    headers: {
                        'X-Requested-With': 'XMLHttpRequest'
                    }
                });

                const result = await response.json();

                if (response.ok && result.success) {
                    contactFeedback.className = 'alert alert-success';
                    contactFeedback.textContent = result.message;
                    contactFeedback.style.display = 'flex';
                    contactForm.reset();
                } else {
                    contactFeedback.className = 'alert alert-danger';
                    contactFeedback.textContent = result.message || 'An error occurred. Please try again.';
                    contactFeedback.style.display = 'flex';
                }
            } catch (err) {
                contactFeedback.className = 'alert alert-danger';
                contactFeedback.textContent = 'Network or submission error. Please check your connection.';
                contactFeedback.style.display = 'flex';
            } finally {
                if (submitBtn) {
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = '<i class="fa-solid fa-paper-plane"></i> <span>Send Message</span>';
                }
            }
        });
    }
});
