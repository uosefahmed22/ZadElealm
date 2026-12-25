import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';

import type { Mock } from 'vitest';

import { appEnvironment } from '../../core/config/app-environment';
import {
  YOUTUBE_PLAYER_STATE,
  YoutubePlayerHandle,
  YoutubePlayerService,
} from '../../core/learning/youtube-player.service';
import { CourseDetailsComponent } from './course-details.component';

/**
 * Drives the page only through its DOM, the player callbacks and real HTTP requests,
 * so these guarantees hold no matter how the page is split internally.
 */
describe('Course details page behavior', () => {
  const api = appEnvironment.apiBaseUrl;
  let http: HttpTestingController;
  let fixture: ComponentFixture<CourseDetailsComponent>;
  let player: { [K in keyof YoutubePlayerHandle]: Mock<YoutubePlayerHandle[K]> };
  let playerEvents: {
    onReady(event: { target: YoutubePlayerHandle }): void;
    onStateChange(event: { data: number; target: YoutubePlayerHandle }): void;
    onError(): void;
  };
  let currentTime: number;

  beforeEach(async () => {
    currentTime = 0;
    player = {
      destroy: vi.fn(),
      getCurrentTime: vi.fn(() => currentTime),
      getDuration: vi.fn(() => 100),
      loadVideoById: vi.fn(),
      pauseVideo: vi.fn(),
    };
    await TestBed.configureTestingModule({
      imports: [CourseDetailsComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ courseId: 10 }) } },
        },
        {
          provide: YoutubePlayerService,
          useValue: {
            createPlayer: vi.fn((_element, _videoId, events) => {
              playerEvents = events;
              events.onReady({ target: player });
              return Promise.resolve(player);
            }),
          },
        },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CourseDetailsComponent);
    fixture.detectChanges();
  });

  afterEach(() => vi.useRealTimers());

  async function openCourse(course: object = {}): Promise<void> {
    http
      .expectOne(`${api}/Course/10`)
      .flush({ statusCode: 200, data: { ...details(), ...course } });
    http.expectOne(`${api}/VideoProgress/course/10`).flush(progress());
    http.expectOne(`${api}/Rating/can-rate/10`).flush({ statusCode: 200, data: true });
    await renderPlayer();
  }

  async function renderPlayer(): Promise<void> {
    fixture.detectChanges();
    for (let frame = 0; frame < 3; frame += 1) {
      await new Promise<void>((resolve) => requestAnimationFrame(() => resolve()));
    }
    fixture.detectChanges();
  }

  function setPlayerState(data: number): void {
    playerEvents.onStateChange({ data, target: player });
    fixture.detectChanges();
  }

  function progressSave(): TestRequest {
    return http.expectOne(`${api}/VideoProgress/update`);
  }

  function saved(isCompleted: boolean): object {
    return {
      statusCode: 200,
      data: { videoId: 3, courseId: 10, watchedDuration: 42, isCompleted },
    };
  }

  function element<T extends HTMLElement>(selector: string, index = 0): T {
    return fixture.nativeElement.querySelectorAll(selector)[index] as T;
  }

  function click(selector: string, index = 0): void {
    element<HTMLButtonElement>(selector, index).click();
    fixture.detectChanges();
  }

  function type(selector: string, value: string): void {
    const field = element<HTMLTextAreaElement>(selector);
    field.value = value;
    field.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  describe('saving the last watched position', () => {
    it('sends the last position while the page closes and never cancels that request', async () => {
      await openCourse();
      currentTime = 42;

      fixture.destroy();

      const save = progressSave();
      expect(save.request.body).toEqual({ videoId: 3, watchedSeconds: 42 });
      expect(save.cancelled).toBe(false);
      expect(() => save.flush(saved(true))).not.toThrow();
      http.verify();
    });

    it('reads the position before destroying the player', async () => {
      await openCourse();
      currentTime = 42;

      fixture.destroy();

      expect(player.destroy).toHaveBeenCalledOnce();
      expect(player.getCurrentTime.mock.invocationCallOrder[0]).toBeLessThan(
        player.destroy.mock.invocationCallOrder[0],
      );
      progressSave();
    });

    it('stops the periodic saving once the page is closed', async () => {
      await openCourse();
      vi.useFakeTimers();
      currentTime = 42;
      setPlayerState(YOUTUBE_PLAYER_STATE.playing);

      fixture.destroy();
      progressSave();
      vi.advanceTimersByTime(20_000);

      http.expectNone(`${api}/VideoProgress/update`);
    });

    it('saves when the browser hides the page, without stopping the player', async () => {
      await openCourse();
      currentTime = 17;

      window.dispatchEvent(new Event('pagehide'));

      expect(progressSave().request.body).toEqual({ videoId: 3, watchedSeconds: 17 });
      expect(player.destroy).not.toHaveBeenCalled();
    });

    it('sends nothing on close when the lesson was never watched', async () => {
      await openCourse();

      fixture.destroy();

      http.expectNone(`${api}/VideoProgress/update`);
      expect(player.destroy).toHaveBeenCalledOnce();
    });

    it('saves every five seconds while playing, then once more on pause', async () => {
      await openCourse();
      vi.useFakeTimers();
      setPlayerState(YOUTUBE_PLAYER_STATE.playing);
      setPlayerState(YOUTUBE_PLAYER_STATE.playing);

      currentTime = 5;
      vi.advanceTimersByTime(5_000);
      expect(progressSave().request.body).toEqual({ videoId: 3, watchedSeconds: 5 });

      currentTime = 7;
      setPlayerState(YOUTUBE_PLAYER_STATE.paused);
      expect(progressSave().request.body).toEqual({ videoId: 3, watchedSeconds: 7 });

      vi.advanceTimersByTime(20_000);
      http.expectNone(`${api}/VideoProgress/update`);
    });

    it('saves the current lesson before switching to another one', async () => {
      await openCourse();
      currentTime = 42;

      click('.lesson-list button', 0);

      expect(progressSave().request.body).toEqual({ videoId: 3, watchedSeconds: 42 });
      expect(player.getCurrentTime.mock.invocationCallOrder[0]).toBeLessThan(
        player.loadVideoById.mock.invocationCallOrder[0],
      );
      expect(player.loadVideoById).toHaveBeenCalledWith('video001', 85);
      expect(element('#lesson-title').textContent).toContain('الدرس 1');
    });

    it('unlocks the next lesson at once, then trusts the refreshed server progress', async () => {
      await openCourse();
      expect(element<HTMLButtonElement>('.lesson-list button', 3).disabled).toBe(true);
      currentTime = 90;
      setPlayerState(YOUTUBE_PLAYER_STATE.ended);

      progressSave().flush(saved(true));
      fixture.detectChanges();
      expect(element<HTMLButtonElement>('.lesson-list button', 3).disabled).toBe(false);
      expect(element('.progress-copy').textContent).toContain('٦٠');
      expect(element('.active-lesson-copy small').textContent).toBe('تم حفظ تقدمك');

      http
        .expectOne(`${api}/VideoProgress/course/10`)
        .flush({ ...progress(), overallProgress: 61, completedVideos: 3 });
      fixture.detectChanges();
      expect(element('.progress-copy').textContent).toContain('٦١');
    });
  });

  describe('leaving the page mid-request', () => {
    it('cancels page loading', () => {
      const course = http.expectOne(`${api}/Course/10`);
      fixture.destroy();
      expect(course.cancelled).toBe(true);
    });

    it('keeps an enrollment that was already sent', async () => {
      await openCourse({ isEnrolled: false });
      click('.course-progress-card button');
      const enrollment = http.expectOne(`${api}/Enrollment/10`);

      fixture.destroy();

      expect(enrollment.cancelled).toBe(false);
    });
  });

  it('shows a retryable player error', async () => {
    await openCourse();
    playerEvents.onError();
    fixture.detectChanges();
    expect(element('.player-error').textContent).toContain('تعذر تحميل الفيديو');

    click('.player-error button');

    expect(player.destroy).toHaveBeenCalledOnce();
    expect(TestBed.inject(YoutubePlayerService).createPlayer).toHaveBeenCalledTimes(2);
    expect(element('.player-error')).toBeUndefined();
  });

  it('reloads the course and starts the player after enrolling', async () => {
    await openCourse({ isEnrolled: false });
    expect(TestBed.inject(YoutubePlayerService).createPlayer).not.toHaveBeenCalled();

    click('.course-progress-card button');
    expect(element('.course-progress-card button').textContent).toContain('جارٍ التسجيل');
    http.expectOne(`${api}/Enrollment/10`).flush({ statusCode: 200 });
    fixture.detectChanges();
    expect(element('.details-skeleton')).toBeDefined();
    await openCourse();

    expect(TestBed.inject(YoutubePlayerService).createPlayer).toHaveBeenCalledOnce();
    expect(element('.active-lesson-copy small').textContent).toBe('تم تسجيلك في الدورة');
  });

  it('refreshes only the rating and reviews, keeping lessons completed in this visit', async () => {
    await openCourse();
    currentTime = 90;
    setPlayerState(YOUTUBE_PLAYER_STATE.ended);
    progressSave().flush(saved(true));
    http.expectOne(`${api}/VideoProgress/course/10`).flush(progress());
    fixture.detectChanges();

    click('.review-actions button');
    http.expectOne(`${api}/Review/16/like`).flush({ statusCode: 200 });
    http.expectOne(`${api}/Course/10`).flush({
      statusCode: 200,
      data: {
        ...details(),
        name: 'اسم آخر',
        rating: 3,
        review: [{ ...review(16), likesCount: 9 }],
      },
    });
    fixture.detectChanges();

    expect(element('.review-actions button').textContent).toContain('٩');
    expect(element('.rating-summary').textContent).toContain('٣');
    expect(element('h1').textContent).toBe('أساسيات التجويد');
    expect(element<HTMLButtonElement>('.lesson-list button', 3).disabled).toBe(false);
  });

  it('keeps the saved message and warns when the list cannot be refreshed', async () => {
    await openCourse();
    click('.star-picker button', 3);
    click('.star-picker + button');
    const rating = http.expectOne(`${api}/Rating`);
    expect(rating.request.body).toEqual({ courseId: 10, value: 4 });
    rating.flush({ statusCode: 200 });
    fixture.detectChanges();
    expect(element('.feedback-message').textContent).toBe('تم حفظ تقييمك.');
    expect(element('.feedback-form-card').textContent).toContain('سبق أن قيّمت هذه الدورة');

    http.expectOne(`${api}/Course/10`).flush(null, { status: 500, statusText: 'error' });
    fixture.detectChanges();
    expect(element('.feedback-message').textContent).toBe('تم الحفظ، لكن تعذر تحديث القائمة الآن.');
  });

  it('publishes a trimmed review and clears the form', async () => {
    await openCourse();
    type('#course-review', '  دورة نافعة وشرحها واضح  ');
    click('form.feedback-form-card button');

    const request = http.expectOne(`${api}/Review`);
    expect(request.request.body).toEqual({ courseId: 10, reviewText: 'دورة نافعة وشرحها واضح' });
    expect(element('form.feedback-form-card button').textContent).toContain('جارٍ النشر');
    request.flush({ statusCode: 200 });
    http.expectOne(`${api}/Course/10`).flush({ statusCode: 200, data: details() });
    fixture.detectChanges();

    expect(element<HTMLTextAreaElement>('#course-review').value).toBe('');
    expect(element('.feedback-message').textContent).toBe('تم نشر مراجعتك.');
  });

  it('keeps a reply draft when the replies are collapsed and reopened', async () => {
    await openCourse();
    click('.review-actions button', 1);
    http.expectOne(`${api}/Reply/review/16`).flush({ statusCode: 200, data: [] });
    fixture.detectChanges();
    type('.reply-composer textarea', 'مسودة رد');

    click('.review-actions button', 1);
    expect(element('.replies-panel')).toBeUndefined();
    click('.review-actions button', 1);
    http.expectOne(`${api}/Reply/review/16`).flush({ statusCode: 200, data: [] });
    fixture.detectChanges();

    expect(element<HTMLTextAreaElement>('.reply-composer textarea').value).toBe('مسودة رد');
  });

  it('blocks a second reply action while one is pending and shows the server error', async () => {
    await openCourse();
    click('.review-actions button', 1);
    http.expectOne(`${api}/Reply/review/16`).flush({ statusCode: 200, data: [] });
    fixture.detectChanges();
    type('.reply-composer textarea', 'رد مفيد');

    click('.reply-composer button');
    click('.reply-composer button');
    http
      .expectOne(`${api}/Reply/review/16`)
      .flush({ statusCode: 400, message: 'غير مسموح' }, { status: 400, statusText: 'bad' });
    fixture.detectChanges();

    expect(element('.feedback-message').textContent).toBe('غير مسموح');
    expect(element<HTMLTextAreaElement>('.reply-composer textarea').value).toBe('رد مفيد');
  });
});

