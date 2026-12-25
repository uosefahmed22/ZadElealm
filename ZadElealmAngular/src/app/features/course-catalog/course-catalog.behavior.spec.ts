import { HttpParams, provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';

import { appEnvironment } from '../../core/config/app-environment';
import { CourseCatalogComponent } from './course-catalog.component';

/** Drives the page only through its DOM and real HTTP requests, independent of its internals. */
describe('Course catalog page behavior', () => {
  const api = appEnvironment.apiBaseUrl;
  let http: HttpTestingController;
  let fixture: ComponentFixture<CourseCatalogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CourseCatalogComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap({ categoryId: 3 }) } },
        },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(CourseCatalogComponent);
    fixture.detectChanges();
  });

  function catalogRequest(): TestRequest {
    return http.expectOne((request) => request.url === `${api}/Category/get-courses-by-category`);
  }

  function catalogPage(currentPage = 1) {
    return {
      statusCode: 200,
      data: [course(1), course(2)],
      metaData: {
        pageSize: 9,
        currentPage,
        totalMatchedItems: 30,
        nextPage: currentPage + 1,
        previousPage: currentPage > 1 ? currentPage - 1 : null,
        numberOfPages: 4,
      },
    };
  }

  function openCatalog(): HttpParams {
    http
      .expectOne(`${api}/Category`)
      .flush({ statusCode: 200, data: [{ id: 3, name: 'الفقه', description: '', imageUrl: '' }] });
    http
      .expectOne(`${api}/Favorite`)
      .flush({ statusCode: 200, data: { courses: [course(2)], allFavoriteCourses: 1 } });
    http.expectOne(`${api}/Enrollment`).flush({
      statusCode: 200,
      data: { courses: [course(2)], progress: [], allEnrolledCourses: 1 },
    });
    const request = catalogRequest();
    request.flush(catalogPage());
    fixture.detectChanges();
    return request.request.params;
  }

  function element<T extends HTMLElement>(selector: string, index = 0): T {
    return fixture.nativeElement.querySelectorAll(selector)[index] as T;
  }

  function click(selector: string, index = 0): void {
    element(selector, index).click();
    fixture.detectChanges();
  }

  function type(selector: string, value: string): void {
    const field = element<HTMLInputElement>(selector);
    field.value = value;
    field.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  it('opens on the category from the link and marks saved and enrolled courses', () => {
    const params = openCatalog();

    expect(params.get('categoryId')).toBe('3');
    expect(params.get('pageNumber')).toBe('1');
    expect(element('#catalog-title').textContent).toBe('الفقه');
    expect(element('.result-count').textContent).toBe('٣٠ دورة في الفقه');
    expect(element('.favorite-heart', 0).getAttribute('aria-pressed')).toBe('false');
    expect(element('.favorite-heart', 1).getAttribute('aria-pressed')).toBe('true');
    expect(element('.enroll-button', 1).textContent).toContain('مسجل بالفعل');
  });

  it('drops an outdated response when the filters change again', () => {
    openCatalog();
    type('#course-author', 'أحمد');
    element('form').dispatchEvent(new Event('submit'));
    const outdated = catalogRequest();

    type('#course-author', 'محمود');
    element('form').dispatchEvent(new Event('submit'));

    expect(outdated.cancelled).toBe(true);
    const latest = http.match((request) => request.url.endsWith('get-courses-by-category')).at(-1);
    expect(latest?.request.params.get('author')).toBe('محمود');
  });

  it('keeps the category when the filters are reset', () => {
    openCatalog();
    type('#course-author', 'أحمد');

    click('.filter-actions button[type="button"]');

    const { params } = catalogRequest().request;
    expect(params.get('categoryId')).toBe('3');
    expect(params.has('author')).toBe(false);
  });

  it('moves between pages and marks the current one', () => {
    openCatalog();
    click('.pagination button', 2);

    const request = catalogRequest();
    expect(request.request.params.get('pageNumber')).toBe('2');
    request.flush(catalogPage(2));
    fixture.detectChanges();

    expect(element('.pagination [aria-current="page"]').textContent?.trim()).toBe('٢');
  });

  it('locks only the pressed card while saving and reports the failure', () => {
    openCatalog();
    click('.favorite-heart', 0);
    click('.enroll-button', 0);

    expect(element<HTMLButtonElement>('.favorite-heart', 0).disabled).toBe(true);
    expect(element<HTMLButtonElement>('.favorite-heart', 1).disabled).toBe(false);
    expect(element('.enroll-button', 0).textContent).toContain('جارٍ التسجيل…');

    http
      .expectOne(`${api}/Favorite/1`)
      .flush({ message: 'تعذر الحفظ' }, { status: 400, statusText: 'bad' });
    http.expectOne(`${api}/Enrollment/1`).flush({ statusCode: 200 });
    fixture.detectChanges();

    expect(element('.favorite-message').textContent).toBe('تعذر الحفظ');
    expect(element('.favorite-heart', 0).getAttribute('aria-pressed')).toBe('false');
    expect(element('.enrollment-message').textContent).toBe('تم تسجيلك في الدورة 1 بنجاح.');
  });

  it('stays usable when the categories, favorites and enrollments fail', () => {
    for (const path of ['Category', 'Favorite', 'Enrollment']) {
      http.expectOne(`${api}/${path}`).flush(null, { status: 500, statusText: 'error' });
    }
    catalogRequest().flush(catalogPage());
    fixture.detectChanges();

    expect(element('.inline-warning').textContent).toContain('تعذر تحميل التصنيفات');
    expect(element('.favorite-message').textContent).toContain('تعذر تحديد الدورات المفضلة');
    expect(element('.enrollment-message').textContent).toContain('تعذر تحديد الدورات المسجل بها');
    expect(fixture.nativeElement.querySelectorAll('.course-tile')).toHaveLength(2);
  });
});

function course(id: number) {
  return {
    id,
    name: `الدورة ${id}`,
    description: 'وصف',
    author: 'أحمد',
    courseLanguage: 'العربية',
    courseVideosCount: 3,
    rating: 4,
    imageUrl: null,
    category: null,
    createdAt: '2026-01-01',
  };
}
