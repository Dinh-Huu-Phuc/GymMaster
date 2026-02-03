import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router, NavigationEnd } from '@angular/router';
import { AuthService } from '../../core/services/auth';
import { CartService } from '../../core/services/cart.service';
import { NotificationBellComponent } from '../notification-bell/notification-bell.component';
import { filter } from 'rxjs/operators';

@Component({
  selector: 'app-header',
  imports: [CommonModule, RouterModule, NotificationBellComponent],
  templateUrl: './header.html',
  styleUrl: './header.css',
})
export class HeaderComponent implements OnInit {
  private authService = inject(AuthService);
  private cartService = inject(CartService);
  private router = inject(Router);

  cartCount = 0;
  currentRoute = '';

  ngOnInit(): void {
    this.cartService.cartItems$.subscribe(() => {
      this.cartCount = this.cartService.getCartCount();
    });

    // Track current route
    this.currentRoute = this.router.url;
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd)
    ).subscribe((event: any) => {
      this.currentRoute = event.url;
    });
  }

  get isAuthenticated(): boolean {
    // Don't show authenticated state on auth pages
    if (this.isAuthPage()) {
      return false;
    }
    return this.authService.isAuthenticated();
  }

  private isAuthPage(): boolean {
    return this.currentRoute.includes('/auth/login') || 
           this.currentRoute.includes('/auth/register') ||
           this.currentRoute.includes('/auth/membership-registration');
  }

  get isAdmin(): boolean {
    return this.authService.isAdmin();
  }

  get isMember(): boolean {
    return this.authService.isMember();
  }

  get isStaff(): boolean {
    return this.authService.isStaff();
  }

  get currentUser() {
    return this.authService.getCurrentUser();
  }

  getPageTitle(): string {
    const url = this.router.url;
    const titleMap: { [key: string]: string } = {
      '/': 'TRANG CHỦ',
      '/member/pt-booking': 'PT BOOKING',
      '/pt-booking': 'PT BOOKING',
      '/store': 'CỬA HÀNG',
      '/cart': 'GIỎ HÀNG',
      '/checkout': 'THANH TOÁN',
      '/news': 'CỘNG ĐỒNG',
      '/community': 'CỘNG ĐỒNG',
      '/auth/login': 'ĐĂNG NHẬP',
      '/auth/register': 'ĐĂNG KÝ',
      '/admin/dashboard': 'ADMIN DASHBOARD',
      '/admin/members': 'QUẢN LÝ THÀNH VIÊN'
    };
    return titleMap[url] || 'GYMMASTER';
  }

  logout(): void {
    this.authService.logout();
  }
}