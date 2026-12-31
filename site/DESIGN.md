# Design system — Trivium Working Timetable

This is the visual contract for the Trivium docs site in `site/`. Product truth lives in `site/PRODUCT.md`.
Global styles live under `site/app/assets/css/` (`fonts.css`, `base.css`, `docs.css` for tokens/reset, prose and
shared diagram classes); component-specific styles live in `<style scoped>` blocks in their Vue components, with
`ProductPreview.vue` keeping a small unscoped block for the expanded wrapper state owned by the landing page.

## World and posture

- **World:** a quiet printed railway working timetable: timetable-white paper, blue-black ink, railway-green route accents,
  and signal red reserved for fallback/security notes. The frame is distinctive; the reading column stays calm.
- **Landing mode:** Persuade — sell the outcome first ("When /start isn't enough."), show a concrete working preview,
  then route the visitor into the docs. No pipeline internals on the landing page.
- **Docs mode:** Read — fast wayfinding, comfortable measure, readable code/tables/diagrams, no decorative noise.
- **Voice:** direct, technical, honest. No hype, no invented benchmarks or timings, and no "in development" status copy.

## Tokens

CSS custom properties are defined on `:root` and `:root[data-theme="dark"]` in `site/app/assets/css/base.css`.

| Role           | Light                          | Dark                              |
| -------------- | ------------------------------ | --------------------------------- |
| Ground         | `--bg: #f7f7f3`                | `--bg: #0c161d`                   |
| Raised surface | `--bg-elevated: #fcfcf9`       | `--bg-elevated: #101e27`          |
| Subtle surface | `--bg-subtle: #eef1ec`         | `--bg-subtle: #152630`            |
| Text           | `--text: #0b182b`              | `--text: #edf2ec`                 |
| Secondary text | `--text-muted: #40576a`        | `--text-muted: #b6c6ca`           |
| Rules/borders  | `--border: rgba(11,24,43,.22)` | `--border: rgba(237,242,236,.19)` |
| Railway green  | `--brand: #1f7a4d`             | `--brand: #64c18b`                |
| Signal red     | `--signal: #c04235`            | `--signal: #ef8376`               |
| Code surface   | `--code-surface: #ffffff`      | `--code-surface: #191a1d`         |

- **Radii:** `10px` panels, `6px` controls and inline code. Corners are restrained; no pill-shaped cards.
- **Rules:** 1px–1.5px lines organize groups. No one-sided colour bars on rounded boxes, no glass/blur decoration
  outside the preview's play overlay, no gradient text, no shadow stacks beyond a single soft panel shadow.
- **Grid:** body uses a very low-contrast 96px timetable ruling grid (`--grid-line`); reading columns stay on plain
  paper inside the frame.
- **Charts:** `--chart-1..5` are green, blue-grey, ochre, muted red, violet in both themes; charts are drawn by code.
- **Code and selection:** code follows Rider's actual editor colors in both themes: **Rider Light** (`#ffffff` surface,
  `#383838` ink) and **Rider Islands Dark** (the active Rider scheme: `#191a1d` surface, `#bdbdbd` ink). Keywords
  `#0f54d6`/`#6c95eb`, types and metadata attributes `#6b2fba`/`#c191ff`, methods `#00855f`/`#39cc9b`, properties/fields
  `#0093a1`/`#66c3cc`, strings and interpolation `#8c6c41`/`#c9a26d`, numbers `#ab2f6b`/`#ed94c0`. Docs snippets use the
  same Rider palette through `site/app/themes/rider.ts`. `--selection-bg`/`--selection-ink` keep paper selection readable;
  code selection uses Rider's selection blue (`#b8d9ff` light, `#08335e` dark) with `--code-selection-ink`.
  Shiki's TextMate grammar lacks Rider's semantic model, so `highlighter.ts` supplements it: property and enum-member
  accesses use the field color, symbolic operators use the base ink, and PascalCase type qualifiers before `.` are
  normalized to the type color. The lighter value-type purple Rider Islands Dark uses (`#debcfb`) is not reproduced.
