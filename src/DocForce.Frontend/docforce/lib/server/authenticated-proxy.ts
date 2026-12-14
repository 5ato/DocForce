import { NextResponse, type NextRequest } from "next/server";
import {
  ACCESS_COOKIE,
  backendRequest,
  clearTokenCookies,
  isTokenPair,
  REFRESH_COOKIE,
  setTokenCookies,
  type BackendResult,
  type TokenPair,
} from "./backend";

function problemResponse(status: number, data: unknown) {
  return NextResponse.json(data ?? { title: "Error", status }, { status });
}

async function refreshTokens(
  rawRefreshToken: string,
): Promise<TokenPair | null> {
  try {
    const result = await backendRequest<TokenPair>("POST", "/api/v1/auth/refresh", {
      body: { rawRefreshToken },
    });
    return result.ok && isTokenPair(result.data) ? result.data : null;
  } catch {
    return null;
  }
}

type ProxyOptions = {
  method?: "GET" | "POST" | "PATCH" | "DELETE";
  body?: Record<string, unknown>;
  /** Белый список query-параметров, которые пробрасываются в backend. */
  queryKeys?: string[];
};

/**
 * Авторизованный proxy в backend: accessToken берётся из httpOnly-cookie,
 * при 401 один раз обновляем пару по refresh-cookie (ротированные токены
 * сразу пишутся обратно в cookie этого ответа) и повторяем запрос.
 * Ротировать refresh можно только здесь: в Server Component cookie не
 * установить, а повторное предъявление уже обменянного refresh backend
 * считает кражей и отзывает все сессии.
 */
export async function proxyAuthenticated(
  request: NextRequest,
  backendPath: string,
  options: ProxyOptions = {},
): Promise<NextResponse> {
  const method = options.method ?? "GET";

  const query = new URLSearchParams();
  for (const key of options.queryKeys ?? []) {
    const value = request.nextUrl.searchParams.get(key);
    if (value !== null && value !== "") query.set(key, value);
  }
  const suffix = query.toString() ? `?${query.toString()}` : "";
  const backendUrl = `${backendPath}${suffix}`;

  const accessToken = request.cookies.get(ACCESS_COOKIE)?.value;
  const refreshToken = request.cookies.get(REFRESH_COOKIE)?.value;

  if (!accessToken && !refreshToken) {
    const response = problemResponse(401, {
      title: "Unauthorized",
      detail: "Нет сессии.",
    });
    clearTokenCookies(response);
    return response;
  }

  const call = (token: string) =>
    backendRequest<unknown>(method, backendUrl, {
      body: options.body,
      accessToken: token,
    });

  let result: BackendResult<unknown>;
  let rotatedTokens: TokenPair | null = null;

  try {
    if (accessToken) {
      result = await call(accessToken);
    } else {
      result = { ok: false, status: 401, data: null };
    }

    if (!result.ok && result.status === 401 && refreshToken) {
      rotatedTokens = await refreshTokens(refreshToken);
      if (rotatedTokens) {
        result = await call(rotatedTokens.accessToken);
      }
    }
  } catch {
    return problemResponse(502, {
      title: "BackendUnavailable",
      detail: "Сервер временно недоступен.",
    });
  }

  if (!result.ok) {
    const response = problemResponse(result.status, result.data);
    if (result.status === 401) {
      clearTokenCookies(response);
    } else if (rotatedTokens) {
      // Пара уже ротирована на backend: старый refresh отозван, новый
      // обязательно сохраняем, иначе следующая ротация предъявит мёртвый
      // токен и backend сочтёт это кражей.
      setTokenCookies(response, rotatedTokens);
    }
    return response;
  }

  const response = NextResponse.json(result.data ?? { ok: true });
  if (rotatedTokens) setTokenCookies(response, rotatedTokens);
  return response;
}

export async function proxyAuthenticatedGet(
  request: NextRequest,
  backendPath: string,
  queryKeys: string[] = [],
): Promise<NextResponse> {
  return proxyAuthenticated(request, backendPath, {
    method: "GET",
    queryKeys,
  });
}
