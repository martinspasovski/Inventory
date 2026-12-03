import { HttpErrorResponse } from '@angular/common/http';

export interface ApiProblem {
  message: string;
  fieldErrors: Record<string, string[]>;
}

export function readApiProblem(error: unknown, fallback: string): ApiProblem {
  const body: unknown = error instanceof HttpErrorResponse ? error.error : null;

  if (!isRecord(body)) {
    return { message: fallback, fieldErrors: {} };
  }

  const errors = isRecord(body['errors']) ? Object.entries(body['errors']) : [];
  const fieldErrors = Object.fromEntries(
    errors.filter(
      (entry): entry is [string, string[]] =>
        Array.isArray(entry[1]) && entry[1].every((value) => typeof value === 'string'),
    ),
  );

  return { message: readText(body, 'detail') ?? readText(body, 'title') ?? fallback, fieldErrors };
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function readText(body: Record<string, unknown>, key: string): string | undefined {
  const value = body[key];
  return typeof value === 'string' && value.trim() ? value : undefined;
}
