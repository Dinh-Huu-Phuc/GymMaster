import { Component, OnInit, Output, EventEmitter, PLATFORM_ID, inject } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { CartService, CartItem } from '../../core/services/cart.service';

@Component({
  selector: 'app-cart-sidebar',
  standalone: true,
  imports: [CommonModule, RouterModule],
  template: `
    <div class="cart-sidebar-overlay" [class.active]="isOpen" (click)="close()"></div>
    
    <div class="cart-sidebar" [class.active]="isOpen">
      <div class="cart-header">
        <div class="header-content">
          <i class="fas fa-shopping-cart"></i>
          <div>
            <h2>GIỎ HÀNG</h2>
            <span class="item-count">{{cartItems.length}} sản phẩm</span>
          </div>
        </div>
        <button class="close-btn" (click)="close()">
          <i class="fas fa-times"></i>
        </button>
      </div>

      @if (cartItems.length === 0) {
        <div class="empty-cart">
          <div class="empty-icon">
            <i class="fas fa-dumbbell"></i>
          </div>
          <h3>Giỏ hàng trống</h3>
          <p>Thêm sản phẩm để tiếp tục mua sắm</p>
          <button class="continue-shopping" (click)="close()">
            <i class="fas fa-arrow-left"></i>
            Tiếp tục mua sắm
          </button>
        </div>
      }

      @if (cartItems.length > 0) {
        <div class="cart-items">
          @for (item of cartItems; track item.product.id) {
            <div class="cart-item">
              <div class="item-image">
                <img [src]="item.product.image" [alt]="item.product.name">
              </div>
              <div class="item-info">
                <h4>{{item.product.name}}</h4>
                <div class="item-price">
                  <span class="price">{{formatPrice(item.product.finalPrice)}}</span>
                  @if (item.product.discount) {
                    <span class="discount-badge">-{{item.product.discount}}%</span>
                  }
                </div>
                <div class="quantity-controls">
                  <button (click)="decreaseQuantity(item)" class="qty-btn">
                    <i class="fas fa-minus"></i>
                  </button>
                  <span class="quantity">{{item.quantity}}</span>
                  <button (click)="increaseQuantity(item)" class="qty-btn">
                    <i class="fas fa-plus"></i>
                  </button>
                </div>
              </div>
              <button (click)="removeItem(item)" class="remove-btn" title="Xóa">
                <i class="fas fa-trash-alt"></i>
              </button>
            </div>
          }
        </div>

        <div class="cart-footer">
          <div class="subtotal">
            <span>Tạm tính:</span>
            <span class="amount">{{formatPrice(getTotal())}}</span>
          </div>
          <div class="total">
            <span>Tổng cộng:</span>
            <span class="amount">{{formatPrice(getTotal())}}</span>
          </div>
          <button (click)="goToCheckout()" class="checkout-btn">
            <span>THANH TOÁN NGAY</span>
            <i class="fas fa-arrow-right"></i>
          </button>
          <button (click)="close()" class="continue-btn">
            Tiếp tục mua sắm
          </button>
        </div>
      }
    </div>
  `,
  styles: [`
    /* Overlay */
    .cart-sidebar-overlay {
      position: fixed;
      top: 0;
      left: 0;
      width: 100%;
      height: 100%;
      background: rgba(0, 0, 0, 0.9);
      backdrop-filter: blur(4px);
      z-index: 999;
      opacity: 0;
      visibility: hidden;
      transition: opacity 0.3s ease, visibility 0.3s ease;
    }

    .cart-sidebar-overlay.active {
      opacity: 1;
      visibility: visible;
    }

    /* Sidebar */
    .cart-sidebar {
      position: fixed;
      top: 0;
      right: -420px;
      width: 420px;
      height: 100vh;
      background: #000;
      border-left: 3px solid #c0ff00;
      z-index: 1000;
      transition: right 0.3s ease;
      display: flex;
      flex-direction: column;
    }

    .cart-sidebar.active {
      right: 0;
    }

    /* Header */
    .cart-header {
      padding: 20px;
      background: #111;
      border-bottom: 2px solid #222;
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .header-content {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .header-content i {
      font-size: 1.5rem;
      color: #c0ff00;
    }

    .header-content h2 {
      margin: 0;
      font-size: 1.2rem;
      font-weight: 800;
      color: #fff;
      text-transform: uppercase;
      letter-spacing: 1px;
    }

    .item-count {
      font-size: 0.8rem;
      color: #c0ff00;
      font-weight: 600;
    }

    .close-btn {
      background: transparent;
      border: 2px solid #c0ff00;
      width: 38px;
      height: 38px;
      border-radius: 50%;
      color: #c0ff00;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      transition: all 0.3s;
      font-size: 1.1rem;
    }

    .close-btn:hover {
      background: #c0ff00;
      color: #000;
    }

    /* Empty Cart */
    .empty-cart {
      flex: 1;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      padding: 40px 20px;
      text-align: center;
    }

    .empty-icon {
      width: 100px;
      height: 100px;
      background: rgba(192, 255, 0, 0.1);
      border: 2px solid #c0ff00;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
      margin-bottom: 20px;
    }

    .empty-icon i {
      font-size: 3rem;
      color: #c0ff00;
    }

    .empty-cart h3 {
      font-size: 1.3rem;
      font-weight: 700;
      color: #fff;
      margin: 0 0 10px 0;
      text-transform: uppercase;
    }

    .empty-cart p {
      font-size: 0.95rem;
      color: #888;
      margin: 0 0 25px 0;
    }

    .continue-shopping {
      padding: 12px 25px;
      background: transparent;
      border: 2px solid #c0ff00;
      color: #c0ff00;
      font-weight: 700;
      font-size: 0.9rem;
      text-transform: uppercase;
      cursor: pointer;
      border-radius: 8px;
      transition: all 0.3s;
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .continue-shopping:hover {
      background: #c0ff00;
      color: #000;
    }

    /* Cart Items */
    .cart-items {
      flex: 1;
      overflow-y: auto;
      padding: 15px;
      background: #000;
    }

    .cart-items::-webkit-scrollbar {
      width: 6px;
    }

    .cart-items::-webkit-scrollbar-track {
      background: #111;
    }

    .cart-items::-webkit-scrollbar-thumb {
      background: #c0ff00;
      border-radius: 3px;
    }

    .cart-item {
      display: flex;
      gap: 12px;
      padding: 15px;
      background: #111;
      border: 2px solid #222;
      border-radius: 10px;
      margin-bottom: 12px;
      transition: all 0.3s ease;
      position: relative;
    }

    .cart-item:hover {
      border-color: #c0ff00;
    }

    .item-image {
      width: 80px;
      height: 80px;
      border-radius: 8px;
      overflow: hidden;
      border: 2px solid #222;
      flex-shrink: 0;
    }

    .item-image img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }

    .item-info {
      flex: 1;
      display: flex;
      flex-direction: column;
      gap: 8px;
    }

    .item-info h4 {
      margin: 0;
      font-size: 0.95rem;
      font-weight: 700;
      color: #fff;
      line-height: 1.3;
      text-transform: uppercase;
      letter-spacing: 0.5px;
      padding-right: 30px;
    }

    .item-price {
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .item-price .price {
      color: #c0ff00;
      font-weight: 800;
      font-size: 1.1rem;
    }

    .discount-badge {
      background: #ff4757;
      color: white;
      padding: 2px 6px;
      border-radius: 4px;
      font-size: 0.7rem;
      font-weight: 700;
    }

    .quantity-controls {
      display: flex;
      align-items: center;
      gap: 10px;
    }

    .qty-btn {
      width: 28px;
      height: 28px;
      border: 2px solid #c0ff00;
      background: transparent;
      color: #c0ff00;
      border-radius: 6px;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      transition: all 0.3s ease;
      font-size: 0.85rem;
      font-weight: 700;
    }

    .qty-btn:hover {
      background: #c0ff00;
      color: #000;
    }

    .quantity {
      min-width: 30px;
      text-align: center;
      font-weight: 800;
      color: #fff;
      font-size: 1rem;
    }

    .remove-btn {
      position: absolute;
      top: 12px;
      right: 12px;
      width: 30px;
      height: 30px;
      background: rgba(255, 71, 87, 0.1);
      border: 2px solid #ff4757;
      border-radius: 6px;
      color: #ff4757;
      cursor: pointer;
      transition: all 0.3s ease;
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 0.85rem;
    }

    .remove-btn:hover {
      background: #ff4757;
      color: white;
    }

    /* Footer */
    .cart-footer {
      padding: 20px;
      background: #111;
      border-top: 2px solid #222;
    }

    .subtotal {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 10px 0;
      color: #888;
      font-size: 0.9rem;
    }

    .subtotal .amount {
      color: #fff;
      font-weight: 600;
    }

    .total {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 12px 0;
      margin-bottom: 15px;
      border-top: 2px solid #222;
      border-bottom: 2px solid #222;
    }

    .total span:first-child {
      font-size: 1rem;
      color: #fff;
      font-weight: 700;
      text-transform: uppercase;
    }

    .total .amount {
      font-size: 1.4rem;
      font-weight: 900;
      color: #c0ff00;
    }

    .checkout-btn {
      width: 100%;
      padding: 15px;
      background: #c0ff00;
      color: #000;
      border: none;
      border-radius: 10px;
      font-size: 1rem;
      font-weight: 900;
      text-transform: uppercase;
      letter-spacing: 1px;
      cursor: pointer;
      transition: all 0.3s ease;
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 10px;
      margin-bottom: 10px;
    }

    .checkout-btn:hover {
      background: #a8e600;
      transform: translateY(-2px);
    }

    .checkout-btn i {
      font-size: 1.1rem;
    }

    .continue-btn {
      width: 100%;
      padding: 12px;
      background: transparent;
      color: #c0ff00;
      border: 2px solid #c0ff00;
      border-radius: 8px;
      font-size: 0.9rem;
      font-weight: 700;
      text-transform: uppercase;
      cursor: pointer;
      transition: all 0.3s ease;
    }

    .continue-btn:hover {
      background: rgba(192, 255, 0, 0.1);
    }

    /* Responsive */
    @media (max-width: 768px) {
      .cart-sidebar {
        width: 100%;
        right: -100%;
      }

      .cart-header {
        padding: 15px;
      }

      .header-content h2 {
        font-size: 1.1rem;
      }

      .cart-items {
        padding: 12px;
      }

      .cart-item {
        padding: 12px;
      }

      .item-image {
        width: 70px;
        height: 70px;
      }
    }
  `]
})
export class CartSidebarComponent implements OnInit {
  @Output() closed = new EventEmitter<void>();
  
