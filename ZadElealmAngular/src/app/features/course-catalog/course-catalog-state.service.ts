import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder } from '@angular/forms';
import { Subscription, debounceTime, distinctUntilChanged, tap } from 'rxjs';

import { CatalogApiService } from '../../core/catalog/catalog-api.service';
import {
  CategoryDto,
  CourseCatalogFilters,
  CourseDto,
  PaginationMetadata,
} from '../../core/catalog/catalog.models';
import { LoadState } from '../../core/requests/load-state';

const pageSize = 9;
const searchDelayMs = 300;

/** The course list of the catalog: filters, pages and results. */
@Injectable()
export class CourseCatalogStateService {
  private readonly formBuilder = inject(FormBuilder);
  private readonly catalogApi = inject(CatalogApiService);
  private readonly destroyRef = inject(DestroyRef);
  private coursesRequest?: Subscription;

  readonly loading = new LoadState();
  readonly categories = signal<CategoryDto[]>([]);
  readonly categoriesError = signal('');
  readonly courses = signal<CourseDto[]>([]);
  readonly metadata = signal<PaginationMetadata | null>(null);
  readonly pageNumber = signal(1);

  readonly filterForm = this.formBuilder.nonNullable.group({
    search: '',
    categoryId: 0,
    author: '',
    language: '',
    minRating: 0,
    sort: 'date-desc',
  });

  readonly selectedCategory = computed(() => {
    const categoryId = this.filterForm.controls.categoryId.value;
    return this.categories().find((category) => category.id === categoryId) ?? null;
  });

  readonly visiblePages = computed(() => {
    const metadata = this.metadata();
    if (!metadata || metadata.numberOfPages <= 1) {
      return [];
    }

    const start = Math.max(1, metadata.currentPage - 2);
    const end = Math.min(metadata.numberOfPages, metadata.currentPage + 2);
    return Array.from({ length: end - start + 1 }, (_, index) => start + index);
  });

  selectCategory(categoryId: number): void {
    this.filterForm.patchValue({ categoryId, sort: 'date-desc' }, { emitEvent: false });
  }

  loadCategories(): void {
    this.catalogApi
      .getCategories()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => this.categories.set(response.data),
        error: () =>
          this.categoriesError.set('تعذر تحميل التصنيفات، وما زال بإمكانك تصفح الدورات.'),
      });
  }

  /** Replaces a request that is still running, so an older answer never overwrites a newer one. */
  loadCourses(): void {
    this.coursesRequest?.unsubscribe();
    const request = this.catalogApi.getCourses(this.buildFilters()).pipe(
      tap({
        error: () => {
          this.courses.set([]);
          this.metadata.set(null);
        },
      }),
    );
    this.coursesRequest = this.loading.run(request, (response) => {
      this.courses.set(response.data);
      this.metadata.set(response.metaData);
      this.pageNumber.set(response.metaData.currentPage);
    });
  }

  searchWhileTyping(): void {
    this.filterForm.controls.search.valueChanges
      .pipe(
        debounceTime(searchDelayMs),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.applyFilters());
  }

  applyFilters(): void {
    this.pageNumber.set(1);
    this.loadCourses();
  }

  resetFilters(): void {
    const categoryId = this.filterForm.controls.categoryId.value;
    this.filterForm.reset({
      search: '',
      categoryId,
      author: '',
      language: '',
      minRating: 0,
      sort: 'date-desc',
    });
    this.applyFilters();
  }

  changePage(page: number): void {
    const totalPages = this.metadata()?.numberOfPages ?? 1;
    if (page < 1 || page > totalPages || page === this.pageNumber()) {
      return;
    }

    this.pageNumber.set(page);
    this.loadCourses();
  }

  private buildFilters(): CourseCatalogFilters {
    const form = this.filterForm.getRawValue();
    const [sortBy, sortDirection] = form.sort.split('-') as [
      CourseCatalogFilters['sortBy'],
      CourseCatalogFilters['sortDirection'],
    ];

    return {
      categoryId: form.categoryId,
      search: form.search.trim(),
      author: form.author.trim(),
      language: form.language,
      minRating: form.minRating,
      sortBy,
      sortDirection,
      pageNumber: this.pageNumber(),
      pageSize,
    };
  }
}
