import { HttpErrorResponse } from '@angular/common/http';
import { describe, expect, it } from 'vitest';
import { adminProblem } from '../admin-problem';
import { discountPercent, priceError } from './product-editor-validation';

describe('product editor validation', () => {
  it('matches the API limits for regular and sale prices', () => {
    expect(priceError(0, null)).toBe('invalidPrice');
    expect(priceError(0.011, null)).toBe('invalidPrice');
    expect(priceError(100_000_000, null)).toBe('invalidPrice');
    expect(priceError(19.99, 19.99)).toBe('invalidSale');
    expect(priceError(19.99, -0.01)).toBe('invalidSale');
    expect(priceError(19.99, 0)).toBeNull();
    expect(priceError(19.99, null)).toBeNull();
  });

  it('previews the rounded discount and treats a zero sale price as valid', () => {
    expect(discountPercent(200, 199)).toBe(1);
    expect(discountPercent(100, 0)).toBe(100);
    expect(discountPercent(89.99, null)).toBeNull();
  });

  it('keeps API validation details and uses a local message for server errors', () => {
    const validation = new HttpErrorResponse({
      status: 400,
      error: {
        errors: { nameAz: ['Both names are required.'], nameEn: ['Both names are required.'] },
      },
    });
    expect(adminProblem(validation)).toEqual(['Both names are required.']);
    expect(
      adminProblem(new HttpErrorResponse({ status: 503, error: { detail: 'internal detail' } })),
    ).toEqual([]);
  });
});
