import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CertificateDto } from '../../core/assessments/assessment.models';
import { formatArabicDate } from '../../core/i18n/arabic-number-format.util';
import { certificateTitle, isHonourCertificate } from './certificate-title.util';
import { CertificatesStateService } from './certificates-state.service';

@Component({
  selector: 'app-certificates',
  imports: [RouterLink],
  providers: [CertificatesStateService],
  templateUrl: './certificates.component.html',
  styleUrl: './certificates.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CertificatesComponent implements OnInit {
  private readonly state = inject(CertificatesStateService);

  readonly certificates = this.state.certificates;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly fileErrorMessage = this.state.fileErrorMessage;
  readonly pendingCertificateIds = this.state.download.pendingKeys;

  ngOnInit(): void {
    this.state.load();
  }

  retry(): void {
    this.state.load();
  }

  formatArabicDate(value: string): string {
    return formatArabicDate(value);
  }

  readonly certificateTitle = certificateTitle;
  readonly isHonourCertificate = isHonourCertificate;

  certificateDescription(certificate: CertificateDto): string {
    const description = certificate.description.trim();
    return description && !/[A-Za-z]/.test(description)
      ? description
      : `شهادة إتمام ${certificate.quizName} بنجاح`;
  }

  openCertificate(certificate: CertificateDto): void {
    if (this.pendingCertificateIds().has(certificate.id)) return;

    const viewer = window.open('about:blank', '_blank');
    if (!viewer) {
      this.fileErrorMessage.set('تعذر فتح نافذة الشهادة. اسمح بالنوافذ المنبثقة ثم حاول مجددًا.');
      return;
    }

    viewer.opener = null;
    this.state.downloadFile(certificate.id, {
      ready: (pdf) => {
        const objectUrl = URL.createObjectURL(pdf);
        viewer.location.replace(objectUrl);
        window.setTimeout(() => URL.revokeObjectURL(objectUrl), 60_000);
      },
      failed: () => viewer.close(),
    });
  }
}
