import { Component, OnInit, OnDestroy, inject, PLATFORM_ID, ChangeDetectorRef } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth';
import { ToastService } from '../../core/services/toast';
import { AvatarService } from '../../core/services/avatar.service';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';

interface UserProfile {
  userId: number;
  fullName: string;
  email: string;
  phone: string;
  membershipType: string;
  membershipId: string | null;
  status: string;
  membershipStartDate: string | null;
  membershipEndDate: string | null;
  avatarUrl: string | null;
  dateOfBirth: string;
  gender: string;
  role: string;
}

@Component({
  selector: 'app-profile',
  imports: [CommonModule, FormsModule],
  templateUrl: './profile.html',
  styleUrl: './profile.css',
})
export class ProfileComponent implements OnInit, OnDestroy {
  private authService = inject(AuthService);
  private toastService = inject(ToastService);
  avatarService = inject(AvatarService); // Public để dùng trong template
  private router = inject(Router);
  private http = inject(HttpClient);
  private platformId = inject(PLATFORM_ID);
  private cdr = inject(ChangeDetectorRef);
  private isBrowser: boolean;

  profile: UserProfile | null = null;
  isLoading = false;
  isEditing = false;

  // Face ID
  faceIdRegistered: boolean = false;
  isLoadingFaceId: boolean = false;

  // Form data
  editForm = {
    fullName: '',
    phone: '',
    dateOfBirth: '',
    gender: ''
  };

  // Avatar color picker
  showColorPicker = false;
  selectedColorIndex = 0;

  // Avatar image upload
  uploadedAvatarImage: string | null = null;
  isUploadingAvatar = false; // Loading state cho upload

  // Avatar change subscription
  private avatarSubscription: any;

  constructor() {
    this.isBrowser = isPlatformBrowser(this.platformId);
  }

  ngOnInit(): void {
    console.log('🚀 Profile component initialized');

    // Check if we should reload Face ID status (from navigation state)
    const shouldReloadFaceId = (window as any).history.state?.reloadFaceId || false;

    if (shouldReloadFaceId) {
      console.log('🔄 Detected reloadFaceId flag - will reload Face ID status');
    }

    // Get current user
    const user = this.authService.getCurrentUser();
    if (!user) {
      this.router.navigate(['/auth/login']);
      return;
    }

    // Load selected color and avatar image immediately
    this.selectedColorIndex = this.avatarService.getSelectedColorIndex(user.userId);
    this.uploadedAvatarImage = this.avatarService.getAvatarImage(user.userId);

    // Subscribe to avatar changes from other components
    this.avatarSubscription = this.authService.avatarChanged$.subscribe(() => {
      console.log('📢 Avatar change notification received in profile component');
      console.log('🔄 Reloading avatar data from localStorage');
      const currentUser = this.authService.getCurrentUser();
      if (currentUser) {
        // Reload avatar data
        this.selectedColorIndex = this.avatarService.getSelectedColorIndex(currentUser.userId);
        this.uploadedAvatarImage = this.avatarService.getAvatarImage(currentUser.userId);
        console.log('✅ Avatar data reloaded:', {
          colorIndex: this.selectedColorIndex,
          hasImage: this.uploadedAvatarImage !== null
        });

        // ✅ FORCE change detection to update UI
        this.cdr.detectChanges();
        console.log('✅ Change detection triggered in profile');
      }
    });

    // Set loading state immediately
    this.isLoading = true;

    // Try to load from cache first for instant display
    const hasCache = this.loadCachedProfile();

    // If we have cache, hide loading immediately
    if (hasCache) {
      this.isLoading = false;
      console.log('✅ Displaying cached profile, loading fresh data in background...');
    }

    // Always load fresh data from API (in background if cache exists)
    this.loadProfile();

    // Force reload Face ID status if flag is set
    if (shouldReloadFaceId) {
      setTimeout(() => {
        console.log('🔄 Force reloading Face ID status after registration...');
        this.checkFaceIdStatus();
      }, 500);
    }
  }

  ngOnDestroy(): void {
    if (this.avatarSubscription) {
      this.avatarSubscription.unsubscribe();
      console.log('🗑️ Unsubscribed from avatar changes in profile');
    }
  }

  private loadCachedProfile(): boolean {
    const user = this.authService.getCurrentUser();
    if (!user) return false;

    const cached = localStorage.getItem(`profile_${user.userId}`);
    if (cached) {
      try {
        this.profile = JSON.parse(cached);
        this.populateForm();

        console.log('✅ Loaded profile from cache for user:', user.userId);
        return true; // Has cache
      } catch (e) {
        console.error('Failed to load cached profile:', e);
        return false; // Cache error
      }
    } else {
      console.log('⚠️ No cached profile found for user:', user.userId);
      return false; // No cache
    }
  }

