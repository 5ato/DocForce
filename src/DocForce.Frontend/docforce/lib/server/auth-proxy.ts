import { NextResponse, type NextRequest } from "next/server";
import {
  clearTokenCookies,
  isTokenPair,
  postBackend,
  setTokenCookies,
  type TokenPair,
} from "./backend";

function problemResponse(status: number, data: unknown) {
  // Пробрасываем ProblemDetails backend как есть (title/detail/errors),
  // но без токенов: на ошибке их в ответе быть не должно.
  return NextResponse.json(data ?? { title: "Error", status }, { status });
}

/**
 * Общий proxy для login/register: вызывает backend, при успехе кладёт
 * токены в httpOnly-cookie и возвращает клиенту только { ok: true }.
 */
export async function proxyAuthRequest(
  request: Request,
  backendPath: string,
  pickBody: (input: Record<string, unknown>) => Record<string, string> | null,
): Promise<NextResponse> {
  let input: unknown;
  try {
    input = await request.json();
  } catch {
    return problemResponse(400, {
      title: "Validation",
      detail: "Некорректный запрос.",
    });
  }

  if (typeof input !== "object" || input === null) {
    return problemResponse(400, {
      title: "Validation",
      detail: "Некорректный запрос.",
    });
  }

  const body = pickBody(input as Record<string, unknown>);
  if (!body) {
    return problemResponse(400, {
      title: "Validation",
      detail: "Заполните все обязательные поля.",
    });
  }

  let result: Awaited<ReturnType<typeof postBackend<TokenPair>>>;
  try {
    result = await postBackend<TokenPair>(backendPath, body);
  } catch {
    return problemResponse(502, {
      title: "BackendUnavailable",
      detail: "Сервер временно недоступен.",
    });
  }

  if (!result.ok) {
    return problemResponse(result.status, result.data);
  }

  if (!isTokenPair(result.data)) {
    return problemResponse(502, {
      title: "BackendUnavailable",
      detail: "Сервер вернул неожиданный ответ.",
    });
  }

  const response = NextResponse.json({ ok: true });
  setTokenCookies(response, result.data);
  return response;
}

/** Обновление пары токенов по refresh-cookie (ротация на стороне backend). */
export async function proxyRefresh(request: NextRequest): Promise<NextResponse> {
  const refreshToken = request.cookies.get("df_refresh")?.value;

  if (!refreshToken) {
    const response = problemResponse(401, {
      title: "Unauthorized",
      detail: "Нет сессии.",
    });
    clearTokenCookies(response);
    return response;
  }

  let result: Awaited<ReturnType<typeof postBackend<TokenPair>>>;
  try {
    result = await postBackend<TokenPair>("/api/v1/auth/refresh", {
      rawRefreshToken: refreshToken,
    });
  } catch {
    return problemResponse(502, {
      title: "BackendUnavailable",
      detail: "Сервер временно недоступен.",
    });
  }

  if (!result.ok || !isTokenPair(result.data)) {
    const response = problemResponse(
      result.ok ? 401 : result.status,
      result.ok ? { title: "Unauthorized", detail: "Сессия устарела." } : result.data,
    );
    clearTokenCookies(response);
    return response;
  }

  const response = NextResponse.json({ ok: true });
  setTokenCookies(response, result.data);
  return response;
}

/** Отзыв refresh-токена на backend (best effort) и очистка cookie. */
export async function proxyRevoke(request: NextRequest): Promise<NextResponse> {
  const refreshToken = request.cookies.get("df_refresh")?.value;

  if (refreshToken) {
    try {
      await postBackend("/api/v1/auth/revoke", {
        rawRefreshToken: refreshToken,
      });
    } catch {
      // Отзыв не удался (backend недоступен) — cookie всё равно очищаем.
    }
  }

  const response = NextResponse.json({ ok: true });
  clearTokenCookies(response);
  return response;
}
