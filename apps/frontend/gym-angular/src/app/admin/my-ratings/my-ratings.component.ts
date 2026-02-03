import { Component, OnInit, OnDestroy, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router, NavigationEnd } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';
import { AuthService } from '../../core/services/auth';
import { filter, Subscription } from 'rxjs';

interface StaffRating {
  id: number;
  bookingId: number;
  memberName: string;
  trainerName?: string; // Optional - chỉ có khi Admin xem
  trainerId?: number; // Optional - chỉ có khi Admin xem
  bookingDate: string;
  startTime: string;
  endTime: string;
  rating: number;
  review: string | null;
  createdAt: string;
}

@Component({
  selector: 'app-my-ratings',
  standalone: true,
  imports: [CommonModule, RouterModule, AdminSidebarComponent],
  templateUrl: './my-ratings.component.html',
  styleUrls: ['./my-ratings.component.css']
})
export class MyRatingsComponent implements OnInit, OnDestroy {
  private apiUrl = environment.apiUrl;
  
  ratings: StaffRating[] = [];
  loading = true;
  error: string | null = null;
  averageRating: number = 0;
  totalRatings: number = 0;
  isAdmin: boolean = false; // Thêm flag để biết user là Admin hay không
  
  private routerSubscription?: Subscription;

  constructor(
    private http: HttpClient,
    private authService: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    console.log('📊 MyRatingsComponent initialized');
    
    // Load dữ liệu ngay lập tức
    this.initializeAndLoadData();
    
    // Subscribe to router events để reload khi navigate lại vào trang này
    this.routerSubscription = this.router.events
      .pipe(filter(event => event instanceof NavigationEnd))
      .subscribe((event: any) => {
        if (event.url.includes('/admin/my-ratings')) {
          console.log('🔄 Navigated to my-ratings, reloading data...');
          this.initializeAndLoadData();
        }
      });
  }
  
  ngOnDestroy() {
    // Cleanup subscription
    if (this.routerSubscription) {
      this.routerSubscription.unsubscribe();
    }
  }
  
  private initializeAndLoadData() {
    // Lấy role từ AuthService (đáng tin cậy hơn localStorage)
    const currentUser = this.authService.getCurrentUser();
    const role = currentUser?.role;
    
    console.log('👤 Current user:', currentUser);
    console.log('👤 User role:', role);
    
    this.isAdmin = role === 'Admin' || role === 'SuperAdmin';
    console.log('👤 isAdmin:', this.isAdmin);
    
    // Đảm bảo role được lưu vào localStorage
    if (role && !localStorage.getItem('gym_role')) {
      localStorage.setItem('gym_role', role);
      console.log('💾 Saved role to localStorage:', role);
    }
    
    this.loadRatings();
  }

  loadRatings() {
    this.loading = true;
    this.error = null;
    
    // Lấy role từ AuthService
    const currentUser = this.authService.getCurrentUser();
    const role = currentUser?.role;
    
    console.log('👤 Loading ratings for role:', role);
    
    // Chọn endpoint dựa vào role
    let endpoint: string;
    
    // Admin hoặc SuperAdmin xem tất cả đánh giá
    if (role === 'Admin' || role === 'SuperAdmin') {
      endpoint = `${this.apiUrl}/PTBooking/all-ratings`;
      console.log('📡 Admin/SuperAdmin - Fetching all ratings from:', endpoint);
    } 
    // Staff hoặc PT xem đánh giá của mình
    else if (role === 'Staff' || role === 'PT') {
      endpoint = `${this.apiUrl}/PTBooking/my-ratings`;
      console.log('📡 Staff/PT - Fetching my ratings from:', endpoint);
    } 
    // Nếu không phải các role trên, hiển thị lỗi
    else {
      console.error('❌ Invalid role:', role);
      this.error = 'Bạn không có quyền truy cập trang này. Vui lòng đăng nhập bằng tài khoản Staff hoặc Admin.';
      this.loading = false;
      return;
    }
    
    this.http.get<StaffRating[]>(endpoint).subscribe({
      next: (data) => {
        console.log('✅ Ratings loaded:', data.length);
        this.ratings = data.sort((a, b) => 
          new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()
        );
        this.calculateStats();
        this.loading = false;
        
        // Force Angular to detect changes
        this.cdr.detectChanges();
        console.log('🔄 Change detection triggered');
      },
      error: (err) => {
        console.error('❌ Error loading ratings:', err);
        
        // Xử lý lỗi cụ thể
        if (err.status === 404) {
          this.error = 'Không tìm thấy endpoint. Vui lòng kiểm tra backend đã chạy chưa.';
        } else if (err.status === 401) {
          this.error = 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.';
        } else if (err.status === 403) {
          this.error = 'Bạn không có quyền truy cập. Vui lòng đăng nhập bằng tài khoản phù hợp.';
        } else {
          this.error = err.error?.message || 'Không thể tải đánh giá. Vui lòng thử lại!';
        }
        
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  calculateStats() {
    this.totalRatings = this.ratings.length;
    if (this.totalRatings > 0) {
      const sum = this.ratings.reduce((acc, r) => acc + r.rating, 0);
      this.averageRating = Math.round((sum / this.totalRatings) * 10) / 10;
    } else {
      this.averageRating = 0;
    }
  }

  getStarArray(rating: number): boolean[] {
    return Array(5).fill(false).map((_, i) => i < rating);
  }

  getRatingColor(rating: number): string {
    if (rating >= 4) return '#4CAF50';
    if (rating >= 3) return '#FFC107';
    return '#f44336';
  }

  formatDate(dateString: string): string {
    return new Date(dateString).toLocaleDateString('vi-VN');
  }

  formatTime(time: string): string {
    return time;
  }
}
