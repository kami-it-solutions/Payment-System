# Bank API for the card page

The Bank.Api endpoints that Bank.PaymentPage calls. The page has no
database access and reads and writes only through these endpoints.

## Authentication
`Authorization: Bearer <service key>`. The key is a generated Aspire
secret parameter (`bank-payment-page-key`, at least 64 characters) that
the AppHost gives to both hosts as `PaymentPage__ServiceKey` and
`BankApi__ServiceKey`. Bank.Api compares the SHA-256 of both values in
constant time. A missing or wrong key gets 401 `UNAUTHENTICATED`.

- The key never reaches the browser. It lives only in the page's server
  configuration.
- It opens only `/api/payment-page/*`, never the PSP endpoints, which
  keep their own signature scheme.
- In the cloud, Caddy publishes only `/api/psp/*` of Bank.Api. The page
  endpoints answer only on the private network.

## Get a payment request for the card form
`GET /api/payment-page/payment-requests/{paymentId}`

Returns only what the form shows.

| JSON field | Format |
|---|---|
| `merchantDisplayName` | the payee, from the payment request |
| `pspName` | shown under the payee as "preko <pspName>" |
| `amount` | decimal string with exactly the currency's decimal places, "150.00" |
| `currency` | RSD, EUR or USD |
| `state` | `Open`, `Expired` or `Used` |
| `expiresAt` | ISO 8601, 10 minutes after the request was created |
| `returnUrl` | the PSP return URL with `?paymentId=<id>`, for "Nazad na <merchant>" |

`state` is `Expired` when the request is still open after `expiresAt`, so
the GET never writes. The row itself becomes Expired on a late submit or
when the PSP asks for the status. Every status after Open is `Used`.

| Status | Body |
|---|---|
| 200 | the fields above |
| 401 | `UNAUTHENTICATED` |
| 404 | `PAYMENT_REQUEST_NOT_FOUND` |

Errors are `application/problem+json` (RFC 9457) with a `code` field.
