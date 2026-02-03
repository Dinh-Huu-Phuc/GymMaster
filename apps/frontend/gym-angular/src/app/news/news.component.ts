import { Component, OnInit, OnDestroy, inject, ViewChild, ChangeDetectorRef, NgZone } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { PostService, Post, PostComment, LeaderboardUser } from '../core/services/post.service';
import { ToastService } from '../core/services/toast.service';
import { AuthService } from '../core/services/auth';
import { AvatarService } from '../core/services/avatar.service';
import { CreatePostDialogComponent } from './create-post-dialog/create-post-dialog';

@Component({
  selector: 'app-news',
  standalone: true,
  imports: [CommonModule, FormsModule, CreatePostDialogComponent],
  styleUrl: './news.component.css',
  templateUrl: './news.component.html'
})
export class NewsComponent implements OnInit, OnDestroy {
  @ViewChild(CreatePostDialogComponent) createPostDialog!: CreatePostDialogComponent;
  private postService = inject(PostService);
  private toastService = inject(ToastService);
  private router = inject(Router);
  private cdr = inject(ChangeDetectorRef);
  private ngZone = inject(NgZone);
  authService = inject(AuthService);
  avatarService = inject(AvatarService);

  posts: Post[] = [];
  myPosts: Post[] = [];
  categories: string[] = [];
  selectedCategory: string | null = null;
  isLoading = false;
  leaderboard: LeaderboardUser[] = [];
  showCommentsFor: Set<number> = new Set();
  postComments: Map<number, PostComment[]> = new Map();
  commentInputs: Map<number, string> = new Map();
  replyingTo: Map<number, number | null> = new Map();
  replyInputs: Map<number, string> = new Map();
  expandedContent: Set<number> = new Set(); // Track expanded content
  
  // Tab management
  activeTab: 'all' | 'my-posts' | 'leaderboard' | 'categories' = 'all';
  
  private readonly POSTS_CACHE_KEY = 'news_posts_cache';
  private readonly MY_POSTS_CACHE_KEY = 'news_my_posts_cache';
  private readonly CATEGORIES_CACHE_KEY = 'news_categories_cache';
  
  private postsPollingInterval: any;
  private commentsPollingInterval: any;
  private avatarSubscription: any; // Subscription for avatar changes
  
  // Avatar style property - will be updated when avatar changes
  currentAvatarStyle: { [key: string]: string } = {};
  currentUserAvatarImage: string | null = null; // Cached avatar image

  get isLoggedIn(): boolean {
    return this.authService.isAuthenticated();
  }

  get currentUserName(): string {
    return this.authService.getCurrentUser()?.name || 'User';
  }

  get currentUserAvatar(): string | null {
    return this.currentUserAvatarImage;
  }

  
  getCurrentUserId(): number | null {
    const user = this.authService.getCurrentUser();
    return user ? Number(user.userId) : null;
  }
  
  getUserAvatar(userId: number | string, avatarUrl?: string | null): string | null {
    if (avatarUrl) {
      return this.avatarService.getAvatarUrl(avatarUrl); 
    }
    return null;
  }

  ngOnInit(): void {
    console.log('🚀 News component initialized');
    
    // Initialize avatar style and image
    this.updateAvatarStyle();
    this.updateAvatarImage();
    
    // Load from cache IMMEDIATELY for instant display
    this.loadFromCache();
    console.log('📦 Loaded from cache - Posts:', this.posts.length, 'Categories:', this.categories.length);
    
    // Then fetch fresh data in background (no loading spinner)
    this.loadPosts();
    this.loadCategories();
    this.loadLeaderboard();
    
    if (this.isLoggedIn) {
      this.loadMyPosts();
      // PRE-LOAD comments cho tất cả posts để toggle instant
      this.preloadAllComments();
    }
    
    // Subscribe to avatar changes
    this.avatarSubscription = this.authService.avatarChanged$.subscribe(() => {
      console.log('📢 Avatar change notification received in news component');
      console.log('🔄 Updating avatar style and image, triggering change detection');
      
      // ✅ USE NgZone.run() to ensure Angular detects changes
      this.ngZone.run(() => {
        // Update avatar data
        this.updateAvatarStyle();
        this.updateAvatarImage();
        
        // Force change detection
        this.cdr.detectChanges();
        this.cdr.markForCheck();
        
        console.log('✅ Avatar updated:', {
          style: this.currentAvatarStyle,
          hasImage: this.currentUserAvatarImage !== null,
          image: this.currentUserAvatarImage ? '(has image)' : '(no image)'
        });
      });
    });
    
    // Polling for updates
    this.postsPollingInterval = setInterval(() => {
      this.refreshPosts();
      if (this.isLoggedIn) {
        this.loadMyPosts();
      }
    }, 15000);
    
    this.commentsPollingInterval = setInterval(() => {
      this.refreshVisibleComments();
    }, 10000);
  }
  