  isOpen = false;
  cartItems: CartItem[] = [];
  
  private cartService = inject(CartService);
  private router = inject(Router);
  private platformId = inject(PLATFORM_ID);
  private isBrowser: boolean;

  constructor() {
    this.isBrowser = isPlatformBrowser(this.platformId);
  }

  ngOnInit(): void {
    this.cartService.cartItems$.subscribe(items => {
      this.cartItems = items;
    });
  }

  open(): void {
    this.isOpen = true;
    if (this.isBrowser) {
      document.body.style.overflow = 'hidden';
    }
  }

  close(): void {
    this.isOpen = false;
    if (this.isBrowser) {
      document.body.style.overflow = '';
    }
    this.closed.emit();
  }

  increaseQuantity(item: CartItem): void {
    this.cartService.updateQuantity(item.product.id, item.quantity + 1);
  }

  decreaseQuantity(item: CartItem): void {
    if (item.quantity > 1) {
      this.cartService.updateQuantity(item.product.id, item.quantity - 1);
    }
  }

  removeItem(item: CartItem): void {
    if (confirm('Bạn có chắc muốn xóa sản phẩm này?')) {
      this.cartService.removeFromCart(item.product.id);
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

  goToCheckout(): void {
    this.close();
    this.router.navigate(['/checkout']);
  }
}
