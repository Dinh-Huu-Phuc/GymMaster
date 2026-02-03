import { Component, OnInit, inject, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { PostService } from '../../core/services/post.service';
import { ToastService } from '../../core/services/toast.service';
import { AuthService } from '../../core/services/auth';

@Component({
  selector: 'app-create-post-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './create-post-dialog.html',
  styleUrl: './create-post-dialog.css'
})
export class CreatePostDialogComponent implements OnInit {
  @Output() postCreated = new EventEmitter<any>();
  
  private postService = inject(PostService);
  private toastService = inject(ToastService);
  private authService = inject(AuthService);
  private http = inject(HttpClient);

  isOpen = false;
  isSubmitting = false;
  
  title = '';
  content = '';
  summary = '';
  category = '';
  categories: string[] = [];
  imageUrl = '';
  imageFile: File | null = null;
  imagePreview: string | null = null;

  ngOnInit(): void {
    this.loadCategories();
  }

  loadCategories(): void {
    this.postService.getCategories().subscribe({
      next: (data) => {
        this.categories = data;
        if (this.categories.length > 0) {
          this.category = this.categories[0];
        }
      },
      error: () => {
        this.categories = ['Tin tức', 'Sự kiện', 'Thông báo'];
        this.category = this.categories[0];
      }
    });
  }
  
  open(): void {
    this.isOpen = true;
    this.resetForm();
  }

  close(): void {
    this.isOpen = false;
    this.resetForm();
  }

  resetForm(): void {
    this.title = '';
    this.content = '';
    this.summary = '';
    this.imageUrl = '';
    this.imageFile = null;
    this.imagePreview = null;
    if (this.categories.length > 0) {
      this.category = this.categories[0];
    }
  }

  onImageSelect(event: any): void {
    const file = event.target.files[0];
    if (file) {
      if (!file.type.startsWith('image/')) {
        this.toastService.show('Lỗi', 'Vui lòng chọn file hình ảnh', 'error');
        return;
      }

      if (file.size > 5 * 1024 * 1024) {
        this.toastService.show('Lỗi', 'Kích thước file không được vượt quá 5MB', 'error');
        return;
      }

      this.imageFile = file;
      
      const reader = new FileReader();
      reader.onload = (e: any) => {
        this.imagePreview = e.target.result;
      };
      reader.readAsDataURL(file);
    }
  }

  removeImage(): void {
    this.imageFile = null;
    this.imagePreview = null;
    this.imageUrl = '';
  }

  onSubmit(): void {
    if (!this.title.trim() || !this.content.trim()) {
      this.toastService.show('Lỗi', 'Vui lòng nhập tiêu đề và nội dung', 'error');
      return;
    }

    if (!this.category) {
      this.toastService.show('Lỗi', 'Vui lòng chọn danh mục', 'error');
      return;
    }

    this.isSubmitting = true;

    // If there's an image file, upload it first
    if (this.imageFile) {
      this.uploadImageThenCreatePost();
    } else {
      this.createPost();
    }
  }

  private uploadImageThenCreatePost(): void {
    const user = this.authService.getCurrentUser();
    if (!user || !user.userId) {
      this.toastService.show('Lỗi', 'Không tìm thấy thông tin người dùng', 'error');
      this.isSubmitting = false;
      return;
    }

    const formData = new FormData();
    formData.append('file', this.imageFile!);

    // ✅ Dùng endpoint riêng cho post images
    this.http.post('http://localhost:5171/api/file/upload-post-image', formData).subscribe({
      next: (response: any) => {
        console.log('✅ Post image uploaded:', response);
        if (response.url) {
          this.imageUrl = response.url;
          this.createPost();
        } else {
          this.toastService.show('Lỗi', 'Upload hình ảnh thất bại', 'error');
          this.isSubmitting = false;
        }
      },
      error: (err) => {
        console.error('❌ Upload image error:', err);
        this.toastService.show('Lỗi', 'Không thể upload hình ảnh', 'error');
        this.isSubmitting = false;
      }
    });
  }

  private createPost(): void {
    // Get current user's avatar
    const user = this.authService.getCurrentUser();
    let authorAvatarUrl: string | undefined = undefined;
    
    if (user && user.userId) {
      // Check for uploaded avatar image in localStorage
      const avatarImage = localStorage.getItem(`avatar_image_${user.userId}`);
      if (avatarImage) {
        authorAvatarUrl = avatarImage; // base64 string
      }
    }
    
    const postData = {
      title: this.title.trim(),
      content: this.content.trim(),
      summary: this.summary.trim() || this.content.substring(0, 150),
      category: this.category,
      author: this.currentUserName,
      authorAvatarUrl: authorAvatarUrl, // ✅ Include avatar
      imageUrl: this.imageUrl.trim() || undefined,
      isPublished: true,
      isFeatured: false
    };

    console.log('Creating post with data:', postData);

    this.postService.createPost(postData).subscribe({
      next: (response) => {
        console.log('Post created successfully:', response);
        
        // ✅ Check if post needs approval
        if (response.status === 'Pending') {
          this.toastService.show('Đã gửi bài viết!', 'Bài viết của bạn đang chờ admin duyệt', 'info');
        } else {
          this.toastService.show('Thành công', 'Đã đăng bài viết!', 'success');
        }
        
        this.close();
        // ✅ Emit event để parent component thêm post mới vào list
        // Thay vì reload trang
        this.postCreated.emit(response);
      },
      error: (err) => {
        console.error('Create post error:', err);
        const errorMsg = err.error?.message || err.message || 'Không thể đăng bài';
        this.toastService.show('Lỗi', errorMsg, 'error');
        this.isSubmitting = false;
      }
    });
  }

  get currentUserName(): string {
    return this.authService.getCurrentUser()?.name || 'User';
  }
}
