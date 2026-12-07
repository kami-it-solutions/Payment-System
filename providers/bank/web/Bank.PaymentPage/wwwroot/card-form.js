'use strict';

(() => {
  const form = document.querySelector('[data-card-form]');
  if (!form) {
    return;
  }

  const maxYearsAhead = 20;
  const digitsOnly = (value) => value.replace(/\D/g, '');
  const isDigit = (character) => character >= '0' && character <= '9';

  const passesLuhn = (digits) => {
    let sum = 0;
    for (let i = 0; i < digits.length; i++) {
      let digit = Number(digits[digits.length - 1 - i]);
      if (i % 2 === 1) {
        digit *= 2;
        if (digit > 9) {
          digit -= 9;
        }
      }
      sum += digit;
    }
    return sum % 10 === 0;
  };

  const checkExpiry = (value) => {
    const match = /^(0[1-9]|1[0-2])\/(\d{2})$/.exec(value);
    if (!match) {
      return 'msgExpiryFormat';
    }
    const now = new Date();
    const expiryMonths = (2000 + Number(match[2])) * 12 + Number(match[1]);
    const currentMonths = now.getUTCFullYear() * 12 + now.getUTCMonth() + 1;
    if (expiryMonths < currentMonths) {
      return 'msgExpiryPast';
    }
    return expiryMonths > currentMonths + maxYearsAhead * 12 ? 'msgExpiryTooFar' : null;
  };

  const fields = [
    {
      input: form.querySelector('#card-number'),
      format: (value) =>
        digitsOnly(value)
          .slice(0, 19)
          .replace(/(\d{4})(?=\d)/g, '$1 '),
      check: (value) => {
        const digits = digitsOnly(value);
        return digits.length >= 12 && digits.length <= 19 && passesLuhn(digits)
          ? null
          : 'msgCardNumberInvalid';
      },
    },
    {
      input: form.querySelector('#card-expiry'),
      format: (value, deleting) => {
        const monthHasOneDigit = value.indexOf('/') === 1;
        let digits = digitsOnly(monthHasOneDigit ? `0${value}` : value).slice(0, 4);
        if (digits.length === 1 && digits > '1') {
          digits = `0${digits}`;
        }
        return digits.length > 2 || (digits.length === 2 && !deleting)
          ? `${digits.slice(0, 2)}/${digits.slice(2)}`
          : digits;
      },
      check: checkExpiry,
      caretAtEnd: true,
    },
    {
      input: form.querySelector('#card-security-code'),
      format: (value) => digitsOnly(value).slice(0, 3),
      check: (value) => (/^\d{3}$/.test(value) ? null : 'msgSecurityCodeInvalid'),
    },
    {
      input: form.querySelector('#card-holder'),
      format: (value) => value.toLocaleUpperCase('sr-Latn'),
      keepCaret: true,
      check: (value) => {
        const name = value.trim().replace(/\s+/g, ' ');
        return name.length >= 2 && name.length <= 26 && /^\p{L}[\p{L} .'-]*$/u.test(name)
          ? null
          : 'msgCardHolderInvalid';
      },
    },
  ];

  // Each logo lists its card number prefixes as single values or ranges, for example "51-55 2221-2720".
  const parsePrefixes = (text) =>
    text.split(' ').map((range) => {
      const [from, to = from] = range.split('-');
      return { from, to };
    });

  const brands = [...form.parentElement.querySelectorAll('[data-brand]')].map((badge) => ({
    badge,
    prefixes: parsePrefixes(badge.dataset.prefixes),
  }));

  const startsWithPrefix = (digits, { from, to }) => {
    const start = digits.slice(0, from.length);
    return start.length === from.length && start >= from && start <= to;
  };

  const highlightBrand = (digits) => {
    const match = brands.find(({ prefixes }) =>
      prefixes.some((prefix) => startsWithPrefix(digits, prefix)),
    );
    for (const { badge } of brands) {
      badge.toggleAttribute('data-active', badge === match?.badge);
      badge.toggleAttribute('data-dimmed', match !== undefined && badge !== match.badge);
    }
  };

  // Puts the caret back behind the same number of digits after spaces are inserted.
  const caretAfterDigits = (value, digitCount) => {
    let position = 0;
    for (let seen = 0; position < value.length && seen < digitCount; position++) {
      if (isDigit(value[position])) {
        seen++;
      }
    }
    return position;
  };

  const reformat = ({ input, format, caretAtEnd, keepCaret }, deleting) => {
    const caret = input.selectionStart ?? input.value.length;
    const formatted = format(input.value, deleting);
    if (formatted === input.value) {
      return;
    }
    const digitsBeforeCaret = [...input.value.slice(0, caret)].filter(isDigit).length;
    input.value = formatted;
    if (document.activeElement !== input) {
      return;
    }
    const position = caretAtEnd
      ? formatted.length
      : keepCaret
        ? caret
        : caretAfterDigits(formatted, digitsBeforeCaret);
    input.setSelectionRange(position, position);
  };

  const showError = (input, messageKey) => {
    const error = document.getElementById(`${input.id}-error`);
    error.textContent = messageKey ? form.dataset[messageKey] : '';
    if (messageKey) {
      input.setAttribute('aria-invalid', 'true');
    } else {
      input.removeAttribute('aria-invalid');
    }
  };

  const validate = ({ input, check }) => {
    const value = input.value.trim();
    const messageKey = value ? check(value) : 'msgRequired';
    showError(input, messageKey);
    return messageKey === null;
  };

  for (const field of fields) {
    const { input } = field;
    input.addEventListener('input', (event) => {
      reformat(field, event.inputType?.startsWith('delete') ?? false);
      if (input.id === 'card-number') {
        highlightBrand(digitsOnly(input.value));
      }
      if (input.hasAttribute('aria-invalid')) {
        validate(field);
      }
    });
    input.addEventListener('blur', () => {
      if (input.value) {
        validate(field);
      }
    });
  }

  form.addEventListener('submit', (event) => {
    const invalid = fields.filter((field) => !validate(field));
    if (invalid.length > 0) {
      event.preventDefault();
      invalid[0].input.focus();
      return;
    }
    const button = form.querySelector('button[type="submit"]');
    button.disabled = true;
    button.textContent = form.dataset.msgProcessing;
    form.setAttribute('aria-busy', 'true');
  });

  const timer = document.querySelector('[data-timer]');
  const clock = timer?.querySelector('time');
  if (clock) {
    const endsAt = Date.now() + Number(clock.dataset.secondsLeft) * 1000;
    const tick = () => {
      const left = Math.max(0, Math.ceil((endsAt - Date.now()) / 1000));
      const minutes = Math.floor(left / 60);
      const seconds = left % 60;
      clock.textContent = `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
      clock.dateTime = `PT${minutes}M${seconds}S`;
      if (left === 0) {
        clearInterval(interval);
        timer.setAttribute('role', 'alert');
        timer.querySelector('span').textContent = timer.dataset.msgTimeUp;
        form.querySelector('button[type="submit"]').disabled = true;
      }
    };
    const interval = setInterval(tick, 1000);
  }
})();
