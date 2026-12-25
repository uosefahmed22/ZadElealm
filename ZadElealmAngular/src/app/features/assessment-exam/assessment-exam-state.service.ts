import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { interval } from 'rxjs';

import { AssessmentApiService } from '../../core/assessments/assessment-api.service';
import {
  AssessmentResultDto,
  CategoryAssessmentDto,
} from '../../core/assessments/assessment.models';
import { ActionState } from '../../core/requests/action-state';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class AssessmentExamStateService {
  private readonly api = inject(AssessmentApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly submission = new ActionState();
  private assessmentId = 0;
  private autoSubmitStarted = false;

  readonly loading = new LoadState();
  readonly errorMessage = this.loading.errorMessage;
  readonly assessment = signal<CategoryAssessmentDto | null>(null);
  readonly answers = signal<Readonly<Record<number, number>>>({});
  readonly result = signal<AssessmentResultDto | null>(null);
  readonly isSubmitting = this.submission.isPending;
  readonly showSubmitConfirmation = signal(false);
  readonly remainingSeconds = signal(0);
  readonly answeredCount = computed(() => Object.keys(this.answers()).length);
  readonly allAnswered = computed(() => {
    const total = this.assessment()?.questions.length ?? 0;
    return total > 0 && this.answeredCount() === total;
  });
  readonly timeExpired = computed(() => this.remainingSeconds() <= 0);
  readonly submitDisabled = computed(
    () => !this.allAnswered() || this.isSubmitting() || this.timeExpired(),
  );

  start(assessmentId: number): void {
    this.assessmentId = assessmentId;
    this.load();
    interval(1000)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.updateTimer());
  }

  load(): void {
    if (!Number.isInteger(this.assessmentId) || this.assessmentId <= 0) {
      this.loading.fail('رابط الاختبار غير صالح.');
      return;
    }

    this.loading.run(this.api.getAssessment(this.assessmentId), (response) => {
      this.assessment.set(response.data);
      this.autoSubmitStarted = false;
      this.updateTimer();
    });
  }

  selectAnswer(questionId: number, choiceId: number): void {
    if (this.isSubmitting()) return;
    this.answers.update((answers) => ({ ...answers, [questionId]: choiceId }));
  }

  requestSubmit(): void {
    if (!this.submitDisabled()) this.showSubmitConfirmation.set(true);
  }

  cancelSubmit(): void {
    this.showSubmitConfirmation.set(false);
  }

  submit(isAutomatic = false): void {
    const assessment = this.assessment();
    if (!assessment || this.isSubmitting() || (!isAutomatic && !this.allAnswered())) return;

    this.showSubmitConfirmation.set(false);
    this.autoSubmitStarted = true;
    this.errorMessage.set('');
    const request = this.api.submitAssessment(this.assessmentId, {
      studentAnswers: assessment.questions
        .filter((question) => Boolean(this.answers()[question.id]))
        .map((question) => ({
          questionId: question.id,
          choiceId: this.answers()[question.id],
        })),
    });
    this.submission.run('submit', request, {
      success: (response) => this.result.set(response.data),
      failure: (error) => this.errorMessage.set(error.message),
    });
  }

  restart(): void {
    this.result.set(null);
    this.assessment.set(null);
    this.answers.set({});
    this.errorMessage.set('');
    this.autoSubmitStarted = false;
    this.load();
  }

  private updateTimer(): void {
    const assessment = this.assessment();
    if (!assessment || this.result()) return;

    const expiresAt = Date.parse(assessment.attemptExpiresAtUtc);
    const remaining = Number.isNaN(expiresAt)
      ? assessment.durationMinutes * 60
      : Math.max(0, Math.ceil((expiresAt - Date.now()) / 1000));
    this.remainingSeconds.set(remaining);

    if (remaining === 0 && !this.autoSubmitStarted && !this.isSubmitting()) this.submit(true);
  }
}
