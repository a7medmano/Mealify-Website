import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { MenuService } from './menu.service';

const failure = (init: { status?: number; body?: unknown; requestId?: string; traceId?: string }) => {
  const headers = new HttpHeaders(init.requestId ? { 'X-Request-Id': init.requestId } : {});
  const body = init.traceId ? { detail: 'Nope', traceId: init.traceId } : init.body;
  return new HttpErrorResponse({ status: init.status ?? 500, error: body, headers, url: '/api/contact' });
};

describe('MenuService.reference', () => {
  it('takes the request id from the header', () => {
    expect(MenuService.reference(failure({ requestId: 'req-abc-123' }))).toBe('req-abc-123');
  });

  it('falls back to the problem document when the header is gone', () => {
    expect(MenuService.reference(failure({ traceId: '0HNPROBLEM' }))).toBe('0HNPROBLEM');
  });

  it('prefers the header when both are present', () => {
    expect(MenuService.reference(failure({ requestId: 'req-header', traceId: '0HNBODY' }))).toBe('req-header');
  });

  it('is null when the failure carries no id at all', () => {
    expect(MenuService.reference(failure({ body: { detail: 'Nope' } }))).toBeNull();
    expect(MenuService.reference(new Error('not an http failure'))).toBeNull();
  });
});

describe('MenuService.message', () => {
  it('ends the sentence a person reads with the reference they can quote', () => {
    const text = MenuService.message(failure({ status: 502, body: { detail: 'The kitchen is closed.' }, requestId: 'req-9f2c' }), 'Try again.');
    expect(text).toBe('The kitchen is closed. (ref req-9f2c)');
  });

  it('says nothing about a reference when there is none', () => {
    expect(MenuService.message(failure({ status: 500, body: { detail: 'Boom' } }), 'Try again.')).toBe('Boom');
  });

  it('keeps the field error first, because that is what the person has to fix', () => {
    const text = MenuService.message(
      failure({ status: 400, body: { errors: { email: ['That address looks wrong.'] } }, requestId: 'req-field-1' }),
      'Try again.'
    );
    expect(text).toBe('That address looks wrong. (ref req-field-1)');
  });

  it('falls back, with the reference, when the body says nothing useful', () => {
    const text = MenuService.message(failure({ status: 503, body: null, requestId: 'req-fallback' }), 'Try again.');
    expect(text).toBe('The server answered 503. Try again. (ref req-fallback)');
  });

  it('logs one line carrying the same id', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => {});
    MenuService.message(failure({ status: 500, body: { detail: 'Boom' }, requestId: 'req-9f2c' }), 'Try again.');
    expect(warn).toHaveBeenCalledTimes(1);
    expect(String(warn.mock.calls[0][0])).toContain('reference=req-9f2c');
    warn.mockRestore();
  });
});
