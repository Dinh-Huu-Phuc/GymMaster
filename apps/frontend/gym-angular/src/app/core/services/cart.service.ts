import { Injectable, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { BehaviorSubject, firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth';
import { Product } from './product.service';

export interface CartItem {
  cartItemId?: number;
  product: Product;
  quantity: number;
}

export interface CartResponse {
  cartId: number;
  userId: number;
  items: CartItemDto[];
  totalAmount: number;
  totalItems: number;
}

export interface CartItemDto {
  cartItemId: number;
  productId: number;
  productName: string;
  productImage: string;
  category: string;
  price: number;
  discountPrice?: number;
  finalPrice: number;
  quantity: number;
  subtotal: number;
}

export interface PaymentMethod {
  id: string;
  name: string;
  icon: string;
  description: string;
}

@Injectable({
  providedIn: 'root'
})
export class CartService {
  private cartItems = new BehaviorSubject<CartItem[]>([]);
  public cartItems$ = this.cartItems.asObservable();

  private http = inject(HttpClient);
  private authService = inject(AuthService);
  private platformId = inject(PLATFORM_ID);
  private isBrowser: boolean;
  private apiUrl = environment.apiUrl;

  paymentMethods: PaymentMethod[] = [
    {
      id: 'cod',
      name: 'Thanh toán khi nhận hàng (COD)',
      icon: 'fa-money-bill-wave',
      description: 'Thanh toán bằng tiền mặt khi nhận hàng'
    },
    {
      id: 'vnpay',
      name: 'VNPay',
      icon: 'fa-credit-card',
      description: 'Thanh toán qua VNPay QR Code'
    },
    {
      id: 'momo',
      name: 'Momo',
      icon: 'fa-wallet',
      description: 'Thanh toán qua ví điện tử Momo'
    }
  ];

  constructor() {
    this.isBrowser = isPlatformBrowser(this.platformId);
    
    if (this.isBrowser) {
      // Load cart from localStorage first (for guest users)
      this.loadCartFromLocalStorage();
      
      // If user is logged in, sync with API
      if (this.authService.isAuthenticated()) {
        this.syncCartWithAPI();
      }
    }
  }

  private getHeaders(): HttpHeaders {
    const token = this.authService.getToken();
    return new HttpHeaders({
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    });
  }

  // Load cart from localStorage (for guest users)
  private loadCartFromLocalStorage(): void {
    if (!this.isBrowser) return;
    
    try {
      const stored = localStorage.getItem('guest_cart');
      if (stored) {
        const items = JSON.parse(stored);
        this.cartItems.next(items);
        console.log('✅ Cart loaded from localStorage:', items.length, 'items');
      }
    } catch (error) {
      console.error('Error loading cart from localStorage:', error);
    }
  }

  // Save cart to localStorage (for guest users)
  private saveCartToLocalStorage(): void {
    if (!this.isBrowser) return;
    
    try {
      const items = this.cartItems.value;
      localStorage.setItem('guest_cart', JSON.stringify(items));
    } catch (error) {
      console.error('Error saving cart to localStorage:', error);
    }
  }

  // Sync localStorage cart with API when user logs in
  private async syncCartWithAPI(): Promise<void> {
    try {
      // Get local cart items
      const localItems = this.cartItems.value;
      
      // Load cart from API
      await this.loadCartFromAPI();
      
      // If there are local items, add them to API cart
      if (localItems.length > 0) {
        for (const item of localItems) {
          try {
            await this.addToCart(item.product, item.quantity);
          } catch (error) {
            console.error('Error syncing item to API:', error);
          }
        }
        
        // Clear localStorage after sync
        localStorage.removeItem('guest_cart');
      }
    } catch (error) {
      console.error('Error syncing cart with API:', error);
    }
  }

  async loadCartFromAPI(): Promise<void> {
    if (!this.authService.isAuthenticated()) {
      return; // Silent return if not authenticated
    }

    try {
      const response = await firstValueFrom(
        this.http.get<CartResponse>(`${this.apiUrl}/cart`, {
          headers: this.getHeaders()
        })
      );

      // Convert API response to CartItem format
      const cartItems: CartItem[] = response.items.map(item => ({
        cartItemId: item.cartItemId,
        product: {
          id: item.productId.toString(),
          name: item.productName,
          description: '',
          content: '',
          price: item.price,
          discount: item.discountPrice ? ((item.price - item.discountPrice) / item.price) * 100 : undefined,
          finalPrice: item.finalPrice,
          image: item.productImage,
          category: item.category,
          categoryId: 0, // Not provided by cart API
          categoryName: item.category,
          rating: 0,
          createdAt: new Date(),
          updatedAt: new Date()
        },
        quantity: item.quantity
      }));

      this.cartItems.next(cartItems);
      console.log('✅ Cart loaded from API:', cartItems.length, 'items');
    } catch (error: any) {
      // Only log errors that are NOT authentication-related
      if (error.status !== 401 && error.status !== 403) {
        console.error('Error loading cart from API:', error);
      }
      this.cartItems.next([]);
    }
  }

  async addToCart(product: Product, quantity: number = 1): Promise<void> {
    // Guest users: save to localStorage
    if (!this.authService.isAuthenticated()) {
      const currentItems = this.cartItems.value;
      const existingItem = currentItems.find(item => item.product.id === product.id);
      
      if (existingItem) {
        existingItem.quantity += quantity;
      } else {
        currentItems.push({ product, quantity });
      }
      
      this.cartItems.next([...currentItems]);
      this.saveCartToLocalStorage();
      console.log('✅ Product added to guest cart');
      return;
    }

    // Logged in users: save to API
    try {
      const addToCartDto = {
        productId: parseInt(product.id),
        quantity: quantity
      };

      await firstValueFrom(
        this.http.post<CartResponse>(`${this.apiUrl}/cart/add`, addToCartDto, {
          headers: this.getHeaders()
        })
      );

      // Reload cart from API
      await this.loadCartFromAPI();
      console.log('✅ Product added to cart');
    } catch (error) {
      console.error('Error adding to cart:', error);
      throw error;
    }
  }

  async removeFromCart(productId: string): Promise<void> {
    // Guest users: remove from localStorage
    if (!this.authService.isAuthenticated()) {
      const currentItems = this.cartItems.value.filter(item => item.product.id !== productId);
      this.cartItems.next(currentItems);
      this.saveCartToLocalStorage();
      console.log('✅ Product removed from guest cart');
      return;
    }

    // Logged in users: remove from API
    try {
      // Find cart item by product ID
      const currentItems = this.cartItems.value;
      const item = currentItems.find(i => i.product.id === productId);
      
      if (!item || !item.cartItemId) {
        console.error('Cart item not found');
        return;
      }

      await firstValueFrom(
        this.http.delete(`${this.apiUrl}/cart/remove/${item.cartItemId}`, {
          headers: this.getHeaders()
        })
      );

      // Reload cart from API
      await this.loadCartFromAPI();
      console.log('✅ Product removed from cart');
    } catch (error) {
      console.error('Error removing from cart:', error);
      throw error;
    }
  }

  async updateQuantity(productId: string, quantity: number): Promise<void> {
    // Guest users: update in localStorage
    if (!this.authService.isAuthenticated()) {
      if (quantity <= 0) {
        await this.removeFromCart(productId);
        return;
      }
      
      const currentItems = this.cartItems.value;
      const item = currentItems.find(i => i.product.id === productId);
      
      if (item) {
        item.quantity = quantity;
        this.cartItems.next([...currentItems]);
        this.saveCartToLocalStorage();
        console.log('✅ Guest cart quantity updated');
      }
      return;
    }

    // Logged in users: update in API
    try {
      // Find cart item by product ID
      const currentItems = this.cartItems.value;
      const item = currentItems.find(i => i.product.id === productId);
      
      if (!item || !item.cartItemId) {
        console.error('Cart item not found');
        return;
      }

      if (quantity <= 0) {
        await this.removeFromCart(productId);
        return;
      }

      const updateDto = { quantity };

      await firstValueFrom(
        this.http.put<CartResponse>(`${this.apiUrl}/cart/update/${item.cartItemId}`, updateDto, {
          headers: this.getHeaders()
        })
      );

      // Reload cart from API
      await this.loadCartFromAPI();
      console.log('✅ Cart quantity updated');
    } catch (error) {
      console.error('Error updating quantity:', error);
      throw error;
    }
  }

  async clearCart(): Promise<void> {
    // Guest users: clear localStorage
    if (!this.authService.isAuthenticated()) {
      this.cartItems.next([]);
      localStorage.removeItem('guest_cart');
      console.log('✅ Guest cart cleared');
      return;
    }

    // Logged in users: clear API cart
    try {
      await firstValueFrom(
        this.http.delete(`${this.apiUrl}/cart/clear`, {
          headers: this.getHeaders()
        })
      );

      this.cartItems.next([]);
      console.log('✅ Cart cleared');
    } catch (error) {
      console.error('Error clearing cart:', error);
      throw error;
    }
  }

  getCartItems(): CartItem[] {
    return this.cartItems.value;
  }

  getCartCount(): number {
    return this.cartItems.value.reduce((total, item) => total + item.quantity, 0);
  }

  getCartTotal(): number {
    return this.cartItems.value.reduce((total, item) => 
      total + (item.product.finalPrice * item.quantity), 0
    );
  }
}
