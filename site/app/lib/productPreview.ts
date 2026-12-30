import { makeBackgroundInert } from "../utils/backgroundInert";

interface Step {
    run: () => void;
    delay: number;
}

export function initProductPreview(root: HTMLElement): () => void {
    const chat = root.querySelector<HTMLElement>("[data-preview-chat]");
    const thread = root.querySelector<HTMLElement>("[data-thread]");
    const messages = root.querySelector<HTMLElement>("[data-preview-messages]");
    const typing = root.querySelector<HTMLElement>("[data-preview-typing]");
    const playButton = root.querySelector<HTMLButtonElement>("[data-preview-play]");
    const latestButton = root.querySelector<HTMLButtonElement>("[data-preview-latest]");
    const progressTrack = root.querySelector<HTMLElement>("[data-preview-progress-track]");
    const progressFill = root.querySelector<HTMLElement>("[data-preview-progress]");
    const progressThumb = root.querySelector<HTMLElement>("[data-preview-progress-thumb]");
    const codeRail = root.querySelector<HTMLElement>("[data-code-rail]");
    const codeCards = Array.from(root.querySelectorAll<HTMLElement>("[data-code-card]"));
    const copyButtons = Array.from(root.querySelectorAll<HTMLButtonElement>("[data-copy-code]"));
    const widget = root.querySelector<HTMLElement>("[data-widget]");
    const calendarSelectedDay = root.querySelector<HTMLElement>('[data-key="cal-24"]');
    const widgetConfirmLabel = root.querySelector<HTMLElement>("[data-widget-confirm-label]");
    const invoice = root.querySelector<HTMLElement>("[data-invoice]");
    const invoiceTag = root.querySelector<HTMLElement>("[data-invoice-tag]");
    const payKeyboard = root.querySelector<HTMLElement>('[data-keyboard="pay"]');
    const payKey = root.querySelector<HTMLElement>('[data-key="pay"]');
    const payLabel = root.querySelector<HTMLElement>("[data-pay-label]");
    const startBubble = root.querySelector<HTMLElement>("[data-row-start] .tg-bubble-out");
    const shell = root.closest<HTMLElement>("[data-preview-shell]");
    const expandButton = shell?.querySelector<HTMLButtonElement>("[data-preview-expand]") ?? null;
    const expandLabel = shell?.querySelector<HTMLElement>("[data-preview-expand-label]") ?? null;

    const rowNames = ["welcome", "widget", "invoice", "paid"] as const;
    const rows: Record<string, HTMLElement | null> = {};

    for (const name of rowNames) {
        rows[name] = root.querySelector<HTMLElement>(`[data-row="${name}"]`);
    }

    const keyMap: Record<string, HTMLElement | null> = {
        "item-day": root.querySelector<HTMLElement>('[data-key="item-day"]'),
        "item-week": root.querySelector<HTMLElement>('[data-key="item-week"]'),
        "item-month": root.querySelector<HTMLElement>('[data-key="item-month"]'),
        pay: payKey,
        "cal-24": calendarSelectedDay,
        "widget-confirm": root.querySelector<HTMLElement>('[data-key="widget-confirm"]'),
    };

    let stepIndex = 0;
    let stepTimer = 0;
    let stepStartedAt = 0;
    let stepRemaining: number | null = null;
    let paused = false;
    let resumeOnVisible = false;
    let pressTimers: number[] = [];
    let snapTimers: number[] = [];
    let snapCancels: Array<() => void> = [];
    let following = true;
    let autoScrollUntil = 0;
    let seekingRender = false;
    let scrubbing = false;
    let lastAriaPercent = -1;
    const copyTimers = new Map<HTMLButtonElement, number>();

    const isReducedMotion = () => window.matchMedia("(prefers-reduced-motion: reduce)").matches;

    const restartClass = (element: HTMLElement, className: string) => {
        element.classList.remove(className);
        void element.offsetWidth;
        element.classList.add(className);
    };

    const setTicksPending = (pending: boolean) => {
        startBubble?.classList.toggle("ticks-pending", pending);
    };

    const scrollToLatest = (smooth: boolean) => {
        if (!thread) {
            return;
        }

        following = true;

        if (latestButton) {
            latestButton.hidden = true;
        }

        const behavior: ScrollBehavior =
            smooth && !isReducedMotion() && !seekingRender ? "smooth" : "auto";
        autoScrollUntil = performance.now() + (behavior === "smooth" ? 700 : 60);
        thread.scrollTo({ top: thread.scrollHeight, behavior });
    };

    const afterAppend = () => {
        if (seekingRender) {
            return;
        }

        window.requestAnimationFrame(() => {
            if (following) {
                scrollToLatest(true);
            } else if (latestButton) {
                latestButton.hidden = false;
            }
        });
    };

    const setActiveCode = (key: string, smooth = true) => {
        let activeCard: HTMLElement | null = null;

        for (const card of codeCards) {
            const active = card.dataset.codeCard === key;
            card.classList.toggle("is-active", active);

            if (active) {
                activeCard = card;
            }
        }

        if (!activeCard || !codeRail) {
            return;
        }

        const behavior: ScrollBehavior =
            smooth && !isReducedMotion() && !seekingRender ? "smooth" : "auto";
        window.requestAnimationFrame(() => {
            const railStyle = window.getComputedStyle(codeRail);
            const horizontal = codeRail.scrollWidth > codeRail.clientWidth + 4;

            if (horizontal) {
                const inset = Number.parseFloat(railStyle.paddingLeft) || 0;
                const target = Math.max(0, activeCard.offsetLeft - inset);
                codeRail.scrollTo({ left: target, behavior });
            } else {
                const inset = Number.parseFloat(railStyle.paddingTop) || 0;
                const target = Math.max(0, activeCard.offsetTop - inset);
                codeRail.scrollTo({ top: target, behavior });
            }
        });
    };

    const clearPressTimers = () => {
        for (const timer of pressTimers) {
            window.clearTimeout(timer);
        }

        pressTimers = [];

        for (const key of Object.values(keyMap)) {
            key?.classList.remove("is-pressed");
        }
    };

    const clearSnapTimers = () => {
        for (const timer of snapTimers) {
            window.clearTimeout(timer);
        }

        snapTimers = [];

        const cancels = snapCancels;
        snapCancels = [];

        for (const cancel of cancels) {
            cancel();
        }
    };

    const pulseKey = (name: string) => {
        if (seekingRender) {
            return;
        }

        const key = keyMap[name];

        if (!key) {
            return;
        }

        key.classList.remove("is-pressed");
        void key.offsetWidth;
        key.classList.add("is-pressed");

        const timer = window.setTimeout(() => {
            key.classList.remove("is-pressed");
            pressTimers = pressTimers.filter((value) => value !== timer);
        }, 190);
        pressTimers.push(timer);
    };

    const showRow = (name: string, animate = true) => {
        const row = rows[name];

        if (!row) {
            return;
        }

        row.classList.remove("is-snapping-out");
        row.hidden = false;

        if (animate && !isReducedMotion() && !seekingRender) {
            restartClass(row, "is-revealing");
        }

        afterAppend();
    };

    interface SnapParticle {
        x: number;
        y: number;
        size: number;
        color: string;
        alpha: number;
        startTime: number;
        life: number;
        vx: number;
        vy: number;
        phase: number;
        active: boolean;
    }

    const parseRadius = (value: string) => {
        const parsed = Number.parseFloat(value);
        return Number.isFinite(parsed) ? parsed : 0;
    };

    const traceRoundedRect = (
        ctx: CanvasRenderingContext2D,
        x: number,
        y: number,
        width: number,
        height: number,
        radii: [number, number, number, number],
    ) => {
        const limit = Math.min(width, height) / 2;
        const tl = Math.min(radii[0], limit);
        const tr = Math.min(radii[1], limit);
        const br = Math.min(radii[2], limit);
        const bl = Math.min(radii[3], limit);

        ctx.beginPath();
        ctx.moveTo(x + tl, y);
        ctx.lineTo(x + width - tr, y);
        ctx.quadraticCurveTo(x + width, y, x + width, y + tr);
        ctx.lineTo(x + width, y + height - br);
        ctx.quadraticCurveTo(x + width, y + height, x + width - br, y + height);
        ctx.lineTo(x + bl, y + height);
        ctx.quadraticCurveTo(x, y + height, x, y + height - bl);
        ctx.lineTo(x, y + tl);
        ctx.quadraticCurveTo(x, y, x + tl, y);
        ctx.closePath();
    };

    const paintRowSnapshot = (
        row: HTMLElement,
        width: number,
        height: number,
        dpr: number,
    ): HTMLCanvasElement => {
        const snapshot = document.createElement("canvas");
        snapshot.width = Math.max(1, Math.ceil(width * dpr));
        snapshot.height = Math.max(1, Math.ceil(height * dpr));

        const context = snapshot.getContext("2d");

        if (!context) {
            return snapshot;
        }

        context.scale(dpr, dpr);
        const rowRect = row.getBoundingClientRect();

        const paintText = (node: Text, style: CSSStyleDeclaration) => {
            const text = node.textContent ?? "";

            if (!text.trim()) {
                return;
            }

            const range = document.createRange();
            range.selectNodeContents(node);
            const rects = Array.from(range.getClientRects()).filter(
                (rect) => rect.width > 0.5 && rect.height > 0.5,
            );

            const firstRect = rects[0];

            if (firstRect === undefined) {
                return;
            }

            context.font = `${style.fontStyle} ${style.fontWeight} ${style.fontSize} ${style.fontFamily}`;
            context.fillStyle = style.color;
            context.textAlign = "left";
            context.textBaseline = "middle";

            const drawLine = (line: string, rect: DOMRect) => {
                if (!line.trim()) {
                    return;
                }

                const x = rect.left - rowRect.left;
                const y = rect.top - rowRect.top + rect.height / 2;
                context.fillText(line, x, y);
            };

            if (!text.includes("\n") && rects.length === 1) {
                drawLine(text, firstRect);
                return;
            }

            const maxWidth = Math.max(...rects.map((rect) => rect.width)) + 0.5;
            const lines: string[] = [];

            for (const rawLine of text.split("\n")) {
                let current = "";

                for (const word of rawLine.split(" ")) {
                    const next = current ? `${current} ${word}` : word;

                    if (context.measureText(next).width <= maxWidth || !current) {
                        current = next;
                    } else {
                        lines.push(current);
                        current = word;
                    }
                }

                if (current) {
                    lines.push(current);
                }
            }

            if (lines.length === rects.length) {
                for (let index = 0; index < lines.length; index += 1) {
                    const line = lines[index];
                    const rect = rects[index];

                    if (line !== undefined && rect !== undefined) {
                        drawLine(line, rect);
                    }
                }

                return;
            }

            const lineHeight = firstRect.height;

            for (let index = 0; index < lines.length; index += 1) {
                const line = lines[index];

                if (line === undefined) {
                    continue;
                }

                const rect = DOMRect.fromRect({
                    x: firstRect.left,
                    y: firstRect.top + index * lineHeight,
                    width: firstRect.width,
                    height: lineHeight,
                });
                drawLine(line, rect);
            }
        };

        const paintElement = (element: Element) => {
            const rect = element.getBoundingClientRect();

            if (rect.width <= 0 || rect.height <= 0) {
                return;
            }

            const style = window.getComputedStyle(element);

            if (
                style.display === "none"
                || style.visibility === "hidden"
                || Number.parseFloat(style.opacity) === 0
            ) {
                return;
            }

            const x = rect.left - rowRect.left;
            const y = rect.top - rowRect.top;
            const radii: [number, number, number, number] = [
                parseRadius(style.borderTopLeftRadius),
                parseRadius(style.borderTopRightRadius),
                parseRadius(style.borderBottomRightRadius),
                parseRadius(style.borderBottomLeftRadius),
            ];

            if (
                style.backgroundColor
                && style.backgroundColor !== "transparent"
                && style.backgroundColor !== "rgba(0, 0, 0, 0)"
            ) {
                context.fillStyle = style.backgroundColor;
                traceRoundedRect(context, x, y, rect.width, rect.height, radii);
                context.fill();
            }

            const topBorder = Number.parseFloat(style.borderTopWidth) || 0;
            const rightBorder = Number.parseFloat(style.borderRightWidth) || 0;
            const bottomBorder = Number.parseFloat(style.borderBottomWidth) || 0;
            const leftBorder = Number.parseFloat(style.borderLeftWidth) || 0;

            if (topBorder > 0) {
                context.fillStyle = style.borderTopColor;
                context.fillRect(x, y, rect.width, topBorder);
            }

            if (rightBorder > 0) {
                context.fillStyle = style.borderRightColor;
                context.fillRect(x + rect.width - rightBorder, y, rightBorder, rect.height);
            }

            if (bottomBorder > 0) {
                context.fillStyle = style.borderBottomColor;
                context.fillRect(x, y + rect.height - bottomBorder, rect.width, bottomBorder);
            }

            if (leftBorder > 0) {
                context.fillStyle = style.borderLeftColor;
                context.fillRect(x, y, leftBorder, rect.height);
            }

            if (element instanceof HTMLImageElement) {
                if (!element.complete || element.naturalWidth === 0 || element.naturalHeight === 0) {
                    return;
                }

                context.save();
                traceRoundedRect(context, x, y, rect.width, rect.height, radii);
                context.clip();
                const scale = Math.max(
                    rect.width / element.naturalWidth,
                    rect.height / element.naturalHeight,
                );
                const sourceWidth = rect.width / scale;
                const sourceHeight = rect.height / scale;
                const sourceX = (element.naturalWidth - sourceWidth) / 2;
                const sourceY = (element.naturalHeight - sourceHeight) / 2;
                context.drawImage(
                    element,
                    sourceX,
                    sourceY,
                    sourceWidth,
                    sourceHeight,
                    x,
                    y,
                    rect.width,
                    rect.height,
                );
                context.restore();
                return;
            }

            for (const child of element.childNodes) {
                if (child.nodeType === Node.TEXT_NODE) {
                    paintText(child as Text, style);
                } else if (child instanceof Element) {
                    paintElement(child);
                }
            }
        };

        paintElement(row);

        return snapshot;
    };

    const buildSnapParticles = (
        snapshot: HTMLCanvasElement,
        width: number,
        height: number,
        dpr: number,
        duration: number,
    ): SnapParticle[] => {
        const context = snapshot.getContext("2d");

        if (!context) {
            return [];
        }

        const pixels = context.getImageData(0, 0, snapshot.width, snapshot.height).data;
        const cell = Math.max(2, Math.min(3, Math.round(Math.sqrt((width * height) / 8000))));
        const particles: SnapParticle[] = [];

        for (let y = 0; y < height; y += cell) {
            for (let x = 0; x < width; x += cell) {
                const sampleX = Math.min(
                    snapshot.width - 1,
                    Math.max(0, Math.floor((x + cell / 2) * dpr)),
                );
                const sampleY = Math.min(
                    snapshot.height - 1,
                    Math.max(0, Math.floor((y + cell / 2) * dpr)),
                );
                const index = (sampleY * snapshot.width + sampleX) * 4;
                const alpha = (pixels[index + 3] ?? 0) / 255;

                if (alpha < 0.08) {
                    continue;
                }

                const start = Math.min(
                    0.94,
                    Math.max(
                        0,
                        (x / width) * 0.78 + (y / height) * 0.05 + Math.random() * 0.15,
                    ),
                );
                const startTime = start * duration * 0.62;
                const life = Math.max(
                    0.08,
                    Math.min(duration - startTime, (0.3 + Math.random() * 0.18) * duration),
                );

                particles.push({
                    x,
                    y,
                    size: cell + 0.35,
                    color: `rgb(${pixels[index]}, ${pixels[index + 1]}, ${pixels[index + 2]})`,
                    alpha,
                    startTime,
                    life,
                    vx: (Math.random() - 0.35) * 16,
                    vy: -(12 + Math.random() * 26),
                    phase: Math.random() * Math.PI * 2,
                    active: false,
                });
            }
        }

        return particles;
    };

    const snapOutRow = (name: string, delay = 0) => {
        const row = rows[name];

        if (!row || row.hidden) {
            return;
        }

        if (isReducedMotion() || seekingRender) {
            row.hidden = true;
            row.classList.remove("is-snapping-out");
            return;
        }

        row.classList.remove("is-revealing");

        const startTimer = window.setTimeout(() => {
            if (!messages) {
                row.hidden = true;
                return;
            }

            const width = row.offsetWidth;
            const height = row.offsetHeight;

            if (width <= 0 || height <= 0) {
                row.hidden = true;
                return;
            }

            const dpr = Math.min(2, window.devicePixelRatio || 1);
            const snapshot = paintRowSnapshot(row, width, height, dpr);
            const remaining = document.createElement("canvas");
            remaining.width = snapshot.width;
            remaining.height = snapshot.height;

            const remainingContext = remaining.getContext("2d");

            if (!remainingContext) {
                row.hidden = true;
                return;
            }

            remainingContext.drawImage(snapshot, 0, 0);

            const pad = 44;
            const overlayWidth = width + pad * 2;
            const overlayHeight = height + pad * 2;
            const overlay = document.createElement("canvas");
            overlay.className = "tg-snap-canvas";
            overlay.width = Math.ceil(overlayWidth * dpr);
            overlay.height = Math.ceil(overlayHeight * dpr);
            overlay.style.width = `${overlayWidth}px`;
            overlay.style.height = `${overlayHeight}px`;
            overlay.style.left = `${row.offsetLeft - pad}px`;
            overlay.style.top = `${row.offsetTop - pad}px`;
            messages.appendChild(overlay);

            const overlayContext = overlay.getContext("2d");

            if (!overlayContext) {
                overlay.remove();
                row.hidden = true;
                return;
            }

            const duration = Math.min(620, Math.max(430, 400 + height * 0.35));
            const particles = buildSnapParticles(snapshot, width, height, dpr, duration);
            const startedAt = window.performance.now();
            let frame = 0;
            let finished = false;

            const cleanup = (complete: boolean) => {
                if (finished) {
                    return;
                }

                finished = true;
                window.cancelAnimationFrame(frame);
                overlay.remove();
                row.style.removeProperty("height");
                row.classList.remove("is-snapping-out");
                row.hidden = true;
                snapCancels = snapCancels.filter((cancel) => cancel !== cancelRun);

                if (complete && following) {
                    scrollToLatest(true);
                }
            };

            const cancelRun = () => {
                cleanup(false);
            };

            snapCancels.push(cancelRun);
            row.classList.add("is-snapping-out");
            row.style.height = `${height}px`;

            const animate = (now: number) => {
                if (finished) {
                    return;
                }

                const elapsed = now - startedAt;
                const progress = Math.min(1, elapsed / duration);
                const eased = 0.5 - 0.5 * Math.cos(Math.PI * progress);
                row.style.height = `${Math.max(0, height * (1 - eased))}px`;

                for (const particle of particles) {
                    if (!particle.active && elapsed >= particle.startTime) {
                        particle.active = true;
                        remainingContext.clearRect(
                            particle.x * dpr,
                            particle.y * dpr,
                            Math.ceil(particle.size * dpr),
                            Math.ceil(particle.size * dpr),
                        );
                    }
                }

                overlayContext.setTransform(dpr, 0, 0, dpr, 0, 0);
                overlayContext.clearRect(0, 0, overlayWidth, overlayHeight);
                overlayContext.drawImage(remaining, pad, pad, width, height);

                for (const particle of particles) {
                    if (!particle.active) {
                        continue;
                    }

                    const age = (elapsed - particle.startTime) / particle.life;

                    if (age >= 1) {
                        continue;
                    }

                    const lift = 1 - Math.pow(1 - age, 2.1);
                    const px =
                        pad
                        + particle.x
                        + particle.vx * lift
                        + Math.sin(particle.phase + age * Math.PI * 3) * 2.4 * age;
                    const py = pad + particle.y + particle.vy * lift;
                    const size = particle.size * (1 - 0.55 * age);

                    overlayContext.globalAlpha = particle.alpha * Math.pow(1 - age, 1.25);
                    overlayContext.fillStyle = particle.color;
                    overlayContext.fillRect(px, py, size, size);
                }

                overlayContext.globalAlpha = 1;

                if (progress >= 1) {
                    cleanup(true);
                    return;
                }

                frame = window.requestAnimationFrame(animate);
            };

            frame = window.requestAnimationFrame(animate);
        }, delay);

        snapTimers.push(startTimer);
    };

    const revealStartReply = () => {
        if (typing) {
            typing.hidden = true;
        }

        showRow("welcome");
        setTicksPending(false);
        messages?.classList.remove("is-playing");
    };

    const resetWidget = () => {
        calendarSelectedDay?.classList.remove("is-selected", "is-pressed");

        if (widget) {
            widget.dataset.widgetState = "idle";
        }

        if (widgetConfirmLabel) {
            widgetConfirmLabel.textContent = "Confirm start date";
        }
    };

    const resetInvoice = () => {
        invoice?.classList.remove("is-paid");
        payKey?.classList.remove("is-processing", "is-paid");

        if (invoiceTag) {
            invoiceTag.textContent = "Test invoice";
        }

        if (payKeyboard) {
            payKeyboard.hidden = false;
        }

        if (payLabel) {
            payLabel.textContent = "Pay ⭐ 12";
        }
    };

    const resetThread = () => {
        clearPressTimers();
        clearSnapTimers();
        resetWidget();
        resetInvoice();

        if (typing) {
            typing.hidden = true;
        }

        for (const name of rowNames) {
            const row = rows[name];

            if (row) {
                row.hidden = true;
                row.classList.remove("is-revealing", "is-snapping-out");
            }
        }

        messages?.classList.remove("is-playing");
        setTicksPending(false);

        following = true;

        if (latestButton) {
            latestButton.hidden = true;
        }

        if (thread) {
            autoScrollUntil = performance.now() + 80;
            thread.scrollTop = 0;
        }
    };

    const showStartSettled = () => {
        resetThread();
        showRow("welcome", false);
        setActiveCode("start", false);
        scrollToLatest(false);
    };

    const beginStartIntro = () => {
        resetThread();
        setActiveCode("start", false);

        if (isReducedMotion()) {
            showRow("welcome", false);
            scrollToLatest(false);
            return;
        }

        setTicksPending(true);

        if (messages) {
            if (seekingRender) {
                messages.classList.add("is-playing");
            } else {
                restartClass(messages, "is-playing");
            }
        }

        if (typing) {
            typing.hidden = false;
        }

        scrollToLatest(false);
    };

    const showTyping = () => {
        if (!isReducedMotion() && typing) {
            typing.hidden = false;
        }

        afterAppend();
    };

    const hideTyping = () => {
        if (typing) {
            typing.hidden = true;
        }
    };

    const selectStartDate = () => {
        calendarSelectedDay?.classList.add("is-selected");

        if (widget) {
            widget.dataset.widgetState = "selected";
        }

        if (widgetConfirmLabel) {
            widgetConfirmLabel.textContent = "Confirm 24 Dec";
        }

        pulseKey("cal-24");
    };

    const confirmWidget = () => {
        if (widget) {
            widget.dataset.widgetState = "confirmed";
        }
    };

    const startPayment = () => {
        if (payLabel) {
            payLabel.textContent = "Processing…";
        }

        payKey?.classList.add("is-processing");
    };

    const completePayment = () => {
        invoice?.classList.add("is-paid");
        payKey?.classList.remove("is-processing");
        payKey?.classList.add("is-paid");

        if (invoiceTag) {
            invoiceTag.textContent = "Paid ✓";
        }

        if (payKeyboard) {
            payKeyboard.hidden = true;
        }

        showRow("paid");

        if (following) {
            scrollToLatest(true);
        }
    };

    const steps: Step[] = [
        { run: beginStartIntro, delay: 500 },
        {
            run: () => {
                revealStartReply();
                setActiveCode("start", false);
            },
            delay: 2000,
        },
        {
            run: () => {
                pulseKey("item-week");
            },
            delay: 180,
        },
        {
            run: () => {
                showRow("widget");
                setActiveCode("choose");
            },
            delay: 160,
        },
        {
            run: () => {
                snapOutRow("welcome");
            },
            delay: 680,
        },
        {
            run: () => {
                setActiveCode("widget");
            },
            delay: 550,
        },
        {
            run: selectStartDate,
            delay: 850,
        },
        {
            run: () => {
                pulseKey("widget-confirm");
            },
            delay: 200,
        },
        {
            run: confirmWidget,
            delay: 700,
        },
        {
            run: showTyping,
            delay: 1400,
        },
        {
            run: () => {
                hideTyping();
                showRow("invoice");
                setActiveCode("invoice");
            },
            delay: 160,
        },
        {
            run: () => {
                snapOutRow("widget");
            },
            delay: 660,
        },
        {
            run: () => {
                pulseKey("pay");
                setActiveCode("precheckout");
            },
            delay: 200,
        },
        {
            run: startPayment,
            delay: 1000,
        },
        {
            run: completePayment,
            delay: 3000,
        },
    ];

    const stepStarts: number[] = [];
    let loopDuration = 0;

    for (const step of steps) {
        stepStarts.push(loopDuration);
        loopDuration += step.delay;
    }

    const stopStepTimer = () => {
        window.clearTimeout(stepTimer);
        stepTimer = 0;
    };

    const updatePlayUi = () => {
        root.classList.toggle("is-paused", paused);

        const label = paused ? "Play demo" : "Pause demo";
        playButton?.setAttribute("aria-label", label);
        playButton?.setAttribute("title", label);

        for (const button of copyButtons) {
            button.disabled = !paused;
        }

        if (!paused) {
            const active = document.activeElement;

            if (active instanceof HTMLElement && active.closest(".code-copy")) {
                active.blur();
            }
        }
    };

    const handleStepTimeout = () => {
        stepTimer = 0;
        stepRemaining = null;
        stepIndex = (stepIndex + 1) % steps.length;
        runCurrentStep();
    };

    const scheduleStepTimer = (delay: number) => {
        const step = steps[stepIndex];

        if (!step) {
            return;
        }

        stopStepTimer();
        stepStartedAt = performance.now() - (step.delay - delay);
        stepRemaining = delay;
        stepTimer = window.setTimeout(handleStepTimeout, delay);
    };

    const runCurrentStep = () => {
        const step = steps[stepIndex];

        if (!step) {
            stepIndex = 0;
            runCurrentStep();
            return;
        }

        step.run();
        scheduleStepTimer(step.delay);
    };

    const pause = () => {
        if (paused) {
            return;
        }

        paused = true;
        updatePlayUi();
        autoScrollUntil = 0;

        if (stepTimer && stepRemaining !== null) {
            stopStepTimer();
            const step = steps[stepIndex];

            if (step !== undefined) {
                stepRemaining = Math.max(0, step.delay - (performance.now() - stepStartedAt));
            }
        }
    };

    const play = () => {
        if (!paused) {
            return;
        }

        paused = false;
        updatePlayUi();

        if (!following) {
            scrollToLatest(false);
        }

        if (stepRemaining === null) {
            stepIndex = 0;
            runCurrentStep();
            return;
        }

        scheduleStepTimer(stepRemaining);
    };

    const copyText = async (text: string) => {
        if (!navigator.clipboard?.writeText) {
            return false;
        }

        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch {
            return false;
        }
    };

    for (const button of copyButtons) {
        const card = button.closest<HTMLElement>("[data-code-card]");
        const code = card?.querySelector<HTMLElement>(".code-card-code");
        const label = button.querySelector<HTMLElement>("[data-copy-label]");
        const defaultAria = button.getAttribute("aria-label") ?? "Copy code";
        const defaultTitle = button.getAttribute("title") ?? "Copy code";

        button.addEventListener("click", async (event) => {
            event.stopPropagation();

            if (!paused) {
                return;
            }

            const text = code?.textContent?.trimEnd() ?? "";

            if (!text) {
                return;
            }

            const copied = await copyText(text);
            window.clearTimeout(copyTimers.get(button));
            button.classList.toggle("is-copied", copied);
            button.classList.toggle("is-copy-failed", !copied);
            button.setAttribute("aria-label", copied ? "Copied to clipboard" : "Copy failed");
            button.setAttribute("title", copied ? "Copied to clipboard" : "Copy failed");

            if (label) {
                label.textContent = copied ? "Copied" : "Copy failed";
            }

            const timer = window.setTimeout(() => {
                copyTimers.delete(button);
                button.classList.remove("is-copied", "is-copy-failed");
                button.setAttribute("aria-label", defaultAria);
                button.setAttribute("title", defaultTitle);

                if (label) {
                    label.textContent = "Copy";
                }
            }, 1500);
            copyTimers.set(button, timer);
        });
    }

    let expanded = false;
    let lastFocusedBeforeExpand: HTMLElement | null = null;
    let scrollYBeforeExpand = 0;
    let restoreBackground: (() => void) | undefined;

    const focusableInShell = () => {
        if (!shell) {
            return [];
        }

        return Array.from(
            shell.querySelectorAll<HTMLElement>('button:not([disabled]), [href], [tabindex]:not([tabindex="-1"])'),
        ).filter((element) => !element.hidden && element.getClientRects().length > 0);
    };

    const setExpanded = (next: boolean) => {
        if (!shell || !expandButton || expanded === next) {
            return;
        }

        if (next) {
            scrollYBeforeExpand = window.scrollY;
        }

        expanded = next;
        shell.classList.toggle("is-expanded", expanded);
        document.documentElement.classList.toggle("preview-expanded", expanded);
        expandButton.setAttribute("aria-expanded", String(expanded));
        expandButton.setAttribute("aria-label", expanded ? "Close expanded preview" : "Expand preview");

        if (expandLabel) {
            expandLabel.textContent = expanded ? "Close" : "Expand";
        }

        if (expanded) {
            lastFocusedBeforeExpand =
                document.activeElement instanceof HTMLElement ? document.activeElement : expandButton;
            shell.setAttribute("role", "dialog");
            shell.setAttribute("aria-modal", "true");
            shell.setAttribute("aria-label", "Expanded Trivium Pass preview");
            restoreBackground = makeBackgroundInert(shell);
            window.requestAnimationFrame(() => {
                expandButton.focus({ preventScroll: true });

                const activeKey = codeCards.find((card) => card.classList.contains("is-active"))?.dataset
                    .codeCard;

                if (activeKey) {
                    setActiveCode(activeKey, false);
                }

                if (following) {
                    scrollToLatest(false);
                }
            });
        } else {
            restoreBackground?.();
            restoreBackground = undefined;
            shell.removeAttribute("role");
            shell.removeAttribute("aria-modal");
            shell.removeAttribute("aria-label");
            window.requestAnimationFrame(() => {
                window.scrollTo({ top: scrollYBeforeExpand, behavior: "auto" });

                const activeKey = codeCards.find((card) => card.classList.contains("is-active"))?.dataset
                    .codeCard;

                if (activeKey) {
                    setActiveCode(activeKey, false);
                }

                if (following) {
                    scrollToLatest(false);
                }

                const target =
                    lastFocusedBeforeExpand && document.contains(lastFocusedBeforeExpand)
                        ? lastFocusedBeforeExpand
                        : expandButton;
                target.focus({ preventScroll: true });
                lastFocusedBeforeExpand = null;
            });
        }
    };

    expandButton?.addEventListener("click", () => {
        setExpanded(!expanded);
    });

    shell?.addEventListener("click", (event) => {
        if (expanded && event.target === shell) {
            setExpanded(false);
        }
    });

    const handleDocumentKeydown = (event: KeyboardEvent) => {
        if (!expanded) {
            return;
        }

        if (event.key === "Escape") {
            event.preventDefault();
            setExpanded(false);
            return;
        }

        if (event.key !== "Tab" || !shell) {
            return;
        }

        const focusable = focusableInShell();

        if (focusable.length === 0) {
            return;
        }

        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        const active = document.activeElement;

        if (first === undefined || last === undefined) {
            return;
        }

        if (event.shiftKey && (active === first || !shell.contains(active))) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && (active === last || !shell.contains(active))) {
            event.preventDefault();
            first.focus();
        }
    };

    document.addEventListener("keydown", handleDocumentKeydown);

    const computeProgress = () => {
        const step = steps[stepIndex];
        let elapsed = 0;

        for (let index = 0; index < stepIndex; index += 1) {
            elapsed += steps[index]?.delay ?? 0;
        }

        if (step) {
            let within = 0;

            if (paused || scrubbing) {
                within = stepRemaining === null ? 0 : step.delay - stepRemaining;
            } else {
                within = performance.now() - stepStartedAt;
            }

            elapsed += Math.min(step.delay, Math.max(0, within));
        }

        return Math.min(1, Math.max(0, elapsed / loopDuration));
    };

    const updateProgress = () => {
        if (!progressFill) {
            return;
        }

        const ratio = computeProgress();
        progressFill.style.transform = `scaleX(${ratio})`;

        if (progressThumb && progressTrack) {
            const width = progressTrack.clientWidth;

            if (width > 0) {
                const inset = 5;
                const x = Math.min(Math.max(ratio * width, inset), Math.max(inset, width - inset));
                progressThumb.style.left = `${x}px`;
            }
        }

        if (progressTrack) {
            const percent = Math.round(ratio * 100);

            if (percent !== lastAriaPercent) {
                lastAriaPercent = percent;
                progressTrack.setAttribute("aria-valuenow", String(percent));
                progressTrack.setAttribute("aria-valuetext", `${percent}%`);
            }
        }
    };

    const renderAtStep = (targetIndex: number) => {
        seekingRender = true;
        resetThread();

        for (let index = 0; index <= targetIndex; index += 1) {
            steps[index]?.run();
        }

        seekingRender = false;
        following = true;

        if (latestButton) {
            latestButton.hidden = true;
        }

        scrollToLatest(false);

        const activeKey = codeCards.find((card) => card.classList.contains("is-active"))?.dataset.codeCard;

        if (activeKey) {
            setActiveCode(activeKey, false);
        }
    };

    const findStepForTime = (time: number) => {
        for (let index = 0; index < steps.length; index += 1) {
            const start = stepStarts[index];
            const step = steps[index];

            if (start !== undefined && step !== undefined && time < start + step.delay) {
                return index;
            }
        }

        return steps.length - 1;
    };

    const seekToTime = (time: number) => {
        const clamped = Math.min(loopDuration, Math.max(0, time));
        const nextIndex = findStepForTime(clamped);
        const step = steps[nextIndex];

        if (step === undefined) {
            return;
        }

        stepIndex = nextIndex;
        stepRemaining = Math.max(0, (stepStarts[nextIndex] ?? 0) + step.delay - clamped);
        stepStartedAt = performance.now() - (step.delay - stepRemaining);
        renderAtStep(nextIndex);
        updateProgress();
    };

    const ratioFromPointer = (clientX: number) => {
        if (!progressTrack) {
            return 0;
        }

        const rect = progressTrack.getBoundingClientRect();

        if (rect.width <= 0) {
            return 0;
        }

        return Math.min(1, Math.max(0, (clientX - rect.left) / rect.width));
    };

    const finishScrub = () => {
        if (!scrubbing) {
            return;
        }

        scrubbing = false;
        root.classList.remove("is-scrubbing");

        if (!paused) {
            scheduleStepTimer(stepRemaining ?? 0);
        }

        updateProgress();
    };

    progressTrack?.addEventListener("pointerdown", (event) => {
        if (event.button !== 0 || !event.isPrimary) {
            return;
        }

        event.preventDefault();
        progressTrack.focus({ preventScroll: true });

        try {
            progressTrack.setPointerCapture(event.pointerId);
        } catch {
            // Pointer capture is best-effort; scrubbing still works while over the track.
        }

        scrubbing = true;
        root.classList.add("is-scrubbing");
        stopStepTimer();
        seekToTime(ratioFromPointer(event.clientX) * loopDuration);
    });

    progressTrack?.addEventListener("pointermove", (event) => {
        if (!scrubbing) {
            return;
        }

        seekToTime(ratioFromPointer(event.clientX) * loopDuration);
    });

    const endPointerScrub = (event: PointerEvent) => {
        if (!scrubbing) {
            return;
        }

        try {
            if (progressTrack?.hasPointerCapture(event.pointerId)) {
                progressTrack.releasePointerCapture(event.pointerId);
            }
        } catch {
            // Ignore capture cleanup failures.
        }

        finishScrub();
    };

    progressTrack?.addEventListener("pointerup", endPointerScrub);
    progressTrack?.addEventListener("pointercancel", endPointerScrub);

    progressTrack?.addEventListener("keydown", (event) => {
        const base = computeProgress();
        let nextRatio: number;

        if (event.key === "ArrowLeft" || event.key === "ArrowDown") {
            nextRatio = base - 0.05;
        } else if (event.key === "ArrowRight" || event.key === "ArrowUp") {
            nextRatio = base + 0.05;
        } else if (event.key === "PageDown") {
            nextRatio = base - 0.1;
        } else if (event.key === "PageUp") {
            nextRatio = base + 0.1;
        } else if (event.key === "Home") {
            nextRatio = 0;
        } else if (event.key === "End") {
            nextRatio = 1;
        } else {
            return;
        }

        event.preventDefault();
        stopStepTimer();
        seekToTime(Math.min(1, Math.max(0, nextRatio)) * loopDuration);

        if (!paused) {
            scheduleStepTimer(stepRemaining ?? 0);
        }
    });

    let progressFrame = 0;
    let disposed = false;
    const progressTick = () => {
        if (disposed) {
            return;
        }

        updateProgress();
        progressFrame = window.requestAnimationFrame(progressTick);
    };

    chat?.addEventListener("click", (event) => {
        if (event.target instanceof Element && event.target.closest("[data-preview-latest]")) {
            return;
        }

        if (paused) {
            play();
        } else {
            pause();
        }
    });

    latestButton?.addEventListener("click", (event) => {
        event.stopPropagation();
        scrollToLatest(true);
    });

    thread?.addEventListener(
        "scroll",
        () => {
            if (!thread || performance.now() < autoScrollUntil) {
                return;
            }

            const nearBottom = thread.scrollHeight - thread.scrollTop - thread.clientHeight <= 16;

            if (nearBottom) {
                following = true;

                if (latestButton) {
                    latestButton.hidden = true;
                }
            } else {
                following = false;

                if (latestButton) {
                    latestButton.hidden = false;
                }
            }
        },
        { passive: true },
    );

    thread?.addEventListener(
        "wheel",
        () => {
            if (paused) {
                autoScrollUntil = 0;
            }
        },
        { passive: true },
    );

    thread?.addEventListener(
        "touchstart",
        () => {
            if (paused) {
                autoScrollUntil = 0;
            }
        },
        { passive: true },
    );

    codeRail?.addEventListener(
        "wheel",
        (event) => {
            if (!paused) {
                return;
            }

            if (codeRail.scrollWidth > codeRail.clientWidth + 4) {
                codeRail.scrollLeft += event.deltaY;
                event.preventDefault();
            }
        },
        { passive: false },
    );

    const handleVisibilityChange = () => {
        if (document.hidden) {
            if (!paused) {
                resumeOnVisible = true;
                pause();
            }
        } else if (resumeOnVisible) {
            resumeOnVisible = false;
            play();
        }
    };

    const reducedMotionQuery = window.matchMedia("(prefers-reduced-motion: reduce)");
    const handleReducedMotionChange = (event: MediaQueryListEvent) => {
        if (event.matches) {
            resumeOnVisible = false;
            pause();
        }
    };

    document.addEventListener("visibilitychange", handleVisibilityChange);
    reducedMotionQuery.addEventListener("change", handleReducedMotionChange);

    if (isReducedMotion()) {
        paused = true;
        stepIndex = 0;
        stepRemaining = null;
        showStartSettled();
    } else {
        paused = false;
        runCurrentStep();
    }

    updatePlayUi();
    progressFrame = window.requestAnimationFrame(progressTick);

    return () => {
        disposed = true;
        stopStepTimer();
        clearPressTimers();
        clearSnapTimers();
        window.cancelAnimationFrame(progressFrame);

        for (const timer of copyTimers.values()) {
            window.clearTimeout(timer);
        }

        copyTimers.clear();
        document.removeEventListener("keydown", handleDocumentKeydown);
        document.removeEventListener("visibilitychange", handleVisibilityChange);
        reducedMotionQuery.removeEventListener("change", handleReducedMotionChange);
        document.documentElement.classList.remove("preview-expanded");
        restoreBackground?.();
        restoreBackground = undefined;
    };
}
