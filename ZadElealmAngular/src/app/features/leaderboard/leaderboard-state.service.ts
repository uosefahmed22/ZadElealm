import { Injectable, inject, signal } from '@angular/core';

import { RankApiService } from '../../core/rank/rank-api.service';
import { RankDashboard } from '../../core/rank/rank.models';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class LeaderboardStateService {
  private readonly rankApi = inject(RankApiService);

  readonly loading = new LoadState();
  readonly dashboard = signal<RankDashboard | null>(null);

  load(): void {
    this.loading.run(this.rankApi.getDashboard(), (response) => this.dashboard.set(response.data));
  }
}
