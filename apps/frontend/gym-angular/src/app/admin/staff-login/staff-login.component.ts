import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { StaffService } from '../../core/services/staff.service';

@Component({
  selector: 'app-staff-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './staff-login.component.html',
  styleUrls: ['./staff-login.component.css']
})
export class StaffLoginComponent {
  username = '';
  password = '';
  isLoading = false;
  errorMessage = '';

  constructor(
    private staffService: StaffService,
    private router: Router
  ) {}

  onSubmit() {
    if (!this.username || !this.password) {
      this.errorMessage = 'Vui lòng nhập đầy đủ thông tin';
      return;
    }

    this.isLoading = true;
    this.errorMessage = '';

    this.staffService.login(this.username, this.password).subscribe({
      next: (response) => {
        console.log('✅ Login thành công:', response);
        
        // Save token to localStorage (dùng gym_token để tương thích với các component khác)
        localStorage.setItem('gym_token', response.token);
        localStorage.setItem('staff_token', response.token); // Giữ lại cho tương thích
        
        // Save role to localStorage
        localStorage.setItem('gym_role', response.staff.role);
        
        // Save staff info
        localStorage.setItem('staff_info', JSON.stringify(response.staff));
        
        console.log('💾 Saved to localStorage:', {
          token: response.token.substring(0, 20) + '...',
          role: response.staff.role,
          staffId: response.staff.staffId
        });
        
        // Navigate to PT Info page
        this.router.navigate(['/admin/pt-info']);
      },
      error: (error) => {
        console.error('❌ Login thất bại:', error);
        this.errorMessage = error.error?.message || 'Đăng nhập thất bại. Vui lòng kiểm tra lại thông tin.';
        this.isLoading = false;
      }
    });
  }
}
