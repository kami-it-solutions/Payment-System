# Data model: PSP

The PSP database, used by Psp.Api, its plug-ins and the webhook outbox
worker.

- Every line is a foreign key.
- Money is `numeric(19,4)` with a `char(3)` ISO 4217 currency code.
- Times are `timestamptz` in UTC.
- `card_` tables belong to the card plug-in.

```mermaid
---
config:
  layout: elk
---
erDiagram
    client |o--o{ user : "has users"
    client ||--o{ merchant : owns
    merchant ||--o{ merchant_domain : allows
    merchant ||--o{ api_key : "authenticates with"
    merchant ||--o{ merchant_payment_method : subscribes
    payment_method ||--o{ merchant_payment_method : "offered as"
    merchant ||--o| card_merchant_config : "configured by"
    merchant ||--o{ transaction : receives
    transaction ||--o| payment_attempt : "paid by"
    payment_method ||--o{ payment_attempt : "used in"
    payment_attempt ||--o| card_payment : "card details"
    transaction ||--o| refund : "refunded by"
    refund ||--o| card_refund : "card details"
    merchant ||--o{ webhook_outbox : "notified by"
    transaction ||--o{ webhook_outbox : "reported in"

    client {
        uuid id PK
        varchar name
        varchar status "Active, Disabled"
        timestamptz created_at
    }
    user {
        uuid id PK
        uuid client_id FK "empty for the super admin"
        varchar email UK
        varchar password_hash
        boolean two_factor_enabled
        boolean must_change_password
        int access_failed_count
        timestamptz lockout_end
        timestamptz created_at
    }
    merchant {
        uuid id PK
        uuid client_id FK
        varchar display_name
        varchar status "Active, Disabled"
        varchar success_url
        varchar failed_url
        varchar error_url
        varchar webhook_url
        varchar webhook_key_id
        bytea webhook_secret "encrypted"
        timestamptz created_at
    }
    merchant_domain {
        uuid id PK
        uuid merchant_id FK
        varchar host "UK with merchant_id"
    }
    api_key {
        uuid id PK
        uuid merchant_id FK
        varchar key_id UK
        bytea secret_hash "HMAC-SHA256"
        varchar status "Active, Revoked"
        timestamptz created_at
        timestamptz last_used_at
        timestamptz revoked_at
    }
    payment_method {
        uuid id PK
        varchar code UK "card, ips_qr, paypal, crypto"
        varchar name
        boolean enabled
    }
    merchant_payment_method {
        uuid merchant_id PK,FK
        uuid payment_method_id PK,FK
        varchar status "Active, Inactive"
        timestamptz updated_at
    }
    transaction {
        uuid id PK
        uuid merchant_id FK
        varchar merchant_order_id "UK with merchant_id"
        timestamptz merchant_timestamp
        numeric amount
        char currency
        varchar success_url "override, optional"
        varchar failed_url "override, optional"
        varchar error_url "override, optional"
        varchar status "Initiated, Processing, Succeeded, Failed, Error, Expired"
        timestamptz expires_at
        timestamptz created_at
        timestamptz completed_at
    }
    payment_attempt {
        uuid id PK
        uuid transaction_id FK,UK
        uuid payment_method_id FK
        varchar status "Started, Redirected, Succeeded, Failed, Error, Expired"
        varchar provider_transaction_id "GLOBAL_TRANSACTION_ID for card"
        timestamptz paid_at "provider confirmation time"
        varchar redirect_url
        varchar result_code
        timestamptz created_at
        timestamptz completed_at
    }
    card_merchant_config {
        uuid merchant_id PK,FK
        varchar bank_merchant_id "Table 2 MERCHANT_ID"
        timestamptz updated_at
    }
    card_payment {
        uuid payment_attempt_id PK,FK
        varchar bank_merchant_id
        char stan "UK with bank_merchant_id, psp_timestamp"
        timestamptz psp_timestamp
        uuid payment_id UK "PAYMENT_ID"
    }
    refund {
        uuid id PK
        uuid transaction_id FK,UK
        varchar idempotency_key "from Parking"
        numeric amount
        char currency
        varchar status "Pending, Succeeded, Failed"
        timestamptz created_at
        timestamptz completed_at
    }
    card_refund {
        uuid refund_id PK,FK
        char refund_stan "UK with bank merchant, psp_timestamp"
        timestamptz psp_timestamp
        uuid bank_refund_id
        timestamptz acquirer_timestamp
    }
    webhook_outbox {
        uuid id PK
        uuid merchant_id FK
        uuid transaction_id FK
        varchar event_type "Succeeded, Failed, Error, Expired"
        jsonb payload
        varchar status "Pending, Delivered, Failed"
        int attempt_count
        timestamptz next_attempt_at
        varchar last_error
        timestamptz created_at
        timestamptz delivered_at
    }
    audit_event {
        uuid id PK
        timestamptz occurred_at
        varchar actor_type "User, Merchant, Service, System"
        varchar actor_id "user id, API key id or service name"
        varchar action
        varchar outcome "Success, Failure"
        varchar resource_type
        varchar resource_id
        varchar source_ip
        varchar trace_id
        jsonb details "never card data or secrets"
    }
```

