# PSP API for the checkout web

The Psp.Api endpoint the PSP checkout web reads. It needs no key. The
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