- **Telegram preview tokens:** `--tg-*` cover the chat frame, wallpaper, incoming/outgoing photo and text bubbles,
  inline widgets, invoice receipt, stamps, scrollbars, Latest chip, hover scrim, center play overlay and draggable loop
  progress scrubber in both themes while staying inside the Working Timetable palette.
- **Code-rail tokens:** the floating handler cards use `--code-surface`, the Rider syntax tokens, `--code-slip-shadow`
  and `--code-scroll-thumb`. Cards sit over the chat frame's wallpaper; the active card's code and label are full
  contrast while inactive ones are dimmed, and the rail scrolls independently. Card code is non-selectable; each card
  header carries an icon-only Copy button. There is no separate IDE pane or file tree.

## Typography

Self-hosted WOFF2 files live in `site/public/fonts/` and load via `@font-face` with `/trivium/fonts/...` URLs.

- **Display:** `Special Gothic Condensed One` for the landing headline, page titles, section headings and destination
  titles; weight 400, tight leading, right-sized for condensed forms.
- **Body/UI:** `Public Sans` (400/500/600/700) for reading text, navigation and controls; body measure ~65–75ch.
- **Mono:** `Courier Prime` (400/700) for preview controls, metadata, diagram labels, code and footer rails — never as
  decorative "technical" body copy.
- **Docs scale:** page title `clamp(2.7rem, 4.8vw, 4rem)`, section titles `2rem` display, body `1rem/1.65`.
- Landing headline uses two intentional lines: **When /start** / **isn't enough.**; `/start` is green.

## Surfaces and components

- **Header (`SiteHeader.vue`):** sticky paper bar, real mark + wordmark + mono subtitle (`Telegram bot framework`),
  primary nav with green active underline, GitHub link, pill theme toggle, far-edge `WORKING TIMETABLE` label (hidden when
  narrow), mobile menu. Keep `.NET` and `OpenTelemetry` out of the masthead, hero and footer meta line; the .NET
  prerequisite belongs in the docs.
- **Landing hero (`app/pages/index.vue`):** two columns — sales copy left (kicker, headline, lead, primary/secondary actions) and
  the animated **Working Preview** right. No feature-card grid, no pipeline diagram, no tech-stack meta strip.
