# Delete Confirmation Dialog Component

A Material Design styled confirmation dialog component for confirming post deletion actions.

## Features

- Material Design styling with smooth animations
- Displays post title for verification
- Clear warning message about permanent deletion
- Cancel and Confirm buttons
- Returns boolean result (true for confirm, false for cancel)
- Responsive design for mobile devices
- Accessible keyboard navigation

## Usage

### Import the Component

```typescript
import { DeleteConfirmationDialogComponent, DeleteConfirmationData } from './admin/post-management/delete-confirmation-dialog';
```

### Add to Component Template

```html
<app-delete-confirmation-dialog
  [data]="dialogData"
  [isOpen]="showDialog"
  (result)="onDialogResult($event)">
</app-delete-confirmation-dialog>
```

### Component Class Example

```typescript
export class PostManagementComponent {
  showDialog = false;
  dialogData: DeleteConfirmationData = { postTitle: '' };

  confirmDelete(post: Post): void {
    this.dialogData = { postTitle: post.title };
    this.showDialog = true;
  }

  onDialogResult(confirmed: boolean): void {
    this.showDialog = false;
    
    if (confirmed) {
      // User confirmed deletion
      this.deletePost();
    } else {
      // User cancelled
      console.log('Deletion cancelled');
    }
  }

  deletePost(): void {
    // Implement deletion logic
  }
}
```

## API

### Inputs

- `data: DeleteConfirmationData` - Object containing the post title to display
  - `postTitle: string` - The title of the post to be deleted
- `isOpen: boolean` - Controls dialog visibility

### Outputs

- `result: EventEmitter<boolean>` - Emits `true` when user confirms, `false` when user cancels

## Styling

The component uses Material Design principles with:
- Elevation shadows for depth
- Smooth fade-in and slide-in animations
- Color-coded buttons (red for destructive action)
- Responsive layout for mobile devices
- Proper focus states for accessibility

## Requirements Validation

This component validates the following requirements:
- **Requirement 3.1**: Displays confirmation dialog when delete is clicked
- **Requirement 6.1**: Shows post title for verification
- **Requirement 6.2**: Provides cancel button that closes dialog without deletion
- **Requirement 6.4**: Clearly indicates deletion is permanent and cannot be undone
