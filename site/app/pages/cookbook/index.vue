<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
];
</script>

<template>
    <DocPage
        slug="cookbook"
        title="Cookbook"
        description="Task-focused recipes built on Trivium&#x27;s public API and ordinary application code."
        :headings="headings"
    >
        <p>Each recipe is a self-contained pattern you can adapt. Code examples are compiled against the framework and keep application concerns — state, payment records, media limits and authorization — in your code where they belong.</p>
        <table>
            <thead>
                <tr>
                    <th>Recipe</th>
                    <th>What you will build</th>
                    <th>Packages</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><NuxtLink to="/cookbook/callbacks/">Callback keyboards</NuxtLink></td>
                    <td>Inline buttons and versioned colon-separated callback paths</td>
                    <td><code>Trivium.Hosting</code>, <code>Trivium.Generators</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/cookbook/pagination/">Pagination</NuxtLink></td>
                    <td>Page navigation with edited messages and bounded page numbers</td>
                    <td><code>Trivium.Hosting</code>, <code>Trivium.Generators</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/cookbook/media/">Media</NuxtLink></td>
                    <td>Send photos, inspect media messages and bounded file downloads</td>
                    <td><code>Trivium.Hosting</code>, <code>Trivium.Generators</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/cookbook/payments/">Payments</NuxtLink></td>
                    <td>Pre-checkout answers, Stars invoices, refunds and idempotency</td>
                    <td><code>Trivium.Hosting</code>, <code>Trivium.Generators</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/cookbook/business-bots/">Business bots</NuxtLink></td>
                    <td>Business connections, messages, edits, deletions, guests and joins</td>
                    <td><code>Trivium.Hosting</code>, <code>Trivium.Generators</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/cookbook/localization/">Localization</NuxtLink></td>
                    <td>Localized command manifests and application message resources</td>
                    <td><code>Trivium.Hosting</code>, <code>Trivium.Generators</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/cookbook/multi-bot/">Multi-bot hosts</NuxtLink></td>
                    <td>Several bots in one process with scoped routes and commands</td>
                    <td><code>Trivium.Hosting</code>, <code>Trivium.Generators</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/cookbook/testing/">Testing</NuxtLink></td>
                    <td>Deterministic handler tests without network calls</td>
                    <td><code>Trivium.Testing</code></td>
                </tr>
            </tbody>
        </table>
        <Callout type="note" title="Generated application, not framework code">
        <p>The route tables and invokers in these recipes are produced by <code>Trivium.Generators</code> inside your project. Generated code lives in <code>Trivium.Generated</code> and is an implementation detail, not a public API contract. Prefer attributes and <code>TriviumContext</code> in application code.</p>
        </Callout>
    </DocPage>
</template>
