import { afterRenderEffect, Directive, ElementRef, inject, input, output } from '@angular/core';

/** Shared behaviour of the side panels. The look is in drawer.scss. */
@Directive({
  selector: 'dialog[appModalDrawer]',
  host: {
    class: 'drawer',
    '(click)': 'closeFromBackdrop($event)',
    '(close)': 'closed.emit()',
    '(keydown)': 'keepTabInside($event)',
  },
})
export class ModalDrawer {
  readonly open = input.required<boolean>({ alias: 'appModalDrawer' });
  readonly closed = output();
  private readonly dialog = inject<ElementRef<HTMLDialogElement>>(ElementRef).nativeElement;

  constructor() {
    afterRenderEffect(() => {
      if (this.open() && !this.dialog.open) this.dialog.showModal();
      if (!this.open() && this.dialog.open) this.dialog.close();
    });
  }

  protected closeFromBackdrop(event: Event) {
    // The content covers the whole panel, so only the backdrop targets the dialog itself.
    if (event.target === this.dialog) this.dialog.close();
  }

  protected keepTabInside(event: KeyboardEvent) {
    if (event.key !== 'Tab') return;
    const controls = [
      ...this.dialog.querySelectorAll<HTMLElement>('button:not([disabled]), a[href]'),
    ].filter((control) => control.getClientRects().length > 0);
    const first = controls[0];
    const last = controls.at(-1);
    const active = this.dialog.ownerDocument.activeElement;
    const outside = !this.dialog.contains(active);
    if (event.shiftKey && (active === first || outside)) {
      event.preventDefault();
      last?.focus();
    } else if (!event.shiftKey && (active === last || outside)) {
      event.preventDefault();
      first?.focus();
    }
  }
}
