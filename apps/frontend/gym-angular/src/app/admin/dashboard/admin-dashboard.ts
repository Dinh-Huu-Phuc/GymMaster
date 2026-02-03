import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AuthService } from '../../core/services/auth';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';
import { CommissionService } from '../../core/services/commission.service';

interface Member {
  userId: number;
  fullName: string;
  email: string;
  phone: string;
  membershipType: string;
  status: string;
  createdAt: string;
}

interface DashboardStats {
  totalMembers: number;
  activeMembers: number;
  totalRevenue: number;
  monthlyRevenue: number;
  totalPTs: number;
  totalBookings: number;
  totalProducts: number;
  totalOrders: number;
}

interface RecentActivity {
  id: string;
  type: 'member' | 'booking' | 'order' | 'post';
  title: string;
  description: string;
  time: string;
  icon: string;
}

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, AdminSidebarComponent],
  templateUrl: './admin-dashboard.html',
  styleUrls: ['./admin-dashboard.css']
})
export class AdminDashboardComponent implements OnInit {
  stats: DashboardStats = {
    totalMembers: 0,
    activeMembers: 0,
    totalRevenue: 0,
    monthlyRevenue: 0,
    totalPTs: 0,
    totalBookings: 0,
    totalProducts: 0,
    totalOrders: 0
  };

  recentActivities: RecentActivity[] = [];

  chartData = {
    labels: [] as string[],
    revenue: [] as number[],
    members: [] as number[]
  };
  
  selectedYear = 2026;
  selectedMonth = 1; // January 2026

  private apiUrl = environment.apiUrl || 'http://localhost:5171/api';
  private currentUserRole: string = '';

  constructor(
    private http: HttpClient, 
    private cdr: ChangeDetectorRef,
    private authService: AuthService,
    private router: Router
  ) {}

  ngOnInit(): void {
    // Get current user role
    const currentUser = this.authService.getCurrentUser();
    this.currentUserRole = currentUser?.role || '';
    
    console.log('Current user role:', this.currentUserRole);
    
    // Redirect PT to bookings page directly
    if (this.currentUserRole === 'PT') {
      this.router.navigate(['/admin/bookings']);
      return;
    }
    
    this.initializeChartData();
    this.loadDashboardData();
  }
  
  /**
   * Check if current user can access a specific menu
   * @param menu Menu identifier
   * @returns true if user can access, false otherwise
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
    
    // Staff can access limited menus
    if (role === 'Staff') {
      return ['members', 'products', 'orders'].includes(menu);
    }
    
    // PT can only access bookings (handled by *ngIf in template)
    if (role === 'PT') {
      return false; // All other menus are hidden
    }
    
    return false;
  }
  
  /**
   * Logout current user
   */
  logout(): void {
    this.authService.logout();
  }
  
  initializeChartData(): void {
    // Initialize chart for current month (January 2026)
    const daysInMonth = new Date(this.selectedYear, this.selectedMonth, 0).getDate();
    this.chartData.labels = [];
    this.chartData.revenue = [];
    
    for (let day = 1; day <= daysInMonth; day++) {
      this.chartData.labels.push(day.toString());
      this.chartData.revenue.push(0);
    }
  }

  loadDashboardData(): void {
    // Load members from API
    this.http.get<Member[]>(`${this.apiUrl}/Auth/users`).subscribe({
      next: (members) => {
        console.log('Dashboard loaded members:', members);
        this.stats.totalMembers = members.length;
        this.stats.activeMembers = members.filter(m => 
          m.status === 'ACTIVE' || m.status === 'Hoạt động'
        ).length;
        
        // Load PT bookings from API
        this.loadPTBookings();
        
        // Load revenue data (membership + orders)
        this.loadRevenueData();
        
        // Force change detection
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Error loading dashboard data:', error);
        this.loadDashboardDataFromLocalStorage();
      }
    });
  }

