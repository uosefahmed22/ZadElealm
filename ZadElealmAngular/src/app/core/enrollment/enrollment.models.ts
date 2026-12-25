import { CourseDto } from '../catalog/catalog.models';
import { CourseProgressDto } from '../learning/learning.models';

export interface EnrolledCoursesData {
  courses: CourseDto[];
  progress: CourseProgressDto[];
  allEnrolledCourses: number;
}
