import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

interface OrderItem {
  productId: number;
  productName: string;
  quantity: number;
  price: number;
  subtotal: number;
}

interface Order {
  orderId: number;
  userId: number | null;
  customerName: string;
  customerPhone: string;
  shippingAddress: string;
  totalAmount: number;
  paymentMethod: string;
  status: string;
  createdAt: string;
  items: OrderItem[];
  originalStatus?: string;
  statusChanged?: boolean;
}

@Component({
  selector: 'app-admin-orders',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule, AdminSidebarComponent],
  template: `
    <div class="admin-layout">
      <!-- Shared Sidebar Component -->
      <app-admin-sidebar></app-admin-sidebar>
      
      <main class="admin-main">
        <header class="admin-header">
          <h1>Quản lý Đơn hàng</h1>
          <p style="color: #999; margin-top: 0.5rem;">Tổng số: {{orders.length}} đơn hàng</p>
        </header>
        
        <div class="content-container">
          <section class="section">
            <div class="section-header">
              <h2><i class="fas fa-shopping-cart"></i> Danh sách Đơn hàng</h2>
              <div class="filter-group">
                <select [(ngModel)]="filterStatus" (change)="applyFilter()" class="filter-select">
                  <option value="">Tất cả trạng thái</option>
                  <option value="Pending">Chờ xử lý</option>
                  <option value="Processing">Đang xử lý</option>
                  <option value="Shipped">Đang giao</option>
                  <option value="Delivered">Đã giao</option>
                  <option value="Cancelled">Đã hủy</option>
                </select>
              </div>
            </div>
            
            <div *ngIf="loading" class="loading">
              <div class="loading-spinner"></div>
            </div>

            <div *ngIf="!loading && filteredOrders.length === 0" class="empty-state">
              <i class="fas fa-shopping-bag"></i>
              <p>Chưa có đơn hàng nào</p>
            </div>

            <div *ngIf="!loading && filteredOrders.length > 0" class="table-container">
              <table class="orders-table">
                <thead>
                  <tr>
                    <th>Mã ĐH</th>
                    <th>Khách hàng</th>
                    <th>SĐT</th>
                    <th>Địa chỉ</th>
                    <th>Tổng tiền</th>
                    <th>Thanh toán</th>
                    <th>Trạng thái</th>
                    <th>Ngày đặt</th>
                    <th>Hành động</th>
                  </tr>
                </thead>
                <tbody>
                  <tr *ngFor="let order of filteredOrders">
                    <td class="order-id">#{{order.orderId}}</td>
                    <td>
                      <div class="customer-info">
                        <strong>{{order.customerName}}</strong>
                        <span *ngIf="order.userId" class="user-badge">User ID: {{order.userId}}</span>
                      </div>
                    </td>
                    <td>
                      <a [href]="'tel:' + order.customerPhone" class="phone-link">
                        <i class="fas fa-phone"></i> {{order.customerPhone}}
                      </a>
                    </td>
                    <td class="address-cell">{{order.shippingAddress}}</td>
                    <td class="amount-cell">{{formatCurrency(order.totalAmount)}}</td>
                    <td>
                      <span class="payment-badge" [ngClass]="getPaymentClass(order.paymentMethod)">
                        {{getPaymentText(order.paymentMethod)}}
                      </span>
                    </td>
                    <td>
                      <select 
                        class="status-select"
                        [(ngModel)]="order.status"
                        [ngClass]="getStatusClass(order.status)"
                        (change)="onStatusChange(order)">
                        <option value="Pending">Chờ xử lý</option>
                        <option value="Processing">Đang xử lý</option>
                        <option value="Shipped">Đang giao</option>
                        <option value="Delivered">Đã giao</option>
                        <option value="Cancelled">Đã hủy</option>
                      </select>
                    </td>
                    <td>{{order.createdAt | date:'dd/MM/yyyy HH:mm'}}</td>
                    <td>
                      <div class="action-buttons">
                        <button 
                          class="btn-update"
                          (click)="updateOrderStatus(order)"
                          [disabled]="!order.statusChanged"
                          title="Lưu thay đổi">
                          <i class="fas fa-save"></i>
                        </button>
                        <button 
                          class="btn-view"
                          (click)="viewOrderDetails(order)"
                          title="Xem chi tiết">
                          <i class="fas fa-eye"></i>
                        </button>
                      </div>
                    </td>
                  </tr>
                </tbody>
              </table>
            </div>
          </section>
        </div>
      </main>
    </div>

    <!-- Order Details Modal -->
    <div class="modal" *ngIf="selectedOrder" (click)="closeModal()">
      <div class="modal-content" (click)="$event.stopPropagation()">
        <button class="btn-close" (click)="closeModal()">
          <i class="fas fa-times"></i>
        </button>
        
        <div class="modal-header">
          <h2>Chi tiết Đơn hàng #{{selectedOrder.orderId}}</h2>
          <span class="status-badge large" [ngClass]="getStatusClass(selectedOrder.status)">
            {{getStatusText(selectedOrder.status)}}
          </span>
        </div>

        <div class="modal-body">
          <div class="info-grid">
            <div class="info-item">
              <label>Khách hàng:</label>
              <span>{{selectedOrder.customerName}}</span>
            </div>
            <div class="info-item">
              <label>Số điện thoại:</label>
              <span>{{selectedOrder.customerPhone}}</span>
            </div>
            <div class="info-item">
              <label>Địa chỉ giao hàng:</label>
              <span>{{selectedOrder.shippingAddress}}</span>
            </div>
            <div class="info-item">
              <label>Phương thức thanh toán:</label>
              <span>{{getPaymentText(selectedOrder.paymentMethod)}}</span>
            </div>
            <div class="info-item">
              <label>Ngày đặt:</label>
              <span>{{selectedOrder.createdAt | date:'dd/MM/yyyy HH:mm'}}</span>
            </div>
            <div class="info-item" *ngIf="selectedOrder.userId">
              <label>User ID:</label>
              <span>{{selectedOrder.userId}}</span>
            </div>
          </div>

          <h3>Sản phẩm đã đặt</h3>
          <table class="items-table">
            <thead>
              <tr>
                <th>Sản phẩm</th>
                <th>Đơn giá</th>
                <th>Số lượng</th>
                <th>Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let item of selectedOrder.items">
                <td>{{item.productName}}</td>
                <td>{{formatCurrency(item.price)}}</td>
                <td>{{item.quantity}}</td>
                <td>{{formatCurrency(item.subtotal)}}</td>
              </tr>
            </tbody>
            <tfoot>
              <tr>
                <td colspan="3" class="text-right"><strong>Tổng cộng:</strong></td>
                <td><strong>{{formatCurrency(selectedOrder.totalAmount)}}</strong></td>
              </tr>
            </tfoot>
          </table>
        </div>
      </div>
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
    }

    .section-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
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

    .filter-group {
      display: flex;
      gap: 1rem;
    }

    .filter-select {
      padding: 8px 16px;
      background: rgba(255,255,255,0.1);
      border: 1px solid rgba(255,255,255,0.2);
      border-radius: 8px;
      color: #fff;
      font-size: 14px;
      cursor: pointer;
    }

    .filter-select:focus {
      outline: none;
      border-color: #ccff00;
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

    .orders-table {
      width: 100%;
      border-collapse: collapse;
      min-width: 1200px;
    }

    .orders-table thead {
      background: rgba(255,255,255,0.1);
    }

    .orders-table th {
      padding: 1rem;
      text-align: left;
      font-weight: 600;
      color: #ccff00;
      border-bottom: 2px solid rgba(255,255,255,0.1);
      white-space: nowrap;
    }

    .orders-table td {
      padding: 1rem;
      border-bottom: 1px solid rgba(255,255,255,0.05);
      color: #ccc;
    }

    .orders-table tbody tr:hover {
      background: rgba(255,255,255,0.05);
    }

    .order-id {
      color: #ccff00;
      font-weight: 600;
    }

    .customer-info {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .user-badge {
      font-size: 11px;
      color: #999;
      background: rgba(255,255,255,0.05);
      padding: 2px 6px;
      border-radius: 4px;
      width: fit-content;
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

    .address-cell {
      max-width: 200px;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .amount-cell {
      color: #ccff00;
      font-weight: 600;
      white-space: nowrap;
    }

    .payment-badge {
      padding: 4px 10px;
      border-radius: 12px;
      font-size: 11px;
      font-weight: 600;
      text-transform: uppercase;
    }

    .payment-badge.cod {
      background: #ff9800;
      color: #fff;
    }

    .payment-badge.vnpay {
      background: #2196F3;
      color: #fff;
    }

    .payment-badge.momo {
      background: #d82d8b;
      color: #fff;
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

    .status-select.processing {
      background: #2196F3;
    }

    .status-select.shipped {
      background: #9C27B0;
    }

    .status-select.delivered {
      background: #4CAF50;
    }

    .status-select.cancelled {
      background: #f44336;
    }

    .action-buttons {
      display: flex;
      gap: 0.5rem;
    }

    .btn-update, .btn-view {
      padding: 8px 12px;
      border: none;
      border-radius: 6px;
      font-size: 14px;
      cursor: pointer;
      transition: all 0.3s;
      display: inline-flex;
      align-items: center;
      justify-content: center;
    }

    .btn-update {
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

    .btn-view {
      background: rgba(255,255,255,0.1);
      color: #fff;
    }

    .btn-view:hover {
      background: rgba(255,255,255,0.2);
    }

    /* Modal */
    .modal {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      bottom: 0;
      background: rgba(0,0,0,0.9);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 1000;
      padding: 2rem;
      overflow-y: auto;
    }

    .modal-content {
      background: #1a1a1a;
      border-radius: 12px;
      max-width: 900px;
      width: 100%;
      max-height: 90vh;
      overflow-y: auto;
      position: relative;
    }

    .btn-close {
      position: sticky;
      top: 1rem;
      right: 1rem;
      float: right;
      background: rgba(255,255,255,0.1);
      border: none;
      width: 40px;
      height: 40px;
      border-radius: 50%;
      color: #fff;
      font-size: 20px;
      cursor: pointer;
      transition: all 0.3s;
      z-index: 10;
    }

    .btn-close:hover {
      background: #f44336;
      transform: rotate(90deg);
    }

    .modal-header {
      padding: 2rem;
      border-bottom: 1px solid rgba(255,255,255,0.1);
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .modal-header h2 {
      color: #ccff00;
      margin: 0;
    }

    .status-badge.large {
      padding: 8px 16px;
      font-size: 14px;
    }

    .modal-body {
      padding: 2rem;
    }

    .info-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
      gap: 1.5rem;
      margin-bottom: 2rem;
    }

    .info-item {
      display: flex;
      flex-direction: column;
      gap: 0.5rem;
    }

    .info-item label {
      color: #999;
      font-size: 13px;
      font-weight: 600;
    }

    .info-item span {
      color: #fff;
      font-size: 15px;
    }

    .modal-body h3 {
      color: #ccff00;
      margin: 2rem 0 1rem 0;
    }

    .items-table {
      width: 100%;
      border-collapse: collapse;
    }

    .items-table th {
      background: rgba(255,255,255,0.05);
      padding: 0.75rem;
      text-align: left;
      color: #ccff00;
      font-weight: 600;
    }

    .items-table td {
      padding: 0.75rem;
      border-bottom: 1px solid rgba(255,255,255,0.05);
      color: #ccc;
    }

    .items-table tfoot td {
      border-top: 2px solid rgba(255,255,255,0.1);
      padding-top: 1rem;
      color: #ccff00;
      font-size: 16px;
    }

    .text-right {
      text-align: right;
    }
  `]
})
export class AdminOrdersComponent implements OnInit {
  private apiUrl = environment.apiUrl;
  
