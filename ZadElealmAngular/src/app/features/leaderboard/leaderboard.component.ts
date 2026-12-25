import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';

import {
  formatArabicDateTime,
  formatArabicNumber,
} from '../../core/i18n/arabic-number-format.util';
import { LeaderboardEntry, RankTier, RankTierDefinition } from '../../core/rank/rank.models';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import { LeaderboardStateService } from './leaderboard-state.service';

const rankLabels: Record<RankTier, string> = {
  Bronze: 'برونزي',
  Silver: 'فضي',
  Gold: 'ذهبي',
  Platinum: 'بلاتيني',
  Diamond: 'ماسي',
};

@Component({
  selector: 'app-leaderboard',
  imports: [ArabicNumberPipe],
  providers: [LeaderboardStateService],
  templateUrl: './leaderboard.component.html',
  styleUrl: './leaderboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LeaderboardComponent implements OnInit {
  private readonly state = inject(LeaderboardStateService);

  readonly formatArabicDateTime = formatArabicDateTime;
  readonly dashboard = this.state.dashboard;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly brokenImages = signal<readonly number[]>([]);
  readonly podiumLeaders = computed(() => this.dashboard()?.leaders.slice(0, 3) ?? []);
  readonly remainingLeaders = computed(() => this.dashboard()?.leaders.slice(3, 10) ?? []);

  ngOnInit(): void {
    this.state.load();
  }

  retry(): void {
    this.state.load();
  }

  rankLabel(rank: RankTier): string {
    return rankLabels[rank];
  }

  pointsToNext(tiers: RankTierDefinition[], rank: RankTier, points: number): number | null {
    const tierIndex = tiers.findIndex((tier) => tier.rank === rank);
    const nextTier = tiers[tierIndex + 1];
    return nextTier ? Math.max(0, nextTier.minimumPoints - points) : null;
  }

  progressPercentage(tiers: RankTierDefinition[], rank: RankTier, points: number): number {
    const tierIndex = tiers.findIndex((tier) => tier.rank === rank);
    const currentTier = tiers[tierIndex];
    const nextTier = tiers[tierIndex + 1];
    if (!currentTier || !nextTier) return 100;
    return Math.min(
      100,
      Math.max(
        0,
        ((points - currentTier.minimumPoints) /
          (nextTier.minimumPoints - currentTier.minimumPoints)) *
          100,
      ),
    );
  }

  tierRange(tier: RankTierDefinition): string {
    return tier.maximumPoints === null
      ? `${formatArabicNumber(tier.minimumPoints)}+ نقطة`
      : `${formatArabicNumber(tier.minimumPoints)}–${formatArabicNumber(tier.maximumPoints)}`;
  }

  initials(entry: LeaderboardEntry): string {
    return entry.displayName
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part[0])
      .join('');
  }

  hideBrokenImage(position: number): void {
    this.brokenImages.update((positions) => [...positions, position]);
  }

  imageIsAvailable(entry: LeaderboardEntry): boolean {
    return Boolean(entry.imageUrl) && !this.brokenImages().includes(entry.position);
  }
}
