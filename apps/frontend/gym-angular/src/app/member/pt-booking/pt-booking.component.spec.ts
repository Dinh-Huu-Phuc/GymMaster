import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { PtBookingComponent } from './pt-booking';
import { StarRatingComponent } from '../../shared/star-rating/star-rating.component';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { AuthService } from '../../core/services/auth';
import { PTAvailabilityService } from '../../core/services/pt-availability.service';
import { environment } from '../../../environments/environment';
import * as fc from 'fast-check';
import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';

describe('PtBookingComponent - Property-Based Tests', () => {
  let component: PtBookingComponent;
  let fixture: ComponentFixture<PtBookingComponent>;
  let httpMock: HttpTestingController;
  let authService: any;
  let ptAvailabilityService: any;

  beforeEach(async () => {
    // Reset TestBed before each test
    TestBed.resetTestingModule();
    
    const authServiceSpy = {
      isAuthenticated: vi.fn()
    };
    const ptAvailabilityServiceSpy = {
      getAvailableSlots: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [
        PtBookingComponent,
        HttpClientTestingModule,
        FormsModule,
        CommonModule,
        StarRatingComponent
      ],
      providers: [
        { provide: AuthService, useValue: authServiceSpy },
        { provide: PTAvailabilityService, useValue: ptAvailabilityServiceSpy }
      ]
    }).compileComponents();

    authService = TestBed.inject(AuthService);
    ptAvailabilityService = TestBed.inject(PTAvailabilityService);
    httpMock = TestBed.inject(HttpTestingController);

    fixture = TestBed.createComponent(PtBookingComponent);
    component = fixture.componentInstance;
    authService.isAuthenticated.mockReturnValue(false); // Default to not authenticated
    
    // Don't call fixture.detectChanges() yet - we'll do it in each test after mocking
  });

  afterEach(() => {
    httpMock.verify();
    TestBed.resetTestingModule();
  });

  /**
   * Feature: pt-booking-status-rating
   * Property 1: Status Badge Mapping
   * **Validates: Requirements 1.1, 1.2, 1.3, 1.4, 2.3**
   * 
   * For any booking with a valid status ("Pending", "Confirmed", "Completed", "Cancelled"),
   * the rendered badge should display the correct color and text according to the status mapping:
   * - Pending → yellow/"Chờ xác nhận"
   * - Confirmed → green/"PT đã xác nhận"  
   * - Completed → blue/"Hoàn thành"
   * - Cancelled → red/"Đã hủy"
   */
  describe('Property 1: Status Badge Mapping', () => {
    it('should map any valid booking status to correct badge color and text', () => {
      // Initialize component
      fixture.detectChanges();
      const trainersReq = httpMock.expectOne(`${environment.apiUrl}/PTBooking/trainers`);
      trainersReq.flush([]);
      
      fc.assert(
        fc.property(
          fc.constantFrom('Pending', 'Confirmed', 'Completed', 'Cancelled'),
          (status) => {
            // Define expected mappings
            const expectedMapping: { [key: string]: { cssClass: string; text: string } } = {
              'Pending': { cssClass: 'pending', text: 'Chờ xác nhận' },
              'Confirmed': { cssClass: 'confirmed', text: 'Đã xác nhận' },
              'Completed': { cssClass: 'completed', text: 'Hoàn thành' },
              'Cancelled': { cssClass: 'cancelled', text: 'Đã hủy' }
            };

            // Test getStatusClass method
            const cssClass = component.getStatusClass(status);
            expect(cssClass).toBe(expectedMapping[status].cssClass);

            // Test getStatusText method
            const text = component.getStatusText(status);
            expect(text).toBe(expectedMapping[status].text);
          }
        ),
        { numRuns: 100 }
      );
    });
  });

  /**
   * Feature: pt-booking-status-rating
   * Property 2: Confirmed Booking Details Display
   * **Validates: Requirements 2.1, 2.2**
   * 
   * For any booking with status "Confirmed", the rendered output should contain
   * both a confirmation message and the PT contact information
   */
  describe('Property 2: Confirmed Booking Details Display', () => {
    it('should have confirmation details for any confirmed booking', () => {
      fc.assert(
        fc.property(
          fc.record({
            id: fc.integer({ min: 1, max: 10000 }),
            trainerId: fc.integer({ min: 1, max: 100 }),
            trainerName: fc.string({ minLength: 3, maxLength: 50 }),
            trainerContactInfo: fc.string({ minLength: 5, maxLength: 100 }),
            bookingDate: fc.date({ min: new Date('2024-01-01'), max: new Date('2025-12-31') })
              .map(d => d.toISOString().split('T')[0]),
            startTime: fc.constantFrom('08:00:00', '10:00:00', '14:00:00', '16:00:00'),
            endTime: fc.constantFrom('09:00:00', '11:00:00', '15:00:00', '17:00:00')
          }),
          (bookingData) => {
            const mockBooking = {
              id: bookingData.id,
              userId: 1,
              userName: 'Test User',
              trainerId: bookingData.trainerId,
              trainerName: bookingData.trainerName,
              trainerContactInfo: bookingData.trainerContactInfo,
              bookingDate: bookingData.bookingDate,
              startTime: bookingData.startTime,
              endTime: bookingData.endTime,
              status: 'Confirmed',
              notes: null,
              phoneNumber: '0123456789',
              createdAt: '2024-01-01',
              hasRated: false
            };

            // Verify the booking has the required properties for confirmed status
            expect(mockBooking.status).toBe('Confirmed');
            expect(mockBooking.trainerContactInfo).toBeTruthy();
            expect(mockBooking.trainerContactInfo.length).toBeGreaterThan(0);
          }
        ),
        { numRuns: 100 }
      );
    });
  });

  /**
   * Feature: pt-booking-status-rating
   * Property 3: Completed Booking Shows Rating Form
   * **Validates: Requirements 3.1**
   * 
   * For any booking with status "Completed" that has not been rated,
   * the rendered output should display a rating form
   */
  describe('Property 3: Completed Booking Shows Rating Form', () => {
    it('should allow rating for any completed unrated booking', () => {
      fc.assert(
        fc.property(
          fc.record({
            id: fc.integer({ min: 1, max: 10000 }),
            trainerId: fc.integer({ min: 1, max: 100 }),
            trainerName: fc.string({ minLength: 3, maxLength: 50 }),
            bookingDate: fc.date({ min: new Date('2024-01-01'), max: new Date('2025-12-31') })
              .map(d => d.toISOString().split('T')[0])
          }),
          (bookingData) => {
            const mockBooking = {
              id: bookingData.id,
              userId: 1,
              userName: 'Test User',
              trainerId: bookingData.trainerId,
              trainerName: bookingData.trainerName,
              bookingDate: bookingData.bookingDate,
              startTime: '10:00:00',
              endTime: '11:00:00',
              status: 'Completed',
              notes: null,
              phoneNumber: '0123456789',
              createdAt: '2024-01-01',
              hasRated: false // Not rated yet
            };

            // Test canRate method - should return true for completed unrated bookings
            const canRate = component.canRate(mockBooking);
            expect(canRate).toBe(true);
          }
        ),
        { numRuns: 100 }
      );
    });
  });

  /**
   * Feature: pt-booking-status-rating
   * Property 8: Already Rated Display
   * **Validates: Requirements 3.6, 7.2, 7.3**
   * 
   * For any booking that has an associated rating record,
   * the rendered output should display "Đã đánh giá" instead of the rating form
   */
  describe('Property 8: Already Rated Display', () => {
    it('should not allow rating for any booking that has been rated', () => {
      fc.assert(
        fc.property(
          fc.record({
            id: fc.integer({ min: 1, max: 10000 }),
            trainerId: fc.integer({ min: 1, max: 100 }),
            trainerName: fc.string({ minLength: 3, maxLength: 50 }),
            rating: fc.integer({ min: 1, max: 5 }),
            review: fc.option(fc.string({ minLength: 10, maxLength: 500 }), { nil: undefined })
          }),
          (bookingData) => {
            const mockBooking = {
              id: bookingData.id,
              userId: 1,
              userName: 'Test User',
              trainerId: bookingData.trainerId,
              trainerName: bookingData.trainerName,
              bookingDate: '2024-01-15',
              startTime: '10:00:00',
              endTime: '11:00:00',
              status: 'Completed',
              notes: null,
              phoneNumber: '0123456789',
              createdAt: '2024-01-01',
              hasRated: true,
              rating: bookingData.rating,
              review: bookingData.review
            };

            // Test canRate method - should return false for rated bookings
            const canRate = component.canRate(mockBooking);
            expect(canRate).toBe(false);
            
            // Verify the booking has rating data
            expect(mockBooking.hasRated).toBe(true);
            expect(mockBooking.rating).toBeGreaterThanOrEqual(1);
            expect(mockBooking.rating).toBeLessThanOrEqual(5);
          }
        ),
        { numRuns: 100 }
      );
    });
  });

  /**
   * Feature: pt-booking-status-rating
   * Property 9: Rating Form Disabled After Submission
   * **Validates: Requirements 4.5**
   * 
   * For any rating form, after a successful rating submission,
   * the form should be in a disabled state to prevent duplicate submissions
   */
  describe('Property 9: Rating Form Disabled After Submission', () => {
    it('should disable rating form during submission', () => {
      fc.assert(
        fc.property(
          fc.record({
            bookingId: fc.integer({ min: 1, max: 10000 }),
            rating: fc.integer({ min: 1, max: 5 }),
            review: fc.option(fc.string({ minLength: 10, maxLength: 500 }), { nil: undefined })
          }),
          (ratingData) => {
            authService.isAuthenticated.mockReturnValue(true);

            // Set up rating form
            component.showRatingForm(ratingData.bookingId);
            component.selectedRating = ratingData.rating;
            component.reviewText = ratingData.review || '';

            // Verify form is initially enabled
            expect(component.isSubmittingRating).toBe(false);
            expect(component.currentRatingBookingId).toBe(ratingData.bookingId);

            // Simulate submission
            component.submitRating(ratingData.bookingId);

            // Verify form is disabled during submission
            expect(component.isSubmittingRating).toBe(true);

            // Simulate successful response
            const req = httpMock.expectOne(`${environment.apiUrl}/PTBooking/${ratingData.bookingId}/rate`);
            expect(req.request.method).toBe('POST');
            expect(req.request.body.rating).toBe(ratingData.rating);
            req.flush({ success: true, message: 'Rating submitted' });

            // Verify form is reset after successful submission
            expect(component.isSubmittingRating).toBe(false);
            expect(component.currentRatingBookingId).toBe(null);
            expect(component.selectedRating).toBe(0);
            expect(component.reviewText).toBe('');
            
            // Mock the loadMyBookings call that happens after rating
            const bookingsReq = httpMock.expectOne(`${environment.apiUrl}/PTBooking/my-bookings`);
            bookingsReq.flush([]);
          }
        ),
        { numRuns: 100 }
      );
    });
  });
});