  private preloadAllComments(): void {
    console.log('🔄 Pre-loading comments for all posts...');
    this.posts.forEach(post => {
      if (post.commentCount > 0) {
        this.postService.getComments(post.id).subscribe({
          next: (comments) => {
            this.postComments.set(post.id, comments);
            console.log(`✅ Pre-loaded ${comments.length} comments for post ${post.id}`);
          },
          error: () => {
            this.postComments.set(post.id, []);
          }
        });
      } else {
        this.postComments.set(post.id, []);
      }
    });
  }

  ngOnDestroy(): void {
    if (this.postsPollingInterval) {
      clearInterval(this.postsPollingInterval);
    }
    if (this.commentsPollingInterval) {
      clearInterval(this.commentsPollingInterval);
    }
    if (this.avatarSubscription) {
      this.avatarSubscription.unsubscribe();
      console.log('🗑️ Unsubscribed from avatar changes');
    }
  }

  private loadFromCache(): boolean {
    try {
      const cachedPosts = localStorage.getItem(this.POSTS_CACHE_KEY);
      const cachedMyPosts = localStorage.getItem(this.MY_POSTS_CACHE_KEY);
      const cachedCategories = localStorage.getItem(this.CATEGORIES_CACHE_KEY);
      
      let hasCache = false;
      
      if (cachedPosts) {
        const parsed = JSON.parse(cachedPosts);
        if (parsed && parsed.length > 0) {
          this.posts = parsed;
          hasCache = true;
          console.log('✅ Loaded posts from cache:', this.posts.length);
          
          // Log like states for debugging
          const likedPosts = this.posts.filter(p => p.isLikedByCurrentUser);
          console.log('💙 Posts liked by current user:', likedPosts.length);
        }
      }
      
      if (cachedMyPosts && this.isLoggedIn) {
        const parsed = JSON.parse(cachedMyPosts);
        if (parsed && parsed.length > 0) {
          this.myPosts = parsed;
          console.log('✅ Loaded my posts from cache:', this.myPosts.length);
        }
      }
      
      if (cachedCategories) {
        const parsed = JSON.parse(cachedCategories);
        if (parsed && parsed.length > 0) {
          this.categories = parsed;
          console.log('✅ Loaded categories from cache:', this.categories.length);
        }
      }
      
      return hasCache;
    } catch (error) {
      console.error('❌ Error loading from cache:', error);
      return false;
    }
  }

  private refreshPosts(): void {
    this.postService.getPosts(this.selectedCategory || undefined).subscribe({
      next: (data) => {
        // ✅ MERGE với state hiện tại để giữ lại like state
        if (this.posts.length > 0) {
          data = data.map(newPost => {
            const existingPost = this.posts.find(p => p.id === newPost.id);
            if (existingPost) {
              // Giữ lại like state từ post hiện tại
              return {
                ...newPost,
                isLikedByCurrentUser: existingPost.isLikedByCurrentUser,
                likeCount: existingPost.likeCount
              };
            }
            return newPost;
          });
        }
        this.posts = data;
      },
      error: () => {}
    });
  }

  private refreshVisibleComments(): void {
    this.showCommentsFor.forEach(postId => {
      this.postService.getComments(postId).subscribe({
        next: (comments) => {
          this.postComments.set(postId, comments);
        },
        error: () => {}
      });
    });
  }