  loadRevenueData(): void {
    // Load membership purchases
    this.http.get<any[]>(`${this.apiUrl}/Membership/purchases`).subscribe({
      next: (purchases) => {
        console.log('Loaded membership purchases:', purchases);
        
        // Calculate total revenue from memberships (all time)
        const membershipRevenue = purchases.reduce((sum, p) => sum + (p.paidAmount || 0), 0);
        
        // Calculate monthly revenue from memberships (selected month/year)
        const monthlyMembershipRevenue = purchases
          .filter(p => {
            const purchaseDate = new Date(p.purchaseDate);
            const purchaseMonth = purchaseDate.getMonth() + 1;
            const purchaseYear = purchaseDate.getFullYear();
            
            // Convert selectedMonth to number to ensure proper comparison
            const selectedMonthNum = Number(this.selectedMonth);
            const selectedYearNum = Number(this.selectedYear);
            
            console.log(`Checking membership ${p.purchaseId || 'N/A'}: date=${p.purchaseDate}, month=${purchaseMonth}, year=${purchaseYear}, selected=${selectedMonthNum}/${selectedYearNum}, match=${purchaseMonth === selectedMonthNum && purchaseYear === selectedYearNum}`);
            
            return purchaseMonth === selectedMonthNum && 
                   purchaseYear === selectedYearNum;
          })
          .reduce((sum, p) => {
            console.log(`✅ Including membership in monthly revenue: ${p.paidAmount}`);
            return sum + (p.paidAmount || 0);
          }, 0);
        
        // Update chart with membership purchases
        this.updateDailyMembershipChart(purchases);
        
        // Load commissions and combine revenue
        this.loadCommissionsRevenue(membershipRevenue, monthlyMembershipRevenue, purchases);
      },
      error: (error) => {
        console.error('Error loading membership purchases:', error);
        // Still try to load commissions
        this.loadCommissionsRevenue(0, 0, []);
      }
    });
  }
  
  updateDailyMembershipChart(purchases: any[]): void {
    // Reset chart data first
    this.chartData.revenue = new Array(this.chartData.labels.length).fill(0);
    
    // Convert to numbers
    const selectedMonthNum = Number(this.selectedMonth);
    const selectedYearNum = Number(this.selectedYear);
    
    // Group membership purchases by day in the selected month/year
    purchases.forEach(purchase => {
      const purchaseDate = new Date(purchase.purchaseDate);
      const purchaseYear = purchaseDate.getFullYear();
      const purchaseMonth = purchaseDate.getMonth() + 1;
      const purchaseDay = purchaseDate.getDate();
      
      // Only include purchases from the selected month and year
      if (purchaseYear === selectedYearNum && purchaseMonth === selectedMonthNum) {
        const dayIndex = purchaseDay - 1;
        if (dayIndex >= 0 && dayIndex < this.chartData.revenue.length) {
          this.chartData.revenue[dayIndex] += purchase.paidAmount || 0;
        }
      }
    });
    
    console.log('Daily membership chart updated:', this.chartData);
  }