  // Static cache
  private static cachedOrders: Order[] = [];
  private static dataLoaded = false;
  
  orders: Order[] = [];
  filteredOrders: Order[] = [];
  selectedOrder: Order | null = null;
  loading = true;
  filterStatus = '';

  constructor(
    private http: HttpClient,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    console.log('🛒 AdminOrdersComponent initialized');
    
    if (AdminOrdersComponent.dataLoaded) {
      this.orders = AdminOrdersComponent.cachedOrders;
      this.filteredOrders = this.orders;
      this.loading = false;
      console.log('✅ Using cached orders:', this.orders.length);
      this.cdr.detectChanges();
    } else {
      console.log('📥 Loading orders from API...');
      this.loadOrders();
    }
  }

  loadOrders() {
    this.loading = true;
    console.log('📡 Fetching orders...');
    
    this.http.get<Order[]>(`${this.apiUrl}/Orders`).subscribe({
      next: (data) => {
        console.log('✅ Orders loaded:', data.length);
        this.orders = data.map(o => ({
          ...o,
          originalStatus: o.status,
          statusChanged: false
        })).sort((a, b) => new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime());
        
        AdminOrdersComponent.cachedOrders = this.orders;
        AdminOrdersComponent.dataLoaded = true;
        
        this.filteredOrders = this.orders;
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading orders:', err);
        this.loading = false;
        this.cdr.detectChanges();
      }
    });
  }

