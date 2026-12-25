import { Language } from '../../../core/catalog-query';
import { StoreSettings } from '../../../core/storefront-api';

export function footerContact(settings: StoreSettings, language: Language) {
  const phone = settings.phoneDisplay?.trim();
  const email = settings.email?.trim();
  const addressAz = settings.addressAz?.trim();
  const addressEn = settings.addressEn?.trim();
  return {
    phone: phone ? { label: phone, href: 'tel:' + phone.replace(/[^\d+]/g, '') } : null,
    whatsapp: 'https://wa.me/' + settings.whatsappNumber,
    email: email ? { label: email, href: 'mailto:' + email } : null,
    address: (language === 'en' ? addressEn || addressAz : addressAz || addressEn) || null,
    social: [
      { label: 'Instagram', href: settings.instagramUrl?.trim() },
      { label: 'Facebook', href: settings.facebookUrl?.trim() },
      { label: 'TikTok', href: settings.tiktokUrl?.trim() },
    ].filter((link): link is { label: string; href: string } => Boolean(link.href)),
  };
}
