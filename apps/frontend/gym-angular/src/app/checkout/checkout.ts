import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { CartService, CartItem, PaymentMethod } from '../core/services/cart.service';
import { ToastService } from '../core/services/toast.service';
import { AuthService } from '../core/services/auth';
import { environment } from '../../environments/environment';
import { firstValueFrom } from 'rxjs';

interface OrderResponse {
  orderId: number;
  customerName: string;
  customerPhone: string;
  shippingAddress: string;
  totalAmount: number;
  paymentMethod: string;
  status: string;
  createdAt: string;
}

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './checkout.html',
  styleUrl: './checkout.css'
})
export class CheckoutComponent implements OnInit {
  cartItems: CartItem[] = [];
  paymentMethods: PaymentMethod[] = [];
  selectedPayment = 'cod';
  shippingFee = 30000;
  isProcessing = false;

  shippingInfo = {
    fullName: '',
    phone: '',
    email: '',
    address: '',
    city: '',
    district: '',
    notes: ''
  };

  private cartService = inject(CartService);
  private toastService = inject(ToastService);
  private authService = inject(AuthService);
  private router = inject(Router);
  private http = inject(HttpClient);

  ngOnInit(): void {
    // Load cart items (works for both guest and logged-in users)
    this.cartService.cartItems$.subscribe(items => {
      this.cartItems = items;
      if (items.length === 0) {
        this.router.navigate(['/store']);
      }
    });

    this.paymentMethods = this.cartService.paymentMethods;

    // Pre-fill user info if logged in
    if (this.authService.isAuthenticated()) {
      const user = this.authService.getCurrentUser();
      if (user) {
        this.shippingInfo.fullName = user.name || '';
        this.shippingInfo.email = user.email || '';
        this.shippingInfo.phone = user.phone || '';
      }
    }
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(price);
  }

  selectPayment(methodId: string): void {
    this.selectedPayment = methodId;
  }

  getSubtotal(): number {
    return this.cartService.getCartTotal();
  }

  getTotal(): number {
    return this.getSubtotal() + this.shippingFee;
  }

  isFormValid(): boolean {
    return !!(
      this.shippingInfo.fullName &&
      this.shippingInfo.phone &&
      this.shippingInfo.address &&
      this.shippingInfo.city &&
      this.shippingInfo.district &&
      this.selectedPayment
    );
  }

  private getHeaders(): HttpHeaders {
    const token = this.authService.getToken();
    return new HttpHeaders({
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    });
  }

  async placeOrder(): Promise<void> {
    if (!this.isFormValid()) {
      return;
    }

    this.isProcessing = true;

    try {
      const fullAddress = `${this.shippingInfo.address}, ${this.shippingInfo.district}, ${this.shippingInfo.city}`;
      
      // Prepare order data
      const orderData = {
        customerName: this.shippingInfo.fullName,
        customerPhone: this.shippingInfo.phone,
        customerEmail: this.shippingInfo.email || '',
        shippingAddress: fullAddress,
        paymentMethod: this.selectedPayment.toUpperCase(),
        notes: this.shippingInfo.notes || '',
        items: this.cartItems.map(item => ({
          productId: parseInt(item.product.id),
          productName: item.product.name,
          price: item.product.finalPrice,
          quantity: item.quantity
        }))
      };

      console.log('📦 Creating order:', orderData);

      // For guest users: call guest order API (no auth required)
      // For logged-in users: call authenticated order API
      let response: OrderResponse;
      
      if (this.authService.isAuthenticated()) {
        // Logged-in user order
        response = await firstValueFrom(
          this.http.post<OrderResponse>(`${environment.apiUrl}/orders`, orderData, {
            headers: this.getHeaders()
          })
        );
      } else {
        // Guest order (no authentication)
        response = await firstValueFrom(
          this.http.post<OrderResponse>(`${environment.apiUrl}/orders/guest`, orderData)
        );
      }
      
      console.log('✅ Order created:', response);

      if (response && response.orderId) {
        // Handle payment method redirects
        if (this.selectedPayment === 'vnpay') {
          // Call VNPay payment API
          try {
            const paymentRequest = {
              orderId: response.orderId,
              amount: this.getTotal(),
              returnUrl: `${window.location.origin}/order-success`
            };

            const paymentResponse = await firstValueFrom(
              this.http.post<{ paymentUrl: string }>(`${environment.apiUrl}/payment/vnpay`, paymentRequest)
            );

            if (paymentResponse && paymentResponse.paymentUrl) {
              // Clear cart before redirecting to payment gateway
              await this.cartService.clearCart();
              // Redirect to VNPay payment page
              window.location.href = paymentResponse.paymentUrl;
            }
          } catch (error) {
            console.error('❌ VNPay payment error:', error);
            this.isProcessing = false;
          }
        } else if (this.selectedPayment === 'momo') {
          // Call Momo payment API
          try {
            const paymentRequest = {
              orderId: response.orderId,
              amount: this.getTotal(),
              returnUrl: `${window.location.origin}/order-success`
            };

            const paymentResponse = await firstValueFrom(
              this.http.post<{ paymentUrl: string }>(`${environment.apiUrl}/payment/momo`, paymentRequest)
            );

            if (paymentResponse && paymentResponse.paymentUrl) {
              // Clear cart before redirecting to payment gateway
              await this.cartService.clearCart();
              // Redirect to Momo payment page
              window.location.href = paymentResponse.paymentUrl;
            }
          } catch (error) {
            console.error('❌ Momo payment error:', error);
            this.isProcessing = false;
          }
        } else {
          // COD - clear cart and direct to success page
          await this.cartService.clearCart();
          this.router.navigate(['/order-success'], {
            queryParams: { orderId: response.orderId }
          });
        }
      }
    } catch (error: any) {
      console.error('❌ Order error:', error);
      this.isProcessing = false;
    }
  }

  goBack(): void {
    this.router.navigate(['/cart']);
  }
}
