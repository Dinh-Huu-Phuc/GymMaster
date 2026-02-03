import { Component, OnInit, inject, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { ToastService } from '../../core/services/toast';
import { environment } from '../../../environments/environment';

interface MembershipPlan {
  id: number;
  name: string;
  description: string;
  price: number;
  durationDays: number;
  features: string;
  isActive: boolean;
}

interface RegistrationData {
  fullName: string;
  email: string;
  phone: string;
  password: string;
  confirmPassword: string;
  dateOfBirth: string;
  gender: string;
  membershipPlanId: number;
  paymentMethod: string;
}

@Component({
  selector: 'app-membership-registration',
  imports: [CommonModule, FormsModule],
  templateUrl: './membership-registration.html',
  styleUrl: './membership-registration.css',
})
export class MembershipRegistration implements OnInit {
  private router = inject(Router);
  private toastService = inject(ToastService);
  private http = inject(HttpClient);
  private cdr = inject(ChangeDetectorRef);
  private apiUrl = environment.apiUrl;

  // Step management
  currentStep: number = 1;
  totalSteps: number = 3;

  // Step 1: Plan selection
  membershipPlans: MembershipPlan[] = [];
  selectedPlan: MembershipPlan | null = null;

  // Step 2: User information
  registrationData: RegistrationData = {
    fullName: '',
    email: '',
    phone: '',
    password: '',
    confirmPassword: '',
    dateOfBirth: '',
    gender: '',
    membershipPlanId: 0,
    paymentMethod: ''
  };
  showPassword: boolean = false;
  showConfirmPassword: boolean = false;

  // Step 3: Payment
  paymentMethods = [
    {
      id: 'VNPAY',
      name: 'VNPay',
      icon: 'fas fa-wallet',
      description: 'Thanh toán qua VNPay',
      logo: 'https://vnpay.vn/s1/statics.vnpay.vn/2023/9/06ncktiwd6dc1694418196384.png'
    },
    {
      id: 'MOMO',
      name: 'MoMo',
      icon: 'fas fa-mobile-alt',
      description: 'Thanh toán qua ví MoMo',
      logo: 'https://developers.momo.vn/v3/assets/images/square-logo.png'
    },
    {
      id: 'COD',
      name: 'Thanh toán tại quầy',
      icon: 'fas fa-money-bill-wave',
      description: 'Thanh toán trực tiếp tại phòng gym',
      logo: null
    }
  ];

  isProcessing: boolean = false;

  ngOnInit(): void {
    console.log('🔵 MembershipRegistration ngOnInit called');
    console.log('🔵 Current membershipPlans:', this.membershipPlans);
    this.loadMembershipPlans();
  }

  loadMembershipPlans(): void {
    console.log('🔵 loadMembershipPlans called');
    console.log('🔵 Before API call, plans count:', this.membershipPlans.length);
    
    this.http.get<MembershipPlan[]>(`${this.apiUrl}/Membership/plans`).subscribe({
      next: (plans) => {
        console.log('✅ API returned:', plans.length, 'plans');
        this.membershipPlans = plans.filter(p => p.isActive);
        console.log('✅ After filter:', this.membershipPlans.length, 'active plans');
        
        // Force Angular to detect changes
        this.cdr.detectChanges();
        console.log('✅ Change detection triggered');
      },
      error: (err) => {
        console.error('❌ Error loading plans:', err);
        this.toastService.showError('Không thể tải danh sách gói tập');
        this.membershipPlans = [];
        this.cdr.detectChanges();
      }
    });
  }

  // Step navigation
  nextStep(): void {
    if (this.currentStep === 1 && !this.selectedPlan) {
      this.toastService.showError('Vui lòng chọn gói tập');
      return;
    }

    if (this.currentStep === 2 && !this.validateStep2()) {
      return;
    }

    if (this.currentStep < this.totalSteps) {
      this.currentStep++;
      window.scrollTo({ top: 0, behavior: 'smooth' });
    }
  }

  previousStep(): void {
    if (this.currentStep > 1) {
      this.currentStep--;
      window.scrollTo({ top: 0, behavior: 'smooth' });
    }
  }

  goToStep(step: number): void {
    if (step <= this.currentStep || step === this.currentStep + 1) {
      this.currentStep = step;
      window.scrollTo({ top: 0, behavior: 'smooth' });
    }
  }

  // Step 1: Plan selection
  selectPlan(plan: MembershipPlan): void {
    this.selectedPlan = plan;
    this.registrationData.membershipPlanId = plan.id;
  }

  getPlanFeatures(featuresJson: string): string[] {
    try {
      return JSON.parse(featuresJson);
    } catch {
      return [];
    }
  }

  formatPrice(price: number): string {
    return price.toLocaleString('vi-VN') + 'đ';
  }

  getPlanDuration(days: number): string {
    if (days === 1) return '1 Ngày';
    if (days === 30) return '1 Tháng';
    if (days === 90) return '3 Tháng';
    if (days === 365) return '1 Năm';
    return `${days} Ngày`;
  }

  // Step 2: Validation
  validateStep2(): boolean {
    const { fullName, email, phone, password, confirmPassword, dateOfBirth, gender } = this.registrationData;

    if (!fullName.trim()) {
      this.toastService.showError('Vui lòng nhập họ và tên');
      return false;
    }

    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    if (!email.trim() || !emailRegex.test(email)) {
      this.toastService.showError('Vui lòng nhập email hợp lệ');
      return false;
    }

    const phoneRegex = /^[0-9]{10,11}$/;
    if (!phone.trim() || !phoneRegex.test(phone.replace(/\s/g, ''))) {
      this.toastService.showError('Vui lòng nhập số điện thoại hợp lệ (10-11 số)');
      return false;
    }

    if (!password || password.length < 6) {
      this.toastService.showError('Mật khẩu phải có ít nhất 6 ký tự');
      return false;
    }

    if (password !== confirmPassword) {
      this.toastService.showError('Mật khẩu xác nhận không khớp');
      return false;
    }

    if (!dateOfBirth) {
      this.toastService.showError('Vui lòng chọn ngày sinh');
      return false;
    }

    if (!gender) {
      this.toastService.showError('Vui lòng chọn giới tính');
      return false;
    }

    return true;
  }

  togglePassword(): void {
    this.showPassword = !this.showPassword;
  }

  toggleConfirmPassword(): void {
    this.showConfirmPassword = !this.showConfirmPassword;
  }

  // Step 3: Payment
  selectPaymentMethod(methodId: string): void {
    this.registrationData.paymentMethod = methodId;
  }

  async submitRegistration(): Promise<void> {
    if (!this.registrationData.paymentMethod) {
      this.toastService.showError('Vui lòng chọn phương thức thanh toán');
      return;
    }

    this.isProcessing = true;

    try {
      // Prepare registration data
      const requestData = {
        fullName: this.registrationData.fullName.trim(),
        email: this.registrationData.email.trim().toLowerCase(),
        phone: this.registrationData.phone.replace(/\s/g, ''),
        password: this.registrationData.password,
        confirmPassword: this.registrationData.confirmPassword,
        dateOfBirth: this.registrationData.dateOfBirth,
        gender: this.registrationData.gender,
        membershipPlanId: this.registrationData.membershipPlanId,
        paymentMethod: this.registrationData.paymentMethod
      };

      console.log('📤 Submitting registration:', requestData);

      // Call API to register with membership
      this.http.post(`${this.apiUrl}/auth/register-with-membership`, requestData).subscribe({
        next: (response: any) => {
          console.log('✅ Registration successful:', response);
          
          // Handle payment redirect for VNPay/MoMo
          if (this.registrationData.paymentMethod === 'VNPAY' && response.paymentUrl) {
            this.toastService.showSuccess('Đang chuyển đến trang thanh toán VNPay...');
            setTimeout(() => {
              window.location.href = response.paymentUrl;
            }, 1000);
          } else if (this.registrationData.paymentMethod === 'MOMO' && response.paymentUrl) {
            this.toastService.showSuccess('Đang chuyển đến trang thanh toán MoMo...');
            setTimeout(() => {
              window.location.href = response.paymentUrl;
            }, 1000);
          } else {
            // COD or direct payment
            this.toastService.showSuccess('Đăng ký thành công!');
            setTimeout(() => {
              this.router.navigate(['/auth/registration-success'], {
                queryParams: {
                  name: this.registrationData.fullName,
                  plan: this.selectedPlan?.name,
                  type: 'membership'
                }
              });
            }, 1500);
          }
        },
        error: (err) => {
          console.error('❌ Registration failed:', err);
          const errorMessage = err.error?.message || 'Đăng ký không thành công. Vui lòng thử lại.';
          this.toastService.showError(errorMessage);
          this.isProcessing = false;
        }
      });
    } catch (error) {
      console.error('❌ Error:', error);
      this.toastService.showError('Có lỗi xảy ra. Vui lòng thử lại');
      this.isProcessing = false;
    }
  }

  goBack(): void {
    this.router.navigate(['/']);
  }
}
