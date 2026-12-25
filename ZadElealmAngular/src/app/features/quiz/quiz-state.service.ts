import { Injectable, computed, inject, signal } from '@angular/core';

import { AssessmentApiService } from '../../core/assessments/assessment-api.service';
import { QuizDto, QuizResultDto } from '../../core/assessments/assessment.models';
import { ActionState } from '../../core/requests/action-state';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class QuizStateService {
  private readonly api = inject(AssessmentApiService);
  private readonly submission = new ActionState();

  readonly loading = new LoadState();
  readonly errorMessage = this.loading.errorMessage;
  readonly quiz = signal<QuizDto | null>(null);
  readonly answers = signal<Readonly<Record<number, number>>>({});
  readonly result = signal<QuizResultDto | null>(null);
  readonly isSubmitting = this.submission.isPending;
  readonly answeredCount = computed(() => Object.keys(this.answers()).length);
  readonly allAnswered = computed(() => {
    const total = this.quiz()?.questions.length ?? 0;
    return total > 0 && this.answeredCount() === total;
  });
  readonly submitDisabled = computed(() => !this.allAnswered() || this.isSubmitting());

  load(quizId: number): void {
    if (!Number.isInteger(quizId) || quizId <= 0) {
      this.loading.fail('رابط الاختبار غير صالح.');
      return;
    }

    this.loading.run(this.api.getQuiz(quizId), (response) => this.quiz.set(response.data));
  }

  selectAnswer(questionId: number, choiceId: number): void {
    if (this.isSubmitting()) return;
    this.answers.update((answers) => ({ ...answers, [questionId]: choiceId }));
  }

  submit(): void {
    const quiz = this.quiz();
    if (!quiz || this.submitDisabled()) return;

    this.errorMessage.set('');
    const request = this.api.submitQuiz({
      quizId: quiz.id,
      studentAnswers: quiz.questions.map((question) => ({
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
    this.answers.set({});
    this.errorMessage.set('');
  }
}
