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

## Pay with a card
`POST /api/payment-page/payment-requests/{paymentId}/card-payment`

| JSON field | Format |
|---|---|
| `pan` | 12 to 19 digits, no spaces |
| `expiryMonth` | 1 to 12 |
| `expiryYear` | four digits, 2028 |
| `securityCode` | 3 digits |

The cardholder name is checked on the page and not sent, because the
specification checks a card by PAN, expiry and security code.

Everything runs in one database transaction. The request moves from Open
to Processing in one conditional update, the issuer module finds the card
by its PAN hash and checks expiry and security code, the available balance
is lowered in one conditional update, the reservation is saved, and the
request ends Approved, Declined or Error. If anything fails, the
transaction rolls back and the form stays open.

A second submit of the same form waits for the first and gets its stored
result. The new card data is ignored.

After the submit that set the final status, the Bank sends the signed
result to the PSP before it answers, as [psp-bank-api](psp-bank-api.md)
describes. The page then redirects the browser to the PSP return.

| Status | Body |
|---|---|
| 200 | `status` (`Approved`, `Declined`, `Error`) and `resultCode` |
| 400 | `VALIDATION_FAILED` with the fields |
| 401 | `UNAUTHENTICATED` |
| 404 | `PAYMENT_REQUEST_NOT_FOUND` |
| 409 | `PAYMENT_REQUEST_EXPIRED`, the request is now Expired |

| `resultCode` | Status | Meaning |
|---|---|---|
| `INVALID_CARD_DATA` | Declined | unknown card, wrong or past expiry, wrong security code |
| `CARD_BLOCKED` | Declined | the card is blocked |
| `INSUFFICIENT_FUNDS` | Declined | the available balance does not cover the amount |
| `CURRENCY_NOT_SUPPORTED` | Error | the account has another currency, until conversion is built |

The response never repeats card data. Logs keep only the payment id,
status, result code and card id.

Errors are `application/problem+json` (RFC 9457) with a `code` field.
