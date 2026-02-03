import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { PTAvailabilityService, PTAvailability, CreatePTAvailability } from '../../core/services/pt-availability.service';
import { AuthService } from '../../core/services/auth';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

@Component({
  selector: 'app-pt-schedule',
  standalone: true,
  imports: [CommonModule, FormsModule, AdminSidebarComponent],
  templateUrl: './pt-schedule.component.html',
  styleUrls: ['./pt-schedule.component.css']
})
export class PTScheduleComponent implements OnInit {
  currentStaffId: number = 0;
  currentUserRole: string = '';
  isSuperAdmin: boolean = false;
  availabilities: PTAvailability[] = [];
  groupedAvailabilities: { [key: number]: PTAvailability[] } = {};
  groupedByStaff: { [key: number]: { staffName: string, availabilities: PTAvailability[] } } = {};

  showAddModal = false;
  showEditModal = false;
  selectedAvailability: PTAvailability | null = null;

  // Form data
  availabilityForm = {
    dayOfWeek: 1, // Monday by default
    startTime: '09:00',
    endTime: '17:00',
    isAvailable: true
  };

  days = [
    { value: 1, name: 'Thứ 2' },
    { value: 2, name: 'Thứ 3' },
    { value: 3, name: 'Thứ 4' },
    { value: 4, name: 'Thứ 5' },
    { value: 5, name: 'Thứ 6' },
    { value: 6, name: 'Thứ 7' },
    { value: 0, name: 'Chủ nhật' }
  ];

  timeSlots: string[] = [];

  constructor(
    private availabilityService: PTAvailabilityService,
    private authService: AuthService,
    private cdr: ChangeDetectorRef
  ) {
    // Generate time slots from 06:00 to 22:00
    for (let hour = 6; hour <= 22; hour++) {
      this.timeSlots.push(`${hour.toString().padStart(2, '0')}:00`);
      if (hour < 22) {
        this.timeSlots.push(`${hour.toString().padStart(2, '0')}:30`);
      }
    }
  }

  ngOnInit(): void {
    const user = this.authService.getCurrentUser();
    console.log('Current user:', user); // Debug log

    if (user && user.userId) {
      this.currentStaffId = parseInt(user.userId);
      this.currentUserRole = user.role || '';
      this.isSuperAdmin = this.currentUserRole === 'SuperAdmin';
      
      console.log('Current staffId:', this.currentStaffId);
      console.log('Current role:', this.currentUserRole);
      console.log('Is SuperAdmin:', this.isSuperAdmin);

      if (isNaN(this.currentStaffId)) {
        console.error('Invalid staffId:', user.userId);
        alert('ID tài khoản không hợp lệ. Vui lòng đăng nhập lại.');
        return;
      }

      this.loadAvailabilities();
    } else {
      console.error('No user ID found. Please ensure you are logged in.');
      alert('Không tìm thấy thông tin tài khoản. Vui lòng đăng nhập lại.');
    }
  }

  loadAvailabilities(): void {
    if (this.isSuperAdmin) {
      // SuperAdmin: Load ALL PT availabilities
      console.log('🔵 Loading ALL PT availabilities (SuperAdmin mode)');
      this.availabilityService.getAllAvailabilities().subscribe({
        next: (data) => {
          console.log('✅ Loaded all availabilities:', data.length);
          this.availabilities = data;
          this.groupByDay();
          this.groupByStaff();
          this.cdr.detectChanges();
        },
        error: (error) => {
          console.error('❌ Error loading all availabilities:', error);
          alert('Không thể tải lịch rảnh của các PT');
        }
      });
    } else {
      // Staff/PT: Load only their own availability
      console.log('🟢 Loading availability for staffId:', this.currentStaffId);
      this.availabilityService.getStaffAvailability(this.currentStaffId).subscribe({
        next: (data) => {
          console.log('✅ Loaded staff availability:', data.length);
          this.availabilities = data;
          this.groupByDay();
          this.cdr.detectChanges();
        },
        error: (error) => {
          console.error('❌ Error loading availabilities:', error);
          alert('Không thể tải lịch rảnh');
        }
      });
    }
  }

  groupByDay(): void {
    this.groupedAvailabilities = {};
    this.availabilities.forEach(avail => {
      if (!this.groupedAvailabilities[avail.dayOfWeek]) {
        this.groupedAvailabilities[avail.dayOfWeek] = [];
      }
      this.groupedAvailabilities[avail.dayOfWeek].push(avail);
    });
  }

  groupByStaff(): void {
    this.groupedByStaff = {};
    this.availabilities.forEach(avail => {
      if (!this.groupedByStaff[avail.staffId]) {
        this.groupedByStaff[avail.staffId] = {
          staffName: avail.staffName || `PT #${avail.staffId}`,
          availabilities: []
        };
      }
      this.groupedByStaff[avail.staffId].availabilities.push(avail);
    });
  }

  getStaffIds(): number[] {
    return Object.keys(this.groupedByStaff).map(id => parseInt(id));
  }

