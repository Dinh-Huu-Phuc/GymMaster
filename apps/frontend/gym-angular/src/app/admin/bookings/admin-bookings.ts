import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';
import { CommissionService } from '../../core/services/commission.service';

interface Booking {
  id: number;
  userId: number;
  userName: string;
  trainerId: number;
  trainerName: string;
  bookingDate: string;
  startTime: string;
  endTime: string;
  phoneNumber: string;
  status: string;
  notes: string;
  hourlyRate?: number; // Session price at time of booking
  originalStatus?: string;
  statusChanged?: boolean;
}

@Component({
  selector: 'app-admin-bookings',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, AdminSidebarComponent],
  template: `
    <div class="admin-layout">
      <!-- Shared Sidebar Component -->
      <app-admin-sidebar></app-admin-sidebar>
      
      <main class="admin-main">
        <header class="admin-header">
          <h1>Quản lý Lịch PT</h1>
          <p style="color: #999; margin-top: 0.5rem;">Tổng số: {{bookings.length}} lịch hẹn</p>
        </header>
        
        <div class="content-container">
          <section class="section">
            <div class="section-header">
              <h2><i class="fas fa-calendar-check"></i> Lịch hẹn PT</h2>
            </div>
            
            <div *ngIf="loading" class="loading">
              <div class="loading-spinner"></div>
            </div>

            <div *ngIf="!loading && bookings.length === 0" class="empty-state">
              <i class="fas fa-calendar-times"></i>
              <p>Chưa có lịch hẹn nào</p>
            </div>

            <div *ngIf="!loading && bookings.length > 0" class="table-container">
              <table class="bookings-table">
                <thead>
                  <tr>
                    <th>ID</th>
                    <th>Hội viên</th>
                    <th>Huấn luyện viên</th>
                    <th>Ngày</th>
                    <th>Giờ</th>
                    <th>SĐT</th>
                    <th>Trạng thái</th>
                    <th>Ghi chú</th>
                    <th>Hành động</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let booking of bookings">
                    <td class="booking-id">#{{booking.id}}</td>
                    <td>
                      <div class="member-info">
                        <strong>{{booking.userName}}</strong>
                        <span class="member-badge">ID: {{booking.userId}}</span>
                      </div>
                    </td>
                    <td>
                      <div class="trainer-info">
                        <strong>{{booking.trainerName}}</strong>
                        <span class="trainer-badge">ID: {{booking.trainerId}}</span>
                      </div>
                    </td>
                    <td>{{booking.bookingDate | date:'dd/MM/yyyy'}}</td>
                    <td class="time-slot">{{formatTimeSlot(booking.startTime, booking.endTime)}}</td>
                    <td>
                      <a [href]="'tel:' + booking.phoneNumber" class="phone-link">
                        <i class="fas fa-phone"></i> {{booking.phoneNumber}}
                      </a>
                    </td>
                    <td>
                      <select 
                        class="status-select"
                        [(ngModel)]="booking.status"
                        [ngClass]="getStatusClass(booking.status)"
                        (change)="onStatusChange(booking)">
                        <option value="Pending">Chờ xác nhận</option>
                        <option value="Confirmed">Đã xác nhận</option>
                        <option value="Cancelled">Đã hủy</option>
                        <option value="Completed">Hoàn thành</option>
                      </select>
                    </td>
                    <td class="notes-cell">{{booking.notes || '-'}}</td>
                    <td>
                      <div class="action-buttons">
                        <button 
                          class="btn-update"
                          (click)="updateBookingStatus(booking)"
                          [disabled]="!booking.statusChanged"
                          [title]="booking.status === 'Completed' && booking.statusChanged ? 'Lưu và tính hoa hồng' : 'Lưu thay đổi'">
                          <i class="fas fa-save"></i>
                        </button>
                      </div>
                    </td>
                  </tr>
                </tbody>
              </table> x
            </div>
          </section>
        </div>
      </main>
    </div>
  `,
  styles: [`
    @import '../dashboard/admin-dashboard.css';
    
    .content-container {
      padding: 2rem;
      max-width: 1600px;
      margin: 0 auto;
    }
    
    .section {
      background: rgba(255,255,255,0.05);
      border-radius: 12px;
      padding: 2rem;
      margin-bottom: 2rem;
    }

    .section-header {
      margin-bottom: 2rem;
    }
    
    .section h2 {
      margin: 0;
      font-size: 24px;
      color: #fff;
    }
    
    .section h2 i {
      margin-right: 10px;
      color: #ccff00;
    }
    
    .loading {
      display: flex;
      justify-content: center;
      align-items: center;
      padding: 4rem;
      min-height: 300px;
    }

    .loading-spinner {
      width: 50px;
      height: 50px;
      border: 4px solid rgba(204, 255, 0, 0.1);
      border-top-color: #ccff00;
      border-radius: 50%;
      animation: spin 1s linear infinite;
    }

    @keyframes spin {
      from { transform: rotate(0deg); }
      to { transform: rotate(360deg); }
    }

    .empty-state {
      text-align: center;
      padding: 4rem;
      color: #666;
    }

    .empty-state i {
      font-size: 64px;
      margin-bottom: 1rem;
      opacity: 0.5;
    }

    .table-container {
      overflow-x: auto;
    }

    .bookings-table {
      width: 100%;
      border-collapse: collapse;
      min-width: 1000px;
    }

    .bookings-table thead {
      background: rgba(255,255,255,0.1);
    }

    .bookings-table th {
      padding: 1rem;
      text-align: left;
      font-weight: 600;
      color: #ccff00;
      border-bottom: 2px solid rgba(255,255,255,0.1);
      white-space: nowrap;
    }

    .bookings-table td {
      padding: 1rem;
      border-bottom: 1px solid rgba(255,255,255,0.05);
      color: #ccc;
    }

    .bookings-table tbody tr:hover {
      background: rgba(255,255,255,0.05);
    }

    .booking-id {
      color: #ccff00;
      font-weight: 600;
    }

    .member-info, .trainer-info {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .member-badge, .trainer-badge {
      font-size: 11px;
      color: #999;
      background: rgba(255,255,255,0.05);
      padding: 2px 6px;
      border-radius: 4px;
      width: fit-content;
    }

    .time-slot {
      color: #ccff00;
      font-weight: 600;
    }

    .phone-link {
      color: #ccff00;
      text-decoration: none;
      display: inline-flex;
      align-items: center;
      gap: 5px;
    }

    .phone-link:hover {
      text-decoration: underline;
    }

    .notes-cell {
      max-width: 200px;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .status-select {
      padding: 6px 12px;
      border-radius: 20px;
      border: none;
      font-size: 12px;
      font-weight: 600;
      cursor: pointer;
      color: #fff;
      background: #666;
      min-width: 120px;
    }

    .status-select.pending {
      background: #ff9800;
    }

    .status-select.confirmed {
      background: #4CAF50;
    }

    .status-select.cancelled {
      background: #f44336;
    }

    .status-select.completed {
      background: #2196F3;
    }

    .btn-update {
      padding: 8px 12px;
      border: none;
      border-radius: 6px;
      font-size: 14px;
      cursor: pointer;
      transition: all 0.3s;
      background: #ccff00;
      color: #000;
    }

    .btn-update:hover:not(:disabled) {
      background: #b3e600;
      transform: translateY(-2px);
    }

    .btn-update:disabled {
      opacity: 0.3;
      cursor: not-allowed;
    }

    .action-buttons {
      display: flex;
      gap: 8px;
      align-items: center;
    }

    .btn-complete {
      padding: 8px 16px;
      border: none;
      border-radius: 6px;
      font-size: 14px;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
      background: #4CAF50;
      color: #fff;
      display: inline-flex;
      align-items: center;
      gap: 6px;
      white-space: nowrap;
    }

    .btn-complete:hover {
      background: #45a049;
      transform: translateY(-2px);
      box-shadow: 0 4px 8px rgba(76, 175, 80, 0.3);
    }

    .btn-complete i {
      font-size: 16px;
    }
  `]
})
export class AdminBookingsComponent implements OnInit {
  private apiUrl = environment.apiUrl;
  
