import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ProductService, Product, Category } from '../../core/services/product.service';
import { AdminSidebarComponent } from '../../shared/admin-sidebar/admin-sidebar.component';

@Component({
  selector: 'app-admin-products',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterModule, AdminSidebarComponent],
  templateUrl: './admin-products.html',
  styleUrls: ['./admin-products.css']
})
export class AdminProductsComponent implements OnInit {
  products: Product[] = [];
  categories: Category[] = [];
  showAddModal = false;
  showEditModal = false;
  selectedProduct: Product | null = null;

  // Form data
  productForm = {
    name: '',
    description: '',
    content: '',
    price: 0,
    discount: 0,
    image: '',
    category: '',
    rating: 5
  };

  // Sample image URLs for user convenience
  sampleImages = [
    'https://images.unsplash.com/photo-1593095948071-474c5cc2989d?auto=format&fit=crop&w=400&q=80',
    'https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b?auto=format&fit=crop&w=400&q=80',
    'https://images.unsplash.com/photo-1534438327276-14e5300c3a48?auto=format&fit=crop&w=400&q=80',
    'https://images.unsplash.com/photo-1517836357463-d25dfeac3438?auto=format&fit=crop&w=400&q=80'
  ];

  // Filters
  selectedCategoryFilter = 'all';
  searchTerm = '';

  constructor(
    private productService: ProductService
  ) {}

  ngOnInit(): void {
    console.log('🛍️ AdminProductsComponent initialized');
    // Force ensure modals are closed on init
    this.showAddModal = false;
    this.showEditModal = false;
    
    this.loadData();
  }

  loadData(): void {
    console.log('📡 Subscribing to products and categories...');
    
    // Subscribe to the products observable - this will automatically update when products change
    this.productService.getProducts().subscribe({
      next: (products) => {
        console.log('✅ Products updated:', products.length);
        this.products = products;
      },
      error: (error) => {
        console.error('❌ Error loading products:', error);
      }
    });

    this.productService.getCategories().subscribe({
      next: (categories) => {
        console.log('✅ Categories loaded:', categories.length);
        this.categories = categories;
      },
      error: (error) => {
        console.error('❌ Error loading categories:', error);
      }
    });
  }

  get filteredProducts(): Product[] {
    let filtered = this.products;

    // Filter by category
    if (this.selectedCategoryFilter !== 'all') {
      filtered = filtered.filter(product => product.category === this.selectedCategoryFilter);
    }

    // Filter by search term
    if (this.searchTerm.trim()) {
      const term = this.searchTerm.toLowerCase();
      filtered = filtered.filter(product => 
        product.name.toLowerCase().includes(term) ||
        product.description.toLowerCase().includes(term)
      );
    }

    return filtered;
  }

  openAddModal(): void {
    console.log('=== openAddModal CALLED ===');
    this.resetForm();
    this.showAddModal = true;
    console.log('Modal opened - showAddModal:', this.showAddModal);
  }

  openEditModal(product: Product): void {
    console.log('=== openEditModal CALLED ===');
    this.selectedProduct = product;
    this.productForm = {
      name: product.name,
      description: product.description,
      content: product.content,
      price: product.price,
      discount: product.discount || 0,
      image: product.image,
      category: product.category,
      rating: product.rating
    };
    this.showEditModal = true;
    console.log('Edit modal opened - showEditModal:', this.showEditModal);
  }

  closeModals(): void {
    this.showAddModal = false;
    this.showEditModal = false;
    this.selectedProduct = null;
    this.resetForm();
  }

  resetForm(): void {
    this.productForm = {
      name: '',
      description: '',
      content: '',
      price: 0,
      discount: 0,
      image: '',
      category: '',
      rating: 5
    };
  }

  onImageChange(event: any): void {
    const file = event.target.files[0];
    if (file) {
      this.processImageFile(file);
    }
  }

  private processImageFile(file: File): void {
    // Kiểm tra loại file
    if (!file.type.startsWith('image/')) {
      alert('Vui lòng chọn file hình ảnh!');
      return;
    }
    
    // Kiểm tra kích thước file (tối đa 5MB)
    if (file.size > 5 * 1024 * 1024) {
      alert('File hình ảnh quá lớn! Vui lòng chọn file nhỏ hơn 5MB.');
      return;
    }
    
    // Upload file to server
    const formData = new FormData();
    formData.append('file', file);
    
    // Show loading
    console.log('Uploading image...');
    
    this.productService.uploadImage(formData).subscribe({
      next: (response: any) => {
        console.log('Image uploaded successfully:', response);
        // Assuming response contains imageUrl or url
        this.productForm.image = response.url || response.imageUrl || response.data?.url || response;
        alert('Upload hình ảnh thành công!');
      },
      error: (error) => {
        console.error('Error uploading image:', error);
        alert('Không thể upload hình ảnh! Vui lòng nhập URL hoặc chọn hình mẫu.');
        // Clear the image field so user can try again
        this.productForm.image = '';
      }
    });
  }

