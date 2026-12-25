import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';

import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import { AssessmentCenterStateService } from './assessment-center-state.service';

@Component({
  selector: 'app-assessment-center',
  imports: [CommonModule, RouterLink, ArabicNumberPipe],
  providers: [AssessmentCenterStateService],
  templateUrl: './assessment-center.component.html',
  styleUrl: './assessment-center.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssessmentCenterComponent implements OnInit {
  private readonly state = inject(AssessmentCenterStateService);

  readonly assessments = this.state.assessments;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;

  ngOnInit(): void {
    this.state.load();
  }

  retry(): void {
    this.state.load();
  }
}
