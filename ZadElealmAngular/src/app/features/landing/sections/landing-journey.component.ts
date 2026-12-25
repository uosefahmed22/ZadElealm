import { ChangeDetectionStrategy, Component } from '@angular/core';

import { formatArabicNumber } from '../../../core/i18n/arabic-number-format.util';

interface JourneyStep {
  readonly number: string;
  readonly title: string;
  readonly description: string;
  readonly icon: string;
}

@Component({
  selector: 'section[app-landing-journey]',
  templateUrl: './landing-journey.component.html',
  styleUrls: [
    './landing-eyebrow.scss',
    './landing-heading.scss',
    './landing-journey.component.scss',
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingJourneyComponent {
  readonly journeySteps: readonly JourneyStep[] = [
    {
      number: formatArabicNumber(1),
      title: 'أنشئ حسابك واختر دورتك',
      description: 'سجّل حسابك واختر الدورة المناسبة لمستواك وهدفك.',
      icon: 'user-plus',
    },
    {
      number: formatArabicNumber(2),
      title: 'تعلّم وتدرّب',
      description: 'شاهد الدروس، ونفذ الأنشطة، وحل الاختبارات.',
      icon: 'play-screen',
    },
    {
      number: formatArabicNumber(3),
      title: 'أكمل واحصل على شهادتك',
      description: 'أتم متطلبات الدورة واحصل على شهادتك.',
      icon: 'award',
    },
  ];
}
