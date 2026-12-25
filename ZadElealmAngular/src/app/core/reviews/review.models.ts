export interface CourseReviewDto {
  id: number;
  text: string;
  courseId: number;
  createdAt: string;
  appUserId: string;
  displayName: string;
  imageUrl: string;
  hasReplies: boolean;
  repliesCount: number;
  likesCount: number;
  isOwnedByCurrentUser: boolean;
  isLikedByCurrentUser: boolean;
}

export interface CourseReplyDto {
  id: number;
  text: string;
  appUserId: string;
  displayName: string;
  userImage: string;
  createdAt: string;
  replyLikesCount: number;
  isOwnedByCurrentUser: boolean;
  isLikedByCurrentUser: boolean;
}
