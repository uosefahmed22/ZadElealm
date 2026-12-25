import { ChangeDetectionStrategy, Component, HostListener, OnInit, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

import { CourseDetailsStateService } from './course-details-state.service';
import { CourseFeedbackStateService } from './feedback/course-feedback-state.service';
import { CourseFeedbackComponent } from './feedback/course-feedback.component';
import { ReviewRepliesStateService } from './feedback/review-replies-state.service';
import { CourseHeaderComponent } from './header/course-header.component';
import { CoursePlaybackService } from './lessons/course-playback.service';
import { LessonListComponent } from './lessons/lesson-list.component';
import { LessonPlayerComponent } from './lessons/lesson-player.component';

@Component({
  selector: 'app-course-details',
  imports: [
    CourseHeaderComponent,
    LessonPlayerComponent,
    LessonListComponent,
    CourseFeedbackComponent,
  ],
  providers: [
    CourseDetailsStateService,
    CoursePlaybackService,
    CourseFeedbackStateService,
    ReviewRepliesStateService,
  ],
  templateUrl: './course-details.component.html',
  styleUrl: './course-details.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly state = inject(CourseDetailsStateService);
  private readonly playback = inject(CoursePlaybackService);

  readonly courseId = Number(this.route.snapshot.paramMap.get('courseId'));
  readonly course = this.state.course;
  readonly progress = this.state.progress;
  readonly activeIndex = this.state.activeIndex;
  readonly activeVideo = this.state.activeVideo;
  readonly completion = this.state.completion;
  readonly quizUnlocked = this.state.quizUnlocked;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly isEnrolled = this.state.isEnrolled;
  readonly isEnrolling = this.state.isEnrolling;
  readonly trackingMessage = this.state.trackingMessage;

  ngOnInit(): void {
    this.state.open(this.courseId, () => this.playback.startAfterRender());
  }

  @HostListener('window:pagehide')
  handlePageHide(): void {
    this.playback.flushProgress();
  }

  selectVideo(index: number): void {
    this.playback.selectVideo(index);
  }

  retryCourse(): void {
    this.state.load();
  }

  enroll(): void {
    this.state.enroll();
  }
}
