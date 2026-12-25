import { DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subscription } from 'rxjs';

import { normalizeApiError } from '../api/api-error.utils';

/**
 * Loading and error state of the data a page cannot be shown without.
 * Create it as a field of a component or a component-provided service: loading stops with its owner.
 */
export class LoadState {
  private readonly destroyRef = inject(DestroyRef);

  readonly isLoading = signal(true);
  readonly errorMessage = signal('');

  /** `silent` keeps the current content on screen while fresh data is on its way. */
  run<T>(
    request: Observable<T>,
    onLoaded: (value: T) => void,
    options: { silent?: boolean } = {},
  ): Subscription {
    if (!options.silent) this.isLoading.set(true);
    this.errorMessage.set('');
    return request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (value) => {
        onLoaded(value);
        this.isLoading.set(false);
      },
      error: (error: unknown) => this.fail(normalizeApiError(error).message),
    });
  }

  fail(message: string): void {
    this.isLoading.set(false);
    this.errorMessage.set(message);
  }
}