  loadPosts(category?: string): void {
    console.log('🔄 Loading posts from API, category:', category || 'all');
    this.postService.getPosts(category).subscribe({
      next: (data) => {
        console.log('✅ Posts loaded from API:', data.length, 'posts');
        
        // ✅ MERGE với state hiện tại để giữ lại like state
        // Nếu đã có posts trong memory, preserve like state của chúng
        if (this.posts.length > 0) {
          console.log('🔄 Merging with existing posts to preserve like state...');
          data = data.map(newPost => {
            const existingPost = this.posts.find(p => p.id === newPost.id);
            if (existingPost) {
              // Giữ lại like state từ post hiện tại
              return {
                ...newPost,
                isLikedByCurrentUser: existingPost.isLikedByCurrentUser,
                likeCount: existingPost.likeCount
              };
            }
            return newPost;
          });
          console.log('✅ Merged posts with preserved like state');
        }
        
        this.posts = data;
        
        // CHỈ cache khi load TẤT CẢ posts (không có category filter)
        // Nếu có category, không ghi đè cache vì sẽ mất posts của category khác
        if (!category) {
          localStorage.setItem(this.POSTS_CACHE_KEY, JSON.stringify(data));
          console.log('💾 Saved all posts to cache');
        } else {
          console.log('⚠️ Not caching filtered posts to preserve full cache');
        }
        
        // Pre-load comments cho posts mới
        if (this.isLoggedIn) {
          this.preloadAllComments();
        }
        
        this.isLoading = false;
      },
      error: (err) => {
        console.error('❌ Error loading posts:', err);
        this.toastService.show('Lỗi', 'Không thể tải bài viết', 'error');
        this.isLoading = false;
      }
    });
  }

  loadCategories(): void {
    this.postService.getCategories().subscribe({
      next: (data) => {
        this.categories = data;
        localStorage.setItem(this.CATEGORIES_CACHE_KEY, JSON.stringify(data));
      },
      error: () => {
        if (this.categories.length === 0) {
          this.categories = [];
        }
      }
    });
  }

  loadLeaderboard(): void {
    this.postService.getLeaderboard(5).subscribe({
      next: (data) => this.leaderboard = data,
      error: () => this.leaderboard = []
    });
  }

  loadMyPosts(): void {
    if (!this.isLoggedIn) return;
    
    const currentUserName = this.currentUserName;
    if (!currentUserName) return;
    
    this.postService.getPosts().subscribe({
      next: (allPosts) => {
        this.myPosts = allPosts.filter(post => post.author === currentUserName).slice(0, 3);
        localStorage.setItem(this.MY_POSTS_CACHE_KEY, JSON.stringify(this.myPosts));
      },
      error: () => {
        this.myPosts = [];
      }
    });
  }

  filterByCategory(category: string | null): void {
    console.log('🔍 Filter clicked - Category:', category);
    this.selectedCategory = category;
    
    // IMMEDIATELY load and filter from cache for instant response
    const cachedPosts = this.loadPostsFromCache();
    console.log('📦 Cache has', cachedPosts.length, 'posts');
    
    // Always filter and display immediately (even if result is empty)
    if (category) {
      this.posts = cachedPosts.filter(p => p.category === category);
      console.log('✅ Filtered to', this.posts.length, 'posts for category:', category);
    } else {
      this.posts = cachedPosts;
      console.log('✅ Showing all', this.posts.length, 'posts');
    }
    
    // Then fetch fresh data from API in background
    // This will update this.posts when ready
    this.loadPosts(category || undefined);
  }
  
  private loadPostsFromCache(): Post[] {
    try {
      const cached = localStorage.getItem(this.POSTS_CACHE_KEY);
      if (cached) {
        const parsed = JSON.parse(cached);
        if (parsed && Array.isArray(parsed)) {
          return parsed;
        }
      }
    } catch (error) {
      console.error('❌ Error loading posts from cache:', error);
    }
    return [];
  }