  getStaffName(staffId: number): string {
    return this.groupedByStaff[staffId]?.staffName || `PT #${staffId}`;
  }

  getStaffAvailabilities(staffId: number): PTAvailability[] {
    return this.groupedByStaff[staffId]?.availabilities || [];
  }

  getStaffAvailabilitiesForDay(staffId: number, dayValue: number): PTAvailability[] {
    const staffAvails = this.getStaffAvailabilities(staffId);
    return staffAvails.filter(a => a.dayOfWeek === dayValue);
  }

  getAvailabilitiesForDay(dayValue: number): PTAvailability[] {
    return this.groupedAvailabilities[dayValue] || [];
  }

  toggleAddForm(): void {
    this.showAddModal = !this.showAddModal;
    if (this.showAddModal) {
      // Close edit form if open
      this.showEditModal = false;
      // Reset form to defaults
      this.availabilityForm = {
        dayOfWeek: 1,
        startTime: '09:00',
        endTime: '17:00',
        isAvailable: true
      };
    }
  }

  openAddModal(dayOfWeek?: number): void {
    console.log('openAddModal called with dayOfWeek:', dayOfWeek);
    this.availabilityForm = {
      dayOfWeek: dayOfWeek !== undefined ? dayOfWeek : 1,
      startTime: '09:00',
      endTime: '17:00',
      isAvailable: true
    };
    this.showAddModal = true;
    console.log('showAddModal set to:', this.showAddModal);

    // Force change detection
    setTimeout(() => {
      this.cdr.detectChanges();
    }, 0);
  }

  openEditModal(availability: PTAvailability): void {
    this.selectedAvailability = availability;
    this.availabilityForm = {
      dayOfWeek: availability.dayOfWeek,
      startTime: this.formatTimeForInput(availability.startTime),
      endTime: this.formatTimeForInput(availability.endTime),
      isAvailable: availability.isAvailable
    };
    this.showEditModal = true;
  }

  closeModals(): void {
    this.showAddModal = false;
    this.showEditModal = false;
    this.selectedAvailability = null;
  }

  addAvailability(): void {
    const data: CreatePTAvailability = {
      staffId: this.currentStaffId,
      dayOfWeek: Number(this.availabilityForm.dayOfWeek), // ✅ Convert to number
      startTime: this.availabilityForm.startTime + ':00',
      endTime: this.availabilityForm.endTime + ':00',
      isAvailable: this.availabilityForm.isAvailable
    };

    console.log('=== SENDING DATA TO API ===');
    console.log('Current staffId:', this.currentStaffId);
    console.log('Data being sent:', JSON.stringify(data, null, 2));
    console.log('=========================');

    this.availabilityService.createAvailability(data).subscribe({
      next: () => {
        alert('Thêm lịch rảnh thành công!');
        this.showAddModal = false; // Close form after success
        this.loadAvailabilities();
      },
      error: (error) => {
        console.error('=== ERROR DETAILS ===');
        console.error('Full error:', error);
        console.error('Error status:', error.status);
        console.error('Error message:', error.error);
        console.error('====================');

        let message = 'Không thể thêm lịch rảnh';
        if (error.error?.message) {
          message = error.error.message;
        } else if (error.error?.errors) {
          // Validation errors from backend
          const errors = error.error.errors;
          message = Object.keys(errors).map(key => `${key}: ${errors[key].join(', ')}`).join('\n');
        }
        alert(message);
      }
    });
  }

  updateAvailability(): void {
    if (!this.selectedAvailability) return;

    const data = {
      startTime: this.availabilityForm.startTime + ':00',
      endTime: this.availabilityForm.endTime + ':00',
      isAvailable: this.availabilityForm.isAvailable
    };

    this.availabilityService.updateAvailability(this.selectedAvailability.id, data).subscribe({
      next: () => {
        alert('Cập nhật lịch rảnh thành công!');
        this.showEditModal = false; // Close edit form
        this.loadAvailabilities();
        this.cdr.detectChanges(); // Force UI update
      },
      error: (error) => {
        console.error('Error updating availability:', error);
        const message = error.error?.message || 'Không thể cập nhật lịch rảnh';
        alert(message);
      }
    });
  }

  deleteAvailability(id: number): void {
    if (!confirm('Bạn có chắc chắn muốn xóa lịch rảnh này?')) return;

    this.availabilityService.deleteAvailability(id).subscribe({
      next: () => {
        alert('Xóa lịch rảnh thành công!');
        this.loadAvailabilities();
      },
      error: (error) => {
        console.error('Error deleting availability:', error);
        alert('Không thể xóa lịch rảnh');
      }
    });
  }

  formatTimeForInput(time: string): string {
    if (!time) return '';
    // Convert "09:00:00" to "09:00"
    const parts = time.split(':');
    return `${parts[0]}:${parts[1]}`;
  }

  formatTimeDisplay(time: string): string {
    if (!time) return '';
    const parts = time.split(':');
    return `${parts[0]}:${parts[1]}`;
  }

  getDayName(dayValue: number): string {
    const day = this.days.find(d => d.value === dayValue);
    return day ? day.name : '';
  }
}