  loadCommissionsRevenue(membershipRevenue: number, monthlyMembershipRevenue: number, purchases: any[]): void {
    // Load commission data (30% gym revenue from PT sessions)
    this.http.get<any[]>(`${this.apiUrl}/Commissions/report`).subscribe({
      next: (commissions) => {
        console.log('Loaded commissions:', commissions);
        
        // Calculate total gym revenue from commissions (all time)
        const commissionsRevenue = commissions.reduce((sum, c) => sum + (c.gymRevenue || 0), 0);
        
        // Calculate monthly gym revenue from commissions (selected month/year)
        const monthlyCommissionsRevenue = commissions
          .filter(c => {
            const completedDate = new Date(c.completedAt);
            const completedMonth = completedDate.getMonth() + 1;
            const completedYear = completedDate.getFullYear();
            
            const selectedMonthNum = Number(this.selectedMonth);
            const selectedYearNum = Number(this.selectedYear);
            
            console.log(`Checking commission ${c.id}: date=${c.completedAt}, month=${completedMonth}, year=${completedYear}, selected=${selectedMonthNum}/${selectedYearNum}, match=${completedMonth === selectedMonthNum && completedYear === selectedYearNum}`);
            
            return completedMonth === selectedMonthNum && 
                   completedYear === selectedYearNum;
          })
          .reduce((sum, c) => {
            console.log(`✅ Including commission in monthly revenue: ${c.gymRevenue}`);
            return sum + (c.gymRevenue || 0);
          }, 0);
        
        // Update chart with daily commission revenue
        this.updateDailyCommissionChart(commissions);
        
        // Load orders and combine all revenue
        this.loadOrdersRevenue(membershipRevenue, monthlyMembershipRevenue, commissionsRevenue, monthlyCommissionsRevenue, purchases);
      },
      error: (error) => {
        console.error('Error loading commissions:', error);
        // Still try to load orders without commission revenue
        this.loadOrdersRevenue(membershipRevenue, monthlyMembershipRevenue, 0, 0, purchases);
      }
    });
  }
  
  updateDailyCommissionChart(commissions: any[]): void {
    // Convert to numbers
    const selectedMonthNum = Number(this.selectedMonth);
    const selectedYearNum = Number(this.selectedYear);
    
    // Group commissions by day in the selected month/year (add to existing revenue)
    commissions.forEach(commission => {
      const completedDate = new Date(commission.completedAt);
      const completedYear = completedDate.getFullYear();
      const completedMonth = completedDate.getMonth() + 1;
      const completedDay = completedDate.getDate();
      
      // Only include commissions from the selected month and year
      if (completedYear === selectedYearNum && completedMonth === selectedMonthNum) {
        const dayIndex = completedDay - 1;
        if (dayIndex >= 0 && dayIndex < this.chartData.revenue.length) {
          this.chartData.revenue[dayIndex] += commission.gymRevenue || 0;
        }
      }
    });
    
    console.log('Daily commission chart updated:', this.chartData);
  }

