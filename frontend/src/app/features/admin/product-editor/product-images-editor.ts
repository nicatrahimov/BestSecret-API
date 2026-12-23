import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Injector,
  computed,
  inject,
  input,
  linkedSignal,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Observable, finalize, map } from 'rxjs';
import { imagePath } from '../../../core/storefront-api';
import { AdminApi, AdminProductImage } from '../admin-api';
import { adminProblem } from '../admin-problem';
import { restoreReorderFocus } from '../reorder-focus';

@Component({
  selector: 'app-product-images-editor',
  imports: [TranslocoPipe],
  templateUrl: './product-images-editor.html',
  styleUrl: './product-images-editor.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProductImagesEditor {
  readonly productId = input.required<string>();
  readonly initialImages = input.required<AdminProductImage[]>();
  readonly busy = signal(false);
  private readonly api = inject(AdminApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly injector = inject(Injector);
  private readonly translations = inject(TranslocoService);
  private readonly stored = linkedSignal(() => this.initialImages());
  protected readonly images = linkedSignal(() => this.stored());
  protected readonly files = signal<File[]>([]);
  protected readonly notice = signal('');
  protected readonly errors = signal<string[]>([]);
  protected readonly dragging = signal<string | null>(null);
  protected readonly imagePath = imagePath;
  protected readonly changed = computed(() => {
    const original = this.stored();
    return this.images().some(
      (image, index) =>
        image.id !== original[index]?.id ||
        image.altAz !== original[index]?.altAz ||
        image.altEn !== original[index]?.altEn,
    );
  });
  readonly hasChanges = computed(() => this.changed() || this.files().length > 0);

  protected acceptFiles(input: HTMLInputElement) {
    const files = Array.from(input.files ?? []);
    input.value = '';
    if (!files.length) return;
    if (files.length > 10 || files.some((file) => !file.size || file.size > 10 * 1024 * 1024)) {
      this.files.set([]);
      this.notice.set('badFiles');
      return;
    }
    this.files.set(files);
    this.notice.set('');
    this.errors.set([]);
  }

  protected upload() {
    const files = this.files();
    if (!files.length) return;
    this.run(this.api.uploadProductImages(this.productId(), files), 'uploaded', (added) => {
      const draft = this.images();
      this.stored.update((images) => [...images, ...added]);
      this.images.set([...draft, ...added]);
      this.files.set([]);
    });
  }

  protected clearFiles() {
    this.files.set([]);
    this.notice.set('');
  }

  protected alt(id: string, field: 'altAz' | 'altEn', value: string) {
    this.images.update((images) =>
      images.map((image) => (image.id === id ? { ...image, [field]: value || null } : image)),
    );
  }

  protected move(from: number, to: number, event?: MouseEvent) {
    if (this.busy() || from < 0 || to < 0 || to >= this.images().length || from === to) return;
    const next = [...this.images()];
    const [image] = next.splice(from, 1);
    next.splice(to, 0, image);
    this.images.set(next);
    if (event?.detail === 0)
      restoreReorderFocus(event.currentTarget as HTMLButtonElement, this.injector);
  }

  protected startDrag(event: DragEvent, id: string) {
    if (this.busy()) {
      event.preventDefault();
      return;
    }
    this.dragging.set(id);
    event.dataTransfer?.setData('text/plain', id);
    if (event.dataTransfer) event.dataTransfer.effectAllowed = 'move';
  }

  protected allowDrop(event: DragEvent) {
    if (this.dragging() && !this.busy()) event.preventDefault();
  }

  protected drop(event: DragEvent, destination: number) {
    if (!this.dragging()) return;
    event.preventDefault();
    this.move(
      this.images().findIndex((image) => image.id === this.dragging()),
      destination,
    );
    this.dragging.set(null);
  }

  protected saveOrder() {
    const order = this.images().map((image) => ({
      id: image.id,
      altAz: image.altAz?.trim() || null,
      altEn: image.altEn?.trim() || null,
    }));
    this.run(this.api.saveProductImages(this.productId(), order), 'imagesSaved', () => {
      const saved = this.images().map((image, index) => ({ ...image, ...order[index] }));
      this.stored.set(saved);
      this.images.set(saved);
    });
  }

  protected remove(id: string) {
    if (
      this.busy() ||
      !window.confirm(this.translations.translate('admin.editor.deleteImageConfirm'))
    )
      return;
    this.run(this.api.deleteProductImage(this.productId(), id), 'imageDeleted', () => {
      const remaining = this.images().filter((image) => image.id !== id);
      this.stored.update((images) => images.filter((image) => image.id !== id));
      this.images.set(remaining);
    });
  }

  protected reload() {
    if (
      this.changed() &&
      !window.confirm(this.translations.translate('admin.editor.discardImageOrder'))
    )
      return;
    this.run(
      this.api.product(this.productId()).pipe(map((product) => product.images)),
      'imagesReloaded',
      (images) => {
        this.stored.set(images);
        this.images.set(images);
      },
    );
  }

  private run<T>(request: Observable<T>, success: string, complete: (result: T) => void) {
    if (this.busy()) return;
    this.busy.set(true);
    this.notice.set('');
    this.errors.set([]);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: (result) => {
          complete(result);
          this.notice.set(success);
        },
        error: (error: unknown) => {
          this.errors.set(adminProblem(error));
          this.notice.set('imageFailed');
        },
      });
  }
}
