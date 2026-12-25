import { CourseDto } from '../catalog/catalog.models';
import { CourseProgressDto } from '../learning/learning.models';

export interface EnrolledCoursesData {
  courses: CourseDto[];
  progress: CourseProgressDto[];
  allEnrolledCourses: number;
}

export interface EnrolledCourse {
  course: CourseDto;
  progress: CourseProgressDto | null;
}

export function toEnrolledCourses(data: EnrolledCoursesData): EnrolledCourse[] {
  const progressByCourse = new Map((data.progress ?? []).map((item) => [item.courseId, item]));
  return data.courses.map((course) => ({
    course,
    progress: progressByCourse.get(course.id) ?? null,
  }));
}
