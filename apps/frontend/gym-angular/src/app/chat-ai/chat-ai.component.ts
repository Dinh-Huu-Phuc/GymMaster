import { Component, OnInit, ViewChild, ElementRef, AfterViewChecked, AfterViewInit, OnDestroy, ChangeDetectorRef, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { MarkdownModule } from 'ngx-markdown';
import { ChatService, Product } from '../core/services/chat.service';
import { animate } from 'animejs';

interface Message {
  type: 'user' | 'bot';
  text: string;
  timestamp: Date;
  recommendedProducts?: Product[];
}

// Bot state types
type BotState = 'idle' | 'listening' | 'thinking' | 'speaking' | 'typing';

@Component({
  selector: 'app-chat-ai',
  standalone: true,
  imports: [CommonModule, FormsModule, MarkdownModule, RouterModule],
  templateUrl: './chat-ai.component.html',
  styleUrls: ['./chat-ai.component.css']
})
export class ChatAIComponent implements OnInit, AfterViewChecked, AfterViewInit, OnDestroy {
  @ViewChild('chatContainer') private chatContainer!: ElementRef;
  @ViewChild('avatarBot') private avatarBot!: ElementRef;
  @ViewChild('headerContainer') private headerContainer!: ElementRef;
  
  messages: Message[] = [];
  messageInput: string = '';
  isLoading: boolean = false;
  sessionId: string = '';
  isLoggedIn: boolean = false;
  
  // Bot state management
  currentBotState: BotState = 'idle';
  
  // Animation instances
  private animations: { [key: string]: any } = {};
  private isReducedMotion: boolean = false;
  
  // Parallax
  private parallaxEnabled: boolean = true;
  private boundParallaxHandler: ((e: MouseEvent) => void) | null = null;
  
  // Sample questions
  sampleQuestions = [
    'Tập gym có giúp giảm cân không?',
    'Nên ăn gì trước khi tập?',
    'Làm sao để tăng cơ bắp?',
    'Tôi muốn mua protein whey',
  ];

  private shouldScrollToBottom = false;

  constructor(
    private chatService: ChatService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {
    // Check for reduced motion preference
    this.isReducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    
    // Disable parallax on mobile
    this.parallaxEnabled = window.innerWidth >= 768 && !this.isReducedMotion;
  }

  ngOnInit() {
    // Check if user is logged in
    const token = localStorage.getItem('gym_token');
    this.isLoggedIn = !!token;

    if (!this.isLoggedIn) {
      // Redirect to login if not logged in
      this.router.navigate(['/login']);
      return;
    }

    // Generate session ID
    this.sessionId = this.generateSessionId();

    // Add welcome message
    this.messages.push({
      type: 'bot',
      text: 'Xin chào! Tớ là trợ lý ảo của phòng gym. Tớ có thể giúp bạn về các vấn đề liên quan đến tập luyện, dinh dưỡng, và dịch vụ phòng gym. Bạn cũng có thể hỏi tớ về các sản phẩm bổ sung thể thao nhé! 💪',
      timestamp: new Date()
    });
    
    // Set initial state
    this.setBotState('idle');
  }

  ngAfterViewInit() {
    this.initAnimations();
    this.setupParallax();
  }

  ngAfterViewChecked() {
    if (this.shouldScrollToBottom) {
      this.scrollToBottom();
      this.shouldScrollToBottom = false;
    }
  }

  ngOnDestroy() {
    this.stopAllAnimations();
    this.cleanupParallax();
  }

  // ============================================
  // STATE MANAGEMENT
  // ============================================
  
  setBotState(state: BotState): void {
    if (this.currentBotState === state) return;
    
    console.log(`🤖 Bot state: ${this.currentBotState} → ${state}`);
    this.currentBotState = state;
    
    // Stop all current animations
    this.stopAllAnimations();
    
    // Play new state animation
    if (!this.isReducedMotion) {
      switch (state) {
        case 'idle':
          this.playIdleAnimation();
          break;
        case 'listening':
          this.playListeningAnimation();
          break;
        case 'thinking':
          this.playThinkingAnimation();
          break;
        case 'speaking':
          this.playSpeakingAnimation();
          break;
        case 'typing':
          this.playTypingAnimation();
          break;
      }
    } else {
      // Reduced motion: simple one-shot animations
      this.playReducedMotionTransition(state);
    }
  }

  // ============================================
  // ANIMATION INITIALIZATION
  // ============================================
  
  private initAnimations(): void {
    if (!this.avatarBot?.nativeElement) return;
    
    // Start with idle state
    this.playIdleAnimation();
  }

  // ============================================
  // STATE ANIMATIONS
  // ============================================
  
  private playIdleAnimation(): void {
    const avatar = this.avatarBot?.nativeElement;
    if (!avatar) return;
    
    // Subtle float
    this.animations['idle-float'] = animate(avatar, {
      translateY: [-4, 4],
      rotate: [-2, 2],
      scale: [0.98, 1.02],
      duration: 4000,
      easing: 'easeInOutSine',
      loop: true,
      direction: 'alternate'
    });
    
    // Gentle glow
    this.animations['idle-glow'] = animate(avatar, {
      boxShadow: [
        '0 4px 12px rgba(204, 255, 0, 0.3)',
        '0 6px 20px rgba(204, 255, 0, 0.5)',
        '0 4px 12px rgba(204, 255, 0, 0.3)'
      ],
      duration: 3000,
      easing: 'easeInOutQuad',
      loop: true
    });
  }

  private playListeningAnimation(): void {
    const avatar = this.avatarBot?.nativeElement;
    if (!avatar) return;
    
    // Faster pulse
    this.animations['listening-pulse'] = animate(avatar, {
      scale: [1, 1.08, 1],
      duration: 1200,
      easing: 'easeInOutQuad',
      loop: true
    });
    
    // Strong glow
    this.animations['listening-glow'] = animate(avatar, {
      boxShadow: [
        '0 4px 16px rgba(204, 255, 0, 0.5)',
        '0 8px 32px rgba(204, 255, 0, 0.9), 0 0 48px rgba(204, 255, 0, 0.6)',
        '0 4px 16px rgba(204, 255, 0, 0.5)'
      ],
      duration: 800,
      easing: 'easeInOutQuad',
      loop: true
    });
    
    // Ring pulse (handled by CSS class)
    avatar.classList.add('state-listening');
  }

  private playThinkingAnimation(): void {
    const avatar = this.avatarBot?.nativeElement;
    if (!avatar) return;
    
    // Rotate thinking
    this.animations['thinking-rotate'] = animate(avatar, {
      rotate: [-5, 5, -5],
      duration: 2000,
      easing: 'easeInOutSine',
      loop: true
    });
    
    // Pulsing glow
    this.animations['thinking-glow'] = animate(avatar, {
      boxShadow: [
        '0 4px 16px rgba(204, 255, 0, 0.4)',
        '0 6px 24px rgba(204, 255, 0, 0.7)',
        '0 4px 16px rgba(204, 255, 0, 0.4)'
      ],
      duration: 1500,
      easing: 'easeInOutQuad',
      loop: true
    });
    
    // Add thinking class for scanline
    avatar.classList.add('state-thinking');
  }

  private playSpeakingAnimation(): void {
    const avatar = this.avatarBot?.nativeElement;
    if (!avatar) return;
    
    // Beat pulse (simulating speech rhythm)
    this.animations['speaking-beat'] = animate(avatar, {
      scale: [1, 1.12, 1, 1.06, 1],
      duration: 1000,
      easing: 'easeInOutQuad',
      loop: true
    });
    
    // Intense glow with rhythm
    this.animations['speaking-glow'] = animate(avatar, {
      boxShadow: [
        '0 6px 20px rgba(204, 255, 0, 0.6)',
        '0 10px 40px rgba(204, 255, 0, 1), 0 0 60px rgba(204, 255, 0, 0.7)',
        '0 6px 20px rgba(204, 255, 0, 0.6)',
        '0 8px 30px rgba(204, 255, 0, 0.8)',
        '0 6px 20px rgba(204, 255, 0, 0.6)'
      ],
      duration: 1000,
      easing: 'easeInOutQuad',
      loop: true
    });
    
    avatar.classList.add('state-speaking');
  }

  private playTypingAnimation(): void {
    const avatar = this.avatarBot?.nativeElement;
    if (!avatar) return;
    
    // Quick bounce
    this.animations['typing-bounce'] = animate(avatar, {
      translateY: [-3, 0, -3],
      duration: 600,
      easing: 'easeInOutQuad',
      loop: true
    });
    
    // Medium glow
    this.animations['typing-glow'] = animate(avatar, {
      boxShadow: [
        '0 4px 16px rgba(204, 255, 0, 0.5)',
        '0 6px 24px rgba(204, 255, 0, 0.7)',
        '0 4px 16px rgba(204, 255, 0, 0.5)'
      ],
      duration: 1000,
      easing: 'easeInOutQuad',
      loop: true
    });
    
    avatar.classList.add('state-typing');
  }

  private playReducedMotionTransition(state: BotState): void {
    const avatar = this.avatarBot?.nativeElement;
    if (!avatar) return;
    
    // Simple one-shot fade/scale
    animate(avatar, {
      scale: [0.95, 1],
      opacity: [0.7, 1],
      duration: 300,
      easing: 'easeOutQuad'
    });
  }

  // ============================================
  // ANIMATION CONTROL
  // ============================================
  
  private stopAllAnimations(): void {
    // Stop all anime instances
    Object.values(this.animations).forEach(anim => {
      if (anim) anim.pause();
    });
    this.animations = {};
    
    // Remove state classes
    const avatar = this.avatarBot?.nativeElement;
    if (avatar) {
      avatar.classList.remove('state-listening', 'state-thinking', 'state-speaking', 'state-typing');
    }
  }

  // ============================================
  // PARALLAX EFFECT
  // ============================================
  
  private setupParallax(): void {
    if (!this.parallaxEnabled || !this.headerContainer?.nativeElement) return;
    
    const header = this.headerContainer.nativeElement;
    const avatar = this.avatarBot?.nativeElement;
    
    if (!avatar) return;
    
    this.boundParallaxHandler = (e: MouseEvent) => {
      const rect = header.getBoundingClientRect();
      const centerX = rect.left + rect.width / 2;
      const centerY = rect.top + rect.height / 2;
      
      const deltaX = (e.clientX - centerX) / rect.width;
      const deltaY = (e.clientY - centerY) / rect.height;
      
      const rotateX = deltaY * -8; // ±8deg max
      const rotateY = deltaX * 8;
      const translateX = deltaX * 6; // ±6px max
      const translateY = deltaY * 6;
      
      animate(avatar, {
        rotateX: rotateX,
        rotateY: rotateY,
        translateX: translateX,
        translateY: translateY,
        duration: 600,
        easing: 'easeOutCubic'
      });
    };
    
    header.addEventListener('mousemove', this.boundParallaxHandler);
    
    // Reset on mouse leave
    header.addEventListener('mouseleave', () => {
      animate(avatar, {
        rotateX: 0,
        rotateY: 0,
        translateX: 0,
        translateY: 0,
        duration: 800,
        easing: 'easeOutCubic'
      });
    });
  }

  private cleanupParallax(): void {
    if (this.boundParallaxHandler && this.headerContainer?.nativeElement) {
      this.headerContainer.nativeElement.removeEventListener('mousemove', this.boundParallaxHandler);
      this.boundParallaxHandler = null;
    }
  }

  @HostListener('window:resize')
  onResize(): void {
    const wasEnabled = this.parallaxEnabled;
    this.parallaxEnabled = window.innerWidth >= 768 && !this.isReducedMotion;
    
    if (wasEnabled && !this.parallaxEnabled) {
      this.cleanupParallax();
    } else if (!wasEnabled && this.parallaxEnabled) {
      this.setupParallax();
    }
  }

  // ============================================
  // CHAT FUNCTIONALITY
  // ============================================

  generateSessionId(): string {
    return 'session_' + Date.now() + '_' + Math.random().toString(36).substring(2, 11);
  }

  /**
   * Normalize text by compressing excessive line breaks
   * Converts CRLF to LF and reduces 3+ consecutive newlines to 2
   */
  private compactText(text: string): string {
    if (!text) return text;
    
    return text
      // Normalize line endings (CRLF -> LF)
      .replace(/\r\n/g, '\n')
      // Compress 3+ consecutive newlines to 2
      .replace(/\n{3,}/g, '\n\n')
      // Trim leading/trailing whitespace
      .trim();
  }

  sendMessage() {
    const message = this.messageInput.trim();
    if (!message || this.isLoading) return;

    console.log('Sending message:', message);
    console.log('Session ID:', this.sessionId);

    // Change state to listening
    this.setBotState('listening');

    // Add user message
    this.messages.push({
      type: 'user',
      text: message,
      timestamp: new Date()
    });

    this.messageInput = '';
    this.isLoading = true;
    this.shouldScrollToBottom = true;
    this.cdr.detectChanges();
    
    // Change to thinking after short delay
    setTimeout(() => {
      this.setBotState('thinking');
    }, 500);

    // Call API
    this.chatService.sendMessage(message, this.sessionId).subscribe({
      next: (response) => {
        console.log('Received response:', response);
        
        // Change to speaking state
        this.setBotState('speaking');
        
        // Nếu có sản phẩm được đề xuất, hãy lấy chúng.
        if (response.recommendedProductIds && response.recommendedProductIds.length > 0) {
          this.chatService.getProductsByIds(response.recommendedProductIds).subscribe({
            next: (products) => {
              this.messages.push({
                type: 'bot',
                text: this.compactText(response.response),
                timestamp: new Date(response.timestamp),
                recommendedProducts: products // <- sản phẩm được gợi ý
              });
              this.isLoading = false;
              this.shouldScrollToBottom = true;
              
              // Return to idle after response
              setTimeout(() => {
                this.setBotState('idle');
              }, 2000);
              
              this.cdr.detectChanges();
            },
            error: (error) => {
              console.error('Error fetching products:', error);
              this.messages.push({
                type: 'bot',
                text: this.compactText(response.response),
                timestamp: new Date(response.timestamp)
              });
              this.isLoading = false;
              this.shouldScrollToBottom = true;
              
              setTimeout(() => {
                this.setBotState('idle');
              }, 2000);
              
              this.cdr.detectChanges();
            }
          });
        } else {
          this.messages.push({
            type: 'bot',
            text: this.compactText(response.response),
            timestamp: new Date(response.timestamp)
          });
          this.isLoading = false;
          this.shouldScrollToBottom = true;
          
          // Return to idle after response
          setTimeout(() => {
            this.setBotState('idle');
          }, 2000);
          
          this.cdr.detectChanges();
        }
      },
      error: (error) => {
        console.error('Error sending message:', error);
        this.messages.push({
          type: 'bot',
          text: 'Xin lỗi, đã có lỗi xảy ra. Vui lòng thử lại sau!',
          timestamp: new Date()
        });
        this.isLoading = false;
        this.shouldScrollToBottom = true;
        
        // Return to idle
        this.setBotState('idle');
        
        this.cdr.detectChanges();
      }
    });
  }

  sendSampleQuestion(question: string) {
    this.messageInput = question;
    this.sendMessage();
  }

  handleKeyPress(event: KeyboardEvent) {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      
      // Change to typing state
      this.setBotState('typing');
      
      // Send after short delay
      setTimeout(() => {
        this.sendMessage();
      }, 300);
    }
  }

  private scrollToBottom(): void {
    try {
      if (this.chatContainer) {
        this.chatContainer.nativeElement.scrollTop = this.chatContainer.nativeElement.scrollHeight;
      }
    } catch (err) {
      console.error('Error scrolling to bottom:', err);
    }
  }

  clearChat() {
    if (confirm('Bạn có chắc muốn xóa toàn bộ cuộc trò chuyện?')) {
      this.messages = [{
        type: 'bot',
        text: 'Xin chào! Tớ là trợ lý ảo của phòng gym. Tớ có thể giúp bạn về các vấn đề liên quan đến tập luyện, dinh dưỡng, và dịch vụ phòng gym. Bạn cũng có thể hỏi tớ về các sản phẩm bổ sung thể thao nhé! 💪',
        timestamp: new Date()
      }];
      this.sessionId = this.generateSessionId();
      
      // Reset to idle state
      this.setBotState('idle');
    }
  }

  formatPrice(price: number): string {
    return new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(price);
  }
}
