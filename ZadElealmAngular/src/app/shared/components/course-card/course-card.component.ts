import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CourseDto } from '../../../core/catalog/catalog.models';
import { ArabicNumberPipe } from '../../pipes/arabic-number.pipe';
import { youtubeThumbnailSrcSet } from '../../utils/youtube-thumbnail.util';

@Component({
  selector: 'app-course-card',
  imports: [RouterLink, ArabicNumberPipe],
  templateUrl: './course-card.component.html',
  styleUrl: './course-card.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseCardComponent {
  readonly course = input.required<CourseDto>();
  readonly tone = input<'paper' | 'ink'>('paper');
  readonly imagePriority = input(false);
  readonly imageFailed = signal(false);

  readonly fallbackImage = 'assets/brand/course-placeholder.svg';
  readonly imageSrcSet = youtubeThumbnailSrcSet;
}
