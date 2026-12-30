<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "command-descriptions", text: "Command descriptions", depth: 2 },
    { id: "synchronizing-scopes-and-languages", text: "Synchronizing scopes and languages", depth: 2 },
    { id: "localizing-message-text", text: "Localizing message text", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/localization"
        title="Localization"
        description="Localize command manifests with attributes and a resolver, and keep message translation in your application."
        :headings="headings"
    >
        <p>Trivium localizes the <strong>Telegram command menu</strong> (<code>setMyCommands</code> / <code>getMyCommands</code>). Message text localization is ordinary application code — use .NET resource files, a database or any library you already run.</p>
        <h2 id="command-descriptions">Command descriptions</h2>
        <Snippet file="LocalizationSnippet.cs" title="LocalizationSnippet.cs" filename="declared descriptions + custom resolver" />
        <p>Add descriptions per language with repeatable <code>[CommandDescription(..., Language = "de")]</code> attributes and order commands with <code>[CommandOrder]</code>. During startup synchronization the generator's manifest supplies command, description, scope, language, hidden and ephemeral flags.</p>
        <p>For translations that live outside attributes (resource files, a database, a translation service), register an <code>ICommandDescriptionLocalizer</code>. It resolves a description per <code>(command, language)</code>; returning <code>null</code> or whitespace falls back to the declared description for that language and then to the default description. The example localizer adds a French description for the <code>/commands</code> command.</p>
        <Callout type="tip">
        <p>Register <code>ICommandDescriptionLocalizer</code> in DI before the host starts, then enable sync per bot with <code>WithCommandSync</code> and add languages resolved only by the localizer with <code>WithCommandLanguages("fr")</code>.</p>
        </Callout>
        <h2 id="synchronizing-scopes-and-languages">Synchronizing scopes and languages</h2>
        <Snippet file="LocalizationExamplesSnippet.cs" region="sync-setup" />
        <ul>
            <li><code>MissingOnly</code> appends missing commands without deleting manually managed commands. <code>Replace</code> makes Telegram match the generated manifest exactly; <code>None</code> (the default) never touches Telegram.</li>
            <li>Without <code>[CommandScope]</code>, an entry joins every configured scope. <code>[CommandScope(BotCommandScopeType.X)]</code> narrows it.</li>
            <li><code>[CommandHidden]</code> keeps a command routable while marking it hidden in the manifest, so it is never sent to <code>SetMyCommands</code>.</li>
            <li>Sync runs once at startup after identity resolution, compares <code>GetMyCommands</code> and only calls <code>SetMyCommands</code> when something changed. A failure logs a warning and does not stop the bot.</li>
        </ul>
        <h2 id="localizing-message-text">Localizing message text</h2>
        <p>A common pattern is to resolve the user's language in a handler and pick a resource:</p>
        <Snippet file="LocalizationExamplesSnippet.cs" region="message-handler" />
        <p>Command text itself is language-neutral; Telegram localizes the command descriptions in its menu while the command name (<code>/start</code>) stays the same in every language.</p>
        <Callout type="warning" title="Validation is compile-time">
        <p>Invalid language codes, duplicate descriptions and invalid scope values produce <code>TRIVIUM0017</code>; a non-hidden command without a default description produces <code>TRIVIUM0009</code> (code fix available). Fix diagnostics instead of suppressing them.</p>
        </Callout>
    </DocPage>
</template>
