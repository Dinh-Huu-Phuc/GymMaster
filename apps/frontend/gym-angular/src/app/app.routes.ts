import { Routes } from '@angular/router';
import { HomeComponent } from './home/home.component';
import { Login } from './auth/login/login';
import { MembershipRegistration } from './auth/membership-registration/membership-registration';
import { RegistrationSuccess } from './auth/registration-success/registration-success';
import { PtBookingComponent } from './member/pt-booking/pt-booking';
import { ProfileComponent } from './member/profile/profile';
import { MyOrdersComponent } from './member/my-orders/my-orders.component';
import { MembershipRenewalComponent } from './member/membership-renewal/membership-renewal';
import { MembershipConfirmationComponent } from './member/membership-confirmation/membership-confirmation.component';
import { StoreComponent } from './store/store';
import { CartComponent } from './cart/cart';
import { CheckoutComponent } from './checkout/checkout';
import { OrderSuccessComponent } from './order-success/order-success';
import { NewsComponent } from './news/news.component';
import { ChatAIComponent } from './chat-ai/chat-ai.component';
import { AuthGuard } from './core/guards/auth-guard';
import { AdminGuard } from './core/guards/admin-guard';
import { AdminDashboardComponent } from './admin/dashboard/admin-dashboard';
import { AdminMembersComponent } from './admin/members/admin-members';
import { AdminProductsComponent } from './admin/products/admin-products';
import { AdminTrainersComponent } from './admin/trainers/admin-trainers';
import { AdminPlansComponent } from './admin/plans/admin-plans';
import { AdminMembershipPlansComponent } from './admin/membership-plans/admin-membership-plans';
import { AdminBookingsComponent } from './admin/bookings/admin-bookings';
import { AdminOrdersComponent } from './admin/orders/admin-orders';
import { AdminPostsComponent } from './admin/posts/admin-posts';
import { AdminAnalyticsComponent } from './admin/analytics/admin-analytics';
import { AdminSettingsComponent } from './admin/settings/admin-settings';
import { AdminStaffComponent } from './admin/staff/admin-staff';
import { AdminCommissionsComponent } from './admin/commissions/admin-commissions.component';
import { PTScheduleComponent } from './admin/pt-schedule/pt-schedule.component';
import { PostManagementComponent } from './admin/post-management/post-management.component';
import { FaceRegistrationComponent } from './face-registration/face-registration.component';
import { MyRatingsComponent } from './admin/my-ratings/my-ratings.component';
import { StaffLoginComponent } from './admin/staff-login/staff-login.component';
import { StaffFaceRegistrationComponent } from './admin/staff-face-registration/staff-face-registration.component';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'home', redirectTo: '', pathMatch: 'full' },
  
  // Auth routes
  { path: 'auth/login', component: Login },
  { path: 'admin/login', component: StaffLoginComponent },
  { path: 'auth/register', component: MembershipRegistration },
  { path: 'auth/registration-success', component: RegistrationSuccess },
  { path: 'login', redirectTo: 'auth/login', pathMatch: 'full' },
  { path: 'register', redirectTo: 'auth/register', pathMatch: 'full' },
  
  // Face Registration (protected)
  { 
    path: 'face-registration', 
    component: FaceRegistrationComponent,
    canActivate: [AuthGuard]
  },
  
  // Staff Face Registration (protected)
  { 
    path: 'admin/register-face-id', 
    component: StaffFaceRegistrationComponent
    // Accessible by Staff/PT role - Face ID registration for staff
  },
  
  // Admin routes (protected)
  { 
    path: 'admin/dashboard', 
    component: AdminDashboardComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/members', 
    component: AdminMembersComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/trainers', 
    component: AdminTrainersComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/plans', 
    component: AdminPlansComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/membership-plans', 
    component: AdminMembershipPlansComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/bookings', 
    component: AdminBookingsComponent
    // canActivate: [AdminGuard] // TEMPORARILY DISABLED FOR TESTING
  },
  { 
    path: 'admin/products', 
    component: AdminProductsComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/orders', 
    component: AdminOrdersComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/posts', 
    component: AdminPostsComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/post-management', 
    component: PostManagementComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/analytics', 
    component: AdminAnalyticsComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/settings', 
    component: AdminSettingsComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/staff', 
    component: AdminStaffComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/commissions', 
    component: AdminCommissionsComponent,
    canActivate: [AdminGuard]
  },
  { 
    path: 'admin/pt-schedule', 
    component: PTScheduleComponent
    // canActivate: [AdminGuard] // Accessible by Staff/PT role
  },
  { 
    path: 'admin/my-ratings', 
    component: MyRatingsComponent
    // canActivate: [AdminGuard] // Accessible by Staff/PT role
  },
  { path: 'admin', redirectTo: 'admin/dashboard', pathMatch: 'full' },
  
  // Member routes (protected)
  { 
    path: 'member/dashboard', 
    redirectTo: 'member/profile',
    pathMatch: 'full'
  },
  { 
    path: 'member/profile', 
    component: ProfileComponent,
    canActivate: [AuthGuard]
  },
  { 
    path: 'member/pt-booking', 
    component: PtBookingComponent,
    canActivate: [AuthGuard]
  },
  { 
    path: 'member/my-orders', 
    component: MyOrdersComponent,
    canActivate: [AuthGuard]
  },
  { 
    path: 'member/membership-renewal', 
    component: MembershipRenewalComponent,
    canActivate: [AuthGuard]
  },
  { 
    path: 'member/membership-confirmation', 
    component: MembershipConfirmationComponent,
    canActivate: [AuthGuard]
  },
  { path: 'member', redirectTo: 'member/profile', pathMatch: 'full' },
  { path: 'dashboard', redirectTo: 'member/profile', pathMatch: 'full' },
  { path: 'profile', redirectTo: 'member/profile', pathMatch: 'full' },
  
  // Public routes
  { path: 'store', component: StoreComponent },
  { path: 'cart', component: CartComponent },
  { path: 'checkout', component: CheckoutComponent },
  { path: 'order-success', component: OrderSuccessComponent },
  { path: 'news', component: NewsComponent },
  { path: 'community', redirectTo: 'news', pathMatch: 'full' },
  
  // ChatAI route (protected - requires login)
  { 
    path: 'chat-ai', 
    component: ChatAIComponent,
    canActivate: [AuthGuard]
  },
  
  // PT Booking public route (for non-authenticated users)
  { path: 'pt-booking', component: PtBookingComponent },
  
  // Fallback
  { path: '**', redirectTo: '', pathMatch: 'full' }
];
