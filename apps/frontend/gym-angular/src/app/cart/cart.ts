import { Component, OnInit, PLATFORM_ID, inject } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { CartService, CartItem } from '../core/services/cart.service';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CommonModule, RouterModule],
  template: `
    <div class="cart-page">
      <div class="cart-container">
        <div class="cart-header">
          <i class="fas fa-shopping-cart"></i>
          <h1>GIỎ HÀNG CỦA BẠN</h1>
          @if (cartItems.length > 0) {
            <p>Bạn có {{cartItems.length}} sản phẩm trong giỏ hàng</p>
          }
        </div>

        @if (cartItems.length > 0) {
          <div class="cart-content">
            <div class="cart-items">
              @for (item of cartItems; track item.product.id) {
                <div class="cart-item">
                  <img [src]="item.product.image" [alt]="item.product.name">
                  <div class="item-info">
                    <h3>{{item.product.name}}</h3>
                    <p class="item-category">{{item.product.category}}</p>
                  </div>
                  <div class="item-actions">
                    <div class="quantity-control">
                      <button (click)="decreaseQuantity(item)" class="qty-btn minus">
                        <i class="fas fa-minus"></i>
                      </button>
                      <span class="quantity">Tổng<br>{{item.quantity}}</span>
                      <button (click)="increaseQuantity(item)" class="qty-btn plus">
                        <i class="fas fa-plus"></i>
                      </button>
                    </div>
                    <p class="item-total">{{formatPrice(item.product.finalPrice * item.quantity)}}</p>
                    <button (click)="removeItem(item)" class="remove-btn">
                      <i class="fas fa-trash"></i>
                    </button>
                  </div>
                </div>
              }
            </div>

            <div class="cart-summary">
              <h2>TÓM TẮT ĐƠN HÀNG</h2>
              <hr>
              <div class="summary-row">
                <span>Tổng cộng:</span>
                <span class="total-amount">{{formatPrice(getTotal())}}</span>
              </div>
              <button (click)="proceedToCheckout()" class="checkout-btn">
                <i class="fas fa-credit-card"></i> Tiến hành thanh toán
              </button>
              <button (click)="continueShopping()" class="continue-btn">
                <i class="fas fa-arrow-left"></i> Tiếp tục mua sắm
              </button>
            </div>
          </div>
        }

        @if (cartItems.length === 0) {
          <div class="empty-cart">
            <i class="fas fa-shopping-cart"></i>
            <h2>Giỏ hàng trống</h2>
            <p>Bạn chưa có sản phẩm nào trong giỏ hàng</p>
            <button (click)="continueShopping()" class="shop-btn">
              <i class="fas fa-store"></i> Đi mua sắm
            </button>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .cart-page {
      min-height: 100vh;
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      padding: 100px 20px 40px;
    }

    .cart-container {
      max-width: 1200px;
      margin: 0 auto;
    }

    .cart-header {
      text-align: center;
      color: white;
      margin-bottom: 40px;
    }

    .cart-header i {
      font-size: 3rem;
      margin-bottom: 15px;
    }

    .cart-header h1 {
      font-size: 2.5rem;
      margin: 0 0 10px 0;
      font-weight: 900;
    }

    .cart-header p {
      font-size: 1.1rem;
      opacity: 0.9;
    }

    .cart-content {
      display: grid;
      grid-template-columns: 1fr 400px;
      gap: 30px;
    }

    .cart-items {
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    .cart-item {
      background: white;
      border-radius: 15px;
      padding: 20px;
      display: grid;
      grid-template-columns: 100px 1fr auto;
      gap: 20px;
      align-items: center;
      box-shadow: 0 4px 15px rgba(0,0,0,0.1);
    }

    .cart-item img {
      width: 100px;
      height: 100px;
      object-fit: cover;
      border-radius: 10px;
    }

    .item-info h3 {
      font-size: 1.2rem;
      margin: 0 0 5px 0;
      color: #333;
      font-weight: 700;
    }

    .item-category {
      color: #666;
      font-size: 0.9rem;
      margin: 0;
    }

    .item-actions {
      display: flex;
      align-items: center;
      gap: 20px;
    }

    .quantity-control {
      display: flex;
      align-items: center;
      gap: 10px;
      background: #f5f5f5;
      padding: 8px 15px;
      border-radius: 25px;
    }

    .qty-btn {
      width: 35px;
      height: 35px;
      border: none;
      border-radius: 50%;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 0.9rem;
      transition: all 0.3s;
    }

    .qty-btn.minus {
      background: #6c7ae0;
      color: white;
    }

    .qty-btn.plus {
      background: #7c5cdb;
      color: white;
    }

    .qty-btn:hover {
      transform: scale(1.1);
    }

    .quantity {
      font-size: 0.85rem;
      font-weight: 600;
      color: #333;
      text-align: center;
      line-height: 1.2;
      min-width: 40px;
    }

    .item-total {
      font-size: 1.3rem;
      font-weight: 700;
      color: #667eea;
      margin: 0;
      min-width: 120px;
      text-align: right;
    }

    .remove-btn {
      width: 40px;
      height: 40px;
      background: #ff4757;
      color: white;
      border: none;
      border-radius: 50%;
      cursor: pointer;
      transition: all 0.3s;
    }

    .remove-btn:hover {
      background: #ff3838;
      transform: scale(1.1);
    }

    .cart-summary {
      background: white;
      border-radius: 15px;
      padding: 30px;
      height: fit-content;
      position: sticky;
      top: 100px;
      box-shadow: 0 4px 15px rgba(0,0,0,0.1);
    }

    .cart-summary h2 {
      font-size: 1.3rem;
      margin: 0 0 15px 0;
      color: #333;
      font-weight: 700;
      text-align: center;
    }

    .cart-summary hr {
      border: none;
      border-top: 1px solid #eee;
      margin: 15px 0;
    }

    .summary-row {
      display: flex;
      justify-content: space-between;
      margin: 20px 0;
      font-size: 1.1rem;
    }

    .summary-row span:first-child {
      color: #666;
    }

    .total-amount {
      font-size: 1.5rem;
      font-weight: 700;
      color: #667eea;
    }

    .checkout-btn,
    .continue-btn,
    .shop-btn {
      width: 100%;
      padding: 15px;
      border: none;
      border-radius: 25px;
      font-size: 1rem;
      font-weight: 600;
      cursor: pointer;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 10px;
    }

    .checkout-btn {
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      color: white;
      margin-bottom: 15px;
    }

    .checkout-btn:hover {
      transform: translateY(-2px);
      box-shadow: 0 6px 20px rgba(102, 126, 234, 0.4);
    }

    .continue-btn {
      background: white;
      color: #667eea;
      border: 2px solid #667eea;
    }

    .continue-btn:hover {
      background: #f8f9fa;
    }

    .empty-cart {
      background: white;
      border-radius: 15px;
      padding: 80px 40px;
      text-align: center;
      box-shadow: 0 4px 15px rgba(0,0,0,0.1);
    }

    .empty-cart i {
      font-size: 5rem;
      color: #ddd;
      margin-bottom: 20px;
    }

    .empty-cart h2 {
      font-size: 2rem;
      color: #333;
      margin: 0 0 15px 0;
    }

    .empty-cart p {
      color: #666;
      font-size: 1.1rem;
      margin: 0 0 30px 0;
    }

    .shop-btn {
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      color: white;
      max-width: 250px;
      margin: 0 auto;
    }

    .shop-btn:hover {
      transform: translateY(-2px);
      box-shadow: 0 6px 20px rgba(102, 126, 234, 0.4);
    }

    @media (max-width: 1024px) {
      .cart-content {
        grid-template-columns: 1fr;
      }

      .cart-summary {
        position: static;
      }
    }

    @media (max-width: 768px) {
      .cart-item {
        grid-template-columns: 80px 1fr;
        gap: 15px;
      }

      .item-actions {
        grid-column: 2;
        flex-wrap: wrap;
        gap: 10px;
      }

      .quantity-control {
        order: 1;
      }

      .item-total {
        order: 2;
        text-align: left;
      }

      .remove-btn {
        order: 3;
      }
    }
  `]
})
export class CartComponent implements OnInit {
  cartItems: CartItem[] = [];
  
