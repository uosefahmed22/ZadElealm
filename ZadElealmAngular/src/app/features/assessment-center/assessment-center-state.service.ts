import { Injectable, inject, signal } from '@angular/core';

import { AssessmentApiService } from '../../core/assessments/assessment-api.service';
import { AssessmentSummaryDto } from '../../core/assessments/assessment.models';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class AssessmentCenterStateService {
  private readonly api = inject(AssessmentApiService);

  readonly loading = new LoadState();
  readonly assessments = signal<AssessmentSummaryDto[]>([]);

  load(): void {
    this.loading.run(this.api.getAssessments(), (response) => this.assessments.set(response.data));
  }
}
