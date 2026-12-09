import { describe, expect, it } from 'vitest';

import { getPollDelayAfter, pollingLimitMs } from './pollingSchedule';

describe('getPollDelayAfter', () => {
  it.each([
    [0, 1_000],
    [9_999, 1_000],
    [10_000, 2_000],
    [29_999, 2_000],
    [30_000, 5_000],
    [pollingLimitMs - 1, 5_000],
  ])('after %i ms waits %i ms', (elapsedMs, delayMs) => {
    expect(getPollDelayAfter(elapsedMs)).toBe(delayMs);
  });

  it('stops at 5 minutes', () => {
    expect(getPollDelayAfter(pollingLimitMs)).toBe(false);
  });
});