  handleLike(post: Post): void {
    if (!this.isLoggedIn) {
      this.toastService.show('Lỗi', 'Vui lòng đăng nhập', 'error');
      this.router.navigate(['/auth/login']);
      return;
    }
    
    console.log('💙 ========== LIKE BUTTON CLICKED ==========');
    console.log('💙 Post ID:', post.id);
    console.log('💙 Current isLiked:', post.isLikedByCurrentUser);
    console.log('💙 Current likeCount:', post.likeCount);
    
    // Save previous state for rollback
    const previousLikedState = post.isLikedByCurrentUser;
    const previousLikeCount = post.likeCount;
    
    console.log('🔄 Toggling state...');
    console.log('🔄 Previous state:', previousLikedState);
    
    // ✅ INSTANT UPDATE - Toggle immediately
    post.isLikedByCurrentUser = !previousLikedState;
    post.likeCount = post.isLikedByCurrentUser ? previousLikeCount + 1 : previousLikeCount - 1;
    
    console.log('✅ New state:', post.isLikedByCurrentUser);
    console.log('✅ New likeCount:', post.likeCount);
    
    // ✅ FORCE Angular to detect changes immediately
    this.cdr.detectChanges();
    console.log('✅ Change detection triggered!');
    
    // Update cache immediately
    this.updatePostInCache(post);
    
    // Call API
    console.log('📡 Calling API...');
    this.postService.likePost(post.id).subscribe({
      next: (result) => {
        console.log('✅ API response:', result);
        // Update with server response
        post.isLikedByCurrentUser = result.liked;
        post.likeCount = result.likeCount;
        this.updatePostInCache(post);
        this.cdr.detectChanges();
        console.log('💾 Updated from server:', {
          liked: result.liked,
          likeCount: result.likeCount
        });
      },
      error: (err) => {
        console.error('❌ Like API error:', err);
        // Revert on error
        post.isLikedByCurrentUser = previousLikedState;
        post.likeCount = previousLikeCount;
        this.updatePostInCache(post);
        this.cdr.detectChanges();
        this.toastService.show('Lỗi', 'Không thể thích bài viết', 'error');
      }
    });
    
    console.log('💙 ========== END LIKE CLICK ==========');
  }
  
  private updatePostInCache(updatedPost: Post): void {
    try {
      // Load cache hiện tại
      const cached = localStorage.getItem(this.POSTS_CACHE_KEY);
      if (cached) {
        const data = JSON.parse(cached);
        
        // Tìm và update post trong cache
        const index = data.findIndex((p: Post) => p.id === updatedPost.id);
        if (index !== -1) {
          // Update toàn bộ post object
          data[index] = { ...updatedPost };
          localStorage.setItem(this.POSTS_CACHE_KEY, JSON.stringify(data));
          console.log('💾 Updated post in cache:', updatedPost.id, {
            isLiked: updatedPost.isLikedByCurrentUser,
            likeCount: updatedPost.likeCount
          });
        } else {
          console.warn('⚠️ Post not found in cache:', updatedPost.id);
        }
      } else {
        console.warn('⚠️ No cache found to update');
      }
    } catch (error) {
      console.error('❌ Error updating cache:', error);
    }
  }

  toggleComments(postId: number): void {
    if (!this.isLoggedIn) {
      this.toastService.show('Lỗi', 'Vui lòng đăng nhập', 'error');
      this.router.navigate(['/auth/login']);
      return;
    }
    
    console.log('💬 Toggle comments clicked for post:', postId);
    
    if (this.showCommentsFor.has(postId)) {
      // Close comments
      this.showCommentsFor.delete(postId);
      console.log('❌ Comments closed for post:', postId);
    } else {
      // IMMEDIATELY open comments section (show UI instantly)
      this.showCommentsFor.add(postId);
      console.log('✅ Comments section opened INSTANTLY for post:', postId);
      
      // Comments đã được pre-load rồi, chỉ cần hiển thị
      const comments = this.postComments.get(postId);
      console.log('📦 Comments available:', comments?.length || 0);
      
      // ✅ FORCE change detection to ensure UI updates
      this.cdr.detectChanges();
    }
  }

  loadComments(postId: number): void {
    console.log('🔄 Loading comments for post:', postId);
    this.postService.getComments(postId).subscribe({
      next: (comments) => {
        console.log('✅ Loaded', comments.length, 'comments for post:', postId);
        this.postComments.set(postId, comments);
      },
      error: (err) => {
        console.error('❌ Error loading comments:', err);
        this.toastService.show('Lỗi', 'Không thể tải bình luận', 'error');
      }
    });
  }