  loadOrdersRevenue(membershipRevenue: number, monthlyMembershipRevenue: number, commissionsRevenue: number, monthlyCommissionsRevenue: number, purchases: any[]): void {
    this.http.get<any[]>(`${this.apiUrl}/Orders`).subscribe({
      next: (orders) => {
        console.log('Loaded orders:', orders);
        
        // Log each order's status in detail
        orders.forEach(o => {
          console.log(`Order ${o.orderId}: status="${o.status}" (type: ${typeof o.status}), amount=${o.totalAmount}`);
        });
        
        // Support multiple status formats for completed/delivered orders
        const completedOrders = orders.filter(o => {
          const status = (o.status || '').toString().toLowerCase().trim();
          const isCompleted = status === 'completed' || 
                             status === 'delivered' ||  // ✅ Added "Delivered" status
                             status === 'hoàn thành' || 
                             status === 'hoanthanh' ||
                             status === 'đã giao' ||    // ✅ Added Vietnamese "Đã giao"
                             status === 'dagiao' ||
                             status === 'done';
          
          if (isCompleted) {
            console.log(`✅ Order ${o.orderId} is completed with status: "${o.status}"`);
          } else {
            console.log(`❌ Order ${o.orderId} NOT completed. Status: "${o.status}" (normalized: "${status}")`);
          }
          
          return isCompleted;
        });
        
        console.log('Completed orders:', completedOrders);
        console.log('Completed orders count:', completedOrders.length);
        
        // Calculate total revenue from completed orders (all time)
        const ordersRevenue = completedOrders.reduce((sum, o) => {
          console.log(`Order ${o.orderId}: ${o.totalAmount}`);
          return sum + (o.totalAmount || 0);
        }, 0);
        
        // Calculate monthly revenue from completed orders (selected month/year)
        const monthlyOrdersRevenue = completedOrders
          .filter(o => {
            const orderDate = new Date(o.createdAt);
            const orderMonth = orderDate.getMonth() + 1; // getMonth() returns 0-11, so add 1
            const orderYear = orderDate.getFullYear();
            
            // Convert selectedMonth to number to ensure proper comparison
            const selectedMonthNum = Number(this.selectedMonth);
            const selectedYearNum = Number(this.selectedYear);
            
            console.log(`Checking order ${o.orderId}: date=${o.createdAt}, month=${orderMonth}, year=${orderYear}, selected=${selectedMonthNum}/${selectedYearNum}, match=${orderMonth === selectedMonthNum && orderYear === selectedYearNum}`);
            
            return orderMonth === selectedMonthNum && 
                   orderYear === selectedYearNum;
          })
          .reduce((sum, o) => {
            console.log(`✅ Including order ${o.orderId} in monthly revenue: ${o.totalAmount}`);
            return sum + (o.totalAmount || 0);
          }, 0);
        
        // Combine revenues: Memberships + Commissions (30%) + Orders
        this.stats.totalRevenue = membershipRevenue + commissionsRevenue + ordersRevenue;
        this.stats.monthlyRevenue = monthlyMembershipRevenue + monthlyCommissionsRevenue + monthlyOrdersRevenue;
        this.stats.totalOrders = orders.length;
        
        console.log('Revenue breakdown:', {
          membershipRevenue,
          commissionsRevenue,
          ordersRevenue,
          totalRevenue: this.stats.totalRevenue,
          monthlyMembershipRevenue,
          monthlyCommissionsRevenue,
          monthlyOrdersRevenue,
          monthlyRevenue: this.stats.monthlyRevenue,
          completedOrdersCount: completedOrders.length,
          selectedMonth: this.selectedMonth,
          selectedYear: this.selectedYear
        });
        
        // Update chart with daily revenue data
        this.updateDailyRevenueChart(completedOrders);
        
        // Load recent activities
        this.loadRecentActivitiesFromAPI();
        
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Error loading orders:', error);
        // Set revenue from memberships and commissions only
        this.stats.totalRevenue = membershipRevenue + commissionsRevenue;
        this.stats.monthlyRevenue = monthlyMembershipRevenue + monthlyCommissionsRevenue;
        this.cdr.detectChanges();
      }
    });
  }
  
  updateDailyRevenueChart(orders: any[]): void {
    // Convert to numbers
    const selectedMonthNum = Number(this.selectedMonth);
    const selectedYearNum = Number(this.selectedYear);
    
    // Group orders by day in the selected month/year (add to existing membership revenue)
    orders.forEach(order => {
      const orderDate = new Date(order.createdAt);
      const orderYear = orderDate.getFullYear();
      const orderMonth = orderDate.getMonth() + 1; // getMonth() returns 0-11
      const orderDay = orderDate.getDate();
      
      // Only include orders from the selected month and year
      if (orderYear === selectedYearNum && orderMonth === selectedMonthNum) {
        const dayIndex = orderDay - 1; // Array is 0-indexed
        if (dayIndex >= 0 && dayIndex < this.chartData.revenue.length) {
          this.chartData.revenue[dayIndex] += order.totalAmount;
        }
      }
    });
    
    console.log('Daily revenue chart updated:', this.chartData);
  }

  loadRecentActivitiesFromAPI(): void {
    // Load all data for recent activities
    Promise.all([
      this.http.get<any[]>(`${this.apiUrl}/Auth/users`).toPromise(),
      this.http.get<any[]>(`${this.apiUrl}/PTBooking/all-bookings`).toPromise(),
      this.http.get<any[]>(`${this.apiUrl}/Orders`).toPromise()
    ]).then(([members, bookings, orders]) => {
      const checkins = JSON.parse(localStorage.getItem('gym_checkins') || '[]');
      this.loadRecentActivities(members || [], bookings || [], orders || [], checkins);
      this.cdr.detectChanges();
    }).catch(error => {
      console.error('Error loading recent activities:', error);
    });
  }

