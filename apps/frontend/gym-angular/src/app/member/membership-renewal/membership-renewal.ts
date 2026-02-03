import { Component, OnInit, OnDestroy, inject, ChangeDetectorRef, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Router, NavigationEnd } from '@angular/router';
import { AuthService } from '../../core/services/auth';
import { ToastService } from '../../core/services/toast.service';
import { Subscription, forkJoin, of } from 'rxjs';
import { catchError, filter } from 'rxjs/operators';

interface MembershipPlan {
  id: number;
  name: string;
  description: string;
  price: number;
  durationDays: number;
  features: string;
  isActive: boolean;
  discountPercent?: number;
  originalPrice?: number;
}

interface MembershipPurchase {
  id: number;
  userId: number;
  userName: string;
  membershipPlanId: number;
  membershipPlanName: string;
  paidAmount: number;
  paymentMethod: string;
  status: string;
  transactionId: string;
  purchaseDate: string;
  startDate: string;
  endDate: string;
  notes: string;
}

interface UserProfile {
  userId: number;
  fullName: string;
  email: string;
  phone: string;
  membershipType: string;
  membershipId: string | null;
  membershipStartDate: string | null;
  membershipEndDate: string | null;
  status: string;
}

@Component({
  selector: 'app-membership-renewal',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './membership-renewal.html',
  styleUrl: './membership-renewal.css',
  changeDetection: ChangeDetectionStrategy.Default
})
export class MembershipRenewalComponent implements OnInit, OnDestroy {
  private http = inject(HttpClient);
  private authService = inject(AuthService);
  private toastService = inject(ToastService);
  private router = inject(Router);
  private cdr = inject(ChangeDetectorRef);

  private apiUrl = 'http://localhost:5171/api';
  private subscriptions: Subscription[] = [];

  currentMembership: UserProfile | null = null;
  availablePlans: MembershipPlan[] = [];
  purchaseHistory: MembershipPurchase[] = [];
  isLoading = true;

  daysRemaining: number = 0;
  isExpired: boolean = false;
  isExpiringSoon: boolean = false;

  ngOnInit(): void {
    console.log('🚀 Membership Renewal component initialized');

    // Check for MoMo callback parameters
    const urlParams = new URLSearchParams(window.location.search);
    const success = urlParams.get('success');

    if (success !== null) {
      if (success === 'true') {
        this.toastService.show('Thành công', 'Thanh toán MoMo thành công! Gói tập đã được kích hoạt.', 'success');
      } else {
        this.toastService.show('Lỗi', 'Thanh toán MoMo thất bại. Vui lòng thử lại.', 'error');
      }
      
      // Clean URL
      window.history.replaceState({}, document.title, window.location.pathname);
    }

    // Load all data immediately - always reload when component initializes
    this.loadAllData();
  }

  ngOnDestroy(): void {
    // Clean up subscriptions
    this.subscriptions.forEach(sub => sub.unsubscribe());
  }

  private loadAllData(): void {
    console.log('🔄 Loading all membership data...');
    this.isLoading = true;

    const currentUser = this.authService.getCurrentUser();
    if (!currentUser || !currentUser.userId) {
      console.error('No user logged in');
      this.toastService.show('Lỗi', 'Vui lòng đăng nhập', 'error');
      this.router.navigate(['/auth/login']);
      return;
    }

    // Load all data in parallel using forkJoin
    const membership$ = this.http.get<UserProfile>(`${this.apiUrl}/Auth/profile/${currentUser.userId}`, { headers: this.getHeaders() })
      .pipe(catchError(err => {
        console.error('❌ Error loading profile:', err);
        this.toastService.show('Lỗi', 'Không thể tải thông tin gói tập', 'error');
        return of(null);
      }));

    const plans$ = this.http.get<MembershipPlan[]>(`${this.apiUrl}/Membership/plans`)
      .pipe(catchError(err => {
        console.error('❌ Error loading plans:', err);
        this.toastService.show('Lỗi', 'Không thể tải danh sách gói tập', 'error');
        return of([]);
      }));

    const history$ = this.http.get<MembershipPurchase[]>(`${this.apiUrl}/Membership/my-purchases`, { headers: this.getHeaders() })
      .pipe(catchError(err => {
        console.error('❌ Error loading purchase history:', err);
        return of([]);
      }));

    const sub = forkJoin({
      membership: membership$,
      plans: plans$,
      history: history$
    }).subscribe({
      next: (results) => {
        console.log('✅ All data loaded successfully');
        console.log('Membership:', results.membership);
        console.log('Plans:', results.plans);
        console.log('History:', results.history);
        
        // Update data
        this.currentMembership = results.membership;
        this.availablePlans = results.plans;
        this.purchaseHistory = results.history;
        
        if (this.currentMembership) {
          this.calculateDaysRemaining();
        }
        
        // Load discounts after plans are loaded
        if (this.availablePlans.length > 0) {
          this.loadUserDiscounts();
        }
        
        this.isLoading = false;
        
        // Force change detection
        this.cdr.detectChanges();
        console.log('🔄 Change detection triggered');
      },
      error: (err) => {
        console.error('❌ Error loading data:', err);
        this.isLoading = false;
        this.cdr.detectChanges();
      }
    });

    this.subscriptions.push(sub);
  }