  // Drag and drop handlers
  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    
    const files = event.dataTransfer?.files;
    if (files && files.length > 0) {
      this.processImageFile(files[0]);
    }
  }

  addProduct(): void {
    console.log('=== addProduct CALLED ===');
    console.log('Form data:', this.productForm);
    console.log('Form valid:', this.isFormValid());
    
    if (this.isFormValid()) {
      console.log('Form is valid, adding product...');
      
      // Call service to add product
      this.productService.addProduct({
        name: this.productForm.name,
        description: this.productForm.description,
        content: this.productForm.content,
        price: this.productForm.price,
        discount: this.productForm.discount,
        image: this.productForm.image,
        category: this.productForm.category,
        categoryId: 0, // Will be set by service based on category
        categoryName: '', // Will be set by service
        rating: this.productForm.rating
      });
      
      // Close modal and show success message after a brief delay
      // This allows the modal to close smoothly before showing alert
      setTimeout(() => {
        this.closeModals();
        alert('Sản phẩm đã được thêm thành công!');
      }, 100);
    } else {
      console.error('Form is invalid!');
      alert('Vui lòng điền đầy đủ thông tin bắt buộc!');
    }
  }

  updateProduct(): void {
    console.log('=== updateProduct CALLED ===');
    console.log('Selected product:', this.selectedProduct);
    console.log('Form data:', this.productForm);
    console.log('Form valid:', this.isFormValid());
    
    if (this.selectedProduct && this.isFormValid()) {
      console.log('Form is valid, updating product...');
      this.productService.updateProduct(this.selectedProduct.id, {
        name: this.productForm.name,
        description: this.productForm.description,
        content: this.productForm.content,
        price: this.productForm.price,
        discount: this.productForm.discount,
        image: this.productForm.image,
        category: this.productForm.category,
        rating: this.productForm.rating
      });
      
      this.closeModals();
      alert('Đang cập nhật sản phẩm...');
      
      // Reload data after a short delay
      setTimeout(() => {
        this.loadData();
      }, 1000);
    } else {
      console.error('Form is invalid or no product selected!');
      alert('Vui lòng điền đầy đủ thông tin bắt buộc!');
    }
  }

  deleteProduct(product: Product): void {
    if (confirm(`Bạn có chắc chắn muốn xóa sản phẩm "${product.name}"?`)) {
      this.productService.deleteProduct(product.id);
      this.showSuccessMessage('Đang xóa sản phẩm...');
      
      // Reload data after a short delay
      setTimeout(() => {
        this.loadData();
      }, 1000);
    }
  }

  isFormValid(): boolean {
    return !!(
      this.productForm.name.trim() &&
      this.productForm.description.trim() &&
      this.productForm.content.trim() &&
      this.productForm.price > 0 &&
      this.productForm.image.trim() && // Có thể là URL hoặc base64 từ file upload
      this.productForm.category.trim()
    );
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', {
      style: 'currency',
      currency: 'VND'
    }).format(price);
  }

  calculateFinalPrice(price: number, discount: number = 0): number {
    return price * (1 - discount / 100);
  }

  getCategoryName(categorySlug: string): string {
    const category = this.categories.find(cat => cat.slug === categorySlug);
    return category ? category.name : categorySlug;
  }

  private showSuccessMessage(message: string): void {
    // Removed - using alert instead
  }

  // Star rating methods
  getStarArray(rating: number): boolean[] {
    return Array(5).fill(false).map((_, index) => index < rating);
  }

  setRating(rating: number): void {
    this.productForm.rating = rating;
  }

  // Method to use sample image
  useSampleImage(imageUrl: string): void {
    this.productForm.image = imageUrl;
  }

  // Debug method to check modal state
  debugModals(): void {
    console.log('=== DEBUG MODALS ===');
    console.log('showAddModal:', this.showAddModal);
    console.log('showEditModal:', this.showEditModal);
    
    const overlays = document.querySelectorAll('.modal-overlay');
    console.log('Modal overlays in DOM:', overlays.length);
    
    overlays.forEach((overlay, index) => {
      console.log(`Overlay ${index}:`, {
        display: (overlay as HTMLElement).style.display,
        visibility: (overlay as HTMLElement).style.visibility,
        zIndex: (overlay as HTMLElement).style.zIndex,
        classList: overlay.classList.toString()
      });
    });
    
    // Force close all modals
    this.showAddModal = false;
    this.showEditModal = false;
    console.log('Modals force closed');
    
    // Check if page is clickable
    const mainElement = document.querySelector('.admin-main');
    if (mainElement) {
      console.log('Main element pointer-events:', window.getComputedStyle(mainElement).pointerEvents);
    }
  }
}