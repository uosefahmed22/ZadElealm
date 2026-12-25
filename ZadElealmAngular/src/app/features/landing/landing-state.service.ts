import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { CatalogApiService } from '../../core/catalog/catalog-api.service';
import { CategoryDto, CourseDto } from '../../core/catalog/catalog.models';
import { LoadState } from '../../core/requests/load-state';

export type CourseRegionState = 'loading' | 'success' | 'empty' | 'error';

/** The latest courses and the categories shown to visitors. */
@Injectable()
export class LandingStateService {
  private readonly catalogApi = inject(CatalogApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly loading = new LoadState();

  readonly courses = signal<readonly CourseDto[]>([]);
  readonly categories = signal<readonly CategoryDto[]>([]);
  readonly featuredCourse = computed(() => this.courses()[0] ?? null);
  readonly courseRegionState = computed<CourseRegionState>(() => {
    if (this.loading.isLoading()) return 'loading';
    if (this.loading.errorMessage()) return 'error';
    return this.courses().length > 0 ? 'success' : 'empty';
  });

  loadCourses(): void {
    const request = this.catalogApi.getCourses({
      categoryId: 0,
      search: '',
      author: '',
      language: '',
      minRating: 0,
      sortBy: 'date',
      sortDirection: 'desc',
      pageNumber: 1,
      pageSize: 3,
    });
    this.loading.run(request, (response) => this.courses.set(response.data.slice(0, 3)));
  }

  loadCategories(): void {
    this.catalogApi
      .getCategories()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (response) => this.categories.set(response.data.slice(0, 5)),
        error: () => this.categories.set([]),
      });
  }
}