  private retryCount = 0;
  private maxRetries = 2;

  loadProfile(): void {
    const user = this.authService.getCurrentUser();
    if (!user) {
      this.router.navigate(['/auth/login']);
      return;
    }

    console.log('🔄 Loading profile for user:', user.userId);

    const apiUrl = `${environment.apiUrl}/Auth/profile/${user.userId}`;
    console.log('📡 API URL:', apiUrl);

    this.http.get<UserProfile>(apiUrl)
      .subscribe({
        next: (data) => {
          console.log('✅ Profile loaded successfully:', data);
          this.retryCount = 0; // Reset retry count on success
          this.profile = data;
          this.populateForm();
          this.isLoading = false;

          // Load avatar from server if exists
          if (data.avatarUrl) {
            // Remove /api from base URL for static files
            const baseUrl = environment.apiUrl.replace('/api', '');
            const fullAvatarUrl = data.avatarUrl.startsWith('http') 
              ? data.avatarUrl 
              : `${baseUrl}${data.avatarUrl}`;
            
            console.log('📸 Loading avatar from:', fullAvatarUrl);
            this.uploadedAvatarImage = fullAvatarUrl;
            
            // Save to avatar service
            const user = this.authService.getCurrentUser();
            if (user) {
              this.avatarService.saveAvatarImage(fullAvatarUrl, user.userId);
            }
          }

          // Cache profile for instant load next time
          const user = this.authService.getCurrentUser();
          if (user) {
            localStorage.setItem(`profile_${user.userId}`, JSON.stringify(data));
            console.log('💾 Profile cached for user:', user.userId);
          }

          // Check Face ID registration status
          this.checkFaceIdStatus();
        },
        error: (err) => {
          console.error('❌ Profile load error:', err);

          // Nếu có cache thì không hiển thị loading
          if (this.profile) {
            this.isLoading = false;
            console.log('ℹ️ Using cached profile due to API error');
            return;
          }

          // Retry on error
          if (this.retryCount < this.maxRetries) {
            this.retryCount++;
            console.log(`🔁 Retry ${this.retryCount}/${this.maxRetries} after error...`);
            setTimeout(() => this.loadProfile(), 500);
          } else {
            console.error('❌ Max retries reached after error');
            this.toastService.showError('Không thể tải thông tin profile. Vui lòng thử lại.');
            this.isLoading = false;
            this.retryCount = 0;
          }
        }
      });
  }

  populateForm(): void {
    if (!this.profile) return;
    this.editForm = {
      fullName: this.profile.fullName,
      phone: this.profile.phone,
      dateOfBirth: this.profile.dateOfBirth ? this.profile.dateOfBirth.split('T')[0] : '',
      gender: this.profile.gender
    };
  }

  toggleEdit(): void {
    this.isEditing = !this.isEditing;
    if (!this.isEditing) {
      this.populateForm();
    }
  }

  saveProfile(): void {
    if (!this.profile || !this.editForm.fullName.trim()) {
      this.toastService.showError('Vui lòng nhập họ tên');
      return;
    }

    console.log('💾 Saving profile locally...');

    // Update local profile data immediately
    this.profile.fullName = this.editForm.fullName;
    this.profile.phone = this.editForm.phone;
    this.profile.dateOfBirth = this.editForm.dateOfBirth;
    this.profile.gender = this.editForm.gender;

    // Update cache
    const user = this.authService.getCurrentUser();
    if (user) {
      localStorage.setItem(`profile_${user.userId}`, JSON.stringify(this.profile));
      console.log('💾 Cache updated');
    }

    // Show success immediately
    this.toastService.showSuccess('✅ Cập nhật thông tin thành công!');
    this.isEditing = false;

    // Call API in background (không đợi response)
    const apiUrl = `${environment.apiUrl}/Auth/profile/${this.profile.userId}`;
    this.http.put(apiUrl, this.editForm).subscribe({
      next: () => {
        console.log('✅ API sync completed');
      },
      error: (err) => {
        console.error('⚠️ API sync failed (but local data saved):', err);
        // Không hiển thị lỗi vì data đã được lưu local
      }
    });
  }

  navigateToPTBooking(): void {
    this.router.navigate(['/member/pt-booking']);
  }

