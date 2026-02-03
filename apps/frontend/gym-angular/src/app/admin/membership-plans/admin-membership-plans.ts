import { Component, OnInit, inject, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

interface MembershipPlan {
  id: number;
  name: string;
  description: string;
  price: number;
  originalPrice?: number;
  discountPercent?: number;
  durationDays: number;
  features: string;
  isActive: boolean;
}

@Component({
  selector: 'app-admin-membership-plans',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, AdminSidebarComponent],
  templateUrl: './admin-membership-plans.html',
  styleUrl: './admin-membership-plans.css'
})
export class AdminMembershipPlansComponent implements OnInit {
  private http = inject(HttpClient);
  private cdr = inject(ChangeDetectorRef);
  private apiUrl = environment.apiUrl;

  plans: MembershipPlan[] = [];
  loading = true;
  
  // Modal states
  showEditModal = false;
  showCreateModal = false;
  showDiscountModal = false;
  showAdvancedDiscountModal = false;
  selectedPlan: MembershipPlan | null = null;
  
  // Form data
  formData: Partial<MembershipPlan> = {
    name: '',
    description: '',
    price: 0,
    durationDays: 30,
    features: '[]',
    isActive: true
  };
  
  // Discount form
  discountPercent = 0;
  
  // Advanced discount form
  discountMode: 'specific' | 'all' | 'holiday' = 'specific';
  selectedUserIds: number[] = [];
  allUsers: any[] = [];
  holidayDescription = 'Giảm giá dịp Tết';
  startDate: string = '';
  endDate: string = '';
  
  // Features array for editing
  featuresList: string[] = [];

  ngOnInit(): void {
    this.loadPlans();
    this.loadUsers();
  }

