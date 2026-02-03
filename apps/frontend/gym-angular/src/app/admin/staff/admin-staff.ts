import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { StaffService, StaffDto, CreateStaffDto, UpdateStaffDto } from '../../core/services/staff.service';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

interface PermissionOption {
  value: string;
  label: string;
}

@Component({
  selector: 'app-admin-staff',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, AdminSidebarComponent],
  templateUrl: './admin-staff.html',
  styleUrls: ['./admin-staff.css', '../dashboard/admin-dashboard.css']
})
export class AdminStaffComponent implements OnInit {
  // Static cache
  private static cachedStaff: StaffDto[] = [];
  private static dataLoaded = false;

  staffList: StaffDto[] = [];
  filteredStaffList: StaffDto[] = [];
  searchTerm: string = '';
  showCreateModal: boolean = false;
  showEditModal: boolean = false;
  selectedStaff: StaffDto | null = null;

  permissionOptions: PermissionOption[] = [
    { value: 'Tay', label: 'Tập Tay (Arms)' },
    { value: 'Chân', label: 'Tập Chân (Legs)' },
    { value: 'Ngực', label: 'Tập Ngực (Chest)' },
    { value: 'Lưng', label: 'Tập Lưng (Back)' },
    { value: 'Vai', label: 'Tập Vai (Shoulders)' },
    { value: 'Bụng', label: 'Tập Bụng (Abs)' },
    { value: 'Cardio', label: 'Cardio' },
    { value: 'Yoga', label: 'Yoga' },
    { value: 'Pilates', label: 'Pilates' },
    { value: 'CrossFit', label: 'CrossFit' },
    { value: 'Bodybuilding', label: 'Bodybuilding' },
    { value: 'Powerlifting', label: 'Powerlifting' }
  ];

  newStaff: CreateStaffDto = {
    fullName: '',
    username: '',
    email: '',
    password: '',
    phoneNumber: '',
    role: 'PT',
    permissions: [],
    notes: ''
  };

  editStaff: UpdateStaffDto = {
    fullName: '',
    email: '',
    phoneNumber: '',
    role: 'PT',
    status: 'ACTIVE',
    permissions: [],
    notes: ''
  };

  loading: boolean = false;
  errorMessage: string = '';
  successMessage: string = '';

  constructor(
    private staffService: StaffService,
    private cdr: ChangeDetectorRef
  ) { }

  ngOnInit(): void {
    console.log('👥 AdminStaffComponent initialized');
    
    if (AdminStaffComponent.dataLoaded && AdminStaffComponent.cachedStaff.length > 0) {
      console.log('✅ Using cached staff:', AdminStaffComponent.cachedStaff.length);
      this.staffList = AdminStaffComponent.cachedStaff;
      this.filteredStaffList = [...this.staffList];
      this.loading = false;
      this.cdr.detectChanges();
    } else {
      console.log('📥 Loading staff from API...');
      this.loadStaff();
    }
  }

