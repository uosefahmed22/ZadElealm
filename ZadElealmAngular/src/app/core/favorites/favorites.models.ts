import { CourseDto } from '../catalog/catalog.models';

export interface FavoriteCoursesData {
  courses: CourseDto[];
  allFavoriteCourses: number;
}
