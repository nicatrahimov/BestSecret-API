import { Injector, afterNextRender } from '@angular/core';

export function restoreReorderFocus(button: HTMLButtonElement, injector: Injector) {
  afterNextRender(
    () => {
      const { activeElement, body } = button.ownerDocument;
      if (!button.isConnected || (activeElement !== body && activeElement !== button)) return;
      const target = button.disabled
        ? button.parentElement?.querySelector<HTMLButtonElement>('[data-reorder]:not(:disabled)')
        : button;
      target?.focus();
    },
    { injector },
  );
}
