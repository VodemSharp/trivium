<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "_1-create-the-project", text: "1. Create the project", depth: 2 },
    { id: "_2-supply-your-token", text: "2. Supply your token", depth: 2 },
    { id: "_3-run-the-bot", text: "3. Run the bot", depth: 2 },
    { id: "_4-add-your-own-command", text: "4. Add your own command", depth: 2 },
    { id: "_5-next-steps", text: "5. Next steps", depth: 2 },
];

const code0 = String.raw`dotnet new trivium-bot -n MyBot --transport polling
cd MyBot`;

const code2 = String.raw`export Telegram__Token="123456789:your-real-token"
export Telegram__Username="my_bot"`;

const code3 = String.raw`dotnet run`;

const code4 = String.raw`/start`;

const code5 = String.raw`curl http://localhost:5080/health`;
</script>

<template>
    <DocPage
        slug="quickstart/polling"
        title="Polling quickstart"
        description="Create, configure and run a polling Trivium bot."
        :headings="headings"
    >
        <p>Polling needs nothing from Telegram except a valid bot token: the bot calls <code>getUpdates</code> over outbound HTTPS and receives updates in order.</p>
        <h2 id="_1-create-the-project">1. Create the project</h2>
        <CodeBlock lang="bash" :code="code0" />
        <p>The generated <code>Program.cs</code> looks like this (abridged):</p>
        <Snippet file="QuickstartSnippet.cs" region="polling-host" />
        <h2 id="_2-supply-your-token">2. Supply your token</h2>
        <p>Set the token and username with environment variables:</p>
        <CodeBlock lang="bash" :code="code2" />
        <p>Or run <code>dotnet user-secrets init</code> once and store the same values with <code>dotnet user-secrets set "Telegram:Token" "..."</code> and <code>dotnet user-secrets set "Telegram:Username" "my_bot"</code> instead of environment variables. <code>dotnet run</code> loads <code>Properties/launchSettings.json</code>, which sets <code>ASPNETCORE_ENVIRONMENT=Development</code> and listens on <code>http://localhost:5080</code>.</p>
        <h2 id="_3-run-the-bot">3. Run the bot</h2>
        <CodeBlock lang="bash" :code="code3" />
        <p>Open Telegram, find your bot and send:</p>
        <CodeBlock lang="text" :code="code4" />
        <p>The bot replies with <code>Trivium bot is running.</code> Try <code>/ping</code> (replies <code>pong</code>) and <code>/noop</code> (accepts the update without calling Telegram).</p>
        <p>In another terminal, check health:</p>
        <CodeBlock lang="bash" :code="code5" />
        <p>You should see a healthy response while the polling worker is running. Stop the bot with <code>Ctrl+C</code>; Trivium drains the in-flight update before exiting.</p>
        <h2 id="_4-add-your-own-command">4. Add your own command</h2>
        <p>Handlers are attributes on methods in <code>Controllers/CommandController.cs</code>. Add <code>using Trivium.Routing;</code> at the top of the file so <code>CommandArguments</code> resolves, then add the method to the existing class:</p>
        <Snippet file="QuickstartSnippet.cs" region="echo-handler" />
        <p>Restart the bot and send <code>/echo hello from Trivium</code>. The generator rebuilds the route table, invoker and command manifest on build; there is no registration call to add.</p>
        <Callout type="warning" title="Placeholder tokens are rejected">
        <p>If the token is invalid, Telegram returns <code>401</code>. Polling backs off and asks the host to shut down after three consecutive authentication failures instead of retrying forever. Check <code>Telegram__Token</code> and restart.</p>
        </Callout>
        <h2 id="_5-next-steps">5. Next steps</h2>
        <ul>
            <li><NuxtLink to="/cookbook/callbacks/">Callback keyboards</NuxtLink></li>
            <li><NuxtLink to="/operations/scaling/">Deduplication and rate limiting</NuxtLink></li>
            <li><NuxtLink to="/operations/configuration/">Configuration reference</NuxtLink> and <NuxtLink to="/operations/observability/">observability</NuxtLink></li>
        </ul>
    </DocPage>
</template>
