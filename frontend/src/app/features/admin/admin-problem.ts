import { HttpErrorResponse } from '@angular/common/http';

export function adminProblem(error: unknown): string[] {
  if (!(error instanceof HttpErrorResponse) || error.status < 400 || error.status >= 500) return [];
  const problem = error.error as { errors?: Record<string, string[]>; detail?: string } | null;
  const messages = Object.values(problem?.errors ?? {})
    .flat()
    .filter((message) => typeof message === 'string');
  return [...new Set(messages.length ? messages : problem?.detail ? [problem.detail] : [])];
}
