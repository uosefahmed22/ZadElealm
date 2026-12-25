import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import { QuizStateService } from './quiz-state.service';

@Component({
  selector: 'app-quiz',
  imports: [CommonModule, RouterLink, ArabicNumberPipe],
  providers: [QuizStateService],
  templateUrl: './quiz.component.html',
  styleUrl: './quiz.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuizComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly state = inject(QuizStateService);

  readonly courseId = Number(this.route.snapshot.paramMap.get('courseId'));
  readonly quizId = Number(this.route.snapshot.paramMap.get('quizId'));
  readonly quiz = this.state.quiz;
  readonly answers = this.state.answers;
  readonly result = this.state.result;
  readonly isLoading = this.state.loading.isLoading;
  readonly isSubmitting = this.state.isSubmitting;
  readonly errorMessage = this.state.errorMessage;
  readonly answeredCount = this.state.answeredCount;
  readonly allAnswered = this.state.allAnswered;
  readonly submitDisabled = this.state.submitDisabled;

  ngOnInit(): void {
    this.state.load(this.quizId);
  }

  selectAnswer(questionId: number, choiceId: number): void {
    this.state.selectAnswer(questionId, choiceId);
  }

  submit(): void {
    this.state.submit();
  }

  retryQuiz(): void {
    this.state.restart();
  }

  retryLoad(): void {
    this.state.load(this.quizId);
  }
}
