import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, map, catchError, of } from 'rxjs';

export interface Product {
  id: string;
  name: string;
  description: string;
  content: string;
  price: number;
  discount?: number;
  finalPrice: number;
  image: string;
  category: string; // category slug
  categoryId: number; // category ID from backend
  categoryName: string; // category name for display
  rating: number;
  createdAt: Date;
  updatedAt: Date;
}

export interface Category {
  id: string;
  name: string;
  slug: string;
}

export interface CreateProductRequest {
  Name: string;
  Description: string;
  Content: string;
  BasePrice: number;
  ImageUrl: string;
  AverageRating: number;
  CategoryId: number;
}

export interface UpdateProductRequest {
  Name: string;
  Description: string;
  Content: string;
  BasePrice: number;
  ImageUrl: string;
  AverageRating: number;
  CategoryId: number;
}

@Injectable({
  providedIn: 'root'
})
export class ProductService {
  private readonly apiUrl = 'http://localhost:5171/api'; // Backend API URL
  private productsSubject = new BehaviorSubject<Product[]>([]);
  public products$ = this.productsSubject.asObservable();

  private categoriesSubject = new BehaviorSubject<Category[]>([
    { id: 'all', name: 'Tất Cả', slug: 'all' }
  ]);
  public categories$ = this.categoriesSubject.asObservable();

  // Category mapping from frontend to backend
  private categoryMapping: { [key: string]: number } = {
    'supplements': 1,
    'equipment': 2,
    'apparel': 3,
    'accessories': 4
  };

  // Reverse mapping from backend to frontend
  private categoryReverseMapping: { [key: number]: string } = {
    1: 'supplements',
    2: 'equipment', 
    3: 'apparel',
    4: 'accessories'
  };

  constructor(private http: HttpClient) {
    this.loadProducts();
    this.loadCategories();
  }

  private loadProducts(): void {
    this.http.get<any>(`${this.apiUrl}/products?pageSize=100`).pipe(
      map(response => {
        if (response && response.items) {
          return response.items.map((item: any) => this.mapApiProductToFrontend(item));
        }
        return [];
      }),
      catchError(error => {
        console.error('Error loading products:', error);
        return of([]);
      })
    ).subscribe(products => {
      this.productsSubject.next(products);
    });
  }

  private loadCategories(): void {
    this.http.get<any[]>(`${this.apiUrl}/categories`).pipe(
      map(categories => {
        const mappedCategories = categories.map(cat => ({
          id: cat.id.toString(),
          name: cat.name,
          slug: cat.slug
        }));
        return [
          { id: 'all', name: 'Tất Cả', slug: 'all' },
          ...mappedCategories
        ];
      }),
      catchError(error => {
        console.error('Error loading categories:', error);
        return of([{ id: 'all', name: 'Tất Cả', slug: 'all' }]);
      })
    ).subscribe(categories => {
      this.categoriesSubject.next(categories);
    });
  }

  private mapApiProductToFrontend(apiProduct: any): Product {
    // Get categoryId - try multiple sources
    let categoryId = apiProduct.categoryId;
    if (!categoryId && apiProduct.category) {
      categoryId = apiProduct.category.id;
    }
    
    // Get category name
    let categoryName = '';
    let categorySlug = '';
    if (apiProduct.category) {
      categoryName = apiProduct.category.name || '';
      categorySlug = apiProduct.category.slug || '';
    }
    
    // Fallback to mapping if no slug
    if (!categorySlug && categoryId) {
      categorySlug = this.getCategorySlugById(categoryId);
    }
    
    return {
      id: apiProduct.id.toString(),
      name: apiProduct.name,
      description: apiProduct.description,
      content: apiProduct.content,
      price: apiProduct.basePrice,
      discount: apiProduct.activeDiscount ? apiProduct.activeDiscount.discountPercent : undefined,
      finalPrice: apiProduct.finalPrice,
      image: apiProduct.imageUrl,
      category: categorySlug,
      categoryId: categoryId || 0,
      categoryName: categoryName,
      rating: apiProduct.averageRating,
      createdAt: new Date(apiProduct.createdAt || Date.now()),
      updatedAt: new Date(apiProduct.updatedAt || Date.now())
    };
  }

  private getCategorySlugById(categoryId: number): string {
    return this.categoryReverseMapping[categoryId] || 'supplements';
  }

  getProducts(): Observable<Product[]> {
    return this.products$;
  }

  getCategories(): Observable<Category[]> {
    return this.categories$;
  }

  addProduct(productData: Omit<Product, 'id' | 'createdAt' | 'updatedAt' | 'finalPrice'>): void {
    const createRequest: CreateProductRequest = {
      Name: productData.name,
      Description: productData.description,
      Content: productData.content,
      BasePrice: productData.price,
      ImageUrl: productData.image,
      AverageRating: productData.rating,
      CategoryId: this.categoryMapping[productData.category] || 1
    };

    console.log('📤 Sending product to API:', createRequest);

    this.http.post<any>(`${this.apiUrl}/products`, createRequest).pipe(
      catchError(error => {
        console.error('❌ Error adding product:', error);
        alert('Có lỗi xảy ra khi thêm sản phẩm!');
        return of(null);
      })
    ).subscribe(response => {
      if (response) {
        console.log('✅ Product added successfully:', response);
        // Reload products immediately to update the UI
        this.loadProducts();
      }
    });
  }

  updateProduct(id: string, productData: Partial<Product>): void {
    const updateRequest: UpdateProductRequest = {
      Name: productData.name!,
      Description: productData.description!,
      Content: productData.content!,
      BasePrice: productData.price!,
      ImageUrl: productData.image!,
      AverageRating: productData.rating!,
      CategoryId: this.categoryMapping[productData.category!] || 1
    };

    this.http.put<any>(`${this.apiUrl}/products/${id}`, updateRequest).pipe(
      catchError(error => {
        console.error('Error updating product:', error);
        alert('Có lỗi xảy ra khi cập nhật sản phẩm!');
        return of(null);
      })
    ).subscribe(response => {
      if (response) {
        console.log('Product updated successfully:', response);
        this.loadProducts(); // Reload products
      }
    });
  }

  deleteProduct(id: string): void {
    this.http.delete(`${this.apiUrl}/products/${id}`).pipe(
      catchError(error => {
        console.error('Error deleting product:', error);
        alert('Có lỗi xảy ra khi xóa sản phẩm!');
        return of(null);
      })
    ).subscribe(response => {
      if (response) {
        console.log('Product deleted successfully');
        this.loadProducts(); // Reload products
      }
    });
  }

  getProductById(id: string): Product | undefined {
    return this.productsSubject.value.find(product => product.id === id);
  }

  uploadImage(formData: FormData): Observable<any> {
    return this.http.post(`${this.apiUrl}/file/upload`, formData);
  }
}