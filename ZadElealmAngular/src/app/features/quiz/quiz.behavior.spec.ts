import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';

import { appEnvironment } from '../../core/config/app-environment';
import { QuizComponent } from './quiz.component';

/** Drives the page only through its DOM and real HTTP requests, independent of its internals. */
describe('Course quiz page behavior', () => {
  const quizUrl = `${appEnvironment.apiBaseUrl}/Quiz`;

  async function openQuiz() {
    await TestBed.configureTestingModule({
      imports: [QuizComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ courseId: 10, quizId: 7 }) } },
        },
      ],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(QuizComponent);
    fixture.detectChanges();
    http
      .expectOne((request) => request.url.startsWith(quizUrl))
      .flush({ statusCode: 200, data: quiz() });
    fixture.detectChanges();
    return { http, fixture, page: fixture.nativeElement as HTMLElement };
  }

  /** What the browser does on a submit click or Enter: reload the page unless it is prevented. */
  function submitForm(page: HTMLElement): Event {
    const event = new Event('submit', { bubbles: true, cancelable: true });
    page.querySelector('form')!.dispatchEvent(event);
    return event;
  }

  it('sends the answers from the form without reloading the page', async () => {
    const { http, fixture, page } = await openQuiz();
    page.querySelectorAll<HTMLInputElement>('input[type="radio"]').forEach((choice) => {
      choice.dispatchEvent(new Event('change'));
    });
    fixture.detectChanges();

    expect(submitForm(page).defaultPrevented).toBe(true);

    const request = http.expectOne((item) => item.method === 'POST');
    expect(request.request.body).toEqual({
      quizId: 7,
      studentAnswers: [
        { questionId: 1, choiceId: 11 },
        { questionId: 2, choiceId: 21 },
      ],
    });
    request.flush({
      statusCode: 200,
      data: {
        quizName: 'اختبار',
        score: 100,
        isCompleted: true,
        totalQuestions: 2,
        correctAnswers: 2,
      },
    });
    fixture.detectChanges();
    expect(page.textContent).toContain('اجتزت الاختبار بنجاح');
  });

  it('neither reloads nor sends while a question is unanswered', async () => {
    const { http, page } = await openQuiz();

    expect(submitForm(page).defaultPrevented).toBe(true);

    http.expectNone((item) => item.method === 'POST');
  });
});

function quiz() {
  return {
    id: 7,
    name: 'اختبار التجويد',
    description: 'اختبار ختامي',
    createdAt: '2026-01-01',
    course: { id: 10, name: 'التجويد' },
    questions: [
      { id: 1, text: 'السؤال الأول', quizId: 7, choices: [{ id: 11, text: 'اختيار' }] },
      { id: 2, text: 'السؤال الثاني', quizId: 7, choices: [{ id: 21, text: 'اختيار' }] },
    ],
  };
}
