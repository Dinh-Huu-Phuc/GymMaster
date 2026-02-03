import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

interface Member {
  userId: number;
  fullName: string;
  email: string;
  phone: string;
  membershipType: string;
  membershipId?: string;
  membershipStartDate?: string;
  membershipEndDate?: string;
  status: string;
  avatarUrl?: string;
  createdAt: string;
}

@Component({
  selector: 'app-admin-members',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, AdminSidebarComponent],
  templateUrl: './admin-members.html',
  styleUrls: ['./admin-members.css']
})
export class AdminMembersComponent implements OnInit {
  members: Member[] = [];
  filteredMembers: Member[] = [];
  searchTerm = '';
  filterStatus = 'all'; // Mặc định là tất cả
  filterPlan = 'all';
  showAddModal = false;
  showEditModal = false;
  selectedMember: Member | null = null;
  loading = false;

  private apiUrl = environment.apiUrl || 'http://localhost:5000/api';

  newMember: Partial<Member> = {
    fullName: '',
    email: '',
    phone: '',
    membershipType: 'Starter',
    status: 'ACTIVE'
  };

  constructor(private http: HttpClient, private cdr: ChangeDetectorRef) {}

  ngOnInit(): void {
    console.log('AdminMembersComponent initialized');
    console.log('API URL:', this.apiUrl);
    this.loadMembers();
  }

  loadMembers(): void {
    console.log('Loading members from:', `${this.apiUrl}/Auth/users`);
    this.loading = true;
    
    // Set timeout to prevent infinite loading
    const timeout = setTimeout(() => {
      if (this.loading) {
        console.warn('Loading timeout - forcing loading to false');
        this.loading = false;
        this.cdr.detectChanges();
      }
    }, 10000); // 10 seconds timeout
    
    this.http.get<Member[]>(`${this.apiUrl}/Auth/users`).subscribe({
      next: (data) => {
        clearTimeout(timeout);
        console.log('Members loaded successfully:', data);
        console.log('Number of members:', data.length);
        this.members = data;
        this.filteredMembers = [...this.members];
        console.log('filteredMembers:', this.filteredMembers);
        console.log('filteredMembers.length:', this.filteredMembers.length);
        this.loading = false;
        console.log('loading set to false');
        this.cdr.detectChanges();
      },
      error: (error) => {
        clearTimeout(timeout);
        console.error('Error loading members:', error);
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  filterMembers(): void {
    this.filteredMembers = this.members.filter(member => {
      const matchesSearch = member.fullName.toLowerCase().includes(this.searchTerm.toLowerCase()) ||
                           member.email.toLowerCase().includes(this.searchTerm.toLowerCase()) ||
                           member.phone.includes(this.searchTerm);
      
      // Support both Vietnamese and English status
      let matchesStatus = this.filterStatus === 'all';
      if (!matchesStatus) {
        if (this.filterStatus === 'ACTIVE' || this.filterStatus === 'Hoạt động') {
          matchesStatus = member.status === 'ACTIVE' || member.status === 'Hoạt động';
        } else if (this.filterStatus === 'INACTIVE' || this.filterStatus === 'Hết hạn') {
          matchesStatus = member.status === 'INACTIVE' || member.status === 'Hết hạn';
        } else if (this.filterStatus === 'SUSPENDED' || this.filterStatus === 'Tạm ngưng') {
          matchesStatus = member.status === 'SUSPENDED' || member.status === 'Tạm ngưng';
        } else {
          matchesStatus = member.status === this.filterStatus;
        }
      }
      
      const matchesPlan = this.filterPlan === 'all' || member.membershipType === this.filterPlan;

      return matchesSearch && matchesStatus && matchesPlan;
    });
  }

  openAddModal(): void {
    this.newMember = {
      fullName: '',
      email: '',
      phone: '',
      membershipType: 'Starter',
      status: 'ACTIVE'
    };
    this.showAddModal = true;
  }

  closeAddModal(): void {
    this.showAddModal = false;
  }

  addMember(): void {
    // TODO: Implement API call to add member
    alert('Chức năng thêm hội viên sẽ được triển khai sau');
    this.closeAddModal();
  }

  openEditModal(member: Member): void {
    console.log('Opening edit modal for member:', member);
    this.selectedMember = { ...member };
    this.showEditModal = true;
    console.log('showEditModal set to:', this.showEditModal);
    console.log('selectedMember:', this.selectedMember);
    this.cdr.detectChanges();
    console.log('Change detection triggered');
  }

  closeEditModal(): void {
    this.showEditModal = false;
    this.selectedMember = null;
  }

  updateMember(): void {
    if (!this.selectedMember) return;

    const updateData = {
      fullName: this.selectedMember.fullName,
      email: this.selectedMember.email,
      phone: this.selectedMember.phone,
      membershipType: this.selectedMember.membershipType,
      membershipStartDate: this.selectedMember.membershipStartDate,
      membershipEndDate: this.selectedMember.membershipEndDate,
      status: this.selectedMember.status
    };

    this.http.put(`${this.apiUrl}/Auth/users/${this.selectedMember.userId}`, updateData).subscribe({
      next: (response: any) => {
        console.log('Member updated successfully:', response);
        // Reload members list
        this.loadMembers();
        this.closeEditModal();
        alert('Cập nhật hội viên thành công!');
      },
      error: (error) => {
        console.error('Error updating member:', error);
        alert('Lỗi khi cập nhật hội viên: ' + (error.error?.message || 'Vui lòng thử lại'));
      }
    });
  }

  deleteMember(userId: number): void {
    if (confirm('Bạn có chắc muốn xóa hội viên này?')) {
      // TODO: Implement API call to delete member
      alert('Chức năng xóa hội viên sẽ được triển khai sau');
    }
  }

  getStatusBadgeClass(status: string): string {
    const classes: { [key: string]: string } = {
      'ACTIVE': 'badge-success',
      'INACTIVE': 'badge-danger',
      'SUSPENDED': 'badge-warning'
    };
    return classes[status] || 'badge-default';
  }

  getStatusText(status: string): string {
    const texts: { [key: string]: string } = {
      'ACTIVE': 'Hoạt động',
      'INACTIVE': 'Hết hạn',
      'SUSPENDED': 'Tạm ngưng'
    };
    return texts[status] || status;
  }

  getAvatarUrl(member: Member): string {
    if (member.avatarUrl) {
      return `${this.apiUrl.replace('/api', '')}${member.avatarUrl}`;
    }
    return `https://ui-avatars.com/api/?name=${encodeURIComponent(member.fullName)}&background=ccff00&color=000`;
  }

  formatDate(dateString?: string): string {
    if (!dateString) return 'N/A';
    const date = new Date(dateString);
    return date.toLocaleDateString('vi-VN');
  }

  exportToCSV(): void {
    const headers = ['ID', 'Họ tên', 'Email', 'Điện thoại', 'Gói tập', 'Ngày bắt đầu', 'Ngày kết thúc', 'Trạng thái'];
    const rows = this.filteredMembers.map(m => [
      m.membershipId || m.userId, 
      m.fullName, 
      m.email, 
      m.phone, 
      m.membershipType, 
      this.formatDate(m.membershipStartDate), 
      this.formatDate(m.membershipEndDate), 
      this.getStatusText(m.status)
    ]);

    let csv = headers.join(',') + '\n';
    rows.forEach(row => {
      csv += row.join(',') + '\n';
    });

    const blob = new Blob([csv], { type: 'text/csv' });
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'members_' + new Date().toISOString().split('T')[0] + '.csv';
    a.click();
  }
}