  loadPTBookings(): void {
    this.http.get<any[]>(`${this.apiUrl}/PTBooking/all-bookings`).subscribe({
      next: (bookings) => {
        console.log('Loaded PT bookings:', bookings);
        this.stats.totalBookings = bookings.length;
        this.cdr.detectChanges();
      },
      error: (error) => {
        console.error('Error loading PT bookings:', error);
        const bookings = JSON.parse(localStorage.getItem('pt_bookings') || '[]');
        this.stats.totalBookings = bookings.length;
        this.cdr.detectChanges();
      }
    });
  }

  loadDashboardDataFromLocalStorage(): void {
    const members = JSON.parse(localStorage.getItem('gym_members') || '[]');
    const bookings = JSON.parse(localStorage.getItem('pt_bookings') || '[]');
    const orders = JSON.parse(localStorage.getItem('gym_orders') || '[]');
    const checkins = JSON.parse(localStorage.getItem('gym_checkins') || '[]');
    
    this.stats.totalMembers = members.length;
    this.stats.activeMembers = members.filter((m: any) => m.status === 'active').length;
    this.stats.totalBookings = bookings.length;
    this.stats.totalOrders = orders.length;
    
    // Calculate revenue from orders
    this.stats.totalRevenue = orders.reduce((sum: number, order: any) => sum + (order.total || 0), 0);
    
    // Load recent activities from localStorage
    this.loadRecentActivities(members, bookings, orders, checkins);
  }
  
  loadRecentActivities(members: any[], bookings: any[], orders: any[], checkins: any[]): void {
    const activities: RecentActivity[] = [];
    
    // Recent members (last 5)
    members.slice(-5).reverse().forEach(member => {
      activities.push({
        id: member.id,
        type: 'member',
        title: 'Hội viên mới',
        description: `${member.fullName} đã đăng ký gói ${member.membershipType}`,
        time: this.getTimeAgo(member.startDate),
        icon: 'fa-user-plus'
      });
    });
    
    // Recent bookings (last 5)
    bookings.slice(-5).reverse().forEach(booking => {
      activities.push({
        id: booking.id,
        type: 'booking',
        title: 'Đặt lịch PT',
        description: `${booking.memberName || 'Hội viên'} đã đặt lịch PT`,
        time: this.getTimeAgo(booking.date),
        icon: 'fa-calendar-check'
      });
    });
    
    // Recent orders (last 5)
    orders.slice(-5).reverse().forEach(order => {
      activities.push({
        id: order.id,
        type: 'order',
        title: 'Đơn hàng mới',
        description: `Đơn hàng #${order.id} - ${order.productName || 'Sản phẩm'}`,
        time: this.getTimeAgo(order.date),
        icon: 'fa-shopping-cart'
      });
    });
    
    // Recent check-ins (last 5)
    checkins.slice(-5).reverse().forEach(checkin => {
      activities.push({
        id: checkin.timestamp,
        type: 'member',
        title: 'Check-in',
        description: `${checkin.fullName} đã check-in vào phòng gym`,
        time: this.getTimeAgo(checkin.timestamp),
        icon: 'fa-qrcode'
      });
    });
    
    // Sort by time and take top 10
    this.recentActivities = activities.slice(0, 10);
  }
  
  getTimeAgo(dateString: string): string {
    if (!dateString) return 'Vừa xong';
    
    const date = new Date(dateString);
    const now = new Date();
    const diffMs = now.getTime() - date.getTime();
    const diffMins = Math.floor(diffMs / 60000);
    const diffHours = Math.floor(diffMs / 3600000);
    const diffDays = Math.floor(diffMs / 86400000);
    
    if (diffMins < 1) return 'Vừa xong';
    if (diffMins < 60) return `${diffMins} phút trước`;
    if (diffHours < 24) return `${diffHours} giờ trước`;
    if (diffDays < 30) return `${diffDays} ngày trước`;
    return date.toLocaleDateString('vi-VN');
  }
  