  private cartService = inject(CartService);
  private router = inject(Router);

  ngOnInit(): void {
    // Load cart from API
    this.cartService.loadCartFromAPI().then(() => {
      this.cartService.cartItems$.subscribe(items => {
        this.cartItems = items;
      });
    });
  }

  async increaseQuantity(item: CartItem): Promise<void> {
    try {
      await this.cartService.updateQuantity(item.product.id, item.quantity + 1);
    } catch (error) {
      console.error('Error increasing quantity:', error);
    }
  }

  async decreaseQuantity(item: CartItem): Promise<void> {
    if (item.quantity > 1) {
      try {
        await this.cartService.updateQuantity(item.product.id, item.quantity - 1);
      } catch (error) {
        console.error('Error decreasing quantity:', error);
      }
    }
  }

  async removeItem(item: CartItem): Promise<void> {
    if (confirm('Bạn có chắc muốn xóa sản phẩm này?')) {
      try {
        await this.cartService.removeFromCart(item.product.id);
      } catch (error) {
        console.error('Error removing item:', error);
      }
    }
  }

  getTotal(): number {
    return this.cartService.getCartTotal();
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(price);
  }

  proceedToCheckout(): void {
    this.router.navigate(['/checkout']);
  }

  continueShopping(): void {
    this.router.navigate(['/store']);
  }
}
