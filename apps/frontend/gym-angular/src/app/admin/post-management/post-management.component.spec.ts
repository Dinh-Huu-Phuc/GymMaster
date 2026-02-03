import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { describe, it, expect, beforeEach, vi } from 'vitest';
import { PostManagementComponent } from './post-management.component';
import { PostManagementService, Post } from '../../services/post-management.service';
import { provideRouter } from '@angular/router';

describe('PostManagementComponent', () => {
  let component: PostManagementComponent;
  let fixture: ComponentFixture<PostManagementComponent>;
  let mockPostService: any;

  const mockPosts: Post[] = [
    {
      id: 1,
      title: 'Test Post 1',
      summary: 'Test summary 1',
      content: 'Test content 1',
      category: 'Test Category',
      author: 'Test Author',
      viewCount: 100,
      isPublished: true,
      isFeatured: false,
      status: 'Published',
      createdAt: '2024-01-01T00:00:00Z',
      likeCount: 10,
      commentCount: 5,
      isLikedByCurrentUser: false
    },
    {
      id: 2,
      title: 'Test Post 2',
      summary: 'Test summary 2',
      content: 'Test content 2',
      category: 'Test Category',
      author: 'Test Author',
      viewCount: 50,
      isPublished: false,
      isFeatured: false,
      status: 'Draft',
      createdAt: '2024-01-02T00:00:00Z',
      likeCount: 5,
      commentCount: 2,
      isLikedByCurrentUser: false
    }
  ];

  beforeEach(async () => {
    mockPostService = {
      getAllPosts: vi.fn(),
      deletePost: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [PostManagementComponent],
      providers: [
        { provide: PostManagementService, useValue: mockPostService },
        provideRouter([])
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(PostManagementComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('ngOnInit', () => {
    it('should call loadPosts on initialization', () => {
      mockPostService.getAllPosts.mockReturnValue(of(mockPosts));
      const loadPostsSpy = vi.spyOn(component, 'loadPosts');

      component.ngOnInit();

      expect(loadPostsSpy).toHaveBeenCalled();
    });
  });

  describe('loadPosts', () => {
    it('should load posts successfully', () => {
      mockPostService.getAllPosts.mockReturnValue(of(mockPosts));

      component.loadPosts();

      expect(component.loading).toBe(false);
      expect(component.posts).toEqual(mockPosts);
      expect(component.error).toBeNull();
    });

    it('should set loading to true while loading', () => {
      mockPostService.getAllPosts.mockReturnValue(of(mockPosts));

      component.loadPosts();

      expect(mockPostService.getAllPosts).toHaveBeenCalled();
    });

    it('should handle error when loading posts fails', () => {
      const errorMessage = 'Lỗi kết nối mạng';
      mockPostService.getAllPosts.mockReturnValue(
        throwError(() => new Error(errorMessage))
      );

      component.loadPosts();

      expect(component.loading).toBe(false);
      expect(component.error).toBe(errorMessage);
      expect(component.posts).toEqual([]);
    });
  });

  describe('confirmDelete', () => {
    it('should open delete dialog with post information', () => {
      const post = mockPosts[0];

      component.confirmDelete(post);

      expect(component.showDeleteDialog).toBe(true);
      expect(component.deleteDialogData.postTitle).toBe(post.title);
      expect(component.postToDelete).toBe(post);
    });
  });

  describe('onDeleteDialogResult', () => {
    it('should delete post when confirmed', () => {
      const post = mockPosts[0];
      component.postToDelete = post;
      mockPostService.deletePost.mockReturnValue(of(void 0));
      mockPostService.getAllPosts.mockReturnValue(of(mockPosts.slice(1)));
      const deletePostSpy = vi.spyOn(component, 'deletePost');

      component.onDeleteDialogResult(true);

      expect(component.showDeleteDialog).toBe(false);
      expect(deletePostSpy).toHaveBeenCalledWith(post.id);
      expect(component.postToDelete).toBeNull();
    });

    it('should not delete post when cancelled', () => {
      const post = mockPosts[0];
      component.postToDelete = post;
      const deletePostSpy = vi.spyOn(component, 'deletePost');

      component.onDeleteDialogResult(false);

      expect(component.showDeleteDialog).toBe(false);
      expect(deletePostSpy).not.toHaveBeenCalled();
      expect(component.postToDelete).toBeNull();
    });
  });

  describe('deletePost', () => {
    it('should delete post successfully and refresh list', () => {
      const postId = 1;
      const remainingPosts = mockPosts.slice(1);
      mockPostService.deletePost.mockReturnValue(of(void 0));
      mockPostService.getAllPosts.mockReturnValue(of(remainingPosts));

      component.deletePost(postId);

      expect(component.deletingPostId).toBeNull();
      expect(mockPostService.deletePost).toHaveBeenCalledWith(postId);
      expect(component.posts).toEqual(remainingPosts);
      expect(component.error).toBeNull();
    });

    it('should set deletingPostId while deleting', () => {
      const postId = 1;
      mockPostService.deletePost.mockReturnValue(of(void 0));
      mockPostService.getAllPosts.mockReturnValue(of(mockPosts));

      component.deletePost(postId);

      expect(mockPostService.deletePost).toHaveBeenCalledWith(postId);
    });

    it('should handle error when deletion fails', () => {
      const postId = 1;
      const errorMessage = 'Không thể xóa bài viết';
      mockPostService.deletePost.mockReturnValue(
        throwError(() => new Error(errorMessage))
      );

      component.deletePost(postId);

      expect(component.deletingPostId).toBeNull();
      expect(component.error).toBe(errorMessage);
    });

    it('should maintain post list when deletion fails', () => {
      const postId = 1;
      component.posts = [...mockPosts];
      mockPostService.deletePost.mockReturnValue(
        throwError(() => new Error('Error'))
      );

      component.deletePost(postId);

      expect(component.posts).toEqual(mockPosts);
    });
  });

  describe('isDeleting', () => {
    it('should return true when post is being deleted', () => {
      component.deletingPostId = 1;

      expect(component.isDeleting(1)).toBe(true);
    });

    it('should return false when post is not being deleted', () => {
      component.deletingPostId = 1;

      expect(component.isDeleting(2)).toBe(false);
    });

    it('should return false when no post is being deleted', () => {
      component.deletingPostId = null;

      expect(component.isDeleting(1)).toBe(false);
    });
  });

  describe('clearError', () => {
    it('should clear error message', () => {
      component.error = 'Test error';

      component.clearError();

      expect(component.error).toBeNull();
    });
  });
});
