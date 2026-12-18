import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { hideSplash } from './splash';

describe('hideSplash', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    document.body.innerHTML = '<div id="splash"></div>';
  });

  afterEach(() => {
    vi.useRealTimers();
    document.body.innerHTML = '';
  });

  it('should start the fade straight away', () => {
    hideSplash();
    expect(document.getElementById('splash')?.classList).toContain(
      'splash-hide',
    );
  });

  it('should remove the splash once the fade is over', () => {
    hideSplash();
    vi.advanceTimersByTime(500);
    expect(document.getElementById('splash')).toBeNull();
  });

  it('should do nothing when there is no splash', () => {
    document.body.innerHTML = '';
    expect(() => hideSplash()).not.toThrow();
  });
});
