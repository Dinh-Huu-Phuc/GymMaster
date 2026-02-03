import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormBuilder, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';
import { CommissionService } from '../../core/services/commission.service';
import { CommissionDetail, CommissionByPT, CommissionByMonth, CommissionFilter } from '../../core/models/commission.models';

interface Trainer {
  id: number;
  name: string;
}

@Component({
  selector: 'app-admin-commissions',
  standalone: true,
  imports: [CommonModule, RouterModule, ReactiveFormsModule, AdminSidebarComponent],
  templateUrl: './admin-commissions.component.html',
  styleUrls: ['./admin-commissions.component.css']
})
export class AdminCommissionsComponent implements OnInit {
  // Static cache
  private static cachedTrainers: Trainer[] = [];
  private static cachedCommissions: CommissionDetail[] = [];
  private static dataLoaded = false;

  currentView: 'sessions' | 'by-pt' | 'by-month' = 'sessions';
  
  // Data
  commissionDetails: CommissionDetail[] = [];
  commissionByPT: CommissionByPT[] = [];
  commissionByMonth: CommissionByMonth[] = [];
  
  // Filters
  filterForm: FormGroup;
  trainers: Trainer[] = [];
  
  // UI State
  loading = false;
  error: string | null = null;

  constructor(
    private commissionService: CommissionService,
    private fb: FormBuilder,
    private http: HttpClient,
    private cdr: ChangeDetectorRef
  ) {
    this.filterForm = this.fb.group({
      fromDate: [''],
      toDate: [''],
      trainerId: [''],
      month: ['']
    });
  }

  ngOnInit(): void {
    console.log('💰 AdminCommissionsComponent initialized');
    
    if (AdminCommissionsComponent.dataLoaded) {
      console.log('✅ Using cached data');
      this.trainers = AdminCommissionsComponent.cachedTrainers;
      this.commissionDetails = AdminCommissionsComponent.cachedCommissions;
      this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
    } else {
      console.log('📥 Loading data from API...');
      this.loadTrainers();
      this.loadCommissionReport();
    }
  }

  loadTrainers(): void {
    console.log('📡 Fetching trainers...');
    
    this.http.get<Trainer[]>(`${environment.apiUrl}/PTBooking/trainers`).subscribe({
      next: (data) => {
        console.log('✅ Trainers loaded:', data.length);
        this.trainers = data;
        AdminCommissionsComponent.cachedTrainers = this.trainers;
        AdminCommissionsComponent.dataLoaded = true;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      },
      error: (err) => {
        console.error('❌ Error loading trainers:', err);
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      }
    });
  }

  switchView(view: 'sessions' | 'by-pt' | 'by-month'): void {
    this.currentView = view;
    this.error = null;
    
    if (view === 'sessions') {
      this.loadCommissionReport();
    } else if (view === 'by-pt') {
      this.loadCommissionByPT();
    } else {
      this.loadCommissionByMonth();
    }
  }

  applyFilters(): void {
    if (this.currentView === 'sessions') {
      this.loadCommissionReport();
    } else if (this.currentView === 'by-pt') {
      this.loadCommissionByPT();
    } else {
      this.loadCommissionByMonth();
    }
  }

  clearFilters(): void {
    this.filterForm.reset();
    this.applyFilters();
  }

  loadCommissionReport(): void {
    this.loading = true;
    this.error = null;
    
    const filter: CommissionFilter = this.buildFilter();
    
    this.commissionService.getCommissionReport(filter).subscribe({
      next: (data) => {
        this.commissionDetails = data;
        AdminCommissionsComponent.cachedCommissions = this.commissionDetails;
        this.loading = false;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      },
      error: (err) => {
        console.error('Error loading commission report:', err);
        this.error = 'Không thể tải báo cáo hoa hồng';
        this.loading = false;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      }
    });
  }

