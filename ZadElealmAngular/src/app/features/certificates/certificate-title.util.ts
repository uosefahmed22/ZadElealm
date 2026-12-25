import { CertificateDto } from '../../core/assessments/assessment.models';

const HONOUR_TITLE = 'شهادة تقدير';

/** The title printed on the certificate: honours from 90, otherwise a pass. */
export function certificateTitle(certificate: Pick<CertificateDto, 'name'>): string {
  return isHonourCertificate(certificate) ? HONOUR_TITLE : 'شهادة اجتياز';
}

export function isHonourCertificate(certificate: Pick<CertificateDto, 'name'>): boolean {
  return certificate.name?.startsWith(HONOUR_TITLE) ?? false;
}
