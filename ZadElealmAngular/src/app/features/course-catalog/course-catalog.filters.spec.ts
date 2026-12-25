import { Location } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { appEnvironment } from '../../core/config/app-environment';
import { CourseCatalogComponent } from './course-catalog.component';

@Component({ template: '' })
class CategoriesPage {}

/** Clearing the filters, driven through the DOM, the address bar and real HTTP requests. */
describe('Course catalog filters', () => {
  const api = appEnvironment.apiBaseUrl;
  let http: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'app/courses', pathMatch: 'full', component: CategoriesPage },
          { path: 'app/courses/catalog', component: CourseCatalogComponent },
        ]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create('/app/courses');
    await harness.navigateByUrl('/app/courses/catalog?categoryId=3');
    http
      .expectOne(`${api}/Category`)
      .flush({ statusCode: 200, data: [{ id: 3, name: 'الفقه', description: '', imageUrl: '' }] });
  });

  afterEach(() => vi.useRealTimers());

  function catalogRequests(): TestRequest[] {
    return http.match((request) => request.url === `${api}/Category/get-courses-by-category`);
  }

  function answerWithNoCourses(): void {
    const requests = catalogRequests();
    expect(requests).toHaveLength(1);
    requests[0].flush({
      statusCode: 200,
      data: [],
      metaData: {
        pageSize: 9,
        currentPage: 1,
        totalMatchedItems: 0,
        nextPage: null,
        previousPage: null,
        numberOfPages: 0,
      },
    });
    harness.detectChanges();
  }

  function element<T extends HTMLElement>(selector: string): T {
    return harness.routeNativeElement!.querySelector(selector) as T;
  }

  function search(text: string): void {
    const field = element<HTMLInputElement>('#course-search');
    field.value = text;
    field.dispatchEvent(new Event('input'));
  }

  function reset(): void {
    element('.filter-actions button[type="button"]').click();
  }

  describe('«عرض كل الدورات»', () => {
    async function showAll(): Promise<void> {
      element('.state-card a').click();
      await harness.fixture.whenStable();
      harness.detectChanges();
    }

    it('drops the category and every other filter, in the request and in the headings', async () => {
      answerWithNoCourses();
      const author = element<HTMLInputElement>('#course-author');
      author.value = 'أحمد';
      author.dispatchEvent(new Event('input'));
      expect(element('#catalog-title').textContent).toBe('الفقه');

      await showAll();

      const requests = catalogRequests();
      expect(requests).toHaveLength(1);
      expect(requests[0].request.params.get('categoryId')).toBe('0');
      expect(requests[0].request.params.has('author')).toBe(false);
      requests[0].flush(null, { status: 500, statusText: 'error' });
      harness.detectChanges();
      expect(element('#catalog-title').textContent).toBe('كل الدورات');
      expect(element('.result-count').textContent).toContain('في المكتبة');
      expect(element<HTMLInputElement>('#course-author').value).toBe('');
    });

    it('leaves no address behind that still names the dropped category', async () => {
      answerWithNoCourses();
      const location = TestBed.inject(Location);

      await showAll();
      expect(location.path()).toBe('/app/courses/catalog');

      location.back();
      await harness.fixture.whenStable();
      expect(location.path()).toBe('/app/courses');
    });
  });

  describe('«إعادة ضبط»', () => {
    beforeEach(() => {
      answerWithNoCourses();
      vi.useFakeTimers();
    });

    it('asks for the courses once', () => {
      search('تجويد');
      vi.advanceTimersByTime(300);
      answerWithNoCourses();

      reset();
      vi.advanceTimersByTime(1_000);

      const requests = catalogRequests();
      expect(requests).toHaveLength(1);
      expect(requests[0].request.params.has('search')).toBe(false);
    });

    it('asks once when pressed before the typed search was sent', () => {
      search('تجويد');
      vi.advanceTimersByTime(100);

      reset();
      vi.advanceTimersByTime(1_000);

      expect(catalogRequests()).toHaveLength(1);
    });

    it('still searches when the same word is typed again', () => {
      search('تجويد');
      vi.advanceTimersByTime(300);
      answerWithNoCourses();
      reset();
      vi.advanceTimersByTime(1_000);
      catalogRequests();

      search('تجويد');
      vi.advanceTimersByTime(300);

      const requests = catalogRequests();
      expect(requests).toHaveLength(1);
      expect(requests[0].request.params.get('search')).toBe('تجويد');
    });
  });
});
