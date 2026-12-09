# PSP webhook to the merchant

The PSP tells the merchant the final result of a transaction with a signed
`POST` to the merchant's webhook URL. Redirects are never trusted, so this
is the only way Parking learns the outcome.

## Signing
The same RFC 9421 profile as between the PSP and the Bank, described in
[bank-psp-api](bank-psp-api.md), with the merchant's webhook key id and
secret. The PSP signs every attempt again, so `created` is always fresh.
Any other shape gets 401 `UNAUTHENTICATED`.

The PSP keeps the secret encrypted with AES-256-GCM in
`merchant.webhook_secret`. Parking keeps it in configuration.

## Payment result
`POST <webhook URL>`, for Parking `/api/psp/payment-results`

| JSON field | Format |
|---|---|
| `eventId` | UUID, the outbox row, the same on every attempt |
| `merchantOrderId` | MERCHANT_ORDER_ID from init |
| `transactionId` | the PSP transaction id |
| `status` | Succeeded, Failed, Error or Expired |
| `resultCode` | the provider's code, `AMOUNT_MISMATCH`, or null |
| `amount` | decimal string with exactly the currency's decimal places, "60.00" |
| `currency` | ISO 4217 code |
| `globalTransactionId` | GLOBAL_TRANSACTION_ID from the Bank, null for Expired |
| `paidAt` | ACQUIRER_TIMESTAMP for Succeeded, otherwise null |
| `occurredAt` | when the PSP saved the final status |

The body is built once, in the same database transaction as the final
status, and sent byte for byte on every attempt.

| Status | Meaning |
|---|---|
| 200 | applied, the same result again, or a paid order that waits for a refund |
| 400 | `VALIDATION_FAILED` |
| 401 | `UNAUTHENTICATED` |
| 404 | `ORDER_NOT_FOUND` |
| 409 | `RESULT_CONFLICT`, another final result is already stored |
| 5xx | a temporary problem |

## Delivery
- The outbox worker in Psp.Api looks for due rows every second. It claims
  up to 20 with `FOR UPDATE SKIP LOCKED` and a 1 minute lease, sends up
  to 8 at a time with a 10 s timeout, and saves each result afterwards.
- Any 2xx is delivered. Everything else is retried: other statuses,
  timeouts and network errors.
- The first attempt is immediate, then 30 s, 2 min and 10 min, then
  every hour until 24 h after the row was created. That is at most 27
  attempts. Then the row is Failed and the reconciliation job takes over.
- A worker that stops mid-batch leaves its rows to come back after the
  lease. The merchant applies a repeated webhook once.
