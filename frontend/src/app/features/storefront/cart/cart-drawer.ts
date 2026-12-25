import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { catalogPath, collectionPath, Language } from '../../../core/catalog-query';
import { CartOffer, MAX_QUANTITY, QuotedLine, cartLineName } from '../../../core/cart/cart-model';
import { CartStore } from '../../../core/cart/cart-store';
import { formatCartMoney } from '../../../core/cart/whatsapp-order';
import { imagePath } from '../../../core/storefront-api';
import { ModalDrawer } from '../shared/modal-drawer';

@Component({
  selector: 'app-cart-drawer',
  imports: [RouterLink, TranslocoPipe, ModalDrawer],
  templateUrl: './cart-drawer.html',
  styleUrls: ['../shared/drawer.scss', './cart-drawer.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CartDrawer {
  protected readonly cart = inject(CartStore);
  private readonly transloco = inject(TranslocoService);
  private readonly closeButton = viewChild<ElementRef<HTMLButtonElement>>('closeButton');
  private readonly activeLanguage = toSignal(this.transloco.langChanges$, {
    initialValue: this.transloco.getActiveLang(),
  });
  protected readonly language = computed<Language>(() =>
    this.activeLanguage() === 'en' ? 'en' : 'az',
  );
  protected readonly catalogPath = catalogPath;
  protected readonly imagePath = imagePath;
  protected readonly maxQuantity = MAX_QUANTITY;
  protected readonly clearing = signal(false);

  protected onClose() {
    this.clearing.set(false);
    this.cart.close();
  }

  protected clear() {
    this.clearing.set(false);
    this.cart.clear();
    this.closeButton()?.nativeElement.focus();
  }

  protected remove(variantId: string) {
    this.cart.remove(variantId);
    this.closeButton()?.nativeElement.focus();
  }

  protected money(value: number) {
    return formatCartMoney(value, this.language(), this.cart.currency());
  }

  protected name(offer?: CartOffer) {
    return (
      (offer && cartLineName(offer, this.language())) ??
      this.transloco.translate<string>('cart.unknown', {}, this.language())
    );
  }

  protected variant(line: CartOffer) {
    return [line.volume, this.language() === 'en' ? line.colorEn : line.colorAz, line.colorCode]
      .filter(Boolean)
      .join(' · ');
  }

  protected productPath(line: QuotedLine) {
    const language = this.language();
    const slug = language === 'en' ? line.slugEn : line.slugAz;
    return slug ? collectionPath('product', language, slug) : null;
  }
}
