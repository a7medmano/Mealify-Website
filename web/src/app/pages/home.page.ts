import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Dish, MenuService } from '../menu.service';

@Component({
  selector: 'app-home',
  imports: [FormsModule],
  templateUrl: './home.page.html',
})
export class HomePage implements OnInit {
  readonly menu = signal<Dish[]>([]);

  readonly contactName = signal('');
  readonly contactEmail = signal('');
  readonly contactSubject = signal('');
  readonly contactBody = signal('');
  readonly contactNotice = signal('');
  readonly contactFailed = signal(false);
  readonly sending = signal(false);

  readonly newsletterEmail = signal('');
  readonly newsletterNotice = signal('');
  readonly newsletterFailed = signal(false);
  readonly subscribing = signal(false);

  readonly dark = signal(false);

  private readonly api = inject(MenuService);

  ngOnInit(): void {
    // The theme the visitor picked last time, as the page has always done.
    const saved = localStorage.getItem('mealify-theme');
    this.dark.set(saved === 'dark');
    document.body.classList.toggle('dark-mode', this.dark());
    this.updateToggleLabel();
    void this.loadMenu();
  }

  toggleTheme(): void {
    this.dark.set(!this.dark());
    document.body.classList.toggle('dark-mode', this.dark());
    localStorage.setItem('mealify-theme', this.dark() ? 'dark' : 'light');
    this.updateToggleLabel();
  }

  async sendMessage(event: Event): Promise<void> {
    event.preventDefault();
    if (this.sending()) return;
    this.contactNotice.set('');
    this.contactFailed.set(false);

    if (!this.contactName().trim() || !this.contactEmail().trim() || !this.contactSubject().trim() || this.contactBody().trim().length < 10) {
      this.contactNotice.set('Please fill in every field - the message needs at least 10 characters.');
      this.contactFailed.set(true);
      return;
    }

    this.sending.set(true);
    try {
      await this.api.sendMessage(this.contactName().trim(), this.contactEmail().trim(), this.contactSubject().trim(), this.contactBody().trim());
      this.contactName.set('');
      this.contactEmail.set('');
      this.contactSubject.set('');
      this.contactBody.set('');
      this.contactNotice.set('Thanks for your message! We will get back to you soon.');
    } catch (error) {
      this.contactNotice.set(MenuService.message(error, 'The message could not be sent. Try again.'));
      this.contactFailed.set(true);
    } finally {
      this.sending.set(false);
    }
  }

  async subscribe(event: Event): Promise<void> {
    event.preventDefault();
    if (this.subscribing()) return;
    this.newsletterNotice.set('');
    this.newsletterFailed.set(false);

    const email = this.newsletterEmail().trim();
    if (!/^[^\s@]+@[^\s@]+\.[A-Za-z]{2,}$/.test(email)) {
      this.newsletterNotice.set('Enter a valid email address.');
      this.newsletterFailed.set(true);
      return;
    }

    this.subscribing.set(true);
    try {
      const answer = await this.api.subscribe(email);
      this.newsletterEmail.set('');
      this.newsletterNotice.set(answer.alreadySubscribed
        ? 'You are already on the list - thank you!'
        : 'Thanks for subscribing!');
    } catch (error) {
      this.newsletterNotice.set(MenuService.message(error, 'The subscription could not be saved. Try again.'));
      this.newsletterFailed.set(true);
    } finally {
      this.subscribing.set(false);
    }
  }

  private async loadMenu(): Promise<void> {
    try {
      this.menu.set(await this.api.dishes());
    } catch {
      // The gallery is decoration next to the forms; the page still works without it.
      this.menu.set([]);
    }
  }

  private updateToggleLabel(): void {
    const button = document.querySelector('.theme-toggle');
    const icon = button?.querySelector('i');
    if (icon) icon.className = this.dark() ? 'fa-solid fa-sun fa-2x' : 'fa-solid fa-moon fa-2x';
    if (button) {
      button.setAttribute('aria-pressed', String(this.dark()));
      button.setAttribute('aria-label', this.dark() ? 'Switch to light mode' : 'Switch to dark mode');
    }
  }
}
