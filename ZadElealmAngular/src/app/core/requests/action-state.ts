import { DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';

import { NormalizedApiError } from '../api/api-error.models';
import { normalizeApiError } from '../api/api-error.utils';

export interface ActionHandlers<T> {
  success(value: T): void;
  failure(error: NormalizedApiError): void;
}

/**
 * Pending state of a user action (save, delete, like...), tracked by the key of the affected item.
 * Create it as a field of a component or a component-provided service: by default an unfinished
 * request is cancelled with its owner. Pass `outlivesOwner` when the request must still reach the
 * server, or its result still matters, after the user has left.
 */
export class ActionState<K = 'submit'> {
  private readonly destroyRef = inject(DestroyRef);
  private readonly outlivesOwner: boolean;

  readonly pendingKeys = signal<ReadonlySet<K>>(new Set());
  readonly isPending = computed(() => this.pendingKeys().size > 0);

  constructor(options: { outlivesOwner?: boolean } = {}) {
    this.outlivesOwner = options.outlivesOwner ?? false;
  }

  isPendingFor(key: K): boolean {
    return this.pendingKeys().has(key);
  }

  run<T>(key: K, request: Observable<T>, handlers: ActionHandlers<T>): void {
    this.setPending(key, true);
    const tracked = this.outlivesOwner
      ? request
      : request.pipe(takeUntilDestroyed(this.destroyRef));
    tracked.subscribe({
      next: (value) => {
        this.setPending(key, false);
        handlers.success(value);
      },
      error: (error: unknown) => {
        this.setPending(key, false);
        handlers.failure(normalizeApiError(error));
      },
    });
  }

  private setPending(key: K, pending: boolean): void {
    this.pendingKeys.update((keys) => {
      const next = new Set(keys);
      if (pending) next.add(key);
      else next.delete(key);
      return next;
    });
  }
}
