import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { localizeArabicDigits } from '../../core/i18n/arabic-number-format.util';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import { AssessmentExamStateService } from './assessment-exam-state.service';

@Component({
  selector: 'app-assessment-exam',
  imports: [CommonModule, RouterLink, ArabicNumberPipe],
  providers: [AssessmentExamStateService],
  templateUrl: './assessment-exam.component.html',
  styleUrl: '../quiz/quiz.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssessmentExamComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly state = inject(AssessmentExamStateService);

  readonly assessmentId = Number(this.route.snapshot.paramMap.get('assessmentId'));
  readonly assessment = this.state.assessment;
  readonly answers = this.state.answers;
  readonly result = this.state.result;
  readonly isLoading = this.state.loading.isLoading;
  readonly isSubmitting = this.state.isSubmitting;
  readonly showSubmitConfirmation = this.state.showSubmitConfirmation;
  readonly remainingSeconds = this.state.remainingSeconds;
  readonly errorMessage = this.state.errorMessage;
  readonly answeredCount = this.state.answeredCount;
  readonly allAnswered = this.state.allAnswered;
  readonly timeExpired = this.state.timeExpired;
  readonly submitDisabled = this.state.submitDisabled;
  readonly formattedRemainingTime = computed(() => {
    const seconds = Math.max(0, this.remainingSeconds());
    const minutesPart = Math.floor(seconds / 60)
      .toString()
      .padStart(2, '0');
    const secondsPart = (seconds % 60).toString().padStart(2, '0');
    return localizeArabicDigits(`${minutesPart}:${secondsPart}`);
  });

  ngOnInit(): void {
    this.state.start(this.assessmentId);
  }

  selectAnswer(questionId: number, choiceId: number): void {
    this.state.selectAnswer(questionId, choiceId);
  }

  requestSubmit(event: SubmitEvent): void {
    event.preventDefault();
    this.state.requestSubmit();
  }

  cancelSubmit(): void {
    this.state.cancelSubmit();
  }

  confirmSubmit(): void {
    this.state.submit();
  }

  retryAssessment(): void {
    this.state.restart();
  }

  retryLoad(): void {
    this.state.load();
  }
}
