import { ChangeDetectionStrategy, Component } from '@angular/core';

interface FeatureCard {
  readonly title: string;
  readonly description: string;
  readonly icon: string;
}

@Component({
  selector: 'section[app-landing-features]',
  templateUrl: './landing-features.component.html',
  styleUrls: [
    './landing-eyebrow.scss',
    './landing-heading.scss',
    './landing-features.component.scss',
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingFeaturesComponent {
  readonly featureCards: readonly FeatureCard[] = [
    {
      title: 'دورات منظمة',
      description: 'مناهج مرتبة من الأساس إلى المتقدم في تجربة واضحة ومنظمة.',
      icon: 'book',
    },
    {
      title: 'متابعة التقدم',
      description: 'تتبع مستواك خطوة بخطوة لتصل إلى أهدافك بثبات.',
      icon: 'trend',
    },
    {
      title: 'اختبارات تفاعلية',
      description: 'اختبر فهمك وتأكد من استيعابك للمفاهيم بعد كل درس.',
      icon: 'clipboard',
    },
    {
      title: 'شهادات إتمام',
      description: 'احصل على شهادة إتمام تحفظ إنجازك وتعزز رحلتك العلمية.',
      icon: 'award',
    },
  ];
}