  handleComment(postId: number): void {
    if (!this.isLoggedIn) {
      this.toastService.show('Lỗi', 'Vui lòng đăng nhập', 'error');
      return;
    }
    
    const replyToCommentId = this.replyingTo.get(postId);
    const content = replyToCommentId 
      ? (this.replyInputs.get(replyToCommentId) || '').trim()
      : (this.commentInputs.get(postId) || '').trim();
    
    if (!content) {
      this.toastService.show('Lỗi', 'Vui lòng nhập nội dung', 'error');
      return;
    }
    
    console.log('📤 Submitting comment for post:', postId);
    
    // ✅ INSTANT UPDATE - Add comment to UI immediately
    const currentUser = this.authService.getCurrentUser();
    const tempComment: PostComment = {
      id: Date.now(), // Temporary ID
      postId: postId,
      userId: currentUser?.userId ? Number(currentUser.userId) : 0,
      userName: currentUser?.name || 'User',
      userAvatarUrl: currentUser?.avatarUrl || undefined,
      content: content,
      createdAt: new Date().toISOString(),
      parentCommentId: replyToCommentId || undefined,
      parentUserName: undefined,
      replyCount: 0,
      replies: []
    };
    
    // Add to UI immediately
    const currentComments = this.postComments.get(postId) || [];
    if (replyToCommentId) {
      // Add as reply
      const parentComment = currentComments.find(c => c.id === replyToCommentId);
      if (parentComment) {
        if (!parentComment.replies) parentComment.replies = [];
        parentComment.replies.push(tempComment);
        parentComment.replyCount++;
      }
    } else {
      // Add as new comment
      currentComments.unshift(tempComment);
    }
    this.postComments.set(postId, [...currentComments]);
    
    // Update post comment count
    const post = this.posts.find(p => p.id === postId);
    if (post) post.commentCount++;
    
    // Clear inputs immediately
    if (replyToCommentId) {
      this.replyInputs.set(replyToCommentId, '');
      this.replyingTo.set(postId, null);
    } else {
      this.commentInputs.set(postId, '');
    }
    
    // ✅ Force change detection to show comment immediately
    this.cdr.detectChanges();
    console.log('✅ Comment added to UI instantly!');
    
    // Show comments section
    this.showCommentsFor.add(postId);
    
    // Call API in background
    this.postService.createComment(postId, content, replyToCommentId || undefined).subscribe({
      next: (response) => {
        // Replace temp comment with real one from API
        const comments = this.postComments.get(postId) || [];
        if (replyToCommentId) {
          const parentComment = comments.find(c => c.id === replyToCommentId);
          if (parentComment && parentComment.replies) {
            const tempIndex = parentComment.replies.findIndex(r => r.id === tempComment.id);
            if (tempIndex !== -1) {
              parentComment.replies[tempIndex] = response;
            }
          }
        } else {
          const tempIndex = comments.findIndex(c => c.id === tempComment.id);
          if (tempIndex !== -1) {
            comments[tempIndex] = response;
          }
        }
        this.postComments.set(postId, [...comments]);
        this.cdr.detectChanges();
        console.log('✅ Comment submitted successfully');
      },
      error: () => {
        // Remove temp comment on error
        const comments = this.postComments.get(postId) || [];
        if (replyToCommentId) {
          const parentComment = comments.find(c => c.id === replyToCommentId);
          if (parentComment && parentComment.replies) {
            parentComment.replies = parentComment.replies.filter(r => r.id !== tempComment.id);
            parentComment.replyCount--;
          }
        } else {
          const filtered = comments.filter(c => c.id !== tempComment.id);
          this.postComments.set(postId, filtered);
        }
        
        // Restore post comment count
        if (post) post.commentCount--;
        
        this.toastService.show('Lỗi', 'Không thể bình luận', 'error');
        this.cdr.detectChanges();
        console.log('❌ Comment submission failed');
      }
    });
  }

  getComments(postId: number): PostComment[] {
    return this.postComments.get(postId) || [];
  }

  isShowingComments(postId: number): boolean {
    return this.showCommentsFor.has(postId);
  }

  getCommentInput(postId: number): string {
    return this.commentInputs.get(postId) || '';
  }

  setCommentInput(postId: number, value: string): void {
    this.commentInputs.set(postId, value);
  }

  getInitials(name: string): string {
    return name.split(' ').map(w => w.charAt(0)).join('').toUpperCase().substring(0, 2);
  }
  
  getAvatarStyle(): { [key: string]: string } {
    return this.currentAvatarStyle;
  }
  
  private updateAvatarStyle(): void {
    const user = this.authService.getCurrentUser();
    this.currentAvatarStyle = this.avatarService.getAvatarStyle(this.currentUserName, user?.userId);
    console.log('✅ Avatar style updated:', this.currentAvatarStyle);
  }
  
