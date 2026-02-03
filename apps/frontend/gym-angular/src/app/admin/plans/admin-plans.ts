import { Component, OnInit, inject, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

interface MembershipPurchase {
  id: number;
  userId: number;
  userName: string;  // ← Changed from user.name
  membershipPlanId: number;
  membershipPlanName: string;  // ← Changed from membershipPlan.name
  paidAmount: number;
  paymentMethod: string;
  purchaseDate: string;
  startDate: string;
  endDate: string;
  status: string;
  transactionId?: string;
  notes?: string;
}

@Component({
  selector: 'app-admin-plans',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, AdminSidebarComponent],
  templateUrl: './admin-plans.component.html',
  styleUrl: './admin-plans.component.css'
})
export class AdminPlansComponent implements OnInit {
  private http = inject(HttpClient);
  private cdr = inject(ChangeDetectorRef);
  private apiUrl = environment.apiUrl;

  // Static cache
  private static cachedPurchases: MembershipPurchase[] = [];
  private static dataLoaded = false;

  purchases: MembershipPurchase[] = [];
  filteredPurchases: MembershipPurchase[] = [];
  loading = true;
  
  // Stats
  totalPurchases = 0;
  activePurchases = 0;
  expiredPurchases = 0;
  expiringSoon = 0;
  
  // Filters
  searchTerm = '';
  statusFilter = '';
  paymentFilter = '';
  
  // Modal
  showDetailModal = false;
  selectedPurchase: MembershipPurchase | null = null;
  newStatus: string = '';

  ngOnInit(): void {
    console.log('💳 AdminPlansComponent initialized');
    
    if (AdminPlansComponent.dataLoaded && AdminPlansComponent.cachedPurchases.length > 0) {
      console.log('✅ Using cached purchases:', AdminPlansComponent.cachedPurchases.length);
      this.purchases = AdminPlansComponent.cachedPurchases;
      this.filteredPurchases = [...this.purchases];
      this.calculateStats();
      this.loading = false;
      this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
    } else {
      console.log('📥 Loading purchases from API...');
      this.loadPurchases();
    }
  }

  loadPurchases(): void {
    this.loading = true;
    console.log('📡 Fetching purchases...');
    
    this.http.get<MembershipPurchase[]>(`${this.apiUrl}/Membership/purchases`).subscribe({
      next: (data) => {
        console.log('✅ Purchases loaded:', data.length);
        this.purchases = data;
        this.filteredPurchases = data;
        
        // Update cache
        AdminPlansComponent.cachedPurchases = this.purchases;
        AdminPlansComponent.dataLoaded = true;
        
        this.calculateStats();
        this.loading = false;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      },
      error: (err) => {
        console.error('❌ Error loading purchases:', err);
        this.loading = false;
        this.loadMockData();
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      }
    });
  }

  loadMockData(): void {
    // Mock data for testing
    this.purchases = [];
    this.filteredPurchases = [];
    this.calculateStats();
  }

  calculateStats(): void {
    this.totalPurchases = this.purchases.length;
    this.activePurchases = this.purchases.filter(p => p.status === 'Active').length;
    this.expiredPurchases = this.purchases.filter(p => p.status === 'Expired').length;
    
    // Calculate expiring soon (within 7 days)
    const now = new Date();
    const sevenDaysFromNow = new Date(now.getTime() + 7 * 24 * 60 * 60 * 1000);
    this.expiringSoon = this.purchases.filter(p => {
      if (p.status !== 'Active') return false;
      const endDate = new Date(p.endDate);
      return endDate >= now && endDate <= sevenDaysFromNow;
    }).length;
  }

  filterPurchases(): void {
    this.filteredPurchases = this.purchases.filter(purchase => {
      // Search filter
      const searchLower = this.searchTerm.toLowerCase();
      const matchesSearch = !this.searchTerm || 
        purchase.userName?.toLowerCase().includes(searchLower) ||
        purchase.membershipPlanName?.toLowerCase().includes(searchLower) ||
        purchase.id.toString().includes(searchLower);
      
      // Status filter
      const matchesStatus = !this.statusFilter || purchase.status === this.statusFilter;
      
      // Payment filter
      const matchesPayment = !this.paymentFilter || purchase.paymentMethod === this.paymentFilter;
      
      return matchesSearch && matchesStatus && matchesPayment;
    });
  }