  loadCommissionByPT(): void {
    this.loading = true;
    this.error = null;
    
    const filter: CommissionFilter = this.buildFilter();
    
    this.commissionService.getCommissionSummaryByPT(filter).subscribe({
      next: (data) => {
        this.commissionByPT = data;
        this.loading = false;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      },
      error: (err) => {
        console.error('Error loading PT summary:', err);
        this.error = 'Không thể tải thống kê theo PT';
        this.loading = false;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      }
    });
  }

  loadCommissionByMonth(): void {
    this.loading = true;
    this.error = null;
    
    const filter: CommissionFilter = this.buildFilter();
    
    this.commissionService.getCommissionSummaryByMonth(filter).subscribe({
      next: (data) => {
        this.commissionByMonth = data;
        this.loading = false;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      },
      error: (err) => {
        console.error('Error loading monthly summary:', err);
        this.error = 'Không thể tải thống kê theo tháng';
        this.loading = false;
        this.cdr.detectChanges(); // ← THÊM DÒNG NÀY
      }
    });
  }

  private buildFilter(): CommissionFilter {
    const formValue = this.filterForm.value;
    const filter: CommissionFilter = {};
    
    if (formValue.fromDate) {
      filter.fromDate = formValue.fromDate;
    }
    if (formValue.toDate) {
      filter.toDate = formValue.toDate;
    }
    if (formValue.trainerId) {
      filter.trainerId = parseInt(formValue.trainerId);
    }
    if (formValue.month) {
      filter.month = formValue.month;
    }
    
    return filter;
  }

  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(amount);
  }

  formatMonthYear(month: number, year: number): string {
    const monthNames = [
      'Tháng 1', 'Tháng 2', 'Tháng 3', 'Tháng 4', 'Tháng 5', 'Tháng 6',
      'Tháng 7', 'Tháng 8', 'Tháng 9', 'Tháng 10', 'Tháng 11', 'Tháng 12'
    ];
    return `${monthNames[month - 1]} ${year}`;
  }

  hasActiveFilters(): boolean {
    const formValue = this.filterForm.value;
    return !!(formValue.fromDate || formValue.toDate || formValue.trainerId || formValue.month);
  }

  getActiveFiltersText(): string {
    const formValue = this.filterForm.value;
    const filters: string[] = [];
    
    if (formValue.fromDate) {
      filters.push(`Từ: ${new Date(formValue.fromDate).toLocaleDateString('vi-VN')}`);
    }
    if (formValue.toDate) {
      filters.push(`Đến: ${new Date(formValue.toDate).toLocaleDateString('vi-VN')}`);
    }
    if (formValue.trainerId) {
      const trainer = this.trainers.find(t => t.id === parseInt(formValue.trainerId));
      if (trainer) {
        filters.push(`PT: ${trainer.name}`);
      }
    }
    if (formValue.month) {
      filters.push(`Tháng: ${formValue.month}`);
    }
    
    return filters.join(' | ');
  }

  // Helper methods for totals in templates
  getTotalSessionsByPT(): number {
    return this.commissionByPT.reduce((sum, item) => sum + item.totalSessions, 0);
  }

  getTotalRevenuByPT(): number {
    return this.commissionByPT.reduce((sum, item) => sum + item.totalRevenue, 0);
  }

  getTotalCommissionByPT(): number {
    return this.commissionByPT.reduce((sum, item) => sum + item.totalCommission, 0);
  }

  getTotalSessionsByMonth(): number {
    return this.commissionByMonth.reduce((sum, item) => sum + item.totalSessions, 0);
  }

  getTotalRevenueByMonth(): number {
    return this.commissionByMonth.reduce((sum, item) => sum + item.totalRevenue, 0);
  }

  getTotalGymRevenueByMonth(): number {
    return this.commissionByMonth.reduce((sum, item) => sum + item.totalGymRevenue, 0);
  }

  getTotalPTCommissionByMonth(): number {
    return this.commissionByMonth.reduce((sum, item) => sum + item.totalPTCommission, 0);
  }
}