  applyFilter() {
    if (this.filterStatus) {
      this.filteredOrders = this.orders.filter(o => o.status === this.filterStatus);
    } else {
      this.filteredOrders = this.orders;
    }
  }

  onStatusChange(order: Order) {
    order.statusChanged = order.status !== order.originalStatus;
  }

  updateOrderStatus(order: Order) {
    if (!order.statusChanged) return;

    this.http.put(`${this.apiUrl}/Orders/${order.orderId}/status`, JSON.stringify(order.status), {
      headers: { 'Content-Type': 'application/json' }
    }).subscribe({
      next: () => {
        order.originalStatus = order.status;
        order.statusChanged = false;
        // Update cache
        AdminOrdersComponent.cachedOrders = this.orders;
        alert('Đã cập nhật trạng thái đơn hàng thành công!');
      },
      error: (err) => {
        console.error('Error updating status:', err);
        alert('Không thể cập nhật trạng thái. Vui lòng thử lại!');
        order.status = order.originalStatus!;
        order.statusChanged = false;
      }
    });
  }

  viewOrderDetails(order: Order) {
    this.selectedOrder = order;
  }

  closeModal() {
    this.selectedOrder = null;
  }

  formatCurrency(amount: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(amount);
  }

  getStatusClass(status: string): string {
    return status.toLowerCase();
  }

  getStatusText(status: string): string {
    const statusMap: { [key: string]: string } = {
      'Pending': 'Chờ xử lý',
      'Processing': 'Đang xử lý',
      'Shipped': 'Đang giao',
      'Delivered': 'Đã giao',
      'Cancelled': 'Đã hủy'
    };
    return statusMap[status] || status;
  }

  getPaymentClass(method: string): string {
    return method.toLowerCase();
  }

  getPaymentText(method: string): string {
    const paymentMap: { [key: string]: string } = {
      'COD': 'COD',
      'VNPAY': 'VNPay',
      'MOMO': 'MoMo'
    };
    return paymentMap[method.toUpperCase()] || method;
  }
}
