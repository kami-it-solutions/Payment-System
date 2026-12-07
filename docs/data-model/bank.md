# Data model: Bank

The Bank database, used by the acquirer and issuer modules of Bank.Api.

- Every line is a foreign key.
- Money is `numeric(19,4)` with a `char(3)` ISO 4217 currency code.
- Times are `timestamptz` in UTC.

```mermaid
---
config:
  layout: elk
---
erDiagram
    psp ||--o{ merchant : integrates
    psp ||--o{ psp_credential : "signs with"
    customer ||--o{ account : owns
    account ||--o| merchant : "receives payments for"
    account ||--o{ card : "has"
    merchant ||--o{ payment_request : receives
    card |o--o{ payment_request : "paid with"
    payment_request ||--o| reservation : reserves
    account ||--o{ reservation : holds
    exchange_rate |o--o{ reservation : "converted with"
    payment_request ||--o| refund : "refunded by"
    merchant ||--o{ refund : receives

    customer {
        uuid id PK
        varchar full_name
        timestamptz created_at
    }
    account {
        uuid id PK
        uuid customer_id FK
        char account_number UK "18 digits, mod 97"
        char currency
        numeric balance
        numeric available_balance "never below 0"
        timestamptz created_at
    }
    card {
        uuid id PK
        uuid account_id FK
        varchar brand "Visa, Mastercard, DinaCard"
        bytea pan_hash UK "HMAC-SHA256"
        char pan_first6
        char pan_last4
        smallint expiry_month
        smallint expiry_year
        varchar holder_name
        varchar status "Active, Blocked"
        timestamptz created_at
    }
    psp {
        uuid id PK
        varchar name
        varchar callback_url
        varchar return_url
        varchar status "Active, Disabled"
        timestamptz created_at
    }
    psp_credential {
        uuid id PK
        uuid psp_id FK
        varchar key_id UK
        bytea encrypted_secret "AES-256-GCM"
        varchar status "Active, Revoked"
        timestamptz created_at
        timestamptz revoked_at
    }
    merchant {
        uuid id PK
        uuid psp_id FK
        uuid account_id FK
        varchar merchant_id UK "Table 2 MERCHANT_ID"
        varchar name
        varchar status "Active, Disabled"
        timestamptz created_at
    }
    payment_request {
        uuid id PK "PAYMENT_ID"
        uuid merchant_id FK
        char stan "UK with merchant_id, psp_timestamp"
        timestamptz psp_timestamp
        numeric amount
        char currency
        varchar merchant_display_name
        varchar status "Open, Processing, Approved, Declined, Expired, Error"
        varchar result_code
        uuid card_id FK
        uuid global_transaction_id UK
        timestamptz acquirer_timestamp
        timestamptz expires_at
        timestamptz created_at
        timestamptz completed_at
    }
    reservation {
        uuid id PK
        uuid payment_request_id FK,UK
        uuid account_id FK
        numeric amount "account currency"
        char currency
        numeric original_amount "payment currency"
        char original_currency
        uuid exchange_rate_id FK "empty without conversion"
        varchar status "Active, Released"
        timestamptz created_at
        timestamptz released_at
    }
    exchange_rate {
        uuid id PK
        char base_currency "payment currency"
        char quote_currency "account currency"
        numeric middle_rate "quote per 1 base"
        numeric buying_rate
        numeric selling_rate
        numeric spread_percent
        varchar source
        timestamptz fetched_at
    }
    refund {
        uuid id PK
        uuid merchant_id FK
        uuid payment_request_id FK,UK
        char refund_stan "UK with merchant_id, psp_timestamp"
        timestamptz psp_timestamp
        numeric amount
        char currency
        varchar status "Succeeded, Rejected"
        timestamptz acquirer_timestamp
        timestamptz created_at
    }
    audit_event {
        uuid id PK
        timestamptz occurred_at
        varchar actor_type "Psp, Visitor, System"
        varchar actor_id "PSP id or service name"
        varchar action
        varchar outcome "Success, Failure"
        varchar resource_type
        varchar resource_id
        varchar source_ip
        varchar trace_id
        jsonb details "never card data or secrets"
    }
```

## Bank rules
- The PSP signs its requests with HTTP Message Signatures and
  HMAC-SHA256, as described in [bank-psp-api.md](../api/bank-psp-api.md).
  The Bank needs the secret to check them, so `psp_credential` keeps it
  encrypted with AES-256-GCM. The key_id is bound to the ciphertext, so a
  secret copied to another row does not decrypt. A PSP may have two active
  credentials while it rotates keys.
- The security code is never stored. The issuer module calculates it from
  PAN and expiry with a secret key and compares it.
- A reservation lowers `available_balance` in one conditional update that
  succeeds only when the balance covers the amount. `balance` stays the
  same because there is no clearing and settlement.
- A card payment runs in one database transaction: Open to Processing,
  card checks, the balance update, the reservation and the final status.
  `result_code` is empty for Approved and otherwise one of
  `INVALID_CARD_DATA`, `CARD_BLOCKED`, `INSUFFICIENT_FUNDS` or
  `CURRENCY_NOT_SUPPORTED`. `global_transaction_id` and
  `acquirer_timestamp` are set on every final status.
- Exchange rate rows are never changed. Each fetch adds a row, so every
  reservation points to the exact rate it used.
- A refund releases the reservation and raises `available_balance` again,
  once per payment request.
- `audit_event` is append-only. The app's database user may only insert
  and read it. It has no foreign keys, so it outlives the rows it names.
  It is saved in the same database transaction as the change it records
  and kept for at least 12 months.

## Seed data
Bank code 384, which no bank has in the NBS list of 31 October 2026.

| Customer | Account | Currency | Balance | Card |
|---|---|---|---|---|
| NS Parking System d.o.o. | 384000000000100188 | RSD | 0,00 | none, merchant account |
| Marko Petrović | 384000000000200195 | RSD | 50.000,00 | Visa, 12/28 |
| Jelena Jovanović | 384000000000200292 | EUR | 300,00 | Mastercard, 06/27 |
| Nikola Nikolić | 384000000000200389 | RSD | 80,00 | DinaCard, 09/29 |

Merchant NS Parking System has MERCHANT_ID 384000000000001 and belongs to
PaymentServiceProvider. The bank-test-cards resource in the Aspire
dashboard prints the PANs and security codes.

PaymentServiceProvider has one credential with key_id `psp-key-1`. Its
secret is a generated Aspire secret parameter that the PSP receives as
well.

## Links to other services
No database checks these. Both sides store the value and match it
through API calls.

| Bank field | Other side | Used in |
|---|---|---|
| `merchant.merchant_id` | PSP card plug-in settings per merchant | payment request, refund |
| `payment_request` stan, psp_timestamp | PSP transaction | payment request, callback, status query |
| `payment_request.id` (PAYMENT_ID) | PSP transaction | payment request response |
| `payment_request.global_transaction_id` | PSP transaction, Parking order | callback, webhook, refund |
| `refund` refund_stan, psp_timestamp | PSP refund | refund |
