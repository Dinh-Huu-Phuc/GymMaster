import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';
import { AnalyticsService, RevenueStatistics } from '../../core/services/analytics.service';
import * as XLSX from 'xlsx';

@Component({
  selector: 'app-admin-analytics',
  standalone: true,
  imports: [CommonModule, RouterModule, AdminSidebarComponent, FormsModule],
  templateUrl: './admin-analytics.html',
  styleUrls: ['./admin-analytics.css']
})
export class AdminAnalyticsComponent implements OnInit {
  activeTab: 'commissions' | 'orders' | 'memberships' = 'commissions';
  
  commissionStats: RevenueStatistics | null = null;
  orderStats: RevenueStatistics | null = null;
  membershipStats: RevenueStatistics | null = null;
  
  startDate: string = '';
  endDate: string = '';
  
  loading = false;
  error: string | null = null;

  constructor(
    private analyticsService: AnalyticsService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadAllStatistics();
  }

  loadAllStatistics(): void {
    this.loadCommissionStatistics();
    this.loadOrderStatistics();
    this.loadMembershipStatistics();
  }

  loadCommissionStatistics(): void {
    this.loading = true;
    this.error = null;
    
    this.analyticsService.getCommissionStatistics(this.startDate, this.endDate)
      .subscribe({
        next: (data) => {
          this.commissionStats = data;
          this.loading = false;
          this.cdr.detectChanges(); // Force change detection
          console.log('✅ Commission stats loaded');
        },
        error: (err) => {
          this.error = 'Không thể tải thống kê hoa hồng';
          this.loading = false;
          this.cdr.detectChanges();
          console.error('Error loading commission statistics:', err);
        }
      });
  }

  loadOrderStatistics(): void {
    this.loading = true;
    this.error = null;
    
    this.analyticsService.getOrderStatistics(this.startDate, this.endDate)
      .subscribe({
        next: (data) => {
          this.orderStats = data;
          this.loading = false;
          this.cdr.detectChanges(); // Force change detection
          console.log('✅ Order stats loaded');
        },
        error: (err) => {
          this.error = 'Không thể tải thống kê đơn hàng';
          this.loading = false;
          this.cdr.detectChanges();
          console.error('Error loading order statistics:', err);
        }
      });
  }

  loadMembershipStatistics(): void {
    this.loading = true;
    this.error = null;
    
    this.analyticsService.getMembershipStatistics(this.startDate, this.endDate)
      .subscribe({
        next: (data) => {
          this.membershipStats = data;
          this.loading = false;
          this.cdr.detectChanges(); // Force change detection
          console.log('✅ Membership stats loaded');
        },
        error: (err) => {
          this.error = 'Không thể tải thống kê gói tập';
          this.loading = false;
          this.cdr.detectChanges();
          console.error('Error loading membership statistics:', err);
        }
      });
  }

  applyFilter(): void {
    this.loadAllStatistics();
  }

  clearFilter(): void {
    this.startDate = '';
    this.endDate = '';
    this.loadAllStatistics();
  }

  exportToExcel(type: 'commissions' | 'orders' | 'memberships'): void {
    let data: RevenueStatistics | null = null;
    let fileName = '';

    switch (type) {
      case 'commissions':
        data = this.commissionStats;
        fileName = 'Thong_Ke_Hoa_Hong.xlsx';
        break;
      case 'orders':
        data = this.orderStats;
        fileName = 'Thong_Ke_Don_Hang.xlsx';
        break;
      case 'memberships':
        data = this.membershipStats;
        fileName = 'Thong_Ke_Goi_Tap.xlsx';
        break;
    }

    if (!data || !data.details || data.details.length === 0) {
      alert('Không có dữ liệu để xuất!');
      return;
    }

    // Prepare data for Excel
    const excelData: any[] = data.details.map(item => ({
      'ID': item.id,
      'Ngày': new Date(item.date).toLocaleDateString('vi-VN'),
      'Số tiền': item.amount.toLocaleString('vi-VN') + ' VNĐ',
      'Mô tả': item.description,
      'Loại': item.type,
      'Trạng thái': item.status
    }));

    // Add summary row
    excelData.push({
      'ID': '',
      'Ngày': '',
      'Số tiền': '',
      'Mô tả': 'TỔNG CỘNG',
      'Loại': '',
      'Trạng thái': data.totalRevenue.toLocaleString('vi-VN') + ' VNĐ'
    });

    // Create worksheet
    const ws: XLSX.WorkSheet = XLSX.utils.json_to_sheet(excelData);
    
    // Create workbook
    const wb: XLSX.WorkBook = XLSX.utils.book_new();
    XLSX.utils.book_append_sheet(wb, ws, 'Thống kê');
    
    // Save file
    XLSX.writeFile(wb, fileName);
  }

  formatCurrency(amount: number): string {
    return amount.toLocaleString('vi-VN') + ' VNĐ';
  }

  formatDate(date: string): string {
    return new Date(date).toLocaleDateString('vi-VN');
  }
}
