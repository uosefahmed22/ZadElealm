import { Injectable, inject, signal } from '@angular/core';

import { AssessmentApiService } from '../../core/assessments/assessment-api.service';
import { CertificateDto } from '../../core/assessments/assessment.models';
import { ActionState } from '../../core/requests/action-state';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class CertificatesStateService {
  private readonly api = inject(AssessmentApiService);

  readonly loading = new LoadState();
  readonly download = new ActionState<number>();
  readonly certificates = signal<readonly CertificateDto[]>([]);
  readonly fileErrorMessage = signal('');

  load(): void {
    this.loading.run(this.api.getCertificates(), (response) =>
      this.certificates.set(response.data),
    );
  }

  downloadFile(certificateId: number, handlers: { ready(pdf: Blob): void; failed(): void }): void {
    this.fileErrorMessage.set('');
    this.download.run(certificateId, this.api.downloadCertificate(certificateId), {
      success: (pdf) => handlers.ready(pdf),
      failure: (error) => {
        handlers.failed();
        this.fileErrorMessage.set(error.message);
      },
    });
  }
}
