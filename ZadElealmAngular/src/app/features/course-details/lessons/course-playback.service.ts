import { Injectable, OnDestroy, inject, signal } from '@angular/core';

import { LearningApiService } from '../../../core/learning/learning-api.service';
import { isLessonLocked, timeSpanToSeconds } from '../../../core/learning/learning.models';
import {
  YOUTUBE_PLAYER_STATE,
  YoutubePlayerHandle,
  YoutubePlayerService,
  extractYoutubeVideoId,
} from '../../../core/learning/youtube-player.service';
import { CourseDetailsStateService } from '../course-details-state.service';

const progressSaveIntervalMs = 5_000;

/** Runs the YouTube player of the active lesson and saves how far the student has watched. */
@Injectable()
export class CoursePlaybackService implements OnDestroy {
  private readonly courseState = inject(CourseDetailsStateService);
  private readonly learningApi = inject(LearningApiService);
  private readonly youtube = inject(YoutubePlayerService);
  private playerHost?: HTMLElement;
  /** Set once the player is ready; before that it cannot be asked for the time. */
  private player?: YoutubePlayerHandle;
  /** Every player on the page, ready or not, so none is left behind. */
  private readonly openPlayers = new Set<YoutubePlayerHandle>();
  /** A player was asked for and has not reported in yet. A second one would fight it for the same place. */
  private isOpening = false;
  private progressTimer?: number;
  private destroyed = false;

  readonly playerError = signal('');

  /** The order matters: read the last position while the player still exists, then close it. */
  ngOnDestroy(): void {
    this.flushProgress();
    this.destroyed = true;
    this.stopTracking();
    this.closePlayers();
  }

  attachHost(host: HTMLElement): void {
    this.playerHost = host;
  }

  detachHost(): void {
    this.playerHost = undefined;
  }

  /** Waits one frame, so the loaded course has been drawn with a place for the player. */
  startAfterRender(): void {
    requestAnimationFrame(() => this.initializePlayer());
  }

  selectVideo(index: number): void {
    const videos = this.courseState.course()?.videos ?? [];
    const video = videos[index];
    if (!video || index === this.courseState.activeIndex() || isLessonLocked(videos, index)) return;

    this.flushProgress();
    this.stopTracking();
    this.courseState.activeIndex.set(index);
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

  retry(): void {
    this.playerError.set('');
    this.closePlayers();
    this.initializePlayer();
  }

  /**
   * Deliberately not tied to the page lifetime: it also runs while the page is closing, and that
   * last request must not be cancelled.
   */
  flushProgress(): void {
    const player = this.player;
    const video = this.courseState.activeVideo();
    if (!player || !video) return;

    const duration = player.getDuration() || timeSpanToSeconds(video.videoDuration);
    const watchedSeconds = Math.min(
      Math.max(0, Math.floor(player.getCurrentTime())),
      Math.floor(duration),
    );
    if (watchedSeconds <= 0) return;

    this.learningApi.updateProgress(video.id, watchedSeconds).subscribe({
      next: (response) => {
        this.courseState.trackingMessage.set('تم حفظ تقدمك');
        if (response.data.isCompleted) {
          this.courseState.markVideoCompleted(video.id);
          this.courseState.refreshProgress();
        }
      },
      error: () => this.courseState.trackingMessage.set('تعذر حفظ التقدم الآن'),
    });
  }

  private initializePlayer(): void {
    if (
      this.destroyed ||
      this.player ||
      this.isOpening ||
      !this.playerHost ||
      this.courseState.isEnrolled() !== true
    ) {
      return;
    }
    const video = this.courseState.activeVideo();
    const videoId = video ? extractYoutubeVideoId(video.videoUrl) : null;
    if (!videoId) {
      if (video) this.playerError.set('تعذر تحميل الفيديو');
      return;
    }

    this.isOpening = true;
    this.youtube
      .createPlayer(this.playerHost, videoId, {
        onReady: ({ target }) => {
          if (this.destroyed) return;
          this.isOpening = false;
          this.player = target;
          // The student may have picked another lesson while this one was loading.
          const current = this.courseState.activeVideo();
          const currentId = (current && extractYoutubeVideoId(current.videoUrl)) || videoId;
          const watchedSeconds = timeSpanToSeconds(current?.watchedDuration);
          if (watchedSeconds > 0 || currentId !== videoId)
            target.loadVideoById(currentId, watchedSeconds);
        },
        onStateChange: ({ data, target }) => {
          if (this.destroyed) return;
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
      .then((player) => {
        if (this.destroyed) player.destroy();
        else this.openPlayers.add(player);
      })
      .catch(() => {
        this.isOpening = false;
        this.playerError.set('تعذر تحميل الفيديو');
      });
  }

  private closePlayers(): void {
    this.openPlayers.forEach((player) => player.destroy());
    this.openPlayers.clear();
    this.isOpening = false;
    this.player = undefined;
  }

  private startTracking(): void {
    if (this.progressTimer !== undefined) return;
    this.progressTimer = window.setInterval(() => this.flushProgress(), progressSaveIntervalMs);
  }

  private stopTracking(): void {
    if (this.progressTimer === undefined) return;
    window.clearInterval(this.progressTimer);
    this.progressTimer = undefined;
  }
}