  navigateToStore(): void {
    this.router.navigate(['/store']);
  }

  goBack(): void {
    this.router.navigate(['/']);
  }

  formatDate(dateStr: string | null): string {
    if (!dateStr) return 'N/A';
    return new Date(dateStr).toLocaleDateString('vi-VN');
  }

  getMembershipBadgeClass(): string {
    switch (this.profile?.membershipType) {
      case 'ROYAL VIP': return 'badge-royal';
      case 'ELITE PRO': return 'badge-elite';
      case 'STARTER': return 'badge-starter';
      default: return '';
    }
  }

  getAvatarInitials(): string {
    return this.avatarService.getInitials(this.profile?.fullName || '');
  }

  getAvatarStyle(): { [key: string]: string } {
    const user = this.authService.getCurrentUser();
    return this.avatarService.getAvatarStyle(this.profile?.fullName || '', user?.userId);
  }

  toggleColorPicker(): void {
    this.showColorPicker = !this.showColorPicker;
  }

  selectColor(colorIndex: number): void {
    this.selectedColorIndex = colorIndex;
    const user = this.authService.getCurrentUser();
    if (user) {
      this.avatarService.saveSelectedColor(colorIndex, user.userId);

      // Notify other components that avatar changed
      this.authService.notifyAvatarChanged();
      console.log('📢 Avatar color changed, notification sent');
    }
    this.showColorPicker = false;
    this.toastService.showSuccess('Đã thay đổi màu avatar!');
  }

  getColorStyle(colorIndex: number): { [key: string]: string } {
    const color = this.avatarService.colors[colorIndex];
    return {
      'background': color.bg,
      'color': color.text
    };
  }

  onAvatarFileSelected(event: any): void {
    const file = event.target.files[0];
    if (!file) return;

    // Validate file type
    const allowedTypes = ['image/jpeg', 'image/jpg', 'image/png', 'image/gif', 'image/webp'];
    if (!allowedTypes.includes(file.type)) {
      this.toastService.showError('Chỉ chấp nhận file ảnh (JPG, PNG, GIF, WebP)');
      return;
    }

    // Validate file size (max 2MB)
    if (file.size > 2 * 1024 * 1024) {
      this.toastService.showError('Kích thước file không được vượt quá 2MB');
      return;
    }

    // Show loading
    this.isUploadingAvatar = true;

    // Compress and save image
    this.compressImage(file);
  }

  private compressImage(file: File): void {
    const reader = new FileReader();
    reader.onload = (e: any) => {
      const img = new Image();
      img.onload = () => {
        // Create canvas to resize
        const canvas = document.createElement('canvas');
        const ctx = canvas.getContext('2d');
        if (!ctx) {
          this.isUploadingAvatar = false;
          return;
        }

        // Resize to max 300x300 (đủ cho avatar)
        const maxSize = 300;
        let width = img.width;
        let height = img.height;

        if (width > height) {
          if (width > maxSize) {
            height = (height * maxSize) / width;
            width = maxSize;
          }
        } else {
          if (height > maxSize) {
            width = (width * maxSize) / height;
            height = maxSize;
          }
        }

        canvas.width = width;
        canvas.height = height;
        ctx.drawImage(img, 0, 0, width, height);

        // Convert canvas to blob for upload
        canvas.toBlob((blob) => {
          if (!blob) {
            this.toastService.showError('Không thể xử lý ảnh');
            this.isUploadingAvatar = false;
            return;
          }

          // Upload to server
          this.uploadAvatarToServer(blob);
        }, 'image/jpeg', 0.8); // Quality 80%
      };
      img.onerror = () => {
        this.toastService.showError('Không thể đọc file ảnh');
        this.isUploadingAvatar = false;
      };
      img.src = e.target.result;
    };
    reader.onerror = () => {
      this.toastService.showError('Không thể đọc file');
      this.isUploadingAvatar = false;
    };
    reader.readAsDataURL(file);
  }

