import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CategoryDto } from '../../core/catalog/catalog.models';
import { CourseCategoriesStateService } from './course-categories-state.service';

@Component({
  selector: 'app-course-categories',
  imports: [RouterLink],
  providers: [CourseCategoriesStateService],
  templateUrl: './course-categories.component.html',
  styleUrl: './course-categories.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CourseCategoriesComponent implements OnInit {
  private readonly state = inject(CourseCategoriesStateService);

  readonly categories = this.state.categories;
  readonly failedImageIds = signal<ReadonlySet<number>>(new Set());
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly skeletonCards = Array.from({ length: 6 });
  readonly fallbackImage = 'assets/brand/course-placeholder.svg';

  ngOnInit(): void {
    this.state.load();
  }

  retry(): void {
    this.state.load();
  }

  categoryImage(category: CategoryDto): string {
    if (!category.imageUrl || this.failedImageIds().has(category.id)) {
      return this.fallbackImage;
    }

    return category.imageUrl.replace(/^http:\/\//i, 'https://');
  }

  markImageFailed(categoryId: number): void {
    this.failedImageIds.update((ids) => new Set(ids).add(categoryId));
  }
}