  private updateAvatarImage(): void {
    const user = this.authService.getCurrentUser();
    if (!user) {
      this.currentUserAvatarImage = null;
      return;
    }
    
    // Check for uploaded avatar image first
    const avatarImage = this.avatarService.getAvatarImage(user.userId);
    if (avatarImage) {
      this.currentUserAvatarImage = avatarImage;
      console.log('✅ Avatar image updated: (uploaded image)');
      return;
    }
    
    // Fallback to avatarUrl from user object
    if (user.avatarUrl) {
      this.currentUserAvatarImage = this.avatarService.getAvatarUrl(user.avatarUrl);
      console.log('✅ Avatar image updated: (from user.avatarUrl)');
      return;
    }
    
    this.currentUserAvatarImage = null;
    console.log('✅ Avatar image updated: (no image, will use colored circle)');
  }

  formatDate(dateStr: string): string {
    const utcDateStr = dateStr.endsWith('Z') ? dateStr : dateStr + 'Z';
    const date = new Date(utcDateStr);
    const now = new Date();
    const diffMs = now.getTime() - date.getTime();
    const diffSeconds = Math.floor(diffMs / 1000);
    const diffMinutes = Math.floor(diffSeconds / 60);
    const diffHours = Math.floor(diffMinutes / 60);
    const diffDays = Math.floor(diffHours / 24);
    
    if (diffSeconds < 60) return 'Vừa xong';
    if (diffMinutes < 60) return diffMinutes + ' phút trước';
    if (diffHours < 24) return diffHours + ' giờ trước';
    if (diffDays < 7) return diffDays + ' ngày trước';
    return date.toLocaleDateString('vi-VN');
  }

  goToLogin(): void {
    this.router.navigate(['/auth/login']);
  }
  
  getCategoryIcon(category: string): string {
    const icons: { [key: string]: string } = {
      'Tin tức': '📰',
      'Sự kiện': '🎉',
      'Thông báo': '📢',
      'Khuyến mãi': '🎁',
      'Hướng dẫn': '📚',
      'Chia sẻ': '💬',
      'Thành tích': '🏆'
    };
    return icons[category] || '📌';
  }
  
