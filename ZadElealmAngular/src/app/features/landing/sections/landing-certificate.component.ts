import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'section[app-landing-certificate]',
  imports: [RouterLink],
  templateUrl: './landing-certificate.component.html',
  styleUrls: [
    './landing-eyebrow.scss',
    './landing-heading.scss',
    './landing-certificate.component.scss',
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingCertificateComponent {}
