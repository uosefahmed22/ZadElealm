import { WritableSignal, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { LearningApiService } from '../../../core/learning/learning-api.service';
import {
  YOUTUBE_PLAYER_STATE,
  YoutubePlayerHandle,
  YoutubePlayerService,
} from '../../../core/learning/youtube-player.service';
import { CourseDetailsStateService } from '../course-details-state.service';
import { CoursePlaybackService } from './course-playback.service';

type PlayerEvents = Parameters<YoutubePlayerService['createPlayer']>[2];

/** YouTube loads in two steps after the page asks for it: the player exists, then it is ready. */
describe('CoursePlaybackService when the student leaves before the player is ready', () => {
  let player: YoutubePlayerHandle;
  let events: PlayerEvents;
  let playerExists: () => Promise<void>;
  let updateProgress: ReturnType<typeof vi.fn>;
  let lesson: WritableSignal<{
    id: number;
    videoUrl: string;
    videoDuration: string;
    watchedDuration: string;
  }>;

  beforeEach(async () => {
    player = {
      destroy: vi.fn(),
      // The real player has no such methods until it is ready.
      getCurrentTime: vi.fn(() => {
        throw new TypeError('getCurrentTime is not a function');
      }),
      getDuration: vi.fn(() => 100),
      loadVideoById: vi.fn(),
      pauseVideo: vi.fn(),
    };
    updateProgress = vi.fn(() => of());
    lesson = signal({
      id: 3,
      videoUrl: 'https://youtu.be/video003',
      videoDuration: '00:01:40',
      watchedDuration: '00:00:30',
    });
    TestBed.configureTestingModule({
      providers: [
        CoursePlaybackService,
        { provide: LearningApiService, useValue: { updateProgress } },
        {
          provide: CourseDetailsStateService,
          useValue: { activeVideo: lesson, isEnrolled: signal(true) },
        },
        {
          provide: YoutubePlayerService,
          useValue: {
            createPlayer: (_host: HTMLElement, _videoId: string, playerEvents: PlayerEvents) => {
              events = playerEvents;
              return new Promise<YoutubePlayerHandle>((resolve) => {
                playerExists = async () => {
                  resolve(player);
                  await new Promise((done) => setTimeout(done));
                };
              });
            },
          },
        },
      ],
    });
    const playback = TestBed.inject(CoursePlaybackService);
    playback.attachHost(document.createElement('div'));
    playback.startAfterRender();
    await new Promise((resolve) => requestAnimationFrame(resolve));
  });

  afterEach(() => vi.useRealTimers());

  function leavePage(): void {
    TestBed.resetTestingModule();
  }

  it('plays the lesson chosen while the first one was still loading', async () => {
    lesson.set({
      ...lesson(),
      id: 4,
      videoUrl: 'https://youtu.be/video004',
      watchedDuration: '00:00:00',
    });
    await playerExists();

    player.getCurrentTime = () => 0;
    events.onReady({ target: player });

    expect(player.loadVideoById).toHaveBeenCalledWith('video004', 0);
  });

  it('destroys a player that is created after leaving', async () => {
    leavePage();

    await playerExists();

    expect(player.destroy).toHaveBeenCalledOnce();
  });

  it('destroys a player that exists but is not ready, without asking it for the time', async () => {
    await playerExists();

    leavePage();

    expect(player.destroy).toHaveBeenCalledOnce();
    expect(player.getCurrentTime).not.toHaveBeenCalled();
  });

  it('never plays or saves progress for a player that reports in after leaving', async () => {
    await playerExists();
    leavePage();
    vi.useFakeTimers();

    events.onReady({ target: player });
    events.onStateChange({ data: YOUTUBE_PLAYER_STATE.playing, target: player });
    vi.advanceTimersByTime(20_000);

    expect(player.loadVideoById).not.toHaveBeenCalled();
    expect(player.getCurrentTime).not.toHaveBeenCalled();
    expect(updateProgress).not.toHaveBeenCalled();
  });
});
