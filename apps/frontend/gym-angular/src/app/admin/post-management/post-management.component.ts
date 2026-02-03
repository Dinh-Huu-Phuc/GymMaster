import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { PostManagementService, Post } from '../../services/post-management.service';
import { DeleteConfirmationDialogComponent, DeleteConfirmationData } from './delete-confirmation-dialog/delete-confirmation-dialog.component';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

@Component({
  selector: 'app-post-management',
  standalone: true,
  imports: [CommonModule, RouterModule, DeleteConfirmationDialogComponent, AdminSidebarComponent],
  templateUrl: './post-management.component.html',
  styleUrls: ['./post-management.component.css']
})
export class PostManagementComponent implements OnInit {
  posts: Post[] = [];
  loading: boolean = false;
  error: string | null = null;
  deletingPostId: number | null = null;
  
  // Dialog state
  showDeleteDialog: boolean = false;
  deleteDialogData: DeleteConfirmationData = { postTitle: '' };
  postToDelete: Post | null = null;

  constructor(
    private postService: PostManagementService
  ) {}

  ngOnInit(): void {
    this.loadPosts();
  }

  /**
   * Loads all posts from the service
   */
  loadPosts(): void {
    this.loading = true;
    this.error = null;

    this.postService.getAllPosts().subscribe({
      next: (posts) => {
        this.posts = posts;
        this.loading = false;
      },
      error: (error) => {
        this.error = error.message || 'Không thể tải danh sách bài viết';
        this.loading = false;
        console.error('Error loading posts:', error);
      }
    });
  }

  /**
   * Opens the confirmation dialog for deleting a post
   * @param post - The post to delete
   */
  confirmDelete(post: Post): void {
    this.postToDelete = post;
    this.deleteDialogData = { postTitle: post.title };
    this.showDeleteDialog = true;
  }

  /**
   * Handles the result from the delete confirmation dialog
   * @param confirmed - Whether the user confirmed the deletion
   */
  onDeleteDialogResult(confirmed: boolean): void {
    this.showDeleteDialog = false;
    
    if (confirmed && this.postToDelete) {
      this.deletePost(this.postToDelete.id);
    }
    
    this.postToDelete = null;
  }

  /**
   * Deletes a post by ID and refreshes the list
   * @param postId - The ID of the post to delete
   */
  deletePost(postId: number): void {
    this.deletingPostId = postId;
    this.error = null;

    this.postService.deletePost(postId).subscribe({
      next: () => {
        // Successfully deleted - refresh the list
        this.deletingPostId = null;
        this.loadPosts();
      },
      error: (error) => {
        // Error occurred - show error message and keep post in list
        this.error = error.message || 'Không thể xóa bài viết';
        this.deletingPostId = null;
        console.error('Error deleting post:', error);
      }
    });
  }

  /**
   * Checks if a specific post is currently being deleted
   * @param postId - The ID of the post to check
   * @returns true if the post is being deleted
   */
  isDeleting(postId: number): boolean {
    return this.deletingPostId === postId;
  }

  /**
   * Clears the error message
   */
  clearError(): void {
    this.error = null;
  }
}
