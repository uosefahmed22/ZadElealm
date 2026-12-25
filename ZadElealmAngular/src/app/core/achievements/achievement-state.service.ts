import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, finalize, map, of, shareReplay, tap, throwError } from 'rxjs';

import { normalizeApiError } from '../api/api-error.utils';
import { AuthSessionService } from '../auth/auth-session.service';
import { AchievementApiService } from './achievement-api.service';
import { AchievementDashboard } from './achievement.models';

@Injectable({ providedIn: 'root' })
export class AchievementStateService {
  private readonly api = inject(AchievementApiService);
  private readonly session = inject(AuthSessionService);
  private readonly loaded = signal<{ visit: number; dashboard: AchievementDashboard } | null>(null);
  private request: { visit: number; result: Observable<AchievementDashboard> } | null = null;

  /** Empty again after a logout: the next student on this device must not see these numbers. */
  readonly dashboard = computed(() => {
    const loaded = this.loaded();
    return loaded?.visit === this.session.visit() ? loaded.dashboard : null;
  });
  readonly isLoading = signal(false);
  readonly errorMessage = signal('');
  readonly currentStreak = computed(() => this.dashboard()?.currentStreak ?? 0);

  load(): Observable<AchievementDashboard> {
    const current = this.dashboard();
    return current ? of(current) : this.executeCheckIn();
  }

  reload(): Observable<AchievementDashboard> {
    return this.executeCheckIn();
  }

  private executeCheckIn(): Observable<AchievementDashboard> {
    const visit = this.session.visit();
    if (this.request?.visit === visit) return this.request.result;

    this.isLoading.set(true);
    this.errorMessage.set('');
    const result = this.api.checkIn().pipe(
      map((response) => response.data),
      tap((dashboard) => {
        this.loaded.set({ visit, dashboard });
        this.isLoading.set(false);
      }),
      catchError((error: unknown) => {
        this.isLoading.set(false);
        this.errorMessage.set(normalizeApiError(error).message);
        return throwError(() => error);
      }),
      finalize(() => {
        if (this.request?.visit === visit) this.request = null;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    this.request = { visit, result };
    return result;
  }
}
