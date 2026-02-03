import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { AuthService } from '../../core/services/auth';
import { ToastService } from '../../core/services/toast.service';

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
  selector: 'app-membership-confirmation',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './membership-confirmation.component.html',
  styleUrl: './membership-confirmation.component.css'
})
export class MembershipConfirmationComponent implements OnInit {
  private http = inject(HttpClient);
  private authService = inject(AuthService);
  private toastService = inject(ToastService);
  private router = inject(Router);

  private apiUrl = 'http://localhost:5171/api';

  selectedPlan: MembershipPlan | null = null;
  userProfile: UserProfile | null = null;
  isLoading = false;

  ngOnInit(): void {
    // Load selected plan from localStorage
    const planData = localStorage.getItem('selectedMembershipPlan');
    if (!planData) {
      this.toastService.show('Lỗi', 'Không tìm thấy gói tập đã chọn', 'error');
      this.router.navigate(['/member/membership-renewal']);
      return;
    }

    try {
      this.selectedPlan = JSON.parse(planData);
    } catch (e) {
      console.error('Error parsing plan data:', e);
      this.toastService.show('Lỗi', 'Dữ liệu gói tập không hợp lệ', 'error');
      this.router.navigate(['/member/membership-renewal']);
      return;
    }

    // Load user profile
    this.loadUserProfile();
  }

  private getHeaders(): HttpHeaders {
    const token = this.authService.getToken();
    return new HttpHeaders({
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    });
  }

  loadUserProfile(): void {
    const currentUser = this.authService.getCurrentUser();
    if (!currentUser || !currentUser.userId) {
      this.toastService.show('Lỗi', 'Vui lòng đăng nhập', 'error');
      this.router.navigate(['/auth/login']);
      return;
    }

    this.http.get<UserProfile>(`${this.apiUrl}/Auth/profile/${currentUser.userId}`, { headers: this.getHeaders() })
      .subscribe({
        next: (data) => {
          this.userProfile = data;
        },
        error: (err) => {
          console.error('Error loading profile:', err);
          this.toastService.show('Lỗi', 'Không thể tải thông tin người dùng', 'error');
        }
      });
  }

  goBack(): void {
    // Clear selected plan and go back to renewal page
    localStorage.removeItem('selectedMembershipPlan');
    this.router.navigate(['/member/membership-renewal']);
  }

  confirmAndPay(): void {
    if (!this.selectedPlan) {
      this.toastService.show('Lỗi', 'Không tìm thấy gói tập đã chọn', 'error');
      return;
    }

    this.isLoading = true;

    const purchaseData = {
      membershipPlanId: this.selectedPlan.id,
      paymentMethod: 'MOMO',
      notes: 'Gia hạn gói tập'
    };

    this.http.post(`${this.apiUrl}/Membership/purchase-momo`, purchaseData, { headers: this.getHeaders() })
      .subscribe({
        next: (response: any) => {
          console.log('✅ MoMo payment URL created:', response);
          
          // Clear selected plan from localStorage
          localStorage.removeItem('selectedMembershipPlan');
          
          // Redirect to MoMo payment page
          if (response.paymentUrl) {
            window.location.href = response.paymentUrl;
          } else {
            this.toastService.show('Lỗi', 'Không thể tạo link thanh toán MoMo', 'error');
            this.isLoading = false;
          }
        },
        error: (err) => {
          console.error('Error creating MoMo payment:', err);
          
          // Display error message from backend
          const errorMessage = err.error?.message || 'Không thể tạo link thanh toán MoMo. Vui lòng thử lại sau.';
          this.toastService.show('Lỗi', errorMessage, 'error');
          
          this.isLoading = false;
        }
      });
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(price);
  }

  getPlanFeatures(features: string): string[] {
    if (!features) return [];
    return features.split(',').map(f => f.trim());
  }
}
