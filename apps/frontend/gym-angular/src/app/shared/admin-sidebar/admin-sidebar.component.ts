import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { AuthService } from '../../core/services/auth';
import { NotificationBellComponent } from '../notification-bell/notification-bell.component';

@Component({
  selector: 'app-admin-sidebar',
  standalone: true,
  imports: [CommonModule, RouterModule, NotificationBellComponent],
  templateUrl: './admin-sidebar.component.html',
  styleUrls: ['./admin-sidebar.component.css']
})
export class AdminSidebarComponent implements OnInit {
  private currentUserRole: string = '';

  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  ngOnInit(): void {
    const currentUser = this.authService.getCurrentUser();
    this.currentUserRole = currentUser?.role || '';
    console.log('Admin Sidebar - Current user role:', this.currentUserRole);
  }

  /**
   * Check if current user can access a specific menu
   */
  canAccessMenu(menu: string): boolean {
    const role = this.currentUserRole;
    
    // SuperAdmin and Admin can access everything
    if (role === 'SuperAdmin' || role === 'Admin') {
      return true;
    }
    
    // Manager can access most things except settings
    if (role === 'Manager') {
      return menu !== 'settings';
    }
    
    // Staff can access limited menus + pt-schedule + my-ratings
    if (role === 'Staff') {
      return ['members', 'products', 'orders', 'bookings', 'pt-schedule', 'my-ratings', 'membership-plans'].includes(menu);
    }
    
    // PT can only access bookings, pt-schedule, my-ratings
    if (role === 'PT') {
      return ['pt-schedule', 'my-ratings'].includes(menu);
    }
    
    return false;
  }

  /**
   * Logout current user
   */
  logout(): void {
    this.authService.logout();
  }
}
