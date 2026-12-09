# PSP API for the Bank

The Psp.Api endpoints the Bank uses: the signed payment result and the
return of the buyer's browser.

## Payment result
`POST /api/bank/payment-results`

Signed by the Bank with the same RFC 9421 profile and key as the
requests in [bank-psp-api](bank-psp-api.md), in the other direction.
The Bank signs with the newest active credential of the PSP, and the
PSP checks it against `Card:KeyId` and `Card:Secret`.

| JSON field | Specification | Format |
|---|---|---|
| `merchantId` | MERCHANT_ID | up to 32 characters |
| `stan` | STAN | 6 digits |
| `pspTimestamp` | PSP_TIMESTAMP | ISO 8601 with offset, kept to the microsecond |
| `paymentId` | PAYMENT_ID | UUID |
| `status` | status | `Approved`, `Declined` or `Error` |
| `resultCode` | addition | empty when approved, otherwise the Bank's code, up to 32 characters |
| `amount` | AMOUNT | decimal string with exactly the currency's decimal places, "150.00" |
| `currency` | CURRENCY | RSD, EUR or USD |
| `globalTransactionId` | GLOBAL_TRANSACTION_ID | UUID |
| `acquirerTimestamp` | ACQUIRER_TIMESTAMP | ISO 8601 with offset |

The Bank does not know MERCHANT_ORDER_ID, so the PSP finds its payment
by `merchantId`, `stan` and `pspTimestamp`, and `paymentId` must match.

| Status | Transaction | Attempt |
|---|---|---|
| Approved with the transaction's amount and currency | Succeeded | Succeeded |
| Approved with another amount or currency | Error | Error, `AMOUNT_MISMATCH` |
| Declined | Failed | Failed, with the Bank's code |
| Error | Error | Error, with the Bank's code |

The attempt keeps GLOBAL_TRANSACTION_ID as `provider_transaction_id` and
ACQUIRER_TIMESTAMP as `paid_at`. The transaction and the attempt change
in one database transaction, and only from Initiated or Processing.

| Status | Body |
|---|---|
| 200 | empty, the result was saved or the same result arrived again |
| 400 | `VALIDATION_FAILED` with a code per field: `REQUIRED`, `TOO_LONG`, `INVALID_FORMAT`, `UNSUPPORTED_CURRENCY` |
| 401 | `UNAUTHENTICATED` |
| 404 | `PAYMENT_NOT_FOUND` |
| 409 | `RESULT_CONFLICT`, another final result is already saved |

The Bank sends the result right after the card payment is saved and
before the card page gets its answer, with one retry after a timeout,
a 5xx, 408 or 429 (2 s per attempt). A result that never arrives is
recovered later by the PSP's status query.

Errors are `application/problem+json` (RFC 9457) with a `code` field.

## Return
`GET /bank/return?paymentId=<PAYMENT_ID>`

The card page sends the buyer's browser here after the payment, and
"Nazad na <merchant>" on an expired or used form leads here too.

- `paymentId` only finds the payment. The redirect proves nothing and
  never changes a transaction.
- While the transaction is still Initiated or Processing, the PSP reads
  it again every 500 ms for up to 5 seconds.
- The answer is a 302 to the merchant URL for the status, with
  `merchantOrderId` and `status` added to its query.
- A missing or unknown `paymentId` goes to the checkout start page,
  which says the payment was not found.
- The answer sends `Cache-Control: no-store` and
  `Referrer-Policy: no-referrer`.

| Transaction | URL | `status` |
|---|---|---|
| Succeeded | SUCCESS_URL | `Succeeded` |
| Failed | FAILED_URL | `Failed` |
| Expired | FAILED_URL | `Expired` |
| Error | ERROR_URL | `Error` |
| still pending after 5 s | ERROR_URL | `Pending` |

`status` is a hint for the page. The merchant reads the outcome from its
own backend, which learns it from the signed webhook.
