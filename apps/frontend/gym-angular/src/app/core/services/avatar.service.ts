import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root'
})
export class AvatarService {
  
  // Màu sắc cho avatar placeholder
  colors = [ // Public để dùng trong component
    { id: 0, name: 'Purple', bg: 'linear-gradient(135deg, #667eea 0%, #764ba2 100%)', text: '#fff' },
    { id: 1, name: 'Pink', bg: 'linear-gradient(135deg, #f093fb 0%, #f5576c 100%)', text: '#fff' },
    { id: 2, name: 'Blue', bg: 'linear-gradient(135deg, #4facfe 0%, #00f2fe 100%)', text: '#000' },
    { id: 3, name: 'Green', bg: 'linear-gradient(135deg, #43e97b 0%, #38f9d7 100%)', text: '#000' },
    { id: 4, name: 'Orange', bg: 'linear-gradient(135deg, #fa709a 0%, #fee140 100%)', text: '#000' },
    { id: 5, name: 'Teal', bg: 'linear-gradient(135deg, #30cfd0 0%, #330867 100%)', text: '#fff' },
    { id: 6, name: 'Pastel', bg: 'linear-gradient(135deg, #a8edea 0%, #fed6e3 100%)', text: '#000' },
    { id: 7, name: 'Rose', bg: 'linear-gradient(135deg, #ff9a9e 0%, #fecfef 100%)', text: '#000' },
    { id: 8, name: 'Peach', bg: 'linear-gradient(135deg, #ffecd2 0%, #fcb69f 100%)', text: '#000' },
    { id: 9, name: 'Neon', bg: 'linear-gradient(135deg, #ccff00 0%, #00f0ff 100%)', text: '#000' },
  ];

  private STORAGE_KEY = 'user_avatar_color';
  private AVATAR_IMAGE_KEY = 'user_avatar_image';

  /**
   * Lưu ảnh avatar (base64) vào localStorage
   */
  saveAvatarImage(imageBase64: string, userId?: string | number): void {
    const key = userId ? `${this.AVATAR_IMAGE_KEY}_${userId}` : this.AVATAR_IMAGE_KEY;
    localStorage.setItem(key, imageBase64);
  }

  /**
   * Lấy ảnh avatar từ localStorage
   */
  getAvatarImage(userId?: string | number): string | null {
    const key = userId ? `${this.AVATAR_IMAGE_KEY}_${userId}` : this.AVATAR_IMAGE_KEY;
    return localStorage.getItem(key);
  }

  /**
   * Xóa ảnh avatar
   */
  removeAvatarImage(userId?: string | number): void {
    const key = userId ? `${this.AVATAR_IMAGE_KEY}_${userId}` : this.AVATAR_IMAGE_KEY;
    localStorage.removeItem(key);
  }

  /**
   * Kiểm tra xem user có ảnh avatar thật không
   */
  hasAvatarImage(userId?: string | number): boolean {
    return this.getAvatarImage(userId) !== null;
  }

  /**
   * Lấy chữ cái đầu tiên từ tên
   */
  getInitials(name: string): string {
    if (!name) return '?';
    
    const parts = name.trim().split(' ');
    if (parts.length === 1) {
      return parts[0].charAt(0).toUpperCase();
    }
    
    // Lấy chữ cái đầu của tên và họ
    return (parts[0].charAt(0) + parts[parts.length - 1].charAt(0)).toUpperCase();
  }

  /**
   * Lấy màu đã chọn từ localStorage hoặc màu mặc định
   */
  getSelectedColorIndex(userId?: string | number): number {
    const key = userId ? `${this.STORAGE_KEY}_${userId}` : this.STORAGE_KEY;
    const saved = localStorage.getItem(key);
    if (saved !== null) {
      return parseInt(saved, 10);
    }
    return 0; // Default: Purple
  }

  /**
   * Lưu màu đã chọn vào localStorage
   */
  saveSelectedColor(colorIndex: number, userId?: string | number): void {
    const key = userId ? `${this.STORAGE_KEY}_${userId}` : this.STORAGE_KEY;
    localStorage.setItem(key, colorIndex.toString());
  }

  /**
   * Lấy màu dựa trên tên (consistent - cùng tên luôn cùng màu)
   * Nếu user đã chọn màu thì dùng màu đã chọn
   */
  getColorForName(name: string, userId?: string | number): { bg: string; text: string } {
    if (!name) return this.colors[0];
    
    // Kiểm tra xem user đã chọn màu chưa
    const selectedIndex = this.getSelectedColorIndex(userId);
    if (selectedIndex >= 0 && selectedIndex < this.colors.length) {
      return this.colors[selectedIndex];
    }
    
    // Nếu chưa chọn, dùng hash tên để lấy màu
    let hash = 0;
    for (let i = 0; i < name.length; i++) {
      hash = name.charCodeAt(i) + ((hash << 5) - hash);
    }
    
    const index = Math.abs(hash) % this.colors.length;
    return this.colors[index];
  }

  /**
   * Generate avatar data URL (base64 image)
   * Có thể dùng để hiển thị như ảnh thật
   */
  generateAvatarDataUrl(name: string, size: number = 150, userId?: string | number): string {
    const canvas = document.createElement('canvas');
    canvas.width = size;
    canvas.height = size;
    const ctx = canvas.getContext('2d');
    
    if (!ctx) return '';
    
    const initials = this.getInitials(name);
    const color = this.getColorForName(name, userId);
    
    // Vẽ background gradient
    const gradient = ctx.createLinearGradient(0, 0, size, size);
    // Parse gradient colors từ string
    if (color.bg.includes('gradient')) {
      // Simplified - dùng màu solid thay vì gradient cho canvas
      ctx.fillStyle = '#667eea'; // Default color
    } else {
      ctx.fillStyle = color.bg;
    }
    
    ctx.fillRect(0, 0, size, size);
    
    // Vẽ chữ
    ctx.fillStyle = color.text;
    ctx.font = `bold ${size * 0.4}px Arial, sans-serif`;
    ctx.textAlign = 'center';
    ctx.textBaseline = 'middle';
    ctx.fillText(initials, size / 2, size / 2);
    
    return canvas.toDataURL('image/png');
  }

  /**
   * Generate avatar style object cho Angular
   */
  getAvatarStyle(name: string, userId?: string | number): { [key: string]: string } {
    const color = this.getColorForName(name, userId);
    return {
      'background': color.bg,
      'color': color.text
    };
  }

  /**
   * Get full avatar URL from relative path
   * Converts backend relative paths to full URLs
   */
  getAvatarUrl(avatarUrl: string): string {
    if (!avatarUrl) return '';
    
    // If already a full URL, return as is
    if (avatarUrl.startsWith('http://') || avatarUrl.startsWith('https://')) {
      return avatarUrl;
    }
    
    // If relative path, prepend API base URL
    const path = avatarUrl.startsWith('/') ? avatarUrl : '/' + avatarUrl;
    return `http://localhost:5171${path}`;
  }
}
