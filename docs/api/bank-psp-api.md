# Bank API for the PSP

The Bank.Api endpoints the PSP calls. Every request is signed. The Bank
signs its payment results to the PSP with the same profile, described in
[psp-bank-api](psp-bank-api.md).

## Signing
HTTP Message Signatures (RFC 9421) with HMAC-SHA256 in one fixed profile.
Any other shape gets 401 `UNAUTHENTICATED`.

| Header | Value |
|---|---|
| `Content-Digest` | `sha-256=:<base64 SHA-256 of the body>:` as in RFC 9530, also for an empty body |
| `Signature-Input` | `sig1=("@method" "@path" "@query" "content-digest");created=<unix seconds>;keyid="<key id>";alg="hmac-sha256"` |
| `Signature` | `sig1=:<base64 HMAC-SHA256 of the signature base>:` |

The signature base has one line per component, joined by a line feed
with none at the end:

```
"@method": POST
"@path": /api/psp/payment-requests
"@query": ?
"content-digest": sha-256=:<base64>:
"@signature-params": ("@method" "@path" "@query" "content-digest");created=1765000000;keyid="psp-key-1";alg="hmac-sha256"
```

- `@query` is `?` when the URL has no query, as RFC 9421 defines.
- The parameters keep this order and only the label `sig1` is accepted.
- `created` must be within 5 minutes of the Bank's clock.
- The HMAC key is the UTF-8 bytes of the shared secret.
- No nonce is kept. A replay within the window gets the same answer,
  because the requests are idempotent.

## Create a payment request
`POST /api/psp/payment-requests`

| JSON field | Specification | Format |
|---|---|---|
| `merchantId` | MERCHANT_ID | up to 32 characters |
| `amount` | AMOUNT | decimal string with exactly the currency's decimal places, "150.00" |
| `currency` | CURRENCY | RSD, EUR or USD |
| `stan` | STAN | 6 digits |
| `pspTimestamp` | PSP_TIMESTAMP | ISO 8601 with offset, kept to the microsecond |
| `merchantDisplayName` | addition | up to 200 characters, shown on the card form |

The request is idempotent on `merchantId`, `stan` and `pspTimestamp`.
`pspTimestamp` is part of the identity and is never checked against
the signing window, so a retry much later still finds its request.

| Status | Body |
|---|---|
| 201 | `paymentId` (PAYMENT_ID, random UUID v4), `paymentUrl` (PAYMENT_URL) |
| 200 | the same body, for a repeated request with the same terms |
| 400 | `VALIDATION_FAILED` with a code per field: `REQUIRED`, `TOO_LONG`, `INVALID_FORMAT`, `UNSUPPORTED_CURRENCY`, `NOT_POSITIVE` |
| 401 | `UNAUTHENTICATED` |
| 409 | `IDEMPOTENCY_CONFLICT`, same identity with another amount, currency or display name |
| 422 | `UNKNOWN_MERCHANT`, the merchant is unknown, disabled or belongs to another PSP |

Errors are `application/problem+json` (RFC 9457) with a `code` field.