  scrollToPost(postId: number): void {
    const element = document.getElementById(`post-${postId}`);
    if (element) {
      element.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
  }
  
  openCreatePostDialog(): void {
    if (this.createPostDialog) {
      this.createPostDialog.open();
    }
  }
  
  onPostCreated(newPost: any): void {
    console.log('✅ New post created:', newPost);
    
    // ✅ CHECK IF POST IS PENDING (needs approval)
    if (newPost.status === 'Pending') {
      // Show notification that post is waiting for approval
      this.toastService.show(
        'Bài viết đã gửi!', 
        'Bài viết của bạn đang chờ admin duyệt. Bạn sẽ nhận được thông báo khi bài viết được phê duyệt.', 
        'info'
      );
      console.log('⏳ Post is pending approval - not adding to main feed');
      
      // DO NOT add to main posts list (user shouldn't see pending posts in feed)
      // Only reload to get fresh data from server
      this.loadPosts();
      if (this.isLoggedIn) {
        this.loadMyPosts();
      }
      return;
    }
    
    // ✅ IF POST IS APPROVED (admin/staff posts), add to feed immediately
    console.log('✅ Post is approved - adding to feed');
    this.posts.unshift(newPost);
    
    // Also add to myPosts if it's the current user's post
    const currentUserId = this.getCurrentUserId();
    if (currentUserId && newPost.userId === currentUserId) {
      this.myPosts.unshift(newPost);
      // Update myPosts cache
      localStorage.setItem(this.MY_POSTS_CACHE_KEY, JSON.stringify(this.myPosts));
    }
    
    // Update posts cache
    localStorage.setItem(this.POSTS_CACHE_KEY, JSON.stringify(this.posts));
    console.log('💾 Updated cache with new post');
    
    this.toastService.show('Thành công!', 'Bài viết đã được đăng', 'success');
  }
  
  startReply(postId: number, commentId: number): void {
    this.replyingTo.set(postId, commentId);
    this.replyInputs.set(commentId, '');
  }
  
  cancelReply(postId: number): void {
    const commentId = this.replyingTo.get(postId);
    if (commentId) {
      this.replyInputs.set(commentId, '');
    }
    this.replyingTo.set(postId, null);
  }
  
  isReplyingTo(postId: number, commentId: number): boolean {
    return this.replyingTo.get(postId) === commentId;
  }
  
  getReplyInput(commentId: number): string {
    return this.replyInputs.get(commentId) || '';
  }
  
  setReplyInput(commentId: number, value: string): void {
    this.replyInputs.set(commentId, value);
  }
  
  deleteComment(postId: number, commentId: number): void {
    if (!confirm('Bạn có chắc muốn xóa bình luận này?')) {
      return;
    }
    
    // ✅ XÓA NGAY TỪ UI (Optimistic Update)
    const comments = this.postComments.get(postId) || [];
    
    // Tìm và xóa comment hoặc reply
    let deleted = false;
    const updatedComments = comments.filter(comment => {
      if (comment.id === commentId) {
        deleted = true;
        return false; // Xóa comment chính
      }
      
      // Kiểm tra trong replies
      if (comment.replies && comment.replies.length > 0) {
        const replyIndex = comment.replies.findIndex(r => r.id === commentId);
        if (replyIndex !== -1) {
          comment.replies.splice(replyIndex, 1);
          comment.replyCount--;
          deleted = true;
        }
      }
      
      return true;
    });
    
    if (deleted) {
      // Update UI immediately
      this.postComments.set(postId, updatedComments);
      
      // Update post comment count
      const post = this.posts.find(p => p.id === postId);
      if (post) post.commentCount--;
      
      // Show success message immediately
      this.toastService.show('Thành công', 'Đã xóa bình luận', 'success');
    }
    
    // Call API in background
    this.postService.deleteComment(commentId).subscribe({
      next: () => {
        console.log('✅ Comment deleted from server');
      },
      error: () => {
        // Revert on error
        this.loadComments(postId);
        this.toastService.show('Lỗi', 'Không thể xóa bình luận', 'error');
      }
    });
  }
  
  getPostImageUrl(imageUrl: string): string {
    if (!imageUrl) {
      console.warn('⚠️ Empty imageUrl');
      return '';
    }
    
    // Nếu imageUrl đã là full URL, return luôn
    if (imageUrl.startsWith('http://') || imageUrl.startsWith('https://')) {
      console.log('✅ Full URL:', imageUrl);
      return imageUrl;
    }
    
    // Nếu không có leading slash, thêm vào
    const path = imageUrl.startsWith('/') ? imageUrl : '/' + imageUrl;
    
    // Return full URL
    const fullUrl = `http://localhost:5171${path}`;
    console.log('🔗 Generated URL:', fullUrl, 'from:', imageUrl);
    return fullUrl;
  }
  
  onImageError(event: any): void {
    const src = event.target.src;
    console.error('❌ Image failed to load:', src);
    console.error('❌ Check if file exists at:', src.replace('http://localhost:5171', 'backend/GymAPI/GymAPI/wwwroot'));
    // Don't hide - keep for debugging
  }
  
  // Parse comment content to highlight @mentions
  parseCommentContent(content: string): string {
    if (!content) return '';
    
    // Replace @mentions with clickable spans
    return content.replace(/@([\w\sÀ-ỹ]+)/g, '<span class="mention-tag clickable-mention" data-mention="$1">@$1</span>');
  }
  
  onMentionClick(event: MouseEvent): void {
    const target = event.target as HTMLElement;
    console.log('🖱️ ========== MENTION CLICK DETECTED ==========');
    console.log('🖱️ Click detected on:', target.tagName);
    console.log('🖱️ Classes:', target.className);
    console.log('🖱️ Text content:', target.textContent);
    
    // Check if clicked element has clickable-mention class
    if (target.classList.contains('clickable-mention')) {
      const mentionName = target.getAttribute('data-mention');
      console.log('🎯 Data-mention attribute:', mentionName);
      
      if (mentionName && (mentionName.includes('HLV') || mentionName.includes('PT'))) {
        console.log('✅ Valid PT mention detected:', mentionName);
        
        // Extract trainer name (remove @HLV or @PT prefix)
        const trainerName = mentionName.replace('@', '').replace('HLV ', '').replace('PT ', '').trim();
        console.log('👤 Extracted trainer name:', trainerName);
        
        // ✅ USE QUERY PARAMS INSTEAD OF STATE
        console.log('🚀 Navigating with query params...');
        this.router.navigate(['/member/pt-booking'], { 
          queryParams: { trainer: trainerName }
        }).then(success => {
          console.log('✅ Navigation completed:', success);
        }).catch(error => {
          console.error('❌ Navigation failed:', error);
        });
        
        this.toastService.show('Chuyển hướng', `Đang chuyển đến trang đặt lịch với ${mentionName}`, 'info');
        console.log('�️ ========== END MENTION CLICK ==========');
        return;
      }
      
      // If no data-mention, use text content
      const textContent = target.textContent || '';
      if (textContent.includes('@HLV') || textContent.includes('@PT')) {
        console.log('✅ Navigating to PT Booking from text:', textContent);
        
        // Extract trainer name from text
        const trainerName = textContent.replace('@', '').replace('HLV ', '').replace('PT ', '').trim();
        console.log('👤 Extracted trainer name from text:', trainerName);
        
        this.router.navigate(['/member/pt-booking'], { 
          queryParams: { trainer: trainerName }
        }).then(success => {
          console.log('✅ Navigation completed:', success);
        });
        
        this.toastService.show('Chuyển hướng', `Đang chuyển đến trang đặt lịch`, 'info');
        console.log('🖱️ ========== END MENTION CLICK ==========');
        return;
      }
    }
    
    // Check if clicked inside a mention span
    const parentSpan = target.closest('.clickable-mention');
    if (parentSpan) {
      const mentionName = parentSpan.getAttribute('data-mention');
      console.log('🎯 Parent mention:', mentionName);
      
      if (mentionName && (mentionName.includes('HLV') || mentionName.includes('PT'))) {
        console.log('✅ Navigating to PT Booking (parent):', mentionName);
        
        const trainerName = mentionName.replace('@', '').replace('HLV ', '').replace('PT ', '').trim();
        console.log('👤 Extracted trainer name (parent):', trainerName);
        
        this.router.navigate(['/member/pt-booking'], { 
          queryParams: { trainer: trainerName }
        }).then(success => {
          console.log('✅ Navigation completed:', success);
        });
        
        this.toastService.show('Chuyển hướng', `Đang chuyển đến trang đặt lịch với ${mentionName}`, 'info');
        console.log('🖱️ ========== END MENTION CLICK ==========');
        return;
      }
    }
    
    // Fallback: Check text content for @HLV or @PT pattern
    const textContent = target.textContent || '';
    if (textContent.includes('@HLV') || textContent.includes('@PT')) {
      console.log('✅ Navigating to PT Booking (fallback):', textContent);
      
      const trainerName = textContent.replace('@', '').replace('HLV ', '').replace('PT ', '').trim();
      console.log('👤 Extracted trainer name (fallback):', trainerName);
      
      const navigationState = { 
        selectedTrainerName: trainerName,
        fromMention: true 
      };
      console.log('📦 Navigation state:', navigationState);
      
      this.router.navigate(['/member/pt-booking'], { 
        state: navigationState
      }).then(success => {
        console.log('✅ Navigation completed:', success);
      });
      
      this.toastService.show('Chuyển hướng', `Đang chuyển đến trang đặt lịch`, 'info');
    }
    
    console.log('🖱️ ========== END MENTION CLICK ==========');
  }
  
  // Helper methods for template
  getCategoryCount(category: string): number {
    return this.posts.filter(p => p.category === category).length;
  }
  
  getTotalComments(): number {
    return this.posts.reduce((sum, p) => sum + p.commentCount, 0);
  }
  
  getTotalLikes(): number {
    return this.posts.reduce((sum, p) => sum + p.likeCount, 0);
  }
  
  formatPoints(points: number): string {
    if (points >= 1000) {
      return (points / 1000).toFixed(1) + 'K';
    }
    return points.toString();
  }
  
  // Calculate progress bar width based on likes (relative to top user)
  getProgressWidth(likeCount: number, index: number): number {
    if (this.leaderboard.length === 0) return 0;
    const maxLikes = this.leaderboard[0].likeCount;
    if (maxLikes === 0) return 0;
    
    // Calculate percentage relative to top user
    const percentage = (likeCount / maxLikes) * 100;
    
    // Ensure minimum 20% for visibility
    return Math.max(20, Math.min(100, percentage));
  }
  
  // Content expansion methods
  isContentLong(content: string): boolean {
    return !!(content && content.length > 200);
  }
  
  isContentExpanded(postId: number): boolean {
    return this.expandedContent.has(postId);
  }
  
  toggleContent(postId: number): void {
    if (this.expandedContent.has(postId)) {
      this.expandedContent.delete(postId);
    } else {
      this.expandedContent.add(postId);
    }
  }
  
  // Tab switching
  switchTab(tab: 'all' | 'my-posts' | 'leaderboard' | 'categories'): void {
    this.activeTab = tab;
    console.log('Switched to tab:', tab);
  }
}
