# PSP API for merchants

The Psp.Api endpoints a merchant such as Parking calls.

## Authentication
Every request carries the merchant's API key:

`Authorization: Bearer psp_<keyId>_<secret>`

- The key id has letters, digits and hyphens. The secret has letters and digits.
- The PSP keeps only an HMAC-SHA256 of the secret and compares in constant time.
- The key identifies the merchant, so MERCHANT_ID and MERCHANT_PASSWORD
  from Table 1 are never sent in the body.
- A missing, unknown or revoked key, or a key whose merchant or client is
  disabled, gets 401 `UNAUTHENTICATED`.

## Initiate a transaction
`POST /api/merchant/transactions`

| JSON field | Specification | Format |
|---|---|---|
| `merchantOrderId` | MERCHANT_ORDER_ID | 1 to 64 letters, digits, hyphens or underscores. Parking sends a UUID. |
| `merchantTimestamp` | MERCHANT_TIMESTAMP | ISO 8601 with offset |
| `amount` | AMOUNT | decimal string with exactly the currency's decimal places, "60.00", above zero |
| `currency` | CURRENCY | RSD, EUR or USD |

SUCCESS_URL, FAILED_URL and ERROR_URL are stored per merchant and are not
sent.

The request is idempotent on `merchantOrderId` per merchant. A repeat with
the same amount and currency gets the same transaction back, whatever its
status and however late it comes. So `merchantTimestamp` must be within
5 minutes of the PSP's clock only for a new order, and only the first
value is kept.

A new transaction starts Initiated and expires 15 minutes later if no
payment method was chosen. The visitor is redirected to `checkoutUrl`.

| Status | Body |
|---|---|
| 201 | `transactionId`, `checkoutUrl`, `expiresAt` |
| 200 | the same body, for a repeated order with the same amount and currency |
| 400 | `VALIDATION_FAILED` with a code per field: `REQUIRED`, `TOO_LONG`, `INVALID_FORMAT`, `UNSUPPORTED_CURRENCY`, `NOT_POSITIVE` |
| 401 | `UNAUTHENTICATED` |
| 409 | `IDEMPOTENCY_CONFLICT`, the same order with another amount or currency |
| 422 | `TIMESTAMP_OUT_OF_WINDOW`, a new order with a timestamp more than 5 minutes from the PSP's clock |

Errors are `application/problem+json` (RFC 9457) with a `code` field.
