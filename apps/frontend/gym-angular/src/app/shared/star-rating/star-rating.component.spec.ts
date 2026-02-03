import { ComponentFixture, TestBed } from '@angular/core/testing';
import { StarRatingComponent } from './star-rating.component';
import { DebugElement } from '@angular/core';
import { By } from '@angular/platform-browser';
import { vi } from 'vitest';

describe('StarRatingComponent', () => {
  let component: StarRatingComponent;
  let fixture: ComponentFixture<StarRatingComponent>;
  let compiled: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StarRatingComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(StarRatingComponent);
    component = fixture.componentInstance;
    compiled = fixture.nativeElement as HTMLElement;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  describe('Star Rendering', () => {
    it('should render 5 stars', () => {
      const stars = compiled.querySelectorAll('.star');
      expect(stars.length).toBe(5);
    });

    it('should display empty stars when rating is 0', () => {
      // Create new component instance with rating 0
      component.rating = 0;
      fixture.detectChanges();
      
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.textContent?.trim()).toBe('☆');
      });
    });

    it('should display filled stars based on rating', async () => {
      // Set rating before first change detection
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.rating = 3;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const stars = compiled.querySelectorAll('.star');
      expect(stars[0].textContent?.trim()).toBe('★');
      expect(stars[1].textContent?.trim()).toBe('★');
      expect(stars[2].textContent?.trim()).toBe('★');
      expect(stars[3].textContent?.trim()).toBe('☆');
      expect(stars[4].textContent?.trim()).toBe('☆');
    });

    it('should display all filled stars when rating is 5', async () => {
      // Set rating before first change detection
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.rating = 5;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.textContent?.trim()).toBe('★');
      });
    });
  });

  describe('Interactive Mode', () => {
    beforeEach(async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.readonly = false;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
    });

    it('should have interactive class when not readonly', () => {
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.classList.contains('interactive')).toBe(true);
      });
    });

    it('should emit ratingChange event when star is clicked', () => {
      const emitSpy = vi.spyOn(component.ratingChange, 'emit');
      
      const stars = compiled.querySelectorAll('.star');
      (stars[2] as HTMLElement).click();
      
      expect(emitSpy).toHaveBeenCalledWith(3);
    });

    it('should update rating when star is clicked', () => {
      const stars = compiled.querySelectorAll('.star');
      (stars[3] as HTMLElement).click();
      
      expect(component.rating).toBe(4);
    });

    it('should show hover preview when hovering over stars', async () => {
      const stars = compiled.querySelectorAll('.star');
      const thirdStar = stars[2] as HTMLElement;
      
      // Trigger hover
      thirdStar.dispatchEvent(new MouseEvent('mouseenter'));
      await fixture.whenStable();
      
      expect(component.hoveredRating).toBe(3);
    });

    it('should reset hover state when mouse leaves', async () => {
      component.hoveredRating = 4;
      
      const container = compiled.querySelector('.star-rating-container') as HTMLElement;
      container.dispatchEvent(new MouseEvent('mouseleave'));
      await fixture.whenStable();
      
      expect(component.hoveredRating).toBe(0);
    });

    it('should display hovered rating preview', async () => {
      // Create fresh component with initial rating
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.readonly = false;
      component.rating = 2;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      // Simulate hover by triggering the actual hover event
      const stars = compiled.querySelectorAll('.star');
      const fourthStar = stars[3] as HTMLElement;
      fourthStar.dispatchEvent(new MouseEvent('mouseenter'));
      fixture.detectChanges();
      await fixture.whenStable();
      
      // Should show 4 filled stars based on hover
      expect(stars[0].textContent?.trim()).toBe('★');
      expect(stars[1].textContent?.trim()).toBe('★');
      expect(stars[2].textContent?.trim()).toBe('★');
      expect(stars[3].textContent?.trim()).toBe('★');
      expect(stars[4].textContent?.trim()).toBe('☆');
    });
  });

  describe('Readonly Mode', () => {
    beforeEach(async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.readonly = true;
      component.rating = 3;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
    });

    it('should have readonly class when readonly is true', () => {
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.classList.contains('readonly')).toBe(true);
      });
    });

    it('should not emit ratingChange event when star is clicked in readonly mode', () => {
      const emitSpy = vi.spyOn(component.ratingChange, 'emit');
      
      const stars = compiled.querySelectorAll('.star');
      (stars[4] as HTMLElement).click();
      
      expect(emitSpy).not.toHaveBeenCalled();
    });

    it('should not update rating when star is clicked in readonly mode', () => {
      const initialRating = component.rating;
      
      const stars = compiled.querySelectorAll('.star');
      (stars[4] as HTMLElement).click();
      
      expect(component.rating).toBe(initialRating);
    });

    it('should not show hover preview in readonly mode', async () => {
      const stars = compiled.querySelectorAll('.star');
      const fourthStar = stars[3] as HTMLElement;
      
      fourthStar.dispatchEvent(new MouseEvent('mouseenter'));
      await fixture.whenStable();
      
      expect(component.hoveredRating).toBe(0);
    });

    it('should display current rating without interaction', () => {
      const stars = compiled.querySelectorAll('.star');
      expect(stars[0].textContent?.trim()).toBe('★');
      expect(stars[1].textContent?.trim()).toBe('★');
      expect(stars[2].textContent?.trim()).toBe('★');
      expect(stars[3].textContent?.trim()).toBe('☆');
      expect(stars[4].textContent?.trim()).toBe('☆');
    });
  });

  describe('Edge Cases', () => {
    it('should handle rating of 0', async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.rating = 0;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const filledStars = Array.from(compiled.querySelectorAll('.star'))
        .filter(star => star.textContent?.trim() === '★');
      expect(filledStars.length).toBe(0);
    });

    it('should handle rating of 5', async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.rating = 5;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const filledStars = Array.from(compiled.querySelectorAll('.star'))
        .filter(star => star.textContent?.trim() === '★');
      expect(filledStars.length).toBe(5);
    });

    it('should handle fractional ratings by rounding down', async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.rating = 3.7;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const filledStars = Array.from(compiled.querySelectorAll('.star'))
        .filter(star => star.textContent?.trim() === '★');
      expect(filledStars.length).toBe(3);
    });
  });

  describe('Accessibility', () => {
    it('should have role="button" for interactive stars', async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.readonly = false;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.getAttribute('role')).toBe('button');
      });
    });

    it('should have role="img" for readonly stars', async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.readonly = true;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.getAttribute('role')).toBe('img');
      });
    });

    it('should have aria-label for each star', () => {
      const stars = compiled.querySelectorAll('.star');
      stars.forEach((star, index) => {
        expect(star.getAttribute('aria-label')).toBe(`Rate ${index + 1} stars`);
      });
    });

    it('should have tabindex=0 for interactive stars', async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.readonly = false;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.getAttribute('tabindex')).toBe('0');
      });
    });

    it('should have tabindex=-1 for readonly stars', async () => {
      fixture = TestBed.createComponent(StarRatingComponent);
      component = fixture.componentInstance;
      component.readonly = true;
      fixture.detectChanges();
      await fixture.whenStable();
      compiled = fixture.nativeElement as HTMLElement;
      
      const stars = compiled.querySelectorAll('.star');
      stars.forEach(star => {
        expect(star.getAttribute('tabindex')).toBe('-1');
      });
    });
  });
});