## PSP rules
- An API key secret is never stored. Only its HMAC-SHA256 with a
  server-side key is kept. A merchant has at most two active keys.
- The webhook secret is stored encrypted with AES-256-GCM, because the
  PSP signs with it. The key comes from configuration, and the key id is
  bound to the ciphertext.
- Every merchant keeps at least one active payment method.
- `payment_method.name` is an internal English name. The checkout shows
  the visitor text through i18n, keyed by `code`.
- The PSP signs its requests to the Bank with a key_id and secret from its
  configuration. That secret is never stored in the PSP database.
- A transaction has one payment attempt. A decline is final.
- A transaction stays Initiated until a plug-in hands out the
  provider's payment URL, which `payment_attempt.redirect_url` keeps.
  Then the attempt is Redirected and the transaction Processing.
- STAN comes from a PostgreSQL sequence that cycles from 1 to 999999.
- A provider result moves the transaction and its attempt to a final
  status once, in one database transaction. The same result again
  changes nothing, another one is a conflict. An approved amount that
  differs from the transaction ends in Error with `AMOUNT_MISMATCH`.
- A final transaction status and its outbox row are saved in one database
  transaction, only when the result was applied and the merchant has a
  webhook URL. One row per transaction and event type.
- The worker claims rows with `FOR UPDATE SKIP LOCKED` and a 1 minute
  lease, and sends with no database transaction open. It retries after
  30 s, 2 min and 10 min, then every hour until 24 h after the row was
  created, then marks it Failed. See [psp-webhook-api](../api/psp-webhook-api.md).
- Identity tables for roles, claims, logins and tokens (including the
  authenticator key) are not drawn.
- `audit_event` is append-only. The app's database user may only insert
  and read it. It has no foreign keys, so it outlives the rows it names.
  It is saved in the same database transaction as the change it records
  and kept for at least 12 months.

## Seed data
Client NS Parking System d.o.o. owns the merchant NS Parking System. Its
success, failed and error URLs all point to Parking's `/payment/return`,
which reads the outcome from the order.

| Payment method | Code | Enabled | NS Parking System |
|---|---|---|---|
| Card | `card` | yes | subscribed |
| IPS QR | `ips_qr` | no | not subscribed |

NS Parking System has one API key with key_id `parking-key-1`. Its secret
is a generated Aspire secret parameter that Parking receives as well. The
card plug-in settings hold the Bank MERCHANT_ID 384000000000001.

The webhook goes to Parking.Api's `/api/psp/payment-results` with key id
`psp-webhook-1`. Its secret is the generated Aspire secret parameter
`psp-parking-webhook-secret`, which Parking receives as well. The seed
fills the webhook of a merchant seeded before webhooks existed.

## Links to other services
No database checks these. Both sides store the value and match it
through API calls.

| PSP field | Other side | Used in |
|---|---|---|
| `api_key` key_id and secret | Parking configuration | init, status query, refund |
| `merchant.webhook_key_id` and `webhook_secret` | Parking configuration | webhook signature |
| `transaction.merchant_order_id` | Parking order | init, webhook |
| `transaction.id` | Parking order | init response, status query, refund |
| `payment_attempt.provider_transaction_id` | Bank `payment_request.global_transaction_id`, Parking order | callback, webhook |
| `payment_attempt.paid_at` | Bank `payment_request.acquirer_timestamp`, Parking `parking_order.paid_at` | callback, webhook |
| `card_merchant_config.bank_merchant_id` | Bank `merchant.merchant_id` | payment request, refund |
| `card_payment` stan, psp_timestamp, payment_id | Bank `payment_request` | payment request, callback, status query |
| `payment_attempt.redirect_url` for card | Bank PAYMENT_URL | payment request |
| `card_refund` refund_stan, psp_timestamp, bank_refund_id | Bank `refund` | refund |
