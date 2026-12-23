import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../environments/environment';

export interface Dish {
  slug: string;
  name: string;
  description: string;
  imageUrl: string;
  category: string;
}

interface Problem {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** The page's only contact with the server: the menu, the contact form and the newsletter. */
@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly base = environment.apiUrl;

  constructor(private readonly http: HttpClient) {}

  async dishes(): Promise<Dish[]> {
    const answer = await firstValueFrom(
      this.http.get<{ count: number; items: Dish[] }>(`${this.base}/api/menu`),
    );
    return answer.items;
  }

  sendMessage(name: string, email: string, subject: string, message: string): Promise<void> {
    return firstValueFrom(
      this.http.post<{ id: string }>(`${this.base}/api/contact`, { name, email, subject, message }),
    ).then(() => undefined);
  }

  subscribe(email: string): Promise<{ alreadySubscribed: boolean }> {
    return firstValueFrom(
      this.http.post<{ alreadySubscribed: boolean }>(`${this.base}/api/newsletter`, { email }),
    );
  }

  /** One sentence a person can act on, from the problem document when there is one. */
  static message(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error as Problem | null;
      if (problem?.errors) {
        const first = Object.values(problem.errors)[0];
        if (first?.length) return first[0];
      }
      if (problem?.detail) return problem.detail;
      if (error.status === 0) return 'The server could not be reached. Try again.';
    }
    return fallback;
  }
}
