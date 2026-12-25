import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

interface FaqItem {
  readonly question: string;
  readonly answer: string;
}

@Component({
  selector: 'section[app-landing-faq]',
  templateUrl: './landing-faq.component.html',
  styleUrls: ['./landing-eyebrow.scss', './landing-heading.scss', './landing-faq.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingFaqComponent {
  readonly faqItems: readonly FaqItem[] = [
    {
      question: 'كيف أبدأ التعلم في المنصة؟',
      answer:
        'تبدأ بإنشاء حسابك، ثم تختار المسار المناسب لك، وبعدها تتابع الدروس والاختبارات من مكان واحد.',
    },
    {
      question: 'هل الدورات تشمل شهادات إتمام؟',
      answer:
        'المنصة تعرض الشهادات ضمن تجربة التعلم، ويمكنك متابعة إنجازك ومعرفة ما يلزمك لإتمام المسار.',
    },
    {
      question: 'هل يمكنني التعلم من الهاتف؟',
      answer:
        'نعم، الواجهة مصممة لتبقى واضحة على الجوال والتابلت وسطح المكتب مع الحفاظ على ترتيب المحتوى.',
    },
    {
      question: 'كيف أتابع تقدمي في الدورات؟',
      answer:
        'من خلال بطاقات التقدم والاختبارات المرتبطة بالمسار، ترى ما أنجزته وما بقي لك لإكمال الرحلة.',
    },
  ];
  readonly openIndex = signal(0);

  toggle(index: number): void {
    this.openIndex.update((current) => (current === index ? -1 : index));
  }
}
