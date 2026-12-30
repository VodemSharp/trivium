<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "what-you-need", text: "What you need", depth: 2 },
    { id: "choose-a-transport", text: "Choose a transport", depth: 2 },
    { id: "create-a-project", text: "Create a project", depth: 2 },
];

const code0 = String.raw`dotnet pack Trivium.slnx -c Release -o artifacts
dotnet nuget add source "$(pwd)/artifacts" --name trivium-local
dotnet new install artifacts/Trivium.Templates.*.nupkg`;

const code2 = String.raw`dotnet new trivium-bot -n MyBot --transport polling
cd MyBot`;
</script>

<template>
    <DocPage
        slug="quickstart"
        title="Quickstart"
        description="Scaffold a Trivium bot, connect it to Telegram and see it reply."
        :headings="headings"
    >
        <p>This guide takes you from an empty folder to a running bot with the <code>trivium-bot</code> template. Choose <strong>polling</strong> for the simplest local start, or <strong>webhooks</strong> when you already have a public HTTPS host.</p>
        <h2 id="what-you-need">What you need</h2>
        <ul>
            <li>A <strong>.NET SDK</strong> installed (<code>dotnet --version</code> succeeds).</li>
            <li>A <strong>bot token</strong> from <a href="https://t.me/BotFather" target="_blank" rel="nofollow noopener noreferrer">@BotFather</a>. A token looks like <code>123456789:AA...</code>; the number before the colon is the bot id.</li>
            <li>Your bot's <strong>username</strong> without the leading <code>@</code> (for example <code>my_bot</code>). Trivium uses it to normalize <code>/command@username</code>.</li>
        </ul>
        <Callout type="note" title="Install the template">
        <p>From a clone of the repository, build the local package feed and install the template package:</p>
        <CodeBlock lang="bash" :code="code0" />
        </Callout>
        <h2 id="choose-a-transport">Choose a transport</h2>
        <table>
            <thead>
                <tr>
                    <th>Transport</th>
                    <th>Best for</th>
                    <th>Telegram needs</th>
                    <th>Template command</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><NuxtLink to="/quickstart/polling/">Polling</NuxtLink></td>
                    <td>Local development, small bots, no public URL</td>
                    <td>Outbound HTTPS only</td>
                    <td><code>--transport polling</code></td>
                </tr>
                <tr>
                    <td><NuxtLink to="/quickstart/webhook/">Webhook</NuxtLink></td>
                    <td>Production, horizontal scale, strict request validation</td>
                    <td>Public HTTPS URL and a secret</td>
                    <td><code>--transport webhook</code></td>
                </tr>
            </tbody>
        </table>
        <p>Both templates expose <code>/health</code>, handle <code>/start</code>, <code>/ping</code> and <code>/noop</code>, and can optionally scaffold PostgreSQL conversation state with <code>--persistence postgres</code>.</p>
        <h2 id="create-a-project">Create a project</h2>
        <CodeBlock lang="bash" :code="code2" />
        <p>That produces an ASP.NET Core host with:</p>
        <ul>
            <li><code>Program.cs</code> — registers <code>AddTrivium&lt;TriviumApplication&gt;</code>, one bot called <code>main</code>, health checks and the transport;</li>
            <li><code>Controllers/CommandController.cs</code> — <code>/start</code>, <code>/ping</code> and <code>/noop</code> handlers;</li>
            <li><code>Options/SampleOptions.cs</code> — options bound from the <code>Telegram</code> configuration section;</li>
            <li><code>appsettings.Development.json</code> — local placeholder token and username (plus a webhook secret for the webhook template) so the project builds without secrets;</li>
            <li><code>Properties/launchSettings.json</code> — listens on <code>http://localhost:5080</code> in <code>Development</code>.</li>
        </ul>
        <Callout type="security" title="Never commit real tokens">
        <p><code>appsettings.Development.json</code> contains placeholders such as <code>100:local-token</code>. Supply real values through environment variables or <code>dotnet user-secrets</code> (run <code>dotnet user-secrets init</code> once) and keep them out of version control.</p>
        </Callout>
        <p>Next, follow the <NuxtLink to="/quickstart/polling/">polling quickstart</NuxtLink> or <NuxtLink to="/quickstart/webhook/">webhook quickstart</NuxtLink>.</p>
    </DocPage>
</template>
