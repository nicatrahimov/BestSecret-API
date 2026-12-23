import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { TranslocoPipe } from '@jsverse/transloco';
import { imagePath } from '../../../core/storefront-api';
import { AdminApi } from '../admin-api';
import { ManagedImageKind } from '../management-models';
import { AdminFeedback, AdminOperation } from './management-ui';

@Component({
  selector: 'app-managed-image',
  imports: [TranslocoPipe, AdminFeedback],
  providers: [AdminOperation],
  template: `
    <div class="admin-managed-image">
      @if (imageKey(); as key) {
        <img [src]="imagePath(key, 400)" alt="" width="72" height="60" />
      }
      <label>
        {{ 'admin.management.image' | transloco }}
        <input
          #picker
          type="file"
          accept="image/jpeg,image/png,image/webp"
          [disabled]="operation.busy() || disabled()"
          (change)="choose(picker)"
        />
      </label>
      @if (file(); as selection) {
        <span class="admin-file-name">{{ selection.name }}</span>
        <button
          class="admin-button"
          type="button"
          [disabled]="operation.busy() || disabled()"
          (click)="upload()"
        >
          {{ 'admin.management.upload' | transloco }}
        </button>
      }
    </div>
    <app-admin-feedback [operation]="operation" />
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ManagedImage {
  readonly kind = input.required<ManagedImageKind>();
  readonly itemId = input.required<string>();
  readonly imageKey = input<string | null>(null);
  readonly disabled = input(false);
  readonly changed = output<string>();
  private readonly api = inject(AdminApi);
  protected readonly operation = inject(AdminOperation);
  protected readonly imagePath = imagePath;
  protected readonly file = signal<File | null>(null);

  protected choose(picker: HTMLInputElement) {
    const file = picker.files?.item(0);
    picker.value = '';
    if (!file) return;
    this.operation.reset();
    if (!file.size || file.size > 10 * 1024 * 1024) {
      this.file.set(null);
      this.operation.invalid('admin.management.fileLimit');
      return;
    }
    this.file.set(file);
  }

  protected upload() {
    const file = this.file();
    if (!file || this.disabled()) return;
    this.operation.run(
      this.api.setManagedImage(this.kind(), this.itemId(), file),
      ({ imageKey }) => {
        this.file.set(null);
        this.changed.emit(imageKey);
      },
      'admin.editor.uploaded',
    );
  }
}