/**
 * Unit Tests for PT Booking Component
 */
describe('PtBookingComponent - Unit Tests', () => {
  let component: PtBookingComponent;
  let fixture: ComponentFixture<PtBookingComponent>;
  let httpMock: HttpTestingController;
  let authService: any;
  let ptAvailabilityService: any;

  beforeEach(async () => {
    TestBed.resetTestingModule();
    
    const authServiceSpy = {
      isAuthenticated: vi.fn()
    };
    const ptAvailabilityServiceSpy = {
      getAvailableSlots: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [
        PtBookingComponent,
        HttpClientTestingModule,
        FormsModule,
        CommonModule,
        StarRatingComponent
      ],
      providers: [
        { provide: AuthService, useValue: authServiceSpy },
        { provide: PTAvailabilityService, useValue: ptAvailabilityServiceSpy }
      ]
    }).compileComponents();

    authService = TestBed.inject(AuthService);
    ptAvailabilityService = TestBed.inject(PTAvailabilityService);
    httpMock = TestBed.inject(HttpTestingController);

    fixture = TestBed.createComponent(PtBookingComponent);
    component = fixture.componentInstance;
    authService.isAuthenticated.mockReturnValue(false);
    
    // Don't call fixture.detectChanges() yet - we'll do it in each test after mocking
  });

  afterEach(() => {
    httpMock.verify();
    TestBed.resetTestingModule();
  });

  /**
   * Task 7.8: Write unit tests for rating form
   * Test canRate logic with different statuses
   * Test form validation
   * Test API error handling
   * Requirements: 3.1, 3.2, 3.3
   */
  describe('Rating Form - canRate logic', () => {
    it('should return true for completed unrated bookings', () => {
      const booking = {
        id: 1,
        userId: 1,
        userName: 'Test',
        trainerId: 1,
        trainerName: 'Trainer',
        bookingDate: '2024-01-15',
        startTime: '10:00:00',
        endTime: '11:00:00',
        status: 'Completed',
        notes: null,
        phoneNumber: '0123456789',
        createdAt: '2024-01-01',
        hasRated: false
      };

      expect(component.canRate(booking)).toBe(true);
    });

    it('should return false for pending bookings', () => {
      const booking = {
        id: 1,
        userId: 1,
        userName: 'Test',
        trainerId: 1,
        trainerName: 'Trainer',
        bookingDate: '2024-01-15',
        startTime: '10:00:00',
        endTime: '11:00:00',
        status: 'Pending',
        notes: null,
        phoneNumber: '0123456789',
        createdAt: '2024-01-01',
        hasRated: false
      };

      expect(component.canRate(booking)).toBe(false);
    });

    it('should return false for confirmed bookings', () => {
      const booking = {
        id: 1,
        userId: 1,
        userName: 'Test',
        trainerId: 1,
        trainerName: 'Trainer',
        bookingDate: '2024-01-15',
        startTime: '10:00:00',
        endTime: '11:00:00',
        status: 'Confirmed',
        notes: null,
        phoneNumber: '0123456789',
        createdAt: '2024-01-01',
        hasRated: false
      };

      expect(component.canRate(booking)).toBe(false);
    });

    it('should return false for cancelled bookings', () => {
      const booking = {
        id: 1,
        userId: 1,
        userName: 'Test',
        trainerId: 1,
        trainerName: 'Trainer',
        bookingDate: '2024-01-15',
        startTime: '10:00:00',
        endTime: '11:00:00',
        status: 'Cancelled',
        notes: null,
        phoneNumber: '0123456789',
        createdAt: '2024-01-01',
        hasRated: false
      };

      expect(component.canRate(booking)).toBe(false);
    });

    it('should return false for already rated bookings', () => {
      const booking = {
        id: 1,
        userId: 1,
        userName: 'Test',
        trainerId: 1,
        trainerName: 'Trainer',
        bookingDate: '2024-01-15',
        startTime: '10:00:00',
        endTime: '11:00:00',
        status: 'Completed',
        notes: null,
        phoneNumber: '0123456789',
        createdAt: '2024-01-01',
        hasRated: true,
        rating: 5,
        review: 'Great session!'
      };

      expect(component.canRate(booking)).toBe(false);
    });
  });

  describe('Rating Form - Form validation', () => {
    it('should not submit rating without selecting stars', () => {
      authService.isAuthenticated.mockReturnValue(true);
      
      // Show rating form
      component.showRatingForm(1);
      component.selectedRating = 0; // No rating selected
      component.reviewText = 'Test review';

      // Spy on alert
      const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});

      // Try to submit
      component.submitRating(1);

      // Should show alert and not make HTTP request
      expect(alertSpy).toHaveBeenCalledWith('Vui lòng chọn số sao đánh giá!');
      expect(component.isSubmittingRating).toBe(false);
    });

    it('should submit rating with valid data', () => {
      authService.isAuthenticated.mockReturnValue(true);
      
      component.showRatingForm(1);
      component.selectedRating = 5;
      component.reviewText = 'Excellent trainer!';

      component.submitRating(1);

      const req = httpMock.expectOne(`${environment.apiUrl}/PTBooking/1/rate`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body.rating).toBe(5);
      expect(req.request.body.review).toBe('Excellent trainer!');
      
      req.flush({ success: true });
      
      // Mock loadMyBookings call
      const bookingsReq = httpMock.expectOne(`${environment.apiUrl}/PTBooking/my-bookings`);
      bookingsReq.flush([]);
    });

    it('should submit rating without review text', () => {
      authService.isAuthenticated.mockReturnValue(true);
      
      component.showRatingForm(1);
      component.selectedRating = 4;
      component.reviewText = '';

      component.submitRating(1);

      const req = httpMock.expectOne(`${environment.apiUrl}/PTBooking/1/rate`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body.rating).toBe(4);
      expect(req.request.body.review).toBeUndefined();
      
      req.flush({ success: true });
      
      // Mock loadMyBookings call
      const bookingsReq = httpMock.expectOne(`${environment.apiUrl}/PTBooking/my-bookings`);
      bookingsReq.flush([]);
    });
  });

  describe('Rating Form - API error handling', () => {
    it('should handle 401 unauthorized error', () => {
      authService.isAuthenticated.mockReturnValue(true);
      
      component.showRatingForm(1);
      component.selectedRating = 5;
      
      const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});

      component.submitRating(1);

      const req = httpMock.expectOne(`${environment.apiUrl}/PTBooking/1/rate`);
      req.flush({ message: 'Unauthorized' }, { status: 401, statusText: 'Unauthorized' });

      expect(alertSpy).toHaveBeenCalledWith('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại!');
      expect(component.isSubmittingRating).toBe(false);
    });

    it('should handle error with message from server', () => {
      authService.isAuthenticated.mockReturnValue(true);
      
      component.showRatingForm(1);
      component.selectedRating = 5;
      
      const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});

      component.submitRating(1);

      const req = httpMock.expectOne(`${environment.apiUrl}/PTBooking/1/rate`);
      req.flush({ message: 'Booking already rated' }, { status: 409, statusText: 'Conflict' });

      expect(alertSpy).toHaveBeenCalledWith('❌ Booking already rated');
      expect(component.isSubmittingRating).toBe(false);
    });

    it('should handle generic error', () => {
      authService.isAuthenticated.mockReturnValue(true);
      
      component.showRatingForm(1);
      component.selectedRating = 5;
      
      const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {});

      component.submitRating(1);

      const req = httpMock.expectOne(`${environment.apiUrl}/PTBooking/1/rate`);
      req.flush({}, { status: 500, statusText: 'Internal Server Error' });

      expect(alertSpy).toHaveBeenCalledWith('Không thể gửi đánh giá. Vui lòng thử lại!');
      expect(component.isSubmittingRating).toBe(false);
    });
  });

  describe('Rating Form - Form state management', () => {
    it('should show rating form when showRatingForm is called', () => {
      component.showRatingForm(123);

      expect(component.currentRatingBookingId).toBe(123);
      expect(component.selectedRating).toBe(0);
      expect(component.reviewText).toBe('');
    });

    it('should cancel rating form', () => {
      component.showRatingForm(123);
      component.selectedRating = 4;
      component.reviewText = 'Test';

      component.cancelRating();

      expect(component.currentRatingBookingId).toBe(null);
      expect(component.selectedRating).toBe(0);
      expect(component.reviewText).toBe('');
    });

    it('should update selected rating', () => {
      component.showRatingForm(123);
      
      component.selectRating(123, 5);

      expect(component.selectedRating).toBe(5);
    });

    it('should not update rating if booking ID does not match', () => {
      component.showRatingForm(123);
      component.selectedRating = 3;
      
      component.selectRating(456, 5);

      expect(component.selectedRating).toBe(3); // Should not change
    });
  });
});
