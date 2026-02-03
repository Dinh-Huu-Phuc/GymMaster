import { Component, OnInit, inject, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';
import { PostService, Post } from '../../core/services/post.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  selector: 'app-admin-posts',
  standalone: true,
  imports: [CommonModule, RouterModule, AdminSidebarComponent, FormsModule],
  templateUrl: './admin-posts.html',
  styleUrls: ['./admin-posts.css']
})
export class AdminPostsComponent implements OnInit {
  private postService = inject(PostService);
  private toastService = inject(ToastService);
  private cdr = inject(ChangeDetectorRef);

  // Static cache to prevent reloading
  private static cachedPosts: Post[] = [];
  private static dataLoaded = false;

  posts: Post[] = [];
  filteredPosts: Post[] = [];
  selectedStatus: string = 'Pending';
  isLoading = false;
  selectedPost: Post | null = null;
  showDetailModal = false;

  pendingCount = 0;
  approvedCount = 0;
  rejectedCount = 0;

  ngOnInit(): void {
    console.log('📰 AdminPostsComponent initialized');
    
    // Use cached data if available
    if (AdminPostsComponent.dataLoaded && AdminPostsComponent.cachedPosts.length > 0) {
      console.log('✅ Using cached posts:', AdminPostsComponent.cachedPosts.length);
      this.posts = AdminPostsComponent.cachedPosts;
      this.filterPosts();
      this.isLoading = false;
      this.cdr.detectChanges();
    } else {
      console.log('📥 Loading posts from API...');
      this.loadPosts();
    }
  }

  loadPosts(): void {
    this.isLoading = true;
    console.log('📡 Fetching posts from API...');
    
    this.postService.getPostsByStatus(undefined, 1, 1000).subscribe({
      next: (data) => {
        console.log('✅ Posts loaded:', data.length);
        this.posts = data;
        
        // Update cache
        AdminPostsComponent.cachedPosts = this.posts;
        AdminPostsComponent.dataLoaded = true;
        
        this.filterPosts();
        this.isLoading = false;
        
        // Force change detection
        this.cdr.detectChanges();
        console.log('✅ UI updated with', this.filteredPosts.length, 'filtered posts');
      },
      error: (err) => {
        console.error('❌ Error loading posts:', err);
        this.toastService.show('Lỗi', 'Không thể tải bài viết', 'error');
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });
  }

  loadCounts(): void {
    this.pendingCount = this.posts.filter(p => p.status === 'Pending').length;
    this.approvedCount = this.posts.filter(p => p.status === 'Approved').length;
    this.rejectedCount = this.posts.filter(p => p.status === 'Rejected').length;
  }

  filterPosts(): void {
    if (this.selectedStatus === 'All') {
      this.filteredPosts = this.posts;
    } else {
      this.filteredPosts = this.posts.filter(p => p.status === this.selectedStatus);
    }
    this.loadCounts();
  }

  selectStatus(status: string): void {
    this.selectedStatus = status;
    this.filterPosts();
  }

  approvePost(post: Post): void {
    if (!confirm(`Duyệt bài viết "${post.title}"?`)) return;

    this.postService.approvePost(post.id).subscribe({
      next: () => {
        post.status = 'Approved';
        
        // Update cache
        AdminPostsComponent.cachedPosts = this.posts;
        
        this.toastService.show('Thành công', 'Đã duyệt bài viết', 'success');
        this.filterPosts();
        this.cdr.detectChanges();
      },
      error: () => {
        this.toastService.show('Lỗi', 'Không thể duyệt bài viết', 'error');
      }
    });
  }

  rejectPost(post: Post): void {
    if (!confirm(`Từ chối bài viết "${post.title}"?`)) return;

    this.postService.rejectPost(post.id).subscribe({
      next: () => {
        post.status = 'Rejected';
        
        // Update cache
        AdminPostsComponent.cachedPosts = this.posts;
        
        this.toastService.show('Thành công', 'Đã từ chối bài viết', 'success');
        this.filterPosts();
        this.cdr.detectChanges();
      },
      error: () => {
        this.toastService.show('Lỗi', 'Không thể từ chối bài viết', 'error');
      }
    });
  }

  deletePost(post: Post): void {
    const confirmMessage = `Bạn có chắc chắn muốn xóa bài viết này?\n\nTiêu đề: ${post.title}\nTác giả: ${post.author}\n\n⚠️ Hành động này không thể hoàn tác!`;
    
    if (!confirm(confirmMessage)) return;

    this.postService.deletePost(post.id).subscribe({
      next: () => {
        this.posts = this.posts.filter(p => p.id !== post.id);
        
        // Update cache
        AdminPostsComponent.cachedPosts = this.posts;
        
        this.filterPosts();
        this.toastService.show('Thành công', 'Đã xóa bài viết thành công', 'success');
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error deleting post:', err);
        const errorMessage = err?.error?.error || 'Không thể xóa bài viết. Vui lòng thử lại.';
        this.toastService.show('Lỗi', errorMessage, 'error');
      }
    });
  }

  viewPost(post: Post): void {
    console.log('👁️ View post clicked:', post);
    console.log('Current modal state BEFORE:', {
      showDetailModal: this.showDetailModal,
      selectedPost: this.selectedPost
    });
    
    this.selectedPost = post;
    this.showDetailModal = true;
    
    console.log('Current modal state AFTER:', {
      showDetailModal: this.showDetailModal,
      selectedPost: this.selectedPost
    });
    
    // Force change detection
    this.cdr.detectChanges();
    
    // Check if modal is in DOM
    setTimeout(() => {
      const modalElement = document.querySelector('.modal-overlay');
      console.log('Modal element in DOM:', modalElement);
      if (modalElement) {
        console.log('Modal styles:', {
          display: window.getComputedStyle(modalElement).display,
          zIndex: window.getComputedStyle(modalElement).zIndex,
          position: window.getComputedStyle(modalElement).position
        });
      }
    }, 100);
  }

  closeDetailModal(): void {
    this.showDetailModal = false;
    this.selectedPost = null;
  }

  formatDate(dateStr: string): string {
    const date = new Date(dateStr);
    return date.toLocaleDateString('vi-VN', {
      year: 'numeric',
      month: '2-digit',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit'
    });
  }

  getStatusBadgeClass(status: string): string {
    switch (status) {
      case 'Pending': return 'badge-warning';
      case 'Approved': return 'badge-success';
      case 'Rejected': return 'badge-danger';
      default: return 'badge-secondary';
    }
  }

  getStatusText(status: string): string {
    switch (status) {
      case 'Pending': return 'Chờ duyệt';
      case 'Approved': return 'Đã duyệt';
      case 'Rejected': return 'Từ chối';
      default: return status;
    }
  }

  getImageUrl(imageUrl: string | null | undefined): string {
    if (!imageUrl || !imageUrl.trim()) {
      return '';
    }
    
    // If already a full URL, return as is
    if (imageUrl.startsWith('http://') || imageUrl.startsWith('https://')) {
      return imageUrl;
    }
    
    // If relative path, prepend backend URL
    const baseUrl = 'http://localhost:5171';
    return imageUrl.startsWith('/') ? `${baseUrl}${imageUrl}` : `${baseUrl}/${imageUrl}`;
  }

  onImageError(event: Event): void {
    const imgElement = event.target as HTMLImageElement;
    const placeholder = imgElement.nextElementSibling as HTMLElement;
    
    if (imgElement && placeholder) {
      imgElement.style.display = 'none';
      placeholder.style.display = 'flex';
    }
  }
}
