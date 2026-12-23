import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  Directive,
  ElementRef,
  Injectable,
  afterRenderEffect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslocoPipe, TranslocoService } from '@jsverse/transloco';
import { Observable, finalize } from 'rxjs';
import { adminProblem } from '../admin-problem';

@Directive({ selector: '[adminEditorFocus]', host: { tabindex: '-1' } })
export class AdminEditorFocus {
  readonly adminEditorFocus = input('');

  constructor() {
    const heading = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    afterRenderEffect(() => {
      this.adminEditorFocus();
      heading.focus();
    });
  }
}

@Injectable()
export class AdminOperation {
  private readonly destroyRef = inject(DestroyRef);
  private readonly translations = inject(TranslocoService);
  readonly busy = signal(false);
  readonly problem = signal<string[] | null>(null);
  readonly message = signal('');

  reset() {
    this.problem.set(null);
    this.message.set('');
  }

  invalid(key: string) {
    this.problem.set(null);
    this.message.set(key);
  }

  confirm(key: string, name?: string) {
    return window.confirm(this.translations.translate(key, name ? { name } : {}));
  }

  run<T>(
    request: Observable<T>,
    complete: (result: T) => void,
    success = 'admin.management.saved',
  ) {
    if (this.busy()) return;
    this.reset();
    this.busy.set(true);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.busy.set(false)),
      )
      .subscribe({
        next: (result) => {
          complete(result);
          this.message.set(success);
        },
        error: (error: unknown) => this.problem.set(adminProblem(error)),
      });
  }
}

@Component({
  selector: 'app-admin-feedback',
  imports: [TranslocoPipe],
  template: `
    @if (operation().busy()) {
      <p role="status">{{ 'admin.editor.saving' | transloco }}</p>
    } @else if (operation().problem(); as problems) {
      <div class="admin-alert" role="alert">
        {{ 'admin.saveFailed' | transloco }}
        @if (problems.length) {
          <ul>
            @for (problem of problems; track problem) {
              <li>{{ problem }}</li>
            }
          </ul>
        }
      </div>
    } @else if (operation().message(); as message) {
      <p class="admin-management-message" role="status">{{ message | transloco }}</p>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminFeedback {
  readonly operation = input.required<AdminOperation>();
}

@Component({
  selector: 'app-admin-load-state',
  imports: [TranslocoPipe],
  template: `
    @if (loading()) {
      <p role="status">{{ 'admin.loading' | transloco }}</p>
    } @else if (failed()) {
      <p class="admin-alert" role="alert">{{ 'admin.requestFailed' | transloco }}</p>
      <button class="admin-button" type="button" (click)="retry.emit()">
        {{ 'admin.retry' | transloco }}
      </button>
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminLoadState {
  readonly loading = input.required<boolean>();
  readonly failed = input.required<boolean>();
  readonly retry = output();
}
