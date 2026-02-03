import { Component, OnInit, inject, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import { ProductService, Product } from '../core/services/product.service';
import { ToastService } from '../core/services/toast';

interface FAQ {
  question: string;
  answer: string;
}

interface MembershipPlan {
  id: number;
  name: string;
  description: string;
  price: number;
  durationDays: number;
  features: string;
  isActive: boolean;
}

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './home.component.html',
  styleUrls: ['./home.component.css']
})
export class HomeComponent implements OnInit {
  private http = inject(HttpClient);
  private router = inject(Router);
  private cdr = inject(ChangeDetectorRef);
  private productService = inject(ProductService);
  private toastService = inject(ToastService);
  private apiUrl = environment.apiUrl;

  activeTab = 'member';
  pricingMode = 'monthly';
  showPlanModal = false;
  selectedPlan = '';
  activeFaq = -1;

  // Real membership plans from API
  membershipPlans: MembershipPlan[] = [];

  // Featured products from API (will show 4 products)
  featuredProducts: Product[] = [];
  isLoadingProducts = true;

  faqs: FAQ[] = [
    {
      question: 'Phòng tập mở cửa 24/7 như thế nào?',
      answer: 'Hội viên Elite và Royal sẽ được cấp quyền truy cập bằng nhận diện khuôn mặt hoặc mã QR. Bạn có thể đến tập bất cứ lúc nào, kể cả 2h sáng hay ngày lễ. Luôn có bảo vệ trực 24/24.'
    },
    {
      question: 'Tôi có thể bảo lưu thẻ tập không?',
      answer: 'Có, bạn có thể bảo lưu tối đa 3 tháng mỗi năm với một khoản phí hành chính nhỏ. Việc này có thể thực hiện online ngay trên Dashboard của hội viên.'
    },
    {
      question: 'Có được tập thử miễn phí không?',
      answer: 'Chắc chắn rồi. Chúng tôi tặng 1 buổi tập thử full tiện ích cho cư dân khu vực lân cận. Hãy đăng ký tại quầy lễ tân.'
    },
    {
      question: 'Gói tập có bao gồm PT không?',
      answer: 'PT sẽ hướng dẫn cơ bản cho mọi người. Tuy nhiên dạy 1 kèm 1 là dịch vụ thêm. Riêng gói Royal VIP đã bao gồm 4 buổi PT 1-1 mỗi tháng.'
    }
  ];

  constructor() {}

  ngOnInit(): void {
    this.loadMembershipPlans();
    this.loadFeaturedProducts();
  }

  loadMembershipPlans(): void {
    this.http.get<MembershipPlan[]>(`${this.apiUrl}/Membership/plans`).subscribe({
      next: (plans) => {
        this.membershipPlans = plans.filter(p => p.isActive);
        console.log('✅ Loaded membership plans:', plans);
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading plans:', err);
        this.membershipPlans = [];
        this.cdr.detectChanges();
      }
    });
  }

  loadFeaturedProducts(): void {
    this.isLoadingProducts = true;
    this.productService.getProducts().subscribe({
      next: (products) => {
        // Get first 4 products with highest ratings as featured
        this.featuredProducts = products
          .sort((a, b) => b.rating - a.rating)
          .slice(0, 4);
        
        this.isLoadingProducts = false;
        console.log('✅ Loaded featured products:', this.featuredProducts.length);
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('❌ Error loading products:', err);
        this.featuredProducts = [];
        this.isLoadingProducts = false;
        this.cdr.detectChanges();
      }
    });
  }

  getPlanFeatures(featuresJson: string): string[] {
    try {
      return JSON.parse(featuresJson);
    } catch {
      return [];
    }
  }

  getPlanDuration(days: number): string {
    if (days === 1) return 'ngày';
    if (days === 30) return 'tháng';
    if (days === 90) return '3 tháng';
    if (days === 365) return 'năm';
    return `${days} ngày`;
  }

  getPlanBadge(name: string): string | null {
    if (name.includes('1 THÁNG')) return 'KHÁCH VÃNG LAI';
    if (name.includes('3 THÁNG')) return 'RECOMMENDED';
    return null;
  }

  isPlanFeatured(name: string): boolean {
    return name.includes('3 THÁNG');
  }

  scrollToMembership(): void {
    const element = document.getElementById('membership');
    if (element) {
      element.scrollIntoView({ behavior: 'smooth' });
    }
  }

  setActiveTab(tab: string): void {
    this.activeTab = tab;
  }

  setPricingMode(mode: string): void {
    this.pricingMode = mode;
  }

  openPlanDetail(planName: string): void {
    this.selectedPlan = planName;
    this.showPlanModal = true;
    // For Day Pass, redirect to membership registration
    if (planName === 'Day Pass') {
      // Could navigate to registration or show specific modal
      // For now, show modal with Day Pass info
    }
  }

  closePlanModal(): void {
    this.showPlanModal = false;
    this.selectedPlan = '';
  }

  toggleFaq(index: number): void {
    this.activeFaq = this.activeFaq === index ? -1 : index;
  }

  getStars(rating: number): number[] {
    return Array(Math.floor(rating)).fill(0);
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

  // Navigate to store with login check
  navigateToStore(): void {
    if (this.isLoggedIn()) {
      this.router.navigate(['/store']);
    } else {
      // Show warning message
      this.toastService.showWarning('Vui lòng đăng nhập để mua sản phẩm');
      // Save intended destination
      localStorage.setItem('returnUrl', '/store');
      // Redirect to login after a short delay
      setTimeout(() => {
        this.router.navigate(['/auth/login']);
      }, 1000);
    }
  }
}