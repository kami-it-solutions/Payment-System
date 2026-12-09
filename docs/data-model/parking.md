# Data model: Parking

The Parking database, used by Parking.Api, the reconciliation worker and
the expiry notification worker.

- Every line is a foreign key.
- Money is `numeric(19,4)` with a `char(3)` ISO 4217 currency code.
- Times are `timestamptz` in UTC. Paid hours in `zone_tariff` are local
  times in Europe/Belgrade.

```mermaid
---
config:
  layout: elk
---
erDiagram
    user ||--o{ vehicle : owns
    user ||--o{ parking_order : places
    user ||--o{ session : has
    zone ||--o{ zone_tariff : "priced by"
    zone ||--o{ parking_order : for
    zone ||--o{ session : in
    vehicle ||--o{ parking_order : for
    vehicle ||--o{ session : parks
    session |o--o{ parking_order : "paid by"
    session ||--|{ session_period : "covered by"
    parking_order ||--o| session_period : "pays for"
    session ||--o{ session_event : "history"
    parking_order |o--o{ session_event : causes
    parking_order ||--o| refund : "refunded by"
    session ||--o{ notification : reminds

    user {
        uuid id PK
        varchar email UK
        varchar password_hash
        int access_failed_count
        timestamptz lockout_end
        smallint notify_minutes_before "default 5"
        timestamptz created_at
    }
    vehicle {
        uuid id PK
        uuid user_id FK
        varchar plate "normalized, UK with user_id while not deleted"
        varchar label
        timestamptz created_at
        timestamptz deleted_at
    }
    zone {
        uuid id PK
        varchar code UK
        varchar name
        varchar kind "Zone, Location"
        char currency
        smallint min_duration_minutes
        smallint max_duration_minutes "empty for no limit"
        smallint duration_step_minutes
        boolean extension_allowed
        smallint max_extensions "empty for no limit"
        smallint restart_cooldown_minutes "empty for none"
        numeric day_ticket_price "empty for none"
        varchar status "Active, Inactive"
        timestamptz created_at
    }
    zone_tariff {
        uuid id PK
        uuid zone_id FK
        smallint days_of_week "bit mask, Monday = 1"
        time start_time
        time end_time
        numeric price_per_hour
    }
    parking_order {
        uuid id PK
        uuid user_id FK
        varchar type "NewSession, Extension"
        varchar pricing "Hourly, DayTicket"
        uuid session_id FK "extended or created session"
        uuid vehicle_id FK
        varchar plate "normalized, copied from the vehicle"
        uuid zone_id FK
        smallint duration_minutes
        numeric amount
        char currency
        varchar merchant_order_id UK
        varchar idempotency_key "UK with user_id"
        uuid psp_transaction_id
        varchar global_transaction_id
        varchar checkout_url
        varchar status "Pending, Paid, Failed, Error, Expired, RefundPending, Refunded"
        timestamptz paid_at "from the webhook"
        timestamptz expires_at
        timestamptz next_check_at "reconciliation"
        timestamptz created_at
        timestamptz completed_at
    }
    session {
        uuid id PK
        uuid user_id FK
        uuid vehicle_id FK
        varchar plate "normalized, copied from the vehicle"
        uuid zone_id FK
        timestamptz starts_at
        timestamptz ends_at
        varchar status "Active, Expired"
        smallint extension_count
        timestamptz created_at
    }
    session_period {
        uuid id PK
        uuid session_id FK
        uuid order_id FK,UK
        timestamptz starts_at
        timestamptz ends_at
    }
    session_event {
        uuid id PK
        uuid session_id FK
        uuid order_id FK "empty for Expired"
        varchar event "Activated, Extended, Expired, ResumedAfterExpiry, ExtensionRejected"
        timestamptz old_ends_at
        timestamptz new_ends_at
        timestamptz occurred_at
    }
    refund {
        uuid id PK
        uuid order_id FK,UK
        varchar reason "ACTIVE_SESSION_EXISTS, PAID_HOURS_ENDED, AMOUNT_MISMATCH, ZONE_RULES"
        uuid psp_refund_id
        varchar status "Pending, Succeeded, Failed"
        timestamptz created_at
        timestamptz completed_at
    }
    notification {
        uuid id PK
        uuid session_id FK
        timestamptz scheduled_at
        varchar status "Scheduled, Sent, Cancelled"
        timestamptz sent_at
        timestamptz created_at
    }
    audit_event {
        uuid id PK
        timestamptz occurred_at
        varchar actor_type "User, Service, System"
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

## Parking rules
- On "Plati" the price is calculated again and compared with the shown
  price. A difference returns PRICE_CHANGED. After that the order's amount
  and currency never change.
- A duration may not run past the end of the zone's paid hours. The last
  step may end early at the end of the paid hours and is paid in full.
- After a session reaches the zone's longest stay, the same vehicle cannot
  start a new session in that zone until the restart cooldown has passed.
- When the chosen duration costs more than the zone's day ticket, the page
  offers the day ticket. The visitor can accept or decline it. A day ticket
  order has pricing DayTicket and lasts until the paid hours end.
- A plate has at most one active session per zone, enforced by a unique
  partial index on `session` (plate, zone_id) for Active sessions. The
  plate is checked, not the vehicle, because two accounts can register
  the same plate.
- Until the expiry job exists, a session past its end is marked Expired
  whenever its plate and zone are checked, on create order and on
  activation.
- A new session order is refused with ACTIVE_SESSION_EXISTS when the
  plate already has an active session in the zone. When a new session
  order for the same plate and zone is already pending, the visitor gets
  its checkout URL back, enforced by a unique partial index on
  `parking_order` (plate, zone_id) for pending new session orders.
- A pending order blocks its plate and zone only until `expires_at`, 20
  minutes after creation. A new order for the same plate and zone marks
  an older one Expired. If that payment still succeeds, activation
  rejects it and it is refunded.
- A session has at most one pending extension, enforced by a unique
  partial index on `parking_order.session_id`. A second request gets the
  pending order's checkout URL back.
- Activation and extension are idempotent by order. The webhook locks
  the order row, so a repeated result waits and then finds the first one.
  The same result again changes nothing, another one is a conflict.
- A new session starts when Parking activates it and lasts the paid
  duration, cut at the end of paid hours. A day ticket ends with the
  paid hours. A success that arrives outside paid hours, for a plate
  with an active session in the zone, or with another amount, leaves
  the order RefundPending with a `refund` row and its reason. An order
  that Parking marked Expired still takes a late success.
- An extension paid before the session ended continues from the old end.
  One paid after the end restarts the session at confirmation for the full
  paid duration, or is refunded when the zone rules no longer allow it.
  The visitor is told about the time without valid parking.
- An extension moves the scheduled notification to the new end. Channel
  fields are added with the notification channel decision.
- Check constraints keep zones and tariffs valid: positive step, minimum
  at least one step, maximum not below the minimum, positive prices,
  start before end and at least one day per tariff.
- Identity tables for roles, claims, logins and tokens are not drawn.
- `audit_event` is append-only. The app's database user may only insert
  and read it. It has no foreign keys, so it outlives the rows it names.
  It is saved in the same database transaction as the change it records
  and kept for at least 12 months.

## Seed zones
Prices in RSD.

| Code | Name | Kind | Step and min | Longest stay | Extension | Cooldown | Day ticket |
|---|---|---|---|---|---|---|---|
| ns-ekstra | Ekstra zona | Zone | 60 min | 60 min | no | 60 min | none |
| ns-crvena | Crvena zona | Zone | 60 min | 120 min | at most 1 | 30 min | none |
| ns-plava | Plava zona | Zone | 60 min | no limit | no limit | none | none |
| ns-bela | Bela zona | Zone | 60 min | no limit | no limit | none | 95,00 |
| ns-spens | Parkiralište SPENS | Location | 60 min | no limit | no limit | none | 95,00 |
| sk-zona-1 | Sremski Karlovci, I zona | Zone | 60 min | no limit | no limit | none | none |
| sk-parkiraliste | Sremski Karlovci, parkiralište | Location | 60 min | no limit | no limit | none | 300,00 |

Tariffs. Days without a row are free.

| Zone | Days | From | To | Price per hour |
|---|---|---|---|---|
| Ekstra zona | Mon to Fri | 07:00 | 21:00 | 100,00 |
| Ekstra zona | Sat | 07:00 | 14:00 | 100,00 |
| Crvena zona | Mon to Fri | 07:00 | 21:00 | 60,00 |
| Crvena zona | Sat | 07:00 | 14:00 | 60,00 |
| Plava zona | Mon to Fri | 07:00 | 21:00 | 50,00 |
| Plava zona | Sat | 07:00 | 14:00 | 50,00 |
| Bela zona | Mon to Fri | 07:00 | 21:00 | 30,00 |
| Bela zona | Sat | 07:00 | 14:00 | 30,00 |
| Parkiralište SPENS | Mon to Fri | 07:00 | 21:00 | 50,00 |
| Parkiralište SPENS | Sat | 07:00 | 14:00 | 50,00 |
| Sremski Karlovci, I zona | Mon to Sun | 08:00 | 20:00 | 80,00 |
| Sremski Karlovci, parkiralište | Mon to Sun | 08:00 | 20:00 | 60,00 |

## Links to other services
No database checks these. Both sides store the value and match it
through API calls.

| Parking field | Other side | Used in |
|---|---|---|
| `parking_order.merchant_order_id` | PSP `transaction.merchant_order_id` | init, webhook |
| `parking_order.psp_transaction_id` | PSP `transaction.id` | init response, status query, refund |
| `parking_order.global_transaction_id` | PSP `payment_attempt.provider_transaction_id` | webhook |
| `parking_order.paid_at` | PSP `payment_attempt.paid_at` | webhook |
| `refund.psp_refund_id` | PSP `refund.id` | refund |
| API key and webhook secret | PSP `api_key`, `merchant.webhook_secret` | kept in configuration, not in the database |
