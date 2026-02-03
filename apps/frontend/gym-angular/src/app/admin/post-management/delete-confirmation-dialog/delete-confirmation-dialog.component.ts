import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';

export interface DeleteConfirmationData {
  postTitle: string;
}

@Component({
  selector: 'app-delete-confirmation-dialog',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './delete-confirmation-dialog.component.html',
  styleUrls: ['./delete-confirmation-dialog.component.css']
})
export class DeleteConfirmationDialogComponent {
  @Input() data: DeleteConfirmationData = { postTitle: '' };
  @Input() isOpen: boolean = false;
  @Output() result = new EventEmitter<boolean>();

  onCancel(): void {
    this.result.emit(false);
  }

  onConfirm(): void {
    this.result.emit(true);
  }

  onOverlayClick(): void {
    this.onCancel();
  }

  onDialogClick(event: Event): void {
    event.stopPropagation();
  }
}
