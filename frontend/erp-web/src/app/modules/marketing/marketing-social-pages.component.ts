import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BadgeComponent, BadgeTone } from '../../shared/components/badge.component';
import { ButtonComponent } from '../../shared/components/button.component';
import { CardComponent } from '../../shared/components/card.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { IconComponent } from '../../shared/components/icon.component';
import { ModalComponent } from '../../shared/components/modal.component';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { SkeletonComponent } from '../../shared/components/skeleton.component';
import { ToastService } from '../../core/toast/toast.service';
import { MarketingService, SocialPage, SocialPost } from './marketing.service';

interface NetworkTab {
  id: 'Facebook' | 'Instagram';
  label: string;
  icon: string;
  color: string;
}

const NETWORK_TABS: NetworkTab[] = [
  { id: 'Facebook', label: 'Facebook',  icon: '📘', color: 'text-blue-600' },
  { id: 'Instagram', label: 'Instagram', icon: '📸', color: 'text-pink-600' },
];

@Component({
  selector: 'app-marketing-social-pages',
  standalone: true,
  imports: [
    FormsModule,
    BadgeComponent, ButtonComponent, CardComponent, EmptyStateComponent,
    IconComponent, ModalComponent, PageHeaderComponent, SkeletonComponent,
  ],
  templateUrl: './marketing-social-pages.component.html',
})
export class MarketingSocialPagesComponent implements OnInit {
  private readonly service = inject(MarketingService);
  private readonly toast   = inject(ToastService);

  readonly networkTabs = NETWORK_TABS;

  activeNetwork = signal<'Facebook' | 'Instagram'>('Facebook');
  pages         = signal<SocialPage[]>([]);
  activePage    = signal<SocialPage | null>(null);
  posts         = signal<SocialPost[]>([]);
  loadingPages  = signal(true);
  loadingPosts  = signal(false);
  deletingPostId = signal<string | null>(null);
  confirmDeletePost = signal<SocialPost | null>(null);

  // Connect page modal
  showConnectModal  = signal(false);
  connecting        = signal(false);
  connectError      = signal('');
  connectForm = { pageId: '', pageName: '', pageAccessToken: '' };

  // Create post modal
  showPostModal  = signal(false);
  posting        = signal(false);
  postError      = signal('');
  postForm = { message: '', imageUrl: '', scheduledAt: '' };

  // Disconnect confirm
  confirmDisconnect = signal<SocialPage | null>(null);
  disconnecting     = signal(false);

  readonly activePages = computed(() =>
    this.pages().filter(p => p.socialNetwork === this.activeNetwork())
  );

  async ngOnInit(): Promise<void> {
    await this.loadPages();
  }

  async selectNetwork(id: 'Facebook' | 'Instagram'): Promise<void> {
    this.activeNetwork.set(id);
    this.activePage.set(null);
    this.posts.set([]);
  }

  async loadPages(): Promise<void> {
    this.loadingPages.set(true);
    try {
      this.pages.set(await this.service.getSocialPages());
    } catch {
      this.toast.error('Could not load connected pages.');
    } finally {
      this.loadingPages.set(false);
    }
  }

  async selectPage(page: SocialPage): Promise<void> {
    this.activePage.set(page);
    this.loadingPosts.set(true);
    this.posts.set([]);
    try {
      this.posts.set(await this.service.getPagePosts(page.id));
    } catch (err: any) {
      const msg = err?.error?.error ?? err?.error?.detail ?? null;
      this.toast.error(msg ?? 'Could not load posts.');
    } finally {
      this.loadingPosts.set(false);
    }
  }

  openConnect(): void {
    this.connectForm = { pageId: '', pageName: '', pageAccessToken: '' };
    this.connectError.set('');
    this.showConnectModal.set(true);
  }

  async connect(): Promise<void> {
    if (!this.connectForm.pageId.trim() || !this.connectForm.pageName.trim() || !this.connectForm.pageAccessToken.trim()) {
      this.connectError.set('All fields are required.');
      return;
    }
    this.connecting.set(true);
    this.connectError.set('');
    try {
      await this.service.connectPage({
        socialNetwork: this.activeNetwork(),
        pageId: this.connectForm.pageId,
        pageName: this.connectForm.pageName,
        pageAccessToken: this.connectForm.pageAccessToken,
      });
      this.toast.success('Page connected successfully.');
      this.showConnectModal.set(false);
      await this.loadPages();
    } catch (err: any) {
      const msg = err?.error?.error ?? err?.error?.detail ?? null;
      this.connectError.set(msg ?? 'Could not connect the page. Check the token and try again.');
    } finally {
      this.connecting.set(false);
    }
  }

  async disconnect(page: SocialPage): Promise<void> {
    this.disconnecting.set(true);
    try {
      await this.service.disconnectPage(page.id);
      this.toast.success(`${page.pageName} disconnected.`);
      this.confirmDisconnect.set(null);
      if (this.activePage()?.id === page.id) {
        this.activePage.set(null);
        this.posts.set([]);
      }
      await this.loadPages();
    } catch {
      this.toast.error('Could not disconnect the page.');
    } finally {
      this.disconnecting.set(false);
    }
  }

  openCreatePost(): void {
    this.postForm = { message: '', imageUrl: '', scheduledAt: '' };
    this.postError.set('');
    this.showPostModal.set(true);
  }

  async createPost(): Promise<void> {
    if (!this.postForm.message.trim()) {
      this.postError.set('Message is required.');
      return;
    }
    const page = this.activePage();
    if (!page) return;

    if (page.socialNetwork === 'Instagram' && !this.postForm.imageUrl.trim()) {
      this.postError.set('Instagram posts require an image URL.');
      return;
    }

    this.posting.set(true);
    this.postError.set('');
    try {
      await this.service.createPost(page.id, {
        message: this.postForm.message,
        imageUrl: this.postForm.imageUrl.trim() || null,
        scheduledAt: this.postForm.scheduledAt || null,
      });
      this.toast.success(this.postForm.scheduledAt ? 'Post scheduled.' : 'Post published successfully.');
      this.showPostModal.set(false);
      await this.selectPage(page);
    } catch (err: any) {
      const msg = err?.error?.error ?? err?.error?.detail ?? null;
      this.postError.set(msg ?? 'Could not publish the post. Check your page token.');
    } finally {
      this.posting.set(false);
    }
  }

  async deletePost(post: SocialPost): Promise<void> {
    const page = this.activePage();
    if (!page) return;
    this.deletingPostId.set(post.id);
    try {
      await this.service.deletePost(page.id, post.id);
      this.toast.success('Post deleted.');
      this.confirmDeletePost.set(null);
      this.posts.update(ps => ps.filter(p => p.id !== post.id));
    } catch {
      this.toast.error('Could not delete the post.');
    } finally {
      this.deletingPostId.set(null);
    }
  }

  networkIcon(network: string): string {
    return NETWORK_TABS.find(t => t.id === network)?.icon ?? '🌐';
  }

  formatDate(d: string): string {
    return new Date(d).toLocaleString();
  }

  isInstagram(): boolean {
    return this.activeNetwork() === 'Instagram';
  }
}
