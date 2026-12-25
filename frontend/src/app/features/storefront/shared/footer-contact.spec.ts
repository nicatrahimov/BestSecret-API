import { describe, expect, it } from 'vitest';
import { StoreSettings } from '../../../core/storefront-api';
import { footerContact } from './footer-contact';

const settings = (values: Partial<StoreSettings> = {}): StoreSettings => ({
  whatsappNumber: '994703408434',
  phoneDisplay: null,
  email: null,
  addressAz: null,
  addressEn: null,
  instagramUrl: null,
  facebookUrl: null,
  tiktokUrl: null,
  currencyCode: 'AZN',
  ...values,
});

describe('footer contact details', () => {
  it('drops empty and blank settings', () => {
    expect(footerContact(settings({ email: ' ', facebookUrl: '' }), 'az')).toEqual({
      phone: null,
      whatsapp: 'https://wa.me/994703408434',
      email: null,
      address: null,
      social: [],
    });
  });

  it('creates call, mail and social links', () => {
    const contact = footerContact(
      settings({
        phoneDisplay: '+994 (70) 340-84-34',
        email: 'shop@example.com',
        instagramUrl: 'https://instagram.com/shop',
        tiktokUrl: 'https://tiktok.com/@shop',
      }),
      'az',
    );
    expect(contact.phone).toEqual({ label: '+994 (70) 340-84-34', href: 'tel:+994703408434' });
    expect(contact.email).toEqual({ label: 'shop@example.com', href: 'mailto:shop@example.com' });
    expect(contact.social).toEqual([
      { label: 'Instagram', href: 'https://instagram.com/shop' },
      { label: 'TikTok', href: 'https://tiktok.com/@shop' },
    ]);
  });

  it('shows the address in the page language or the one that exists', () => {
    const both = settings({ addressAz: 'Bakı', addressEn: 'Baku' });
    expect(footerContact(both, 'az').address).toBe('Bakı');
    expect(footerContact(both, 'en').address).toBe('Baku');
    expect(footerContact(settings({ addressAz: 'Bakı' }), 'en').address).toBe('Bakı');
    expect(footerContact(settings({ addressEn: 'Baku' }), 'az').address).toBe('Baku');
  });
});