  // Static cache
  private static cachedBookings: Booking[] = [];
  private static dataLoaded = false;
  
  bookings: Booking[] = [];
  loading = true;

  constructor(
    private http: HttpClient,
    private commissionService: CommissionService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    console.log('📅 AdminBookingsComponent initialized');
    
    if (AdminBookingsComponent.dataLoaded) {
      this.bookings = AdminBookingsComponent.cachedBookings;
      this.loading = false;
      console.log('✅ Using cached bookings:', this.bookings.length);
      this.cdr.detectChanges();
    } else {
      console.log('📥 Loading bookings from API...');
      this.loadBookings();
    }
  }

  loadBookings() {
    this.loading = true;
    console.log('📡 Fetching bookings...');
    
    this.http.get<Booking[]>(`${this.apiUrl}/PTBooking/all-bookings`).subscribe({
      next: (data) => {
        console.log('✅ Bookings loaded:', data.length);
        this.bookings = data.map(b => ({
          ...b,
          originalStatus: b.status,
          statusChanged: false
        })).sort((a, b) => new Date(b.bookingDate).getTime() - new Date(a.bookingDate).getTime());
        
        AdminBookingsComponent.cachedBookings = this.bookings;
        AdminBookingsComponent.dataLoaded = true;
        
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading bookings:', err);
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  onStatusChange(booking: Booking) {
    booking.statusChanged = booking.status !== booking.originalStatus;
  }

  updateBookingStatus(booking: Booking) {
    if (!booking.statusChanged) return;

    // If status is changed to "Completed", trigger commission calculation
    if (booking.status === 'Completed' && booking.originalStatus !== 'Completed') {
      this.completeBookingWithCommission(booking);
      return;
    }

    // For other status changes, just update the status
    this.http.put(`${this.apiUrl}/PTBooking/${booking.id}/update-status`, 
      { status: booking.status },
      { headers: { 'Content-Type': 'application/json' } }
    ).subscribe({
      next: () => {
        booking.originalStatus = booking.status;
        booking.statusChanged = false;
        // Update cache
        AdminBookingsComponent.cachedBookings = this.bookings;
        alert('Đã cập nhật trạng thái lịch hẹn thành công!');
      },
      error: (err) => {
        console.error('Error updating status:', err);
        alert('Không thể cập nhật trạng thái. Vui lòng thử lại!');
        booking.status = booking.originalStatus!;
        booking.statusChanged = false;
      }
    });
  }

  async completeBookingWithCommission(booking: Booking): Promise<void> {
    // Show confirmation dialog
    const confirmed = confirm(
      `Xác nhận hoàn thành buổi tập và tính hoa hồng?\n\n` +
      `Huấn luyện viên: ${booking.trainerName}\n` +
      `Hội viên: ${booking.userName}\n` +
      `Ngày: ${new Date(booking.bookingDate).toLocaleDateString('vi-VN')}\n\n` +
      `Hoa hồng sẽ được tính tự động (PT nhận 70%, Gym giữ 30%)`
    );

    if (!confirmed) {
      // Revert status if user cancels
      booking.status = booking.originalStatus!;
      booking.statusChanged = false;
      return;
    }

    try {
      // Call API to calculate commission (backend will update status to Completed)
      const commission = await this.commissionService.completeBooking(booking.id).toPromise();
      
      // Update booking status in UI
      booking.status = 'Completed';
      booking.originalStatus = 'Completed';
      booking.statusChanged = false;
      
      // Update cache
      AdminBookingsComponent.cachedBookings = this.bookings;
      
      // Show success message with commission details
      alert(
        `✅ Đã hoàn thành buổi tập và tính hoa hồng!\n\n` +
        `💰 Giá buổi tập: ${this.formatCurrency(commission!.sessionPrice)}\n` +
        `🏢 Doanh thu Gym (30%): ${this.formatCurrency(commission!.gymRevenue)}\n` +
        `👤 Hoa hồng PT (70%): ${this.formatCurrency(commission!.ptCommission)}\n\n` +
        `Hoa hồng đã được ghi nhận vào hệ thống.`
      );
    } catch (error: any) {
      console.error('Error completing booking:', error);
      const errorMessage = error.error?.message || 'Không thể hoàn thành buổi tập. Vui lòng thử lại!';
      alert(`❌ Lỗi: ${errorMessage}`);
      // Revert status on error
      booking.status = booking.originalStatus!;
      booking.statusChanged = false;
    }
  }

  formatTimeSlot(startTime: string, endTime: string): string {
    return `${startTime} - ${endTime}`;
  }

  getStatusClass(status: string): string {
    return status.toLowerCase();
  }

  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(amount);
  }
}
