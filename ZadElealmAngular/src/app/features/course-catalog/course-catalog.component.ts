import { ChangeDetectionStrategy, Component, OnInit, computed, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';

import { CourseDto } from '../../core/catalog/catalog.models';
import { formatArabicNumber } from '../../core/i18n/arabic-number-format.util';
import { CourseCatalogStateService } from './course-catalog-state.service';
import { CatalogCourseTileComponent } from './parts/catalog-course-tile.component';
import { CatalogFiltersComponent } from './parts/catalog-filters.component';
import { CatalogPaginationComponent } from './parts/catalog-pagination.component';
import { StudentCoursesStateService } from './student-courses-state.service';

@Component({
  selector: 'app-course-catalog',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    CatalogFiltersComponent,
    CatalogCourseTileComponent,
    CatalogPaginationComponent,
  ],
  providers: [CourseCatalogStateService, StudentCoursesStateService],
  templateUrl: './course-catalog.component.html',
  styleUrls: ['./parts/catalog-button.scss', './course-catalog.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseCatalogComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly state = inject(CourseCatalogStateService);
  private readonly studentCourses = inject(StudentCoursesStateService);

  readonly filterForm = this.state.filterForm;
  readonly courses = this.state.courses;
  readonly metadata = this.state.metadata;
  readonly pageNumber = this.state.pageNumber;
  readonly visiblePages = this.state.visiblePages;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly categoriesError = this.state.categoriesError;
  readonly favoriteIds = this.studentCourses.favoriteIds;
  readonly pendingFavoriteIds = this.studentCourses.favoriteChange.pendingKeys;
  readonly favoriteMessage = this.studentCourses.favoriteMessage;
  readonly enrolledCourseIds = this.studentCourses.enrolledCourseIds;
  readonly pendingEnrollmentIds = this.studentCourses.enrollment.pendingKeys;
  readonly enrollmentMessage = this.studentCourses.enrollmentMessage;
  readonly skeletonCards = Array.from({ length: 6 });

  readonly catalogTitle = computed(() => this.state.selectedCategory()?.name ?? 'كل الدورات');
  readonly resultSummary = computed(() => {
    const total = this.metadata()?.totalMatchedItems ?? 0;
    if (this.isLoading()) {
      return 'جارٍ تحميل الدورات…';
    }
    const courseLabel = total === 1 ? 'دورة واحدة' : `${formatArabicNumber(total)} دورة`;
    return `${courseLabel} في ${this.state.selectedCategory()?.name ?? 'المكتبة'}`;
  });

  ngOnInit(): void {
    const routeCategoryId = Number(this.route.snapshot.queryParamMap.get('categoryId'));
    if (Number.isInteger(routeCategoryId) && routeCategoryId > 0) {
      this.state.selectCategory(routeCategoryId);
    }

    this.state.loadCategories();
    this.studentCourses.loadFavorites();
    this.studentCourses.loadEnrollments();
    this.state.loadCourses();
    this.state.searchWhileTyping();
  }

  applyFilters(): void {
    this.state.applyFilters();
  }

  resetFilters(): void {
    this.state.resetFilters();
  }

  showAllCourses(): void {
    this.state.showAllCourses();
  }

  changePage(page: number): void {
    this.state.changePage(page);
  }

  retry(): void {
    this.state.loadCourses();
  }

  toggleFavorite(course: CourseDto): void {
    this.studentCourses.toggleFavorite(course);
  }

  enroll(course: CourseDto): void {
    this.studentCourses.enroll(course);
  }
}
