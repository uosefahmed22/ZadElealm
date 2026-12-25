import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import {
  CourseVideoDto,
  formatDuration,
  isLessonLocked,
} from '../../../core/learning/learning.models';
import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';

@Component({
  selector: 'aside[app-lesson-list]',
  imports: [ArabicNumberPipe],
  templateUrl: './lesson-list.component.html',
  styleUrls: ['../course-parts.scss', './lesson-list.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonListComponent {
  readonly videos = input.required<readonly CourseVideoDto[]>();
  readonly activeIndex = input.required<number>();
  readonly completedCount = input.required<number>();
  readonly lessonSelected = output<number>();

  readonly formatDuration = formatDuration;

  isLocked(index: number): boolean {
    return isLessonLocked(this.videos(), index);
  }
}
