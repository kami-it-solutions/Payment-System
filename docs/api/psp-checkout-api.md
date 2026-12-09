# PSP API for the checkout web

The Psp.Api endpoints the PSP checkout web calls. They need no key. The
transaction id in the checkout URL is a random UUID v4 and is the only
access.

The checkout web calls Psp.Api on its own origin, through a Vite proxy
locally and Caddy path routing in the cloud, so Psp.Api sends no CORS
headers.

## Get the checkout details
`GET /api/checkout/transactions/{transactionId}`

| JSON field | Content |
|---|---|
| `merchantDisplayName` | the merchant name shown to the visitor |
| `amount` | decimal string with exactly the currency's decimal places, "60.00" |
| `currency` | ISO 4217 code |
| `state` | `Open`, `Expired` or `Used` |
| `expiresAt` | when the choice of a method expires |
| `paymentMethods` | codes of the methods the merchant subscribed to and the PSP has enabled, ordered by code, for example `["card"]`. The checkout shows their names through i18n keyed by code. |

| Transaction status | State |
|---|---|
| Initiated before `expiresAt` | `Open`, the visitor chooses a method |
| Initiated after `expiresAt`, Expired | `Expired` |
| Processing, Succeeded, Failed, Error | `Used` |

The GET never writes. An Initiated transaction past its expiry already
reads as Expired. Responses carry `Cache-Control: no-store`.

| Status | Body |
|---|---|
| 200 | the details |
| 404 | `TRANSACTION_NOT_FOUND` |

Errors are `application/problem+json` (RFC 9457) with a `code` field.

## Start a payment
`POST /api/checkout/transactions/{transactionId}/payments`

| JSON field | Content |
|---|---|
| `method` | a payment method code from the checkout details, for example `card` |

The PSP passes the choice to the plug-in registered for the code. The
card plug-in sends the Bank payment request and gets back PAYMENT_ID and
PAYMENT_URL. The browser then goes to the returned URL in the same tab
and replaces the checkout in its history, as a server redirect would.

- The transaction stays Initiated until the plug-in hands out a payment
  URL, then becomes Processing. A failed provider call leaves the
  checkout Open, so the visitor can try again.
- A transaction has one payment attempt. A repeated call returns the
  stored URL, or retries the provider with the same STAN and
  PSP_TIMESTAMP when no URL was handed out yet.
- The card plug-in retries a timeout or 5xx from the Bank once.

| Status | Body |
|---|---|
| 200 | `redirectUrl`, where the browser goes next |
| 400 | `VALIDATION_FAILED`, `method` is `REQUIRED` or `TOO_LONG` |
| 404 | `TRANSACTION_NOT_FOUND` |
| 409 | `TRANSACTION_EXPIRED`, `TRANSACTION_ALREADY_USED`, or `PAYMENT_ALREADY_STARTED` with another method |
| 422 | `PAYMENT_METHOD_NOT_AVAILABLE`, the merchant has not subscribed to the method or the PSP has disabled it |
| 502 | `PROVIDER_ERROR`, the provider refused the request, which points to a configuration problem |
| 503 | `PROVIDER_UNAVAILABLE`, the provider did not answer, even after the retry |

Responses carry `Cache-Control: no-store`.

## Return to the merchant
`GET /api/checkout/transactions/{transactionId}/return`

"Nazad na <merchant>" on an expired or used checkout is a link here.
The checkout details carry no merchant URLs, the PSP picks one.

- An Initiated transaction past `expiresAt` and without a payment
  attempt becomes Expired here, once, with its webhook outbox row in the
  same database transaction. A repeat changes nothing.
- Then it answers like the [Bank return](psp-bank-api.md#return): a 302
  to the merchant URL for the status, with `merchantOrderId` and
  `status` in the query. An expired checkout goes to FAILED_URL with
  `Expired`.
- An unknown transaction goes to the checkout start page.
- The answer sends `Cache-Control: no-store` and
  `Referrer-Policy: no-referrer`.
