import { Component, OnInit, ViewChild, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { ProductService, Product, Category } from '../core/services/product.service';
import { CartService } from '../core/services/cart.service';
import { ToastService } from '../core/services/toast';
import { CartSidebarComponent } from '../shared/cart-sidebar/cart-sidebar.component';

@Component({
  selector: 'app-store',
  imports: [CommonModule, RouterModule, CartSidebarComponent],
  templateUrl: './store.html',
  styleUrl: './store.css',
})
export class StoreComponent implements OnInit {
  @ViewChild(CartSidebarComponent) cartSidebar!: CartSidebarComponent;
  
  selectedCategory = 'all';
  products: Product[] = [];
  categories: Category[] = [];
  cartCount = 0;

  constructor(
    private productService: ProductService,
    private cartService: CartService,
    private toastService: ToastService,
    private cdr: ChangeDetectorRef,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadData();
    this.cartService.cartItems$.subscribe(() => {
      this.cartCount = this.cartService.getCartCount();
    });
  }

  private loadData(): void {
    this.productService.getProducts().subscribe(products => {
      this.products = products;
      console.log('Products loaded in store:', products.length);
      console.log('Sample product:', products[0]);
      this.cdr.detectChanges();
    });

    this.productService.getCategories().subscribe(categories => {
      // Check if "Tất cả" already exists in categories
      const hasAllCategory = categories.some(cat => cat.id === 'all' || cat.slug === 'all');
      
      if (hasAllCategory) {
        // Use categories as is
        this.categories = categories;
      } else {
        // Add "Tất cả" category at the beginning
        this.categories = [
          { id: 'all', name: 'Tất cả', slug: 'all' },
          ...categories
        ];
      }
      console.log('Categories loaded:', this.categories);
      this.cdr.detectChanges();
    });
  }

  get filteredProducts(): Product[] {
    // Always show all products if category is 'all' or not set
    if (this.selectedCategory === 'all' || !this.selectedCategory) {
      return this.products;
    }
    
    // Filter by categoryId (categories from backend have numeric IDs)
    const filtered = this.products.filter(product => {
      // Handle undefined/null categoryId
      if (!product.categoryId && product.categoryId !== 0) {
        return false;
      }
      
      return product.categoryId.toString() === this.selectedCategory;
    });
    
    return filtered;
  }

  selectCategory(categoryId: string): void {
    this.selectedCategory = categoryId;
    this.cdr.detectChanges();
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(price);
  }

  // Check if user is logged in
  isLoggedIn(): boolean {
    return !!localStorage.getItem('gym_token');
  }

  async addToCart(product: Product): Promise<void> {
    // Check if user is logged in
    if (!this.isLoggedIn()) {
      this.toastService.showWarning('Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng');
      // Save current page as return URL
      localStorage.setItem('returnUrl', '/store');
      // Redirect to login after a short delay
      setTimeout(() => {
        this.router.navigate(['/auth/login']);
      }, 1000);
      return;
    }

    try {
      // Optimistic update - update UI immediately
      this.cartCount++;
      
      // Add to cart (works for both guest and logged-in users)
      this.cartService.addToCart(product, 1).then(() => {
        // Open cart sidebar after adding
        if (this.cartSidebar) {
          this.cartSidebar.open();
        }
      }).catch(error => {
        // Revert optimistic update on error
        this.cartCount--;
        console.error('Error adding to cart:', error);
      });
    } catch (error) {
      console.error('Error adding to cart:', error);
    }
  }

  openCart(): void {
    // Check if user is logged in before opening cart
    if (!this.isLoggedIn()) {
      this.toastService.showWarning('Vui lòng đăng nhập để xem giỏ hàng');
      // Save current page as return URL
      localStorage.setItem('returnUrl', '/store');
      // Redirect to login after a short delay
      setTimeout(() => {
        this.router.navigate(['/auth/login']);
      }, 1000);
      return;
    }

    if (this.cartSidebar) {
      this.cartSidebar.open();
    }
  }

  navigateToOrders(): void {
    // Check if user is logged in before viewing orders
    if (!this.isLoggedIn()) {
      this.toastService.showWarning('Vui lòng đăng nhập để xem đơn hàng');
      // Save intended destination
      localStorage.setItem('returnUrl', '/member/my-orders');
      // Redirect to login after a short delay
      setTimeout(() => {
        this.router.navigate(['/auth/login']);
      }, 1000);
      return;
    }

    this.router.navigate(['/member/my-orders']);
  }
}