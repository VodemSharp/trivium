<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "the-payment-lifecycle", text: "The payment lifecycle", depth: 2 },
    { id: "make-fulfilment-idempotent", text: "Make fulfilment idempotent", depth: 2 },
    { id: "paid-media-and-stars", text: "Paid media and Stars", depth: 2 },
    { id: "testing-payments", text: "Testing payments", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/payments"
        title="Payments"
        description="Answer pre-checkout queries, handle successful payments and refunds, and keep fulfilment idempotent."
        :headings="headings"
    >
        <p>Trivium routes payment updates and provides a few <code>TriviumContext</code> helpers, but payment logic — pricing, orders, idempotency and reconciliation — is application code.</p>
        <h2 id="the-payment-lifecycle">The payment lifecycle</h2>
        <ol>
            <li>Your command sends an invoice with <code>SendInvoice</code>. Use <code>currency: "XTR"</code> for Telegram Stars, or a provider token and currency for a payment provider. The <code>payload</code> is your order reference — treat it as untrusted input when it comes back.</li>
            <li>Telegram sends a <code>pre_checkout_query</code>. You must answer it quickly with <code>ctx.AnswerPreCheckoutAsync(ct)</code> to accept or <code>ctx.AnswerPreCheckoutAsync("reason", ct)</code> to decline. Validate the payload, amount and currency against your order record before accepting.</li>
            <li>After payment, Telegram sends a message with <code>Message.SuccessfulPayment</code>. Fulfil the order and record <code>TelegramPaymentChargeId</code>.</li>
            <li>Stars refunds use <code>ctx.RefundStarPaymentAsync(chargeId, ct)</code>; the helper resolves the user from the update actor.</li>
        </ol>
        <Snippet file="PaymentsSnippet.cs" title="PaymentsSnippet.cs" filename="invoice, pre-checkout, fulfilment, refund" />
        <h2 id="make-fulfilment-idempotent">Make fulfilment idempotent</h2>
        <p>Telegram can redeliver updates. Record payments by <code>TelegramPaymentChargeId</code> with a unique constraint in your database before delivering goods or credits. If the same update arrives again, the insert fails or returns the existing record and you can answer without charging or fulfilling twice.</p>
        <Callout type="warning" title="Validate before answering pre-checkout">
        <p>A pre-checkout answer is your last synchronous chance to reject a payment. Check that the order exists, the amount matches, the currency matches and the user is allowed to pay. Answer within Telegram's timeout or the payment is cancelled.</p>
        </Callout>
        <h2 id="paid-media-and-stars">Paid media and Stars</h2>
        <ul>
            <li><code>[PurchasedPaidMedia]</code> routes <code>PaidMediaPurchased</code> updates; the payload carries the <code>PaidMediaPayload</code> you supplied.</li>
            <li><code>[PreCheckoutQuery]</code> handles pre-checkout queries for both Stars and provider payments.</li>
            <li>Stars balance, transaction history and subscription management stay on <code>ITelegramBotClient</code>; the context helper surface intentionally does not wrap every payment method.</li>
        </ul>
        <h2 id="testing-payments">Testing payments</h2>
        <p><code>UpdateBuilder.CreatePreCheckoutQuery</code> and <code>FakeTelegramBotClient</code> let you assert that the handler answers with <code>AnswerPreCheckoutQueryRequest</code>. Test invalid payloads and amounts, not only the happy path. For successful payments, build a message with <code>SuccessfulPayment</code> and assert your handler records the charge id once across duplicate dispatches.</p>
    </DocPage>
</template>