function details() {
  return {
    name: 'أساسيات التجويد',
    description: 'شرح مبسط',
    author: 'الشيخ أحمد',
    rating: 4.8,
    courseLanguage: 'العربية',
    courseVideosCount: 5,
    imageUrl: 'course.jpg',
    createdAt: '2026-01-01',
    totalEnrolledStudents: 12,
    isEnrolled: true,
    category: { id: 1, name: 'القرآن', description: '', imageUrl: '' },
    videos: [1, 2, 3, 4, 5].map((id) => ({
      id,
      title: `الدرس ${id}`,
      description: 'وصف الدرس',
      videoUrl: `https://youtu.be/video00${id}`,
      thumbnailUrl: '',
      videoDuration: '00:01:40',
      isCompleted: id <= 2,
      watchedDuration: id <= 2 ? '00:01:25' : '00:00:00',
    })),
    review: [review(16)],
    quizzes: [],
  };
}

function review(id: number) {
  return {
    id,
    text: 'دورة نافعة',
    courseId: 10,
    createdAt: '2026-01-02',
    appUserId: 'student-2',
    displayName: 'سارة علي',
    imageUrl: '',
    hasReplies: false,
    repliesCount: 0,
    likesCount: 0,
    isOwnedByCurrentUser: false,
    isLikedByCurrentUser: false,
  };
}

function progress() {
  return {
    courseId: 10,
    videoProgress: 40,
    overallProgress: 40,
    completedVideos: 2,
    totalVideos: 5,
    remainingVideos: 3,
    isEligibleForQuiz: false,
  };
}