  loadStaff(): void {
    this.loading = true;
    console.log('📡 Fetching staff from API...');
    
    this.staffService.getAllStaff().subscribe({
      next: (staff) => {
        console.log('✅ Staff loaded:', staff.length);
        this.staffList = staff;
        this.filteredStaffList = staff;
        
        // Update cache
        AdminStaffComponent.cachedStaff = this.staffList;
        AdminStaffComponent.dataLoaded = true;
        
        this.loading = false;
        this.cdr.detectChanges();
        console.log('✅ UI updated with', this.filteredStaffList.length, 'staff members');
      },
      error: (error) => {
        console.error('❌ Error loading staff:', error);
        this.showError('Không thể tải danh sách nhân viên');
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  filterStaff(): void {
    if (!this.searchTerm.trim()) {
      this.filteredStaffList = this.staffList;
      return;
    }

    const term = this.searchTerm.toLowerCase();
    this.filteredStaffList = this.staffList.filter(staff =>
      staff.fullName.toLowerCase().includes(term) ||
      staff.username.toLowerCase().includes(term) ||
      staff.email.toLowerCase().includes(term) ||
      (staff.phoneNumber && staff.phoneNumber.includes(term))
    );
  }

  openCreateModal(): void {
    console.log('🔵 openCreateModal() called!');
    console.log('🔵 Current showCreateModal:', this.showCreateModal);
    console.log('🔵 Component instance:', this);
    this.resetNewStaff();
    this.showCreateModal = true;
    console.log('🔵 After set showCreateModal:', this.showCreateModal);
    this.errorMessage = '';

    // Force change detection
    setTimeout(() => {
      console.log('🔵 After timeout showCreateModal:', this.showCreateModal);
    }, 100);
  }

  closeCreateModal(): void {
    this.showCreateModal = false;
    this.resetNewStaff();
  }

  openEditModal(staff: StaffDto): void {
    this.selectedStaff = staff;
    this.editStaff = {
      fullName: staff.fullName,
      email: staff.email,
      phoneNumber: staff.phoneNumber,
      role: staff.role,
      status: staff.status,
      permissions: [...staff.permissions],
      notes: staff.notes
    };
    this.showEditModal = true;
    this.errorMessage = '';
  }

  closeEditModal(): void {
    this.showEditModal = false;
    this.selectedStaff = null;
  }

  resetNewStaff(): void {
    this.newStaff = {
      fullName: '',
      username: '',
      email: '',
      password: '',
      phoneNumber: '',
      role: 'PT',
      permissions: [],
      notes: ''
    };
  }

  togglePermission(permission: string, isCreate: boolean = true): void {
    const permissions = isCreate ? this.newStaff.permissions : this.editStaff.permissions!;
    const index = permissions.indexOf(permission);

    if (index > -1) {
      permissions.splice(index, 1);
    } else {
      permissions.push(permission);
    }
  }

  hasPermission(permission: string, isCreate: boolean = true): boolean {
    const permissions = isCreate ? this.newStaff.permissions : this.editStaff.permissions!;
    return permissions.includes(permission);
  }

  createStaff(event?: Event): void {
    if (event) {
      event.preventDefault();
    }

    if (!this.validateCreateForm()) {
      return;
    }

    this.loading = true;
    this.staffService.createStaff(this.newStaff).subscribe({
      next: () => {
        this.showSuccess('Tạo tài khoản nhân viên thành công!');
        this.loadStaff();
        this.closeCreateModal();
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Error creating staff:', error);
        this.showError(error.error?.message || 'Không thể tạo tài khoản nhân viên');
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  updateStaffInfo(): void {
    if (!this.selectedStaff) return;

    if (!this.validateEditForm()) {
      return;
    }

    this.loading = true;
    this.staffService.updateStaff(this.selectedStaff.staffId, this.editStaff).subscribe({
      next: () => {
        this.showSuccess('Cập nhật thông tin nhân viên thành công!');
        this.loadStaff();
        this.closeEditModal();
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Error updating staff:', error);
        this.showError(error.error?.message || 'Không thể cập nhật thông tin nhân viên');
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  deleteStaff(staff: StaffDto): void {
    if (!confirm(`Bạn có chắc chắn muốn xóa nhân viên ${staff.fullName}?`)) {
      return;
    }

    this.loading = true;
    this.staffService.deleteStaff(staff.staffId).subscribe({
      next: () => {
        this.showSuccess('Xóa nhân viên thành công!');
        this.loadStaff();
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Error deleting staff:', error);
        this.showError(error.error?.message || 'Không thể xóa nhân viên');
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  toggleStatus(staff: StaffDto): void {
    const newStatus = staff.status === 'ACTIVE' ? 'INACTIVE' : 'ACTIVE';

    this.staffService.updateStaff(staff.staffId, { status: newStatus }).subscribe({
      next: () => {
        this.showSuccess(`${newStatus === 'ACTIVE' ? 'Kích hoạt' : 'Vô hiệu hóa'} tài khoản thành công!`);
        this.loadStaff();
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Error toggling status:', error);
        this.showError('Không thể thay đổi trạng thái tài khoản');
        this.cdr.detectChanges();
      }
    });
  }

  validateCreateForm(): boolean {
    if (!this.newStaff.fullName.trim()) {
      this.showError('Vui lòng nhập họ tên');
      return false;
    }

    if (!this.newStaff.username.trim()) {
      this.showError('Vui lòng nhập username');
      return false;
    }

    if (!this.newStaff.email.trim() || !this.isValidEmail(this.newStaff.email)) {
      this.showError('Vui lòng nhập email hợp lệ');
      return false;
    }

    if (!this.newStaff.password || this.newStaff.password.length < 6) {
      this.showError('Mật khẩu phải có ít nhất 6 ký tự');
      return false;
    }

    if (this.newStaff.permissions.length === 0) {
      this.showError('Vui lòng chọn ít nhất một phân quyền');
      return false;
    }

    return true;
  }

  validateEditForm(): boolean {
    if (!this.editStaff.fullName?.trim()) {
      this.showError('Vui lòng nhập họ tên');
      return false;
    }

    if (!this.editStaff.email?.trim() || !this.isValidEmail(this.editStaff.email)) {
      this.showError('Vui lòng nhập email hợp lệ');
      return false;
    }

    if (!this.editStaff.permissions || this.editStaff.permissions.length === 0) {
      this.showError('Vui lòng chọn ít nhất một phân quyền');
      return false;
    }

    return true;
  }

  isValidEmail(email: string): boolean {
    const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return emailRegex.test(email);
  }

  showError(message: string): void {
    this.errorMessage = message;
    setTimeout(() => {
      this.errorMessage = '';
    }, 5000);
  }

  showSuccess(message: string): void {
    this.successMessage = message;
    setTimeout(() => {
      this.successMessage = '';
    }, 3000);
  }

  getStatusBadgeClass(status: string): string {
    return status === 'ACTIVE' ? 'badge-success' : 'badge-danger';
  }

  getStatusText(status: string): string {
    return status === 'ACTIVE' ? 'Hoạt động' : 'Vô hiệu hóa';
  }

  formatDate(dateString: string): string {
    const date = new Date(dateString);
    return date.toLocaleDateString('vi-VN');
  }
}
