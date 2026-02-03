import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { OrderService, Order } from '../../core/services/order.service';

@Component({
  selector: 'app-my-orders',
  standalone: true,
  imports: [CommonModule, RouterModule, FormsModule],
  templateUrl: './my-orders.component.html',
  styleUrls: ['./my-orders.component.css']
})
export class MyOrdersComponent implements OnInit {
  orders: Order[] = [];
  filteredOrders: Order[] = [];
  selectedOrder: Order | null = null;
  loading = true;
  filterStatus = '';

  constructor(
    private orderService: OrderService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    this.loadMyOrders();
  }

  loadMyOrders() {
    this.loading = true;
    this.orderService.getMyOrders().subscribe({
      next: (data) => {
        this.orders = data.sort((a, b) => 
          new Date(b.createdAt).getTime() - new Date(a.createdAt).getTime()
        );
        this.filteredOrders = this.orders;
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error loading orders:', err);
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

  viewOrderDetails(order: Order) {
    console.log('View order details clicked:', order);
    this.selectedOrder = order;
    // Prevent body scroll when modal is open
    document.body.style.overflow = 'hidden';
    this.cdr.detectChanges();
    console.log('Selected order set:', this.selectedOrder);
    
    // Force a reflow to ensure modal renders
    setTimeout(() => {
      const modalElement = document.querySelector('.modal-overlay');
      console.log('Modal element found:', modalElement);
    }, 0);
  }

  closeModal() {
    console.log('Close modal clicked');
    this.selectedOrder = null;
    // Restore body scroll
    document.body.style.overflow = 'auto';
    this.cdr.detectChanges();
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

  getPaymentText(method: string): string {
    const paymentMap: { [key: string]: string } = {
      'COD': 'Thanh toán khi nhận hàng',
      'VNPAY': 'VNPay',
      'MOMO': 'MoMo'
    };
    return paymentMap[method.toUpperCase()] || method;
  }

  getStatusIcon(status: string): string {
    const iconMap: { [key: string]: string } = {
      'Pending': 'fa-clock',
      'Processing': 'fa-spinner',
      'Shipped': 'fa-truck',
      'Delivered': 'fa-check-circle',
      'Cancelled': 'fa-times-circle'
    };
    return iconMap[status] || 'fa-box';
  }
}