- **Working Preview (`ProductPreview.vue`):** one framed Trivium Pass checkout demo — a scrollable Telegram-style
  chat thread on the left and five floating Rider code cards in a right overlay rail, all on the chat wallpaper. There is
  no outer header, chat header, composer, tabs/chapters, footer or routing link, and no `Sample bot` badge.
  - **Trivium Pass dialogue (~12s loop):** `/start` → welcome photo card with a clear two-line caption
    (bold “Trivium Pass” / “Day, week and month passes.”) and an inline keyboard listing the three real Stars
    choices directly (`Day Pass · 5 Stars`, `Week Pass · 12 Stars`, `Month Pass · 25 Stars`); the simulated tap on
    `Week Pass · 12 Stars` sends one widget message with the two-line caption “Week Pass selected.” / “When should the
    pass start?” and the **inline Telegram HTML widget** (a December 2026 calendar with `Mo Tu We Th Fr Sa Su`, past
    dates muted, today outlined, selecting `24`, confirming → `24 Dec confirmed ✓`), then snaps the welcome photo out;
    confirming the date sends a Telegram-style Stars invoice message directly (blue `Trivium Pass #4821` title,
    `Week Pass · Starts 24 Dec`, `⭐ 12 TEST INVOICE` price line with the timestamp, and a separate `Pay ⭐ 12` keyboard
    bubble below with the card icon) and snaps the widget out; pressing Pay shows `Processing…` then `Paid ✓` on the
    retained invoice receipt, followed by the paid confirmation and pass code with the green Week Pass photo above the
    caption. Inline keyboard rows render as separate rounded Telegram bubbles with primary-colour bold labels; photos
    fill their bubble edge to edge, matching Telegram. The widget HTML
    (`PassStartDateWidget.Render()`) contains only the calendar, sent at width `288` with automatic height (no fixed
    height anchor), so it always fits; the welcome image and the purchased-pass photo are the photo messages. Each new
    bot message is sent first
    and the superseded bot message is then deleted, so Telegram plays its
    native message-deletion animation while the new state is already visible; the user’s `/start` bubble and the paid
    invoice receipt stay. The preview reproduces Telegram’s Thanos delete effect from Telegram Desktop: the row crumbles
    left-to-right into pixel-colored dust that lifts and fades while the gap collapses with a half-sine curve, using an
    offscreen snapshot canvas and a short particle animation (skipped under reduced motion). No action-toast pills are
    shown. No inline button is marked selected: standard Telegram inline keyboards have no persistent
    chosen/checkmarked button state, so old keyboards are deleted with their messages.
    The calendar’s own date selection is custom HTML-widget UI, not a Telegram keyboard state. Photo captions use bold
    first-line titles followed by a real line break, never a run-on middle-dot sentence; the widget caption and its
    timestamp sit below the calendar at the bottom of the message bubble. The invoice message has no thumbnail, matching
    Telegram’s native Stars receipt layout.
  - **Playback-gated interactions:** while playback runs, the preview is a watch-only surface — the chat thread and
    code rail are locked against scrolling (`overflow: hidden` with hidden scrollbars) and the Copy buttons are hidden
    and disabled. Clicking the chat or the centered control pauses playback and unlocks the interactive reading state.
    While paused, the thread scrolls independently (`overflow-y: auto`, thin scrollbar), the code rail scrolls, and Copy
    buttons appear and work. The centered play/pause button and dark blur scrim are shown only while the chat is hovered
    or keyboard-focused; when the pointer leaves, paused playback shows the crisp chat with no overlay. Autoplay follows new messages; if the visitor scrolls up while
    paused, auto-follow stops and a `Latest ↓` chip appears, and clicking `Latest ↓` returns to the newest message.
    Pressing Play snaps back to the live tail, locks scrolling and hides Copy again. Loop reset clears the thread to the
    top, restores the keyboards and scrolls the code rail back to the first card. The progress scrubber is a playback
    control available in both playback and paused states: dragging it seeks to the matching beat state without
    changing the pause/Copy lock, the timer stops during the drag and resumes from the released position if playback
    was running, and keyboard focus supports arrows (±5%), PageUp/PageDown (±10%), Home and End.
  - **Inline widget:** the start-date calendar is a self-contained widget inside the bot's pass message (not a modal or
    Mini App), styled as a compact Telegram widget (system sans calendar, muted past days, outlined today, action-blue
    selected day) with a two-line caption below it. Its code card is explicitly
    labelled `Telegram HTML widget`; widgets, templated `[WidgetQuery]` / `[SharedWidgetQuery]` routing,
    `ctx.AnswerWidgetAsync` and `ctx.EditWidgetDataAsync` are supported. The runnable `samples/Trivium.Sample.Checkout` project implements this same flow end-to-end with Telegram
    Stars (`XTR`, empty provider token) and the `/paysupport` command.
  - **Images:** `public/preview/pass-shop-welcome.webp` is an original vector illustration rasterized with
    `rsvg-convert` and optimized with `cwebp -q 82` to `960×605` WebP. It shows all three offered passes — the dark Day
    Pass (5 Stars), green Week Pass (12 Stars) and cream Month Pass (25 Stars) — on a paper desk so it matches the menu
    choices. `public/preview/pass-shop-week.webp` is the matching green Week Pass card on the paper desk, rasterized to
    `1920×1210` WebP for the purchased-pass photo message; the sample embeds matching Day, Week and Month pass photos
    for payment fulfilment. The Week Pass card is not repeated inside the widget or invoice; the WebPs are illustrative
    sample artwork, alt text describes them, and the preview/thread accessible labels identify the demo as a sample.
  - **Video-style player:** a centered circular play/pause button sits over the chat. While playing, hovering or
    keyboard-focusing the chat fades in a darker full-chat blur scrim (`--tg-scrim`, 2.5px backdrop blur) behind a
    darker glass button; clicking the chat toggles play/pause and a thin 2px loop progress line runs along the full
    panel's bottom edge (across both chat and code rail). The full-width 16px bottom track is an interactive `role="slider"`
    with a green thumb vertically centered on the line; clicking, dragging or keyboard controls seek across the loop,
    with the fill line and thumb tracking the position. Hover/focus/drag only scale and brighten the thumb; the line
    stays 2px and focus draws a ring around the thumb rather than a full-track outline. Once paused, Copy buttons
    appear and the history stays readable; moving the pointer away clears the scrim and hides the centered Play button
    until the chat is hovered or focused again. On touch, tapping toggles and the Play button appears while paused.
    `prefers-reduced-motion` starts paused at the settled `/start` + welcome photo and pass-keyboard frame with no
    overlay, skips typing/slide/snap motion and scroll smoothing, and keeps Play working on hover or focus. Hiding the
    tab pauses playback; returning resumes only if playback was running before the tab was hidden.
  - **Expanded preview:** an `Expand` control sits inside the panel's top-right corner. In the two-column layout the
    code rail reserves a 42px top padding strip for it, the active-card scroll keeps the selected card below that strip
    and the top 42px fade masks cards scrolling past; in the stacked layout (≤720px and 981–1180px) the control
    overlays a reserved 42px chat top strip whose top fade is extended to match. It opens a modal-style overlay
    (`.home-preview.is-expanded`, `role="dialog"`, `aria-modal`, scroll lock, focus trap, Escape and backdrop click to
    close, focus restored on close). The same preview DOM grows to `min(1400px, 100vw − 40px)` × `min(800px, 100vh −
68px)` with a wider centered 720px chat column, larger type and photos, a `clamp(400px, 32vw, 480px)` code rail and
    larger 0.7rem code type so the expanded view fills the available space instead of leaving broad wallpaper margins.
    Playback and conversation state continue uninterrupted across expand/collapse. The control switches to `Close` in the
    overlay; at ≤900px the expanded panel stacks chat over the horizontal code strip and fills `calc(100dvh − 64px)`.
  - **Handler rail:** five Rider cards, each with a numbered header (`01 StartAsync`, `02 ChoosePassAsync`,
    `03 SendWidget`, `04 SendInvoice`, `05 ApprovePreCheckout`) and an icon-only Copy button that is hidden and disabled while
    playing and appears when paused. The site examples are deliberately simple, readable C#: `[MessageCommand("/start")]`
    `StartAsync` (`SendPhoto`) builds the direct pass keyboard, `[CallbackQuery("pass:item:{id}")] ChoosePassAsync` uses
    `ctx.Parameters.TryGet` (raw path, no typed payload wrapper), sends the merged widget message and calls
    `ctx.DeleteAsync(ct)` to replace the welcome photo, the labelled `Telegram HTML widget` `SendWidget` call
    (`var data = PassStartDateWidget.SerializeState` to keep the line short; `PassStartDateWidget.Render()` returns the
    calendar markup with automatic height), `SendInvoice` (`providerToken: ""`, `currency: "XTR"`, integer Stars prices)
    called from
    `ConfirmStartDateAsync`, and `[PreCheckoutQuery] ApprovePreCheckoutAsync`. The runnable `Trivium.Sample.Checkout`
    project keeps its production-shaped strongly typed `ConversationStateKey`/`ConversationState<T>` repository
    internally while implementing the same send-then-delete flow end-to-end: it stores the widget and invoice message
    ids, deletes each superseded bot message after its replacement is sent, logs deletion failures without blocking the
    purchase, and keeps the paid invoice as the receipt. Every handler method name is a verb; no `message.From!` null-forgiving
    access or noun handlers such as `NameAsync`. Snippets minimize line wrapping by keeping expressions short and formatting
    natural C# with one parameter per line; card code is `user-select: none`. Each card header carries an icon-only Copy
    button with a tooltip and accessible label; when paused it swaps to a check for 1.5s after copying the exact snippet
    (Clipboard API; failed copies show an exclamation glyph briefly), then returns to the copy glyph. Hovering code cards or
    code text does not toggle playback, and Copy only exists while paused. The active card matches the current beat and is
    programmatically scrolled into view; inactive cards stay dimmed. While playing the rail does not accept manual
    scrolling; while paused it scrolls freely. Desktop/preview widths ≥1181px and 721–980px use the 500px split layout
    (thread + 312px rail); ≤720px and 981–1180px stack a 400px chat above a horizontal scroll strip of equal-width code
    cards, with the active card scrolled into view. The thread begins 12px from the top with only a small soft top fade;
    there is no badge or pill overlay.