  hasRevenueData(): boolean {
    return this.chartData.revenue.some(v => v > 0);
  }
  
  getMaxRevenue(): number {
    const max = Math.max(...this.chartData.revenue);
    return max > 0 ? max : 100;
  }
  
  getCurrentMonth(): string {
    const months = ['1', '2', '3', '4', '5', '6', '7', '8', '9', '10', '11', '12'];
    return months[new Date().getMonth()];
  }
  
  getAverageRevenue(): number {
    const total = this.chartData.revenue.reduce((sum, val) => sum + val, 0);
    const daysWithRevenue = this.chartData.revenue.filter(v => v > 0).length;
    return daysWithRevenue > 0 ? Math.round(total / daysWithRevenue) : 0;
  }
  
  getCurrentMonthName(): string {
    const months = ['Tháng 1', 'Tháng 2', 'Tháng 3', 'Tháng 4', 'Tháng 5', 'Tháng 6', 
                    'Tháng 7', 'Tháng 8', 'Tháng 9', 'Tháng 10', 'Tháng 11', 'Tháng 12'];
    return months[this.selectedMonth - 1];
  }
  
  getDaysInMonth(): number {
    return new Date(this.selectedYear, this.selectedMonth, 0).getDate();
  }
  
  getChartPath(fillArea: boolean): string {
    if (!this.chartData.revenue || this.chartData.revenue.length === 0) {
      return '';
    }
    
    const maxRevenue = this.getMaxRevenue();
    const points: string[] = [];
    const width = 1000;
    const height = 300;
    const padding = 280; // Height for data (300 - 20 padding)
    
    this.chartData.revenue.forEach((value, index) => {
      const x = (index / (this.chartData.revenue.length - 1)) * width;
      const y = height - ((value / maxRevenue) * padding);
      points.push(`${x},${y}`);
    });
    
    if (fillArea) {
      // Create area path (fill to bottom)
      return `M 0,${height} L ${points.join(' L ')} L ${width},${height} Z`;
    } else {
      // Create line path
      return `M ${points.join(' L ')}`;
    }
  }
  
  getXAxisLabels(): string[] {
    const daysInMonth = this.getDaysInMonth();
    const labels: string[] = [];
    
    // Show labels for every 5 days to avoid crowding
    for (let i = 1; i <= daysInMonth; i += 5) {
      labels.push(i.toString());
    }
    
    // Always show the last day
    if (labels[labels.length - 1] !== daysInMonth.toString()) {
      labels.push(daysInMonth.toString());
    }
    
    return labels;
  }
  
  onMonthYearChange(): void {
    console.log(`Month/Year changed to: ${this.selectedMonth}/${this.selectedYear}`);
    // Reset chart data
    this.initializeChartData();
    // Reload revenue data for the selected month
    this.loadRevenueData();
    // Force change detection
    this.cdr.detectChanges();
  }
  
  showTooltip(event: any, day: number, value: number): void {
    // Tooltip is handled by SVG title element
  }
  
  hideTooltip(): void {
    // Tooltip is handled by SVG title element
  }

  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(amount);
  }

  getActivityIcon(type: string): string {
    const icons: { [key: string]: string } = {
      member: 'fa-user-plus',
      booking: 'fa-calendar-check',
      order: 'fa-shopping-cart',
      post: 'fa-newspaper'
    };
    return icons[type] || 'fa-info-circle';
  }

  getActivityColor(type: string): string {
    const colors: { [key: string]: string } = {
      member: '#ccff00',
      booking: '#00d4ff',
      order: '#ff6b6b',
      post: '#ffd93d'
    };
    return colors[type] || '#888';
  }
}
