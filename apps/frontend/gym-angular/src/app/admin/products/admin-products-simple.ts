import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ProductService, Product, Category } from '../../core/services/product.service';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

@Component({
  selector: 'app-admin-products-simple',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, AdminSidebarComponent],
  template: `
    <div class="admin-layout" style="display: flex; min-height: 100vh; background: #0a0e27;">
      <app-admin-sidebar></app-admin-sidebar>
      
      <main class="admin-main" style="flex: 1; margin-left: 280px; padding: 2rem; background: #0a0e27;">
        <div style="padding: 1rem 1.5rem; background: rgba(255, 255, 255, 0.05); border-radius: 12px; margin-bottom: 1.5rem;">
          <h1 style="margin: 0; color: #fff; font-size: 20px;">
            <i class="fas fa-box" style="color: #ccff00;"></i> Quản lý Sản phẩm (Simple Version)
          </h1>
          <p style="margin: 0.5rem 0 0 0; color: #999; font-size: 12px;">Test version - minimal code</p>
        </div>

        <div style="background: rgba(255, 255, 255, 0.05); padding: 2rem; border-radius: 12px;">
          <h2 style="color: #fff;">Products List</h2>
          <p style="color: #999;">Total products: {{products.length}}</p>
          
          <div *ngFor="let product of products" style="padding: 1rem; background: rgba(255, 255, 255, 0.03); margin: 0.5rem 0; border-radius: 8px;">
            <h3 style="color: #fff; margin: 0;">{{product.name}}</h3>
            <p style="color: #999; margin: 0.5rem 0 0 0;">{{product.description}}</p>
            <p style="color: #ccff00; margin: 0.5rem 0 0 0;">{{formatPrice(product.price)}}</p>
          </div>

          <div *ngIf="products.length === 0" style="text-align: center; padding: 2rem; color: #999;">
            <i class="fas fa-box-open" style="font-size: 3rem; opacity: 0.3;"></i>
            <p>No products found</p>
          </div>
        </div>
      </main>
    </div>
  `,
  styles: [`
    :host {
      display: block;
    }
  `]
})
export class AdminProductsSimpleComponent implements OnInit {
  products: Product[] = [];

  constructor(private productService: ProductService) {}

  ngOnInit(): void {
    console.log('Simple Products Component initialized');
    this.loadProducts();
  }

  loadProducts(): void {
    this.productService.getProducts().subscribe({
      next: (products) => {
        console.log('Products loaded:', products.length);
        this.products = products;
      },
      error: (error) => {
        console.error('Error loading products:', error);
      }
    });
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(price);
  }
}
