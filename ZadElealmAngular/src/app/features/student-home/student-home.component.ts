import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';

import { AchievementItem } from '../../core/achievements/achievement.models';
import { AchievementStateService } from '../../core/achievements/achievement-state.service';
import { AuthSessionService } from '../../core/auth/auth-session.service';
import { CourseDto } from '../../core/catalog/catalog.models';
import { EnrolledCourse } from '../../core/enrollment/enrollment.models';
import { AchievementBadgeComponent } from '../../shared/components/achievement-badge/achievement-badge.component';
import { CourseCardComponent } from '../../shared/components/course-card/course-card.component';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import { ArabicDatePipe } from '../../shared/pipes/arabic-date.pipe';
import { certificateTitle } from '../certificates/certificate-title.util';
import { StudentHomeStateService } from './student-home-state.service';

@Component({
  selector: 'app-student-home',
  imports: [
    CommonModule,
    RouterLink,
    AchievementBadgeComponent,
    CourseCardComponent,
    ArabicNumberPipe,
    ArabicDatePipe,
  ],
  providers: [StudentHomeStateService],
  templateUrl: './student-home.component.html',
  styleUrl: './student-home.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentHomeComponent implements OnInit {
  readonly session = inject(AuthSessionService);
  private readonly state = inject(StudentHomeStateService);
  readonly achievementState = inject(AchievementStateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly enrolledCourses = this.state.enrolledCourses;
  readonly visibleEnrolledCourses = computed(() => this.enrolledCourses().slice(0, 3));
  readonly certificates = this.state.certificates;
  readonly certificateTitle = certificateTitle;
  readonly favoriteCourses = this.state.favoriteCourses;
  readonly achievementDashboard = this.achievementState.dashboard;
  readonly achievementError = this.achievementState.errorMessage;
  readonly visibleAchievements = computed(() =>
    this.sortAchievements(this.achievementDashboard()?.achievements ?? []).slice(0, 6),
  );
  readonly failedCourseImages = signal<ReadonlySet<number>>(new Set());
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly ongoingCount = computed(
    () =>
      this.enrolledCourses().filter((item) => (item.progress?.overallProgress ?? 0) < 100).length,
  );
  readonly completedCount = computed(
    () =>
      this.enrolledCourses().filter((item) => (item.progress?.overallProgress ?? 0) >= 100).length,
  );
  readonly closestToCompletionCourseId = computed(() => {
    const closestCourse = this.enrolledCourses()
      .filter((item) => {
        const progress = item.progress?.overallProgress ?? 0;
        return progress > 0 && progress < 100;
      })
      .reduce<EnrolledCourse | null>((closest, item) => {
        if (!closest) {
          return item;
        }

        return (item.progress?.overallProgress ?? 0) > (closest.progress?.overallProgress ?? 0)
          ? item
          : closest;
      }, null);

    return closestCourse?.course.id ?? null;
  });

  ngOnInit(): void {
    this.state.load();
  }
  retry(): void {
    this.state.load();
  }

  retryAchievements(): void {
    this.achievementState
      .reload()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ error: () => undefined });
  }

  isNewAchievement(achievement: AchievementItem): boolean {
    return this.achievementDashboard()?.newlyUnlocked.includes(achievement.code) ?? false;
  }

  courseCategoryName(course: CourseDto): string {
    return course.category?.name || 'دورة تعليمية';
  }

  courseImage(course: CourseDto): string {
    return !course.imageUrl || this.failedCourseImages().has(course.id)
      ? 'assets/brand/course-placeholder.svg'
      : course.imageUrl;
  }

  markCourseImageFailed(courseId: number): void {
    this.failedCourseImages.update((ids) => new Set(ids).add(courseId));
  }

  private sortAchievements(achievements: readonly AchievementItem[]): AchievementItem[] {
    const newlyUnlocked = new Set(this.achievementDashboard()?.newlyUnlocked ?? []);
    return [...achievements].sort((left, right) => {
      const newDifference =
        Number(newlyUnlocked.has(right.code)) - Number(newlyUnlocked.has(left.code));
      if (newDifference !== 0) return newDifference;

      const unlockedDifference = Number(right.isUnlocked) - Number(left.isUnlocked);
      if (unlockedDifference !== 0) return unlockedDifference;

      if (left.isUnlocked && right.isUnlocked) {
        return (right.unlockedAtUtc ?? '').localeCompare(left.unlockedAtUtc ?? '');
      }

      const leftProgress = left.target > 0 ? left.currentValue / left.target : 0;
      const rightProgress = right.target > 0 ? right.currentValue / right.target : 0;
      return rightProgress - leftProgress;
    });
  }
}