  private uploadAvatarToServer(blob: Blob): void {
    const user = this.authService.getCurrentUser();
    if (!user) {
      this.toastService.showError('Vui lòng đăng nhập lại');
      this.isUploadingAvatar = false;
      return;
    }

    // Create FormData
    const formData = new FormData();
    formData.append('file', blob, 'avatar.jpg');

    // Upload to server
    const apiUrl = `${environment.apiUrl}/Auth/upload-avatar/${user.userId}`;
    
    this.http.post<any>(apiUrl, formData).subscribe({
      next: (response) => {
        console.log('✅ Avatar uploaded successfully:', response);
        
        if (response.success && response.data?.avatarUrl) {
          // Server returns URL like "/uploads/avatars/filename.jpg"
          // We need to prepend the base URL (without /api)
          const baseUrl = environment.apiUrl.replace('/api', ''); // Remove /api from base URL
          const fullAvatarUrl = `${baseUrl}${response.data.avatarUrl}`;
          
          console.log('📸 Full avatar URL:', fullAvatarUrl);
          
          this.uploadedAvatarImage = fullAvatarUrl;
          
          // Update profile
          if (this.profile) {
            this.profile.avatarUrl = response.data.avatarUrl; // Save relative URL to profile
            
            // Update cache
            localStorage.setItem(`profile_${user.userId}`, JSON.stringify(this.profile));
          }
          
          // Save to avatar service (for consistency)
          this.avatarService.saveAvatarImage(fullAvatarUrl, user.userId);
          
          this.toastService.showSuccess('Đã tải lên avatar mới!');
          
          // Notify other components that avatar changed
          this.authService.notifyAvatarChanged();
          console.log('📢 Avatar image uploaded to server, notification sent');
        } else {
          this.toastService.showError('Upload thất bại: ' + (response.message || 'Unknown error'));
        }
        
        this.isUploadingAvatar = false;
      },
      error: (err) => {
        console.error('❌ Error uploading avatar:', err);
        this.toastService.showError('Không thể tải lên avatar. Vui lòng thử lại.');
        this.isUploadingAvatar = false;
      }
    });
  }

  removeUploadedAvatar(): void {
    const user = this.authService.getCurrentUser();
    if (!user) return;
    
    // Remove from UI immediately
    this.uploadedAvatarImage = null;
    this.avatarService.removeAvatarImage(user.userId);
    
    // Update profile
    if (this.profile) {
      this.profile.avatarUrl = null;
      localStorage.setItem(`profile_${user.userId}`, JSON.stringify(this.profile));
    }
    
    this.toastService.showSuccess('Đã xóa avatar!');
    
    // Notify other components
    this.authService.notifyAvatarChanged();
    console.log('📢 Avatar removed, notification sent');
    
    // Call API to remove from server (in background)
    const apiUrl = `${environment.apiUrl}/Auth/profile/${user.userId}`;
    this.http.put(apiUrl, { ...this.editForm, avatarUrl: null }).subscribe({
      next: () => console.log('✅ Avatar removed from server'),
      error: (err) => console.error('⚠️ Failed to remove avatar from server:', err)
    });
  }

  hasUploadedAvatar(): boolean {
    return this.uploadedAvatarImage !== null;
  }

  // Face ID Methods
  checkFaceIdStatus(): void {
    this.isLoadingFaceId = true;
    const apiUrl = `${environment.apiUrl}/FaceRecognition/status`;

    // Check if user is authenticated
    if (!this.authService.isAuthenticated()) {
      console.warn('⚠️ User not authenticated, skipping Face ID status check');
      this.faceIdRegistered = false;
      this.isLoadingFaceId = false;
      return;
    }

    this.http.get<any>(apiUrl).subscribe({
      next: (response) => {
        console.log('📥 Face ID status API response:', response);
        console.log('🔍 Before update - faceIdRegistered:', this.faceIdRegistered);

        this.faceIdRegistered = response.isRegistered;
        this.isLoadingFaceId = false;

        console.log('🔍 After update - faceIdRegistered:', this.faceIdRegistered);
        console.log('✅ Face ID status:', this.faceIdRegistered ? 'Registered' : 'Not registered');

        // Force change detection to update UI
        this.cdr.detectChanges();
        console.log('🔄 Change detection triggered after Face ID status update');

        // Log component state for debugging
        console.log('📊 Component state:', {
          faceIdRegistered: this.faceIdRegistered,
          isLoadingFaceId: this.isLoadingFaceId
        });
      },
      error: (err) => {
        console.error('❌ Error checking Face ID status:', err);

        // Handle specific error cases
        if (err.status === 0) {
          console.error('❌ Backend not responding. Is the server running on http://localhost:5171?');
        } else if (err.status === 401) {
          console.error('❌ Unauthorized. Token may be expired or invalid.');
        } else if (err.status === 404) {
          console.error('❌ API endpoint not found. Check if FaceRecognitionController is registered.');
        }

        this.faceIdRegistered = false;
        this.isLoadingFaceId = false;
      }
    });
  }

  navigateToFaceRegistration(): void {
    this.router.navigate(['/face-registration']);
  }
}
