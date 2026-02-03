import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Post {
  id: number;
  title: string;
  summary: string;
  content: string;
  imageUrl?: string;
  category: string;
  author: string;
  authorAvatarUrl?: string;
  viewCount: number;
  isPublished: boolean;
  isFeatured: boolean;
  tags?: string;
  status: string; // Pending, Approved, Rejected
  approvedBy?: number;
  approvedAt?: string;
  createdAt: string;
  publishedAt?: string;
  likeCount: number;
  commentCount: number;
  isLikedByCurrentUser: boolean;
}

export interface PostComment {
  id: number;
  postId: number;
  userId: number;
  userName: string;
  userAvatarUrl?: string;
  content: string;
  createdAt: string;
  updatedAt?: string;
  parentCommentId?: number;
  parentUserName?: string;
  replyCount: number;
  replies?: PostComment[];
}

export interface CreateCommentDto {
  content: string;
  parentCommentId?: number;
}

export interface LeaderboardUser {
  userId: number;
  fullName: string;
  membershipId?: string;
  avatarUrl?: string;
  points: number;
  likeCount: number;
  commentCount: number;
}

@Injectable({
  providedIn: 'root'
})
export class PostService {
  private http = inject(HttpClient);
  private apiUrl = 'http://localhost:5171/api/Posts';

  getPosts(category?: string, featured?: boolean, page: number = 1, pageSize: number = 10): Observable<Post[]> {
    let url = `${this.apiUrl}?page=${page}&pageSize=${pageSize}`;
    if (category) url += `&category=${category}`;
    if (featured !== undefined) url += `&featured=${featured}`;
    return this.http.get<Post[]>(url);
  }

  getPost(id: number): Observable<Post> {
    return this.http.get<Post>(`${this.apiUrl}/${id}`);
  }

  getCategories(): Observable<string[]> {
    return this.http.get<string[]>(`${this.apiUrl}/categories`);
  }

  likePost(postId: number): Observable<{ liked: boolean; likeCount: number }> {
    return this.http.post<{ liked: boolean; likeCount: number }>(`${this.apiUrl}/${postId}/like`, {});
  }

  getComments(postId: number): Observable<PostComment[]> {
    return this.http.get<PostComment[]>(`${this.apiUrl}/${postId}/comments`);
  }

  createComment(postId: number, content: string, parentCommentId?: number): Observable<PostComment> {
    const dto: CreateCommentDto = { content };
    if (parentCommentId) {
      dto.parentCommentId = parentCommentId;
    }
    return this.http.post<PostComment>(`${this.apiUrl}/${postId}/comments`, dto);
  }

  deleteComment(commentId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/comments/${commentId}`);
  }

  getLeaderboard(top: number = 10): Observable<LeaderboardUser[]> {
    return this.http.get<LeaderboardUser[]>(`${this.apiUrl}/leaderboard?top=${top}`);
  }

  createPost(dto: any): Observable<Post> {
    return this.http.post<Post>(this.apiUrl, dto);
  }

  // Admin methods
  getPostsByStatus(status?: string, page: number = 1, pageSize: number = 100): Observable<Post[]> {
    let url = `${this.apiUrl}?page=${page}&pageSize=${pageSize}`;
    if (status) url += `&status=${status}`;
    return this.http.get<Post[]>(url);
  }

  approvePost(postId: number): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${postId}/approve`, {});
  }

  rejectPost(postId: number): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/${postId}/reject`, {});
  }

  getPendingCount(): Observable<number> {
    return this.http.get<number>(`${this.apiUrl}/pending-count`);
  }

  deletePost(postId: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${postId}`);
  }
}