  loadPlans(): void {
    this.loading = true;
    this.http.get<MembershipPlan[]>(`${this.apiUrl}/Membership/plans/all`).subscribe({
      next: (data) => {
        this.plans = data;
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error loading plans:', err);
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  loadUsers(): void {
    this.http.get<any[]>(`${this.apiUrl}/Auth/users`).subscribe({
      next: (users) => {
        console.log('✅ Users loaded:', users.length);
        this.allUsers = users;
      },
      error: (err) => {
        console.error('❌ Error loading users:', err);
      }
    });
  }

  openCreateModal(): void {
    this.formData = {
      name: '',
      description: '',
      price: 0,
      durationDays: 30,
      features: '[]',
      isActive: true
    };
    this.featuresList = [];
    this.showCreateModal = true;
  }

  openEditModal(plan: MembershipPlan): void {
    console.log('🔵 openEditModal clicked!', plan);
    this.selectedPlan = plan;
    this.formData = { ...plan };
    try {
      this.featuresList = JSON.parse(plan.features);
    } catch {
      this.featuresList = [];
    }
    this.showEditModal = true;
    console.log('✅ Modal should be visible now:', this.showEditModal);
  }

  openDiscountModal(plan: MembershipPlan): void {
    console.log('🟡 openDiscountModal clicked!', plan);
    this.selectedPlan = plan;
    this.discountPercent = plan.discountPercent || 0;
    this.discountMode = 'specific';
    this.selectedUserIds = [];
    this.showAdvancedDiscountModal = true;
    console.log('✅ Discount modal should be visible now:', this.showAdvancedDiscountModal);
    this.cdr.detectChanges();
    console.log('🔄 Change detection triggered');
  }

  closeModals(): void {
    this.showEditModal = false;
    this.showCreateModal = false;
    this.showDiscountModal = false;
    this.showAdvancedDiscountModal = false;
    this.selectedPlan = null;
  }

  addFeature(): void {
    this.featuresList.push('');
  }

  removeFeature(index: number): void {
    this.featuresList.splice(index, 1);
  }

  trackByIndex(index: number): number {
    return index;
  }

  createPlan(): void {
    if (!this.formData.name || !this.formData.price) {
      alert('Vui lòng điền đầy đủ thông tin!');
      return;
    }

    const payload = {
      name: this.formData.name,
      description: this.formData.description,
      price: this.formData.price,
      durationDays: this.formData.durationDays,
      features: JSON.stringify(this.featuresList.filter(f => f.trim())),
      isActive: this.formData.isActive
    };

    this.http.post(`${this.apiUrl}/Membership/plans`, payload).subscribe({
      next: () => {
        alert('Tạo gói tập thành công!');
        this.closeModals();
        this.loadPlans();
      },
      error: (err) => {
        console.error('Error creating plan:', err);
        alert('Không thể tạo gói tập. Vui lòng thử lại!');
      }
    });
  }

  updatePlan(): void {
    if (!this.selectedPlan) return;

    const payload = {
      name: this.formData.name,
      description: this.formData.description,
      price: this.formData.price,
      durationDays: this.formData.durationDays,
      features: JSON.stringify(this.featuresList.filter(f => f.trim())),
      isActive: this.formData.isActive
    };

    this.http.put(`${this.apiUrl}/Membership/plans/${this.selectedPlan.id}`, payload).subscribe({
      next: () => {
        alert('Cập nhật gói tập thành công!');
        this.closeModals();
        this.loadPlans();
      },
      error: (err) => {
        console.error('Error updating plan:', err);
        alert('Không thể cập nhật gói tập. Vui lòng thử lại!');
      }
    });
  }

  applyDiscount(): void {
    if (!this.selectedPlan) return;

    if (this.discountMode === 'specific' && this.selectedUserIds.length === 0) {
      alert('Vui lòng chọn ít nhất 1 user!');
      return;
    }

    if (this.discountMode === 'specific') {
      this.applyDiscountToUsers();
    } else if (this.discountMode === 'all' || this.discountMode === 'holiday') {
      this.applyHolidayDiscount();
    }
  }

  applyDiscountToUsers(): void {
    if (!this.selectedPlan) return;

    const payload = {
      membershipPlanId: this.selectedPlan.id,
      userIds: this.selectedUserIds,
      discountPercent: this.discountPercent,
      description: `Giảm giá ${this.discountPercent}% cho user được chọn`,
      startDate: this.startDate || null,
      endDate: this.endDate || null
    };

    this.http.post(`${this.apiUrl}/MembershipDiscount/apply-to-users`, payload).subscribe({
      next: (response: any) => {
        alert(response.message || 'Áp dụng giảm giá thành công!');
        this.closeModals();
        this.loadPlans();
      },
      error: (err) => {
        console.error('Error applying discount:', err);
        alert('Không thể áp dụng giảm giá. Vui lòng thử lại!');
      }
    });
  }

  applyHolidayDiscount(): void {
    if (!this.selectedPlan) return;

    const payload = {
      membershipPlanId: this.selectedPlan.id,
      discountPercent: this.discountPercent,
      description: this.holidayDescription,
      startDate: this.startDate || null,
      endDate: this.endDate || null
    };

    this.http.post(`${this.apiUrl}/MembershipDiscount/apply-holiday`, payload).subscribe({
      next: (response: any) => {
        alert(response.message || 'Áp dụng giảm giá cho tất cả users thành công!');
        this.closeModals();
        this.loadPlans();
      },
      error: (err) => {
        console.error('Error applying holiday discount:', err);
        alert('Không thể áp dụng giảm giá. Vui lòng thử lại!');
      }
    });
  }

  toggleUserSelection(userId: number): void {
    const index = this.selectedUserIds.indexOf(userId);
    if (index > -1) {
      this.selectedUserIds.splice(index, 1);
    } else {
      this.selectedUserIds.push(userId);
    }
  }

  isUserSelected(userId: number): boolean {
    return this.selectedUserIds.includes(userId);
  }

  selectAllUsers(): void {
    this.selectedUserIds = this.allUsers.map(u => u.userId);
  }

  deselectAllUsers(): void {
    this.selectedUserIds = [];
  }

  removeDiscount(plan: MembershipPlan): void {
    if (!confirm('Bạn có chắc muốn xóa giảm giá?')) return;

    const payload = {
      price: plan.originalPrice || plan.price,
      originalPrice: null,
      discountPercent: 0
    };

    this.http.put(`${this.apiUrl}/Membership/plans/${plan.id}`, payload).subscribe({
      next: () => {
        alert('Đã xóa giảm giá!');
        this.loadPlans();
      },
      error: (err) => {
        console.error('Error removing discount:', err);
        alert('Không thể xóa giảm giá. Vui lòng thử lại!');
      }
    });
  }

  togglePlanStatus(plan: MembershipPlan): void {
    console.log('🟢 togglePlanStatus clicked!', plan);
    const payload = {
      isActive: !plan.isActive
    };

    this.http.put(`${this.apiUrl}/Membership/plans/${plan.id}`, payload).subscribe({
      next: () => {
        console.log('✅ Plan status toggled successfully');
        plan.isActive = !plan.isActive;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error toggling plan status:', err);
        alert('Không thể thay đổi trạng thái. Vui lòng thử lại!');
      }
    });
  }

  deletePlan(plan: MembershipPlan): void {
    console.log('🔴 deletePlan clicked!', plan);
    if (!confirm(`Bạn có chắc muốn xóa gói "${plan.name}"?`)) {
      console.log('❌ User cancelled delete');
      return;
    }

    this.http.delete(`${this.apiUrl}/Membership/plans/${plan.id}`).subscribe({
      next: () => {
        console.log('✅ Plan deleted successfully');
        alert('Đã xóa gói tập!');
        this.loadPlans();
      },
      error: (err) => {
        console.error('❌ Error deleting plan:', err);
        alert('Không thể xóa gói tập. Có thể gói này đã có người mua!');
      }
    });
  }

  formatPrice(price: number): string {
    return price.toLocaleString('vi-VN') + 'đ';
  }

  getPlanDuration(days: number): string {
    if (days === 1) return '1 Ngày';
    if (days === 30) return '1 Tháng';
    if (days === 90) return '3 Tháng';
    if (days === 180) return '6 Tháng';
    if (days === 365) return '1 Năm';
    return `${days} Ngày`;
  }

  getPlanFeatures(featuresJson: string): string[] {
    try {
      return JSON.parse(featuresJson);
    } catch {
      return [];
    }
  }

  getPlanBadge(name: string): string | null {
    if (name.includes('1 THÁNG')) return 'KHÁCH VÃNG LAI';
    if (name.includes('3 THÁNG')) return 'RECOMMENDED';
    return null;
  }

  isPlanFeatured(name: string): boolean {
    return name.includes('3 THÁNG');
  }
}
