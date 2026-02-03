# StarRatingComponent

A reusable Angular standalone component for displaying and selecting star ratings.

## Features

- **Standalone Component**: Can be imported directly without module dependencies
- **Interactive Mode**: Clickable stars with hover preview
- **Readonly Mode**: Display-only mode for showing existing ratings
- **Accessibility**: Proper ARIA labels and keyboard navigation support
- **Responsive**: Works on all screen sizes

## Usage

### Import the Component

```typescript
import { StarRatingComponent } from './shared/star-rating';
```

### Basic Usage (Interactive)

```html
<app-star-rating
  [rating]="currentRating"
  [readonly]="false"
  (ratingChange)="onRatingChange($event)">
</app-star-rating>
```

```typescript
currentRating = 0;

onRatingChange(rating: number): void {
  this.currentRating = rating;
  console.log('New rating:', rating);
}
```

### Readonly Mode

```html
<app-star-rating
  [rating]="3.5"
  [readonly]="true">
</app-star-rating>
```

## API

### Inputs

| Input | Type | Default | Description |
|-------|------|---------|-------------|
| `rating` | `number` | `0` | Current rating value (0-5) |
| `readonly` | `boolean` | `false` | Whether the component is interactive or display-only |

### Outputs

| Output | Type | Description |
|--------|------|-------------|
| `ratingChange` | `EventEmitter<number>` | Emits when a star is clicked (only in interactive mode) |

## Styling

The component uses the following CSS classes:

- `.star-rating-container`: Container for all stars
- `.star`: Individual star element
- `.star.interactive`: Star in interactive mode
- `.star.readonly`: Star in readonly mode
- `.star.filled`: Filled star (★)

You can override these styles in your component's CSS if needed.

## Examples

### Rating Form

```html
<div class="rating-form">
  <label>Rate this service:</label>
  <app-star-rating
    [rating]="userRating"
    [readonly]="false"
    (ratingChange)="userRating = $event">
  </app-star-rating>
  <p>You rated: {{ userRating }} stars</p>
</div>
```

### Display Average Rating

```html
<div class="trainer-card">
  <h3>{{ trainerName }}</h3>
  <app-star-rating
    [rating]="averageRating"
    [readonly]="true">
  </app-star-rating>
  <span>({{ totalRatings }} reviews)</span>
</div>
```

## Testing

The component includes comprehensive unit tests covering:

- Star rendering (5 stars)
- Interactive mode functionality
- Readonly mode behavior
- Hover effects
- Click handlers
- Event emission
- Accessibility features
- Edge cases

Run tests with:

```bash
npm test
```

## Accessibility

The component follows accessibility best practices:

- **ARIA Labels**: Each star has a descriptive `aria-label`
- **Role Attributes**: `role="button"` for interactive stars, `role="img"` for readonly
- **Keyboard Navigation**: Interactive stars are focusable with `tabindex="0"`
- **Visual Feedback**: Clear hover and focus states

## Browser Support

Works in all modern browsers that support Angular 21+.

## License

Part of the GymMaster application.