  private getHeaders(): HttpHeaders {
    const token = this.authService.getToken();
    return new HttpHeaders({
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    });
  }

  calculateDaysRemaining(): void {
    if (!this.currentMembership?.membershipEndDate) {
      this.daysRemaining = 0;
      this.isExpired = true;
      return;
    }

    const endDate = new Date(this.currentMembership.membershipEndDate);
    const today = new Date();
    const diffTime = endDate.getTime() - today.getTime();
    this.daysRemaining = Math.ceil(diffTime / (1000 * 60 * 60 * 24));

    this.isExpired = this.daysRemaining < 0;
    this.isExpiringSoon = this.daysRemaining > 0 && this.daysRemaining <= 7;
  }

  private loadUserDiscounts(): void {
    const currentUser = this.authService.getCurrentUser();
    if (!currentUser?.userId) return;

    let discountsLoaded = 0;
    const totalPlans = this.availablePlans.length;

    // Loop qua moi plan de check discount
    this.availablePlans.forEach(plan => {
      const sub = this.http.get<any>(
        `${this.apiUrl}/MembershipDiscount/user/${currentUser.userId}/plan/${plan.id}`,
        { headers: this.getHeaders() }
      ).subscribe({
        next: (discount) => {
          if (discount && discount.discountPercent > 0) {
            console.log(`✅ User has ${discount.discountPercent}% discount for plan ${plan.name}`);
            plan.originalPrice = plan.price;
            plan.discountPercent = discount.discountPercent;
            plan.price = plan.originalPrice * (1 - discount.discountPercent / 100);
          }
          
          discountsLoaded++;
          if (discountsLoaded === totalPlans) {
            // All discounts loaded, trigger change detection
            this.cdr.detectChanges();
            console.log('✅ All discounts loaded');
          }
        },
        error: (err) => {
          // 404 = khong co discount, ignore
          if (err.status !== 404) {
            console.warn('Error checking discount for plan', plan.id, err);
          }
          
          discountsLoaded++;
          if (discountsLoaded === totalPlans) {
            // All discounts checked, trigger change detection
            this.cdr.detectChanges();
            console.log('✅ All discounts checked');
          }
        }
      });
      this.subscriptions.push(sub);
    });
  }

  purchasePlan(plan: MembershipPlan): void {
    console.log('💳 Purchase plan clicked:', plan.name);
    
    // Save plan to localStorage and navigate to confirmation page
    localStorage.setItem('selectedMembershipPlan', JSON.stringify(plan));
    this.router.navigate(['/member/membership-confirmation']);
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(price);
  }

  formatDate(dateStr: string): string {
    if (!dateStr) return 'N/A';
    const date = new Date(dateStr);
    return date.toLocaleDateString('vi-VN');
  }

  getStatusClass(status: string): string {
    switch (status.toUpperCase()) {
      case 'ACTIVE': return 'status-active';
      case 'EXPIRED': return 'status-expired';
      case 'SUSPENDED': return 'status-suspended';
      case 'COMPLETED': return 'status-completed';
      case 'PENDING': return 'status-pending';
      default: return '';
    }
  }

  getStatusText(status: string): string {
    switch (status.toUpperCase()) {
      case 'ACTIVE': return 'Đang hoạt động';
      case 'EXPIRED': return 'Đã hết hạn';
      case 'SUSPENDED': return 'Tạm ngưng';
      case 'COMPLETED': return 'Hoàn thành';
      case 'PENDING': return 'Chờ xử lý';
      default: return status;
    }
  }

  getPlanFeatures(features: string): string[] {
    if (!features) return [];
    return features.split(',').map(f => f.trim());
  }
}
