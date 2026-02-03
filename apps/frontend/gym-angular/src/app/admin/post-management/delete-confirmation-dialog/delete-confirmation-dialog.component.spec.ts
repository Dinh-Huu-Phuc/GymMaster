import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DeleteConfirmationDialogComponent } from './delete-confirmation-dialog.component';
import { describe, it, expect, beforeEach, vi } from 'vitest';

describe('DeleteConfirmationDialogComponent', () => {
  let component: DeleteConfirmationDialogComponent;
  let fixture: ComponentFixture<DeleteConfirmationDialogComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [DeleteConfirmationDialogComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(DeleteConfirmationDialogComponent);
    component = fixture.componentInstance;
    // Don't call detectChanges here to avoid initial change detection
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display post title from data input', () => {
    const testTitle = 'Test Post Title';
    component.data = { postTitle: testTitle };
    component.isOpen = true;
    
    // First detectChanges call after setting properties
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const postTitleElement = compiled.querySelector('.post-title');
    expect(postTitleElement?.textContent).toContain(testTitle);
  });

  it('should emit false when cancel button is clicked', () => {
    return new Promise<void>((resolve) => {
      component.result.subscribe((result: boolean) => {
        expect(result).toBe(false);
        resolve();
      });

      component.onCancel();
    });
  });

  it('should emit true when confirm button is clicked', () => {
    return new Promise<void>((resolve) => {
      component.result.subscribe((result: boolean) => {
        expect(result).toBe(true);
        resolve();
      });

      component.onConfirm();
    });
  });

  it('should emit false when overlay is clicked', () => {
    return new Promise<void>((resolve) => {
      component.result.subscribe((result: boolean) => {
        expect(result).toBe(false);
        resolve();
      });

      component.onOverlayClick();
    });
  });

  it('should not close dialog when dialog content is clicked', () => {
    const event = new Event('click');
    const stopPropagationSpy = vi.spyOn(event, 'stopPropagation');
    
    component.onDialogClick(event);
    
    expect(stopPropagationSpy).toHaveBeenCalled();
  });

  it('should display warning message about permanent deletion', () => {
    component.isOpen = true;
    
    // First detectChanges call after setting properties
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const warningElement = compiled.querySelector('.warning-message');
    expect(warningElement?.textContent).toContain('không thể hoàn tác');
  });

  it('should not render dialog when isOpen is false', () => {
    component.isOpen = false;
    
    // First detectChanges call after setting properties
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const dialogOverlay = compiled.querySelector('.dialog-overlay');
    expect(dialogOverlay).toBeNull();
  });

  it('should render dialog when isOpen is true', () => {
    component.isOpen = true;
    
    // First detectChanges call after setting properties
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const dialogOverlay = compiled.querySelector('.dialog-overlay');
    expect(dialogOverlay).toBeTruthy();
  });
});