  viewDetails(purchase: MembershipPurchase): void {
    console.log('👁️ View details clicked for purchase:', purchase);
    console.log('Before - showDetailModal:', this.showDetailModal);
    console.log('Before - selectedPurchase:', this.selectedPurchase);
    
    this.selectedPurchase = purchase;
    this.showDetailModal = true;
    this.newStatus = purchase.status; // Set current status as default
    
    console.log('After - showDetailModal:', this.showDetailModal);
    console.log('After - selectedPurchase:', this.selectedPurchase);
    console.log('Condition check:', this.showDetailModal && this.selectedPurchase);
    
    // Force multiple change detections
    this.cdr.detectChanges();
    setTimeout(() => {
      this.cdr.detectChanges();
      console.log('Second change detection triggered');
    }, 0);
    
    // Check if modal element exists
    setTimeout(() => {
      const modalElement = document.querySelector('.modal-overlay');
      console.log('Modal element in DOM:', modalElement);
      if (modalElement) {
        console.log('Modal display:', window.getComputedStyle(modalElement).display);
        console.log('Modal z-index:', window.getComputedStyle(modalElement).zIndex);
      } else {
        console.error('❌ Modal element NOT found in DOM!');
      }
    }, 100);
  }

  closeDetailModal(): void {
    this.showDetailModal = false;
    this.selectedPurchase = null;
    this.newStatus = '';
  }

  updatePurchaseStatus(): void {
    if (!this.selectedPurchase || !this.newStatus) {
      return;
    }

    if (this.newStatus === this.selectedPurchase.status) {
      alert('Trạng thái mới giống trạng thái hiện tại!');
      return;
    }

    if (!confirm(`Bạn có chắc muốn đổi trạng thái từ "${this.getStatusName(this.selectedPurchase.status)}" sang "${this.getStatusName(this.newStatus)}"?`)) {
      return;
    }

    const purchaseId = this.selectedPurchase.id;
    
    this.http.put(`${this.apiUrl}/Membership/purchases/${purchaseId}/status`, {
      status: this.newStatus
    }).subscribe({
      next: () => {
        alert('Đã cập nhật trạng thái thành công!');
        
        // Update local data
        const purchase = this.purchases.find(p => p.id === purchaseId);
        if (purchase) {
          purchase.status = this.newStatus;
        }
        
        if (this.selectedPurchase) {
          this.selectedPurchase.status = this.newStatus;
        }
        
        // Recalculate stats
        this.calculateStats();
        this.filterPurchases();
        
        // Close modal
        this.closeDetailModal();
        
        // Reload data to ensure sync
        this.loadPurchases();
      },
      error: (err) => {
        console.error('Error updating status:', err);
        alert('Không thể cập nhật trạng thái. Vui lòng thử lại!');
      }
    });
  }

  cancelPurchase(purchase: MembershipPurchase): void {
    if (!confirm(`Bạn có chắc muốn hủy gói tập #${purchase.id}?`)) {
      return;
    }
    
    this.http.put(`${this.apiUrl}/Membership/purchases/${purchase.id}/cancel`, {}).subscribe({
      next: () => {
        alert('Đã hủy gói tập thành công');
        this.loadPurchases();
      },
      error: (err) => {
        console.error('Error cancelling purchase:', err);
        alert('Không thể hủy gói tập. Vui lòng thử lại!');
      }
    });
  }

  formatPrice(price: number | undefined): string {
    if (!price) return '0đ';
    return price.toLocaleString('vi-VN') + 'đ';
  }

  formatDate(dateStr: string): string {
    if (!dateStr) return 'N/A';
    const date = new Date(dateStr);
    return date.toLocaleDateString('vi-VN');
  }

  getPlanDuration(days: number | undefined): string {
    if (!days) return 'N/A';
    if (days === 30) return '1 Tháng';
    if (days === 90) return '3 Tháng';
    if (days === 180) return '6 Tháng';
    if (days === 365) return '12 Tháng';
    return `${days} Ngày`;
  }

  getPaymentMethodName(method: string): string {
    const methods: { [key: string]: string } = {
      'MOMO': 'MoMo',
      'CASH': 'Tiền mặt',
      'CARD': 'Thẻ ngân hàng',
      'TRANSFER': 'Chuyển khoản'
    };
    return methods[method] || method;
  }

  getStatusName(status: string): string {
    const statuses: { [key: string]: string } = {
      'COMPLETED': 'Hoàn thành',
      'PENDING': 'Chờ xử lý',
      'FAILED': 'Thất bại',
      'Active': 'Đang hoạt động',
      'Expired': 'Đã hết hạn',
      'Cancelled': 'Đã hủy'
    };
    return statuses[status] || status;
  }

  trackById(index: number, item: MembershipPurchase): number {
    return item.id;
  }
}
