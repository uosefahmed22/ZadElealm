import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';

import { AchievementItem } from '../../core/achievements/achievement.models';
import { AchievementStateService } from '../../core/achievements/achievement-state.service';
import { LoadState } from '../../core/requests/load-state';
import { AchievementBadgeComponent } from '../../shared/components/achievement-badge/achievement-badge.component';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';

@Component({
  selector: 'app-achievements',
  imports: [AchievementBadgeComponent, ArabicNumberPipe],
  templateUrl: './achievements.component.html',
  styleUrl: './achievements.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AchievementsComponent implements OnInit {
  private readonly achievementState = inject(AchievementStateService);
  private readonly loading = new LoadState();

  readonly dashboard = this.achievementState.dashboard;
  readonly isLoading = this.loading.isLoading;
  readonly errorMessage = this.loading.errorMessage;

  ngOnInit(): void {
    this.loading.run(this.achievementState.load(), () => undefined);
  }

  retry(): void {
    this.loading.run(this.achievementState.reload(), () => undefined);
  }

  isNew(achievement: AchievementItem): boolean {
    return this.dashboard()?.newlyUnlocked.includes(achievement.code) ?? false;
  }
}
