import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth';
import { ToastService } from '../../core/services/toast';
import { LoadingService } from '../../core/services/loading';

@Component({
  selector: 'app-login',
  imports: [CommonModule, FormsModule, RouterModule],
  templateUrl: './login.html',
  styleUrls: ['./login.css'],
})
export class Login implements OnInit {
  private authService = inject(AuthService);
  private router = inject(Router);
  private toastService = inject(ToastService);
  private loadingService = inject(LoadingService);

  loginData = {
    emailOrMembershipId: '',
    password: '',
    rememberMe: false
  };

  showPassword = false;
  isLoading = false;
  successMessage = '';
  errorMessage = '';

  ngOnInit(): void {
    // ✅ Load saved credentials if "Remember Me" was checked
    this.loadSavedCredentials();
  }

  /**
   * Load saved credentials from localStorage
   */
  private loadSavedCredentials(): void {
    const savedEmail = localStorage.getItem('rememberedEmail');
    const savedPassword = localStorage.getItem('rememberedPassword');
    const rememberMe = localStorage.getItem('rememberMe') === 'true';

    if (rememberMe && savedEmail && savedPassword) {
      this.loginData.emailOrMembershipId = savedEmail;
      this.loginData.password = savedPassword;
      this.loginData.rememberMe = true;
    }
  }

  /**
   * Save or clear credentials based on "Remember Me" checkbox
   */
  private handleRememberMe(): void {
    if (this.loginData.rememberMe) {
      // Save credentials
      localStorage.setItem('rememberedEmail', this.loginData.emailOrMembershipId);
      localStorage.setItem('rememberedPassword', this.loginData.password);
      localStorage.setItem('rememberMe', 'true');
    } else {
      // Clear saved credentials
      localStorage.removeItem('rememberedEmail');
      localStorage.removeItem('rememberedPassword');
      localStorage.removeItem('rememberMe');
    }
  }

  togglePassword(): void {
    this.showPassword = !this.showPassword;
  }

  async onSubmit(): Promise<void> {
    if (!this.loginData.emailOrMembershipId || !this.loginData.password) {
      this.errorMessage = 'Vui lòng nhập đầy đủ thông tin đăng nhập';
      this.toastService.showError(this.errorMessage);
      return;
    }

    this.isLoading = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.loadingService.show();

    try {
      const success = await this.authService.login(
        this.loginData.emailOrMembershipId, 
        this.loginData.password, 
        this.loginData.rememberMe
      );
      
      if (success) {
        // ✅ Save credentials if "Remember Me" is checked
        this.handleRememberMe();
        
        this.successMessage = 'Đăng nhập thành công! Đang chuyển hướng...';
        this.toastService.showSuccess(this.successMessage);
        
        setTimeout(() => {
          // Check if there's a return URL
          const returnUrl = localStorage.getItem('returnUrl');
          
          if (returnUrl) {
            // Clear the return URL and navigate to it
            localStorage.removeItem('returnUrl');
            this.router.navigate([returnUrl]);
          } else {
            // Check user role and redirect accordingly
            const user = this.authService.getCurrentUser();
            // Admin, SuperAdmin, and Staff roles (PT, Manager, Staff) go to admin panel
            if (user?.role === 'Admin' || user?.role === 'SuperAdmin' || 
                user?.role === 'PT' || user?.role === 'Manager' || user?.role === 'Staff') {
              this.router.navigate(['/admin/dashboard']);
            } else {
              // Regular members go to member dashboard
              this.router.navigate(['/member/dashboard']);
            }
          }
        }, 1500);
      } else {
        this.errorMessage = 'Tài khoản hoặc mật khẩu không đúng. Vui lòng kiểm tra lại!';
        this.toastService.showError(this.errorMessage);
      }
    } catch (error: any) {
      console.error('Login error:', error);
      
      // ✅ Clear and specific error messages
      if (error.status === 401 || error.status === 400) {
        this.errorMessage = 'Tài khoản hoặc mật khẩu không đúng. Vui lòng kiểm tra lại!';
      } else if (error.status === 0) {
        this.errorMessage = 'Không thể kết nối đến server. Vui lòng kiểm tra kết nối mạng.';
      } else if (error.message) {
        this.errorMessage = error.message;
      } else {
        this.errorMessage = 'Đã có lỗi xảy ra. Vui lòng thử lại sau.';
      }
      
      this.toastService.showError(this.errorMessage);
    } finally {
      this.isLoading = false;
      this.loadingService.hide();
    }
  }

  showForgotPassword(): void {
    const contact = prompt('Nhập mã thẻ hội viên hoặc email để khôi phục mật khẩu:');
    if (contact) {
      this.toastService.showSuccess('Hướng dẫn khôi phục mật khẩu đã được gửi đến email đăng ký của bạn!');
    }
  }
}