- **Destination strip:** four equal columns numbered 01–04 (Concepts, Quickstart, Cookbook, Operations) with title,
  one-line description, action and arrow; rules only, no card chrome.
- **Footer (`SiteFooter.vue`):** slim mono rail with brand line, GitHub/security/contributing links and
  `Deterministic by default`. No development status.
- **Docs shell (`DocsShell.vue`):** left sticky section tree (green dot section labels, soft-green active row), center
  reading column with mono breadcrumbs and display page title, right sticky "On this page" rail on wide screens;
  mobile collapses into a `<details>` docs menu.
- **Prose (`site/app/assets/css/docs.css`):** ragged-right Public Sans paragraphs without automatic hyphenation; display H2s; mono inline
  code and tables; full-border tinted callouts (note/tip/warning/security) with small mono labels; framed snippet
  panels with header and icon-only copy button; framed diagram plates using SVG classes; dashboard cards one per row
  with charts, legends, `<details>` data tables and PromQL lines.
- **Diagrams & charts:** `app/components/content/*.vue` and `ObservabilityDashboard.vue` use the same ink/paper/
  green palette and chart tokens in both themes; corners are square-ish (2px) and lines thin. The three framed diagrams
  (`RoutingDiagram`, `PipelineDiagram`, `TraceWaterfall`) render inside `DiagramFrame`, with an icon+text `Expand`
  control inside the plate's top-right corner (in a reserved top strip; same control treatment as the preview).
  Expanding opens
  a modal-style overlay (`is-expanded`, `role="dialog"`, `aria-modal`, scroll lock, Escape and backdrop click to close,
  focus kept on the control and restored on close, `aria-controls`/`aria-expanded`): the same figure grows to
  `min(1400px, 100vw − 40px)`, height-capped by `--diagram-ratio` so tall diagrams fit the viewport; at ≤900px the SVG
  keeps a horizontally scrollable `min(760px, …)` width so labels stay readable on narrow screens. SVG diagram type
  sizes are 14.5px titles, 12.5px subtext and 12px mono on the 860-unit viewBox. Connector strokes and arrowheads share
  the opaque `--diagram-line` token so the stem does not double up inside the arrowhead or where connectors cross, and
  connector paths begin at the box border's outer edge instead of painting over the border. The observability
  references render each span as a two-column card row (`ActivityReference.vue`, markers matching `TraceWaterfall`) and
  metrics as a two-column table (`MetricsReference.vue`, metric name plus type/unit badges and wrapped label chips);
  activity rows stack on narrow screens.

## Page rules

- Routes and slugs live in `app/data/navigation.ts` and must stay aligned with the Vue pages under `app/pages/` and
  built-site link check scope.
- Base path is `/trivium/`; use `NuxtLink` or `useWithBase()` for internal links in components.
- All C# in docs is compiled by `site/snippets/Trivium.Docs.Snippets.csproj`; do not hand-write unverifiable API examples.
- Landing page must not name Telegram.Bot; docs may reference the underlying library where technically necessary.
- Never claim a public package/release status; no in-development, M9, pre-1.0 or "no public package" copy.
- Never invent timings, benchmarks, customer quotes or performance numbers. Observability sample data is labelled illustrative.
- Keep both light and dark themes legible; test at 1440 and 390 widths; preserve keyboard focus, skip link and reduced motion.
