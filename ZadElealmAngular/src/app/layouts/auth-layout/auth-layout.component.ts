import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-auth-layout',
  imports: [RouterLink, RouterOutlet],
  templateUrl: './auth-layout.component.html',
  styleUrl: './auth-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthLayoutComponent {
  readonly trustPoints = [
    'محتوى تعليمي منظّم',
    'متابعة واضحة لتقدّمك',
    'تجربة عربية على كل الأجهزة',
  ];

  readonly knowledgeQuote = '«مَن سلك طريقًا يلتمس فيه علمًا سهّل الله له به طريقًا إلى الجنة»';
}
