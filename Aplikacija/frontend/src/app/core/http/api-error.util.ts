export type ApiProblemDetails = {
  detail?: string;
  title?: string;
  message?: string;
  errors?: Record<string, string[]>;
};

export function apiErrorMessage(error: unknown, fallback: string): string {
  const response = error as { error?: string | ApiProblemDetails };
  const body = response?.error;

  if (typeof body === 'string' && body.trim()) {
    return body;
  }

  if (body && typeof body !== 'string') {
    const validationMessages = Object.values(body.errors ?? {}).flat();

    if (validationMessages.length > 0) {
      return validationMessages.join(' ');
    }

    if (body.detail) return body.detail;
    if (body.message) return body.message;
    if (body.title) return body.title;
  }

  return fallback;
}
