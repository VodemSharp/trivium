<script setup lang="ts">
const githubUrl = "https://github.com/VodemSharp/trivium";
</script>

<template>
    <footer class="site-footer">
        <div class="site-footer-inner">
            <span class="footer-brand">Trivium — routing, dispatch, hosting</span>
            <div class="footer-links">
                <a :href="githubUrl" target="_blank" rel="noopener noreferrer">GitHub</a>
                <a :href="`${githubUrl}/blob/main/SECURITY.md`" target="_blank" rel="noopener noreferrer">Security</a>
                <a :href="`${githubUrl}/blob/main/CONTRIBUTING.md`" target="_blank" rel="noopener noreferrer">Contributing</a>
            </div>
            <span class="footer-note">Deterministic by default</span>
        </div>
    </footer>
</template>

<style scoped>
/* Footer */

.site-footer {
    border-top: 1px solid var(--border-strong);
    background: var(--bg);
}

.site-footer-inner {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 14px;
    width: min(var(--page-width), calc(100% - 56px));
    margin: 0 auto;
    padding: 17px 0;
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.68rem;
    letter-spacing: 0.02em;
}

.footer-brand {
    color: var(--text-muted);
    text-transform: uppercase;
    letter-spacing: 0.06em;
}

.footer-links {
    display: flex;
    flex-wrap: wrap;
    gap: 16px;
}

.footer-links a {
    color: var(--text-muted);
    text-decoration: none;
}

.footer-links a:hover {
    color: var(--brand-strong);
}

.footer-note {
    color: var(--text-muted);
    text-transform: uppercase;
    letter-spacing: 0.06em;
}

@media (max-width: 720px) {
    .site-footer-inner {
        width: min(var(--page-width), calc(100% - 32px));
        align-items: flex-start;
        flex-direction: column;
        gap: 10px;
        padding: 18px 0;
    }
}
</style>
