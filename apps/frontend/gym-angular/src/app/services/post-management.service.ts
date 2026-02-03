import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { environment } from '../../environments/environment';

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
  status: string;
  approvedBy?: number;
  approvedAt?: string;
  createdAt: string;
  publishedAt?: string;
  likeCount: number;
  commentCount: number;
  isLikedByCurrentUser: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class PostManagementService {
  private apiUrl = `${environment.apiUrl}/Posts`;

  constructor(private http: HttpClient) {}

  /**
   * Retrieves all posts from the system
   * @returns Observable<Post[]> - Array of all posts
   */
  getAllPosts(): Observable<Post[]> {
    return this.http.get<Post[]>(`${this.apiUrl}?page=1&pageSize=1000`)
      .pipe(
        catchError(this.handleError)
      );
  }

  /**
   * Deletes a post by ID
   * @param id - The ID of the post to delete
   * @returns Observable<void>
   */
  deletePost(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`)
      .pipe(
        catchError(this.handleError)
      );
  }

  /**
   * Handles HTTP errors
   * @param error - The HTTP error response
   * @returns Observable that throws an error
   */
  private handleError(error: HttpErrorResponse): Observable<never> {
    let errorMessage = 'Đã xảy ra lỗi không xác định';

    if (error.error instanceof ErrorEvent) {
      // Client-side or network error
      errorMessage = `Lỗi kết nối: ${error.error.message}`;
    } else {
      // Backend returned an unsuccessful response code
      switch (error.status) {
        case 0:
          errorMessage = 'Không thể kết nối đến máy chủ. Vui lòng kiểm tra kết nối mạng.';
          break;
        case 400:
          errorMessage = 'Yêu cầu không hợp lệ.';
          break;
        case 401:
          errorMessage = 'Bạn cần đăng nhập để thực hiện thao tác này.';
          break;
        case 403:
          errorMessage = 'Bạn không có quyền thực hiện thao tác này.';
          break;
        case 404:
          errorMessage = 'Không tìm thấy bài viết.';
          break;
        case 500:
          errorMessage = error.error?.error || 'Lỗi máy chủ. Vui lòng thử lại sau.';
          break;
        default:
          errorMessage = `Lỗi: ${error.status} - ${error.message}`;
      }
    }

    console.error('PostManagementService Error:', error);
    return throwError(() => new Error(errorMessage));
  }
}
