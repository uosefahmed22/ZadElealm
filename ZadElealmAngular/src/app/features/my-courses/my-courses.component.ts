import { CommonModule } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CourseDto } from '../../core/catalog/catalog.models';
import { EnrolledCourse } from '../../core/enrollment/enrollment.models';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import { MyCoursesStateService } from './my-courses-state.service';

@Component({
  selector: 'app-my-courses',
  imports: [CommonModule, RouterLink, ArabicNumberPipe],
  providers: [MyCoursesStateService],
  templateUrl: './my-courses.component.html',
  styleUrl: './my-courses.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyCoursesComponent implements OnInit {
  private readonly state = inject(MyCoursesStateService);

  readonly courses = this.state.courses;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly statusMessage = this.state.statusMessage;
  readonly confirmingCourseId = this.state.confirmingCourseId;
  readonly unenrollingIds = this.state.unenrollment.pendingKeys;
  readonly restoringIds = this.state.restoration.pendingKeys;
  readonly undoItem = this.state.undoItem;
  readonly undoSeconds = this.state.undoSeconds;

  ngOnInit(): void {
    this.state.load();
  }

  retry(): void {
    this.state.load();
  }

  requestUnenroll(courseId: number): void {
    this.state.requestUnenroll(courseId);
  }

  cancelUnenroll(): void {
    this.state.cancelUnenroll();
  }

  confirmUnenroll(item: EnrolledCourse): void {
    this.state.confirmUnenroll(item);
  }

  undoUnenroll(): void {
    this.state.undoUnenroll();
  }

  courseCategoryName(course: CourseDto): string {
    return course.category?.name || 'دورة تعليمية';
  }
}
