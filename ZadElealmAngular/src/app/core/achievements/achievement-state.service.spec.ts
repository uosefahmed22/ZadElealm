import { TestBed } from '@angular/core/testing';
import { Subject, of } from 'rxjs';

import { ApiDataResponseEnvelope } from '../api/api-error.models';
import { AuthSessionService } from '../auth/auth-session.service';
import { AchievementApiService } from './achievement-api.service';
import { AchievementDashboard } from './achievement.models';
import { AchievementStateService } from './achievement-state.service';

describe('AchievementStateService', () => {
  it('shares one check-in request between navbar and page consumers', () => {
    const response = new Subject<ApiDataResponseEnvelope<AchievementDashboard>>();
    const api = { checkIn: vi.fn(() => response.asObservable()) };
    TestBed.configureTestingModule({
      providers: [AchievementStateService, { provide: AchievementApiService, useValue: api }],
    });
    const state = TestBed.inject(AchievementStateService);

    state.load().subscribe();
    state.load().subscribe();
    expect(api.checkIn).toHaveBeenCalledOnce();

    response.next({ statusCode: 200, data: dashboard() });
    response.complete();
    expect(state.currentStreak()).toBe(3);
  });

  it('forgets one student when another logs in on the same tab', () => {
    const api = { checkIn: vi.fn(() => of({ statusCode: 200, data: dashboard() })) };
    TestBed.configureTestingModule({
      providers: [AchievementStateService, { provide: AchievementApiService, useValue: api }],
    });
    const state = TestBed.inject(AchievementStateService);
    state.load().subscribe();

    TestBed.inject(AuthSessionService).clearSession();

    expect(state.dashboard()).toBeNull();
    state.load().subscribe();
    expect(api.checkIn).toHaveBeenCalledTimes(2);
  });
});

function dashboard(): AchievementDashboard {
  return {
    currentStreak: 3,
    longestStreak: 5,
    unlockedCount: 1,
    totalCount: 11,
    newlyUnlocked: [],
    achievements: [],
  };
}
