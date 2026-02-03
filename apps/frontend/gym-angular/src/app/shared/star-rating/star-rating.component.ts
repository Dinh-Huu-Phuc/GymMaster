import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-star-rating',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './star-rating.component.html',
  styleUrl: './star-rating.component.css'
})
export class StarRatingComponent {
  @Input() rating: number = 0;
  @Input() readonly: boolean = false;
  @Output() ratingChange = new EventEmitter<number>();

  hoveredRating: number = 0;
  stars: number[] = [1, 2, 3, 4, 5];

  /**
   * Handle star click event
   * Only emit rating change if not in readonly mode
   */
  onStarClick(star: number): void {
    if (!this.readonly) {
      this.rating = star;
      this.ratingChange.emit(star);
    }
  }

  /**
   * Handle star hover event
   * Show preview of rating selection
   */
  onStarHover(star: number): void {
    if (!this.readonly) {
      this.hoveredRating = star;
    }
  }

  /**
   * Handle mouse leave event
   * Reset hover state
   */
  onStarLeave(): void {
    this.hoveredRating = 0;
  }

  /**
   * Determine if a star should be filled
   * Uses hovered rating if hovering, otherwise uses actual rating
   */
  isStarFilled(star: number): boolean {
    const displayRating = this.hoveredRating > 0 ? this.hoveredRating : this.rating;
    return star <= displayRating;
  }

  /**
   * Get the appropriate CSS class for interactive/readonly mode
   */
  getStarClass(): string {
    return this.readonly ? 'star readonly' : 'star interactive';
  }
}
