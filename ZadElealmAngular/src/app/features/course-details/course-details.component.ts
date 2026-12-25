import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  OnDestroy,
  OnInit,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { LearningApiService } from '../../core/learning/learning-api.service';
import { formatDuration, timeSpanToSeconds } from '../../core/learning/learning.models';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import {
  YOUTUBE_PLAYER_STATE,
  YoutubePlayerHandle,
  YoutubePlayerService,
  extractYoutubeVideoId,
} from '../../core/learning/youtube-player.service';
import { CourseDetailsStateService } from './course-details-state.service';
import { CourseFeedbackStateService } from './feedback/course-feedback-state.service';
import { CourseFeedbackComponent } from './feedback/course-feedback.component';
import { ReviewRepliesStateService } from './feedback/review-replies-state.service';

@Component({
  selector: 'app-course-details',
  imports: [CommonModule, RouterLink, ArabicNumberPipe, CourseFeedbackComponent],
  providers: [CourseDetailsStateService, CourseFeedbackStateService, ReviewRepliesStateService],
  templateUrl: './course-details.component.html',
  styleUrls: ['./course-parts.scss', './course-details.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseDetailsComponent implements OnInit, OnDestroy {
  @ViewChild('playerHost') private playerHost?: ElementRef<HTMLElement>;

  private readonly route = inject(ActivatedRoute);
  private readonly learningApi = inject(LearningApiService);
  private readonly youtube = inject(YoutubePlayerService);
  private readonly state = inject(CourseDetailsStateService);
  readonly courseId = Number(this.route.snapshot.paramMap.get('courseId'));
  private player?: YoutubePlayerHandle;
  private progressTimer?: number;
  private destroyed = false;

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
  readonly playerError = signal('');
  readonly isFiqhCourse = computed(() => {
    const categoryName = this.course()?.category?.name?.trim();
    return categoryName === 'الفقه' || categoryName === 'الفقه الإسلامي';
  });

  readonly formatDuration = formatDuration;

  ngOnInit(): void {
    this.state.open(this.courseId, () => requestAnimationFrame(() => this.initializePlayer()));
  }

  ngOnDestroy(): void {
    this.flushProgress();
    this.destroyed = true;
    this.stopTracking();
    this.player?.destroy();
  }

  @HostListener('window:pagehide')
  handlePageHide(): void {
    this.flushProgress();
  }

  selectVideo(index: number): void {
    const video = this.course()?.videos[index];
    if (!video || index === this.activeIndex() || this.isVideoLocked(index)) return;

    this.flushProgress();
    this.stopTracking();
    this.activeIndex.set(index);
    this.playerError.set('');
    const videoId = extractYoutubeVideoId(video.videoUrl);
    if (!videoId) {
      this.playerError.set('تعذر تحميل الفيديو');
      return;
    }

    if (this.player) {
      this.player.loadVideoById(videoId, timeSpanToSeconds(video.watchedDuration));
    } else {
      this.initializePlayer();
    }
  }

  retryPlayer(): void {
    this.playerError.set('');
    this.player?.destroy();
    this.player = undefined;
    this.initializePlayer();
  }

  retryCourse(): void {
    this.state.load();
  }

  isVideoLocked(index: number): boolean {
    const videos = this.course()?.videos ?? [];
    return index > 0 && videos.slice(0, index).some((video) => !video.isCompleted);
  }

  enroll(): void {
    this.state.enroll();
  }

  private initializePlayer(): void {
    if (this.destroyed || this.player || !this.playerHost || this.isEnrolled() !== true) return;
    const video = this.activeVideo();
    const videoId = video ? extractYoutubeVideoId(video.videoUrl) : null;
    if (!videoId) {
      if (video) this.playerError.set('تعذر تحميل الفيديو');
      return;
    }

    this.youtube
      .createPlayer(this.playerHost.nativeElement, videoId, {
        onReady: ({ target }) => {
          this.player = target;
          const watchedSeconds = timeSpanToSeconds(this.activeVideo()?.watchedDuration);
          if (watchedSeconds > 0) target.loadVideoById(videoId, watchedSeconds);
        },
        onStateChange: ({ data, target }) => {
          this.player = target;
          if (data === YOUTUBE_PLAYER_STATE.playing) this.startTracking();
          if (data === YOUTUBE_PLAYER_STATE.paused || data === YOUTUBE_PLAYER_STATE.ended) {
            this.stopTracking();
            this.flushProgress();
          }
        },
        onError: () => {
          this.stopTracking();
          this.playerError.set('تعذر تحميل الفيديو');
        },
      })
      .catch(() => this.playerError.set('تعذر تحميل الفيديو'));
  }

  private startTracking(): void {
    if (this.progressTimer !== undefined) return;
    this.progressTimer = window.setInterval(() => this.flushProgress(), 5_000);
  }

  private stopTracking(): void {
    if (this.progressTimer === undefined) return;
    window.clearInterval(this.progressTimer);
    this.progressTimer = undefined;
  }

  private flushProgress(): void {
    const player = this.player;
    const video = this.activeVideo();
    if (!player || !video) return;

    const duration = player.getDuration() || timeSpanToSeconds(video.videoDuration);
    const watchedSeconds = Math.min(
      Math.max(0, Math.floor(player.getCurrentTime())),
      Math.floor(duration),
    );
    if (watchedSeconds <= 0) return;

    this.learningApi.updateProgress(video.id, watchedSeconds).subscribe({
      next: (response) => {
        this.trackingMessage.set('تم حفظ تقدمك');
        if (response.data.isCompleted) {
          this.state.markVideoCompleted(video.id);
          this.state.refreshProgress();
        }
      },
      error: () => this.trackingMessage.set('تعذر حفظ التقدم الآن'),
    });
  }
}
