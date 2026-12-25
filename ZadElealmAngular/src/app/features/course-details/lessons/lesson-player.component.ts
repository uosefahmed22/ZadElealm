import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';

import { CourseVideoDto } from '../../../core/learning/learning.models';
import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';
import { CoursePlaybackService } from './course-playback.service';

@Component({
  selector: 'div[app-lesson-player]',
  imports: [ArabicNumberPipe],
  templateUrl: './lesson-player.component.html',
  styleUrls: ['../course-parts.scss', './lesson-player.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LessonPlayerComponent implements AfterViewInit, OnDestroy {
  private readonly playback = inject(CoursePlaybackService);
  private readonly playerHost = viewChild.required<ElementRef<HTMLElement>>('playerHost');

  readonly lesson = input.required<CourseVideoDto | null>();
  readonly lessonNumber = input.required<number>();
  readonly trackingMessage = input.required<string>();
  readonly isEnrolled = input.required<boolean | null>();
  readonly isEnrolling = input.required<boolean>();
  readonly enroll = output<void>();

  readonly playerError = this.playback.playerError;

  ngAfterViewInit(): void {
    this.playback.attachHost(this.playerHost().nativeElement);
  }

  ngOnDestroy(): void {
    this.playback.detachHost();
  }

  retry(): void {
    this.playback.retry();
  }
}
