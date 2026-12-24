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
  /** The API's request id, written into every problem document it returns. */
  traceId?: string;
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

  /**
   * The reference a person can quote: the API's request id, from the X-Request-Id header, or from the
   * problem document's traceId when a proxy has dropped the header. Both are the value the API
   * logged, so one quote finds one log line.
   */
  static reference(error: unknown): string | null {
    if (!(error instanceof HttpErrorResponse)) return null;
    const header = error.headers?.get('X-Request-Id');
    if (header) return header;
    const problem = error.error as Problem | null;
    return problem?.traceId || null;
  }

  /** One sentence a person can act on, from the problem document when there is one, ending with the reference. */
  static message(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse) {
      const problem = error.error as Problem | null;
      const reference = MenuService.reference(error);
      // One console line with the same id, so the tab and the API's log meet on one string.
      console.warn(`[menu] ${error.status} ${error.url ?? ''} reference=${reference ?? 'none'}`);

      const suffix = reference ? ` (ref ${reference})` : '';
      if (problem?.errors) {
        const first = Object.values(problem.errors)[0];
        if (first?.length) return first[0] + suffix;
      }
      if (problem?.detail) return problem.detail + suffix;
      if (error.status === 0) return 'The server could not be reached. Try again.';
      return `The server answered ${error.status}. Try again.${suffix}`;
    }
    return fallback;
  }
}
