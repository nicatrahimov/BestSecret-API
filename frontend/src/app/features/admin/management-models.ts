export interface CategoryDraft {
  parentId: string | null;
  nameAz: string;
  nameEn: string;
  slugAz: string;
  slugEn: string;
  isActive: boolean;
}

export interface AudienceDraft {
  nameAz: string;
  nameEn: string;
  taglineAz: string | null;
  taglineEn: string | null;
}

export interface BannerDraft {
  sortOrder: number;
  isActive: boolean;
  titleAz: string | null;
  titleEn: string | null;
  subtitleAz: string | null;
  subtitleEn: string | null;
  buttonTextAz: string | null;
  buttonTextEn: string | null;
  linkUrl: string | null;
}

export interface AdminBanner extends BannerDraft {
  id: string;
  imageKey: string | null;
}

export interface StoreSettingsDraft {
  whatsappNumber: string;
  phoneDisplay: string | null;
  email: string | null;
  addressAz: string | null;
  addressEn: string | null;
  instagramUrl: string | null;
  facebookUrl: string | null;
  tiktokUrl: string | null;
}

export interface AdminStoreSettings extends StoreSettingsDraft {
  currencyCode: string;
}

export interface AdminUser {
  id: string;
  username: string;
  createdAt: string;
  lastLoginAt: string | null;
}

export type ManagedImageKind = 'categories' | 'audiences' | 'banners';
