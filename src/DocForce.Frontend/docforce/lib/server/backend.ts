import https from "node:https";
import http from "node:http";
import fs from "node:fs";
import path from "node:path";

/**
 * Серверный клиент к DocForce API. Используется ТОЛЬКО из Route Handlers.
 *
 * Токены сюда приходят из backend и сюда же уходят в httpOnly-cookie:
 * браузерный JS их никогда не видит (ни localStorage, ни sessionStorage).
 *
 * Dev-сертификат: backend в разработке сидит на self-signed сертификате
 * ASP.NET, которому Node по умолчанию не доверяет. Поэтому для localhost
 * подмешиваем экспортированный PEM:
 *   dotnet dev-certs https --export-path certs\docforce-dev.pem --format Pem
 * Файл можно переопределить через DOCFORCE_API_CA_PATH. В production
 * сертификат публичный, и ca не нужен.
 */

const API_BASE_URL =
  process.env.DOCFORCE_API_URL ?? "http://localhost:8080";

export const ACCESS_COOKIE = "df_access";
export const REFRESH_COOKIE = "df_refresh";

// Refresh в cookie живёт дольше access; реальный срок определяет backend,
// при протухании /refresh вернёт 401 и cookie будут очищены.
const REFRESH_MAX_AGE_SECONDS = 7 * 24 * 60 * 60;

let cachedCa: Buffer | undefined | null = null;

function loadCa(): Buffer | undefined {
  if (cachedCa !== null) return cachedCa;
  try {
    cachedCa = process.env.DOCFORCE_API_CA_PATH
      ? fs.readFileSync(
          /*turbopackIgnore: true*/ process.env.DOCFORCE_API_CA_PATH,
        )
      : fs.readFileSync(
          path.join(process.cwd(), "certs", "docforce-dev.pem"),
        );
  } catch {
    cachedCa = undefined;
  }
  return cachedCa;
}

export type TokenPair = {
  accessToken: string;
  refreshToken: string;
};

export type BackendResult<T> =
  | { ok: true; status: number; data: T }
  | { ok: false; status: number; data: unknown };

function parseJson(text: string): unknown {
  try {
    return JSON.parse(text) as unknown;
  } catch {
    return null;
  }
}

/**
 * Запрос в backend API. Бросает исключение только при сетевой недоступности
 * (backend лежит / TLS) — вызывающий код превращает это в 502.
 */
export function backendRequest<T>(
  method: "GET" | "POST" | "PATCH" | "DELETE",
  pathname: string,
  options?: {
    body?: Record<string, unknown>;
    accessToken?: string;
  },
): Promise<BackendResult<T>> {
  const url = new URL(pathname, API_BASE_URL);
  const payload = options?.body ? JSON.stringify(options.body) : null;

  const headers: Record<string, string> = {};
  if (payload !== null) {
    headers["Content-Type"] = "application/json";
    headers["Content-Length"] = String(Buffer.byteLength(payload));
  }
  if (options?.accessToken) {
    headers.Authorization = `Bearer ${options.accessToken}`;
  }

  return new Promise((resolve, reject) => {
    const isHttps = url.protocol === "https:";
    const client = isHttps ? https : http;

    const req = client.request(
      {
        hostname: url.hostname,
        port: url.port || (isHttps ? 443 : 80),
        path: `${url.pathname}${url.search}`,
        method,
        headers,
        ca: isHttps ? loadCa() : undefined,
      },
      (res) => {
        const chunks: Buffer[] = [];
        res.on("data", (chunk: Buffer) => chunks.push(chunk));
        res.on("end", () => {
          const text = Buffer.concat(chunks).toString("utf8");
          const data = text ? parseJson(text) : null;
          const status = res.statusCode ?? 502;
          if (status >= 200 && status < 300) {
            resolve({ ok: true, status, data: data as T });
          } else {
            resolve({ ok: false, status, data });
          }
        });
      },
    );
    req.on("error", reject);
    req.end(payload ?? undefined);
  });
}

export function postBackend<T>(
  pathname: string,
  body: Record<string, unknown>,
): Promise<BackendResult<T>> {
  return backendRequest<T>("POST", pathname, { body });
}

export function getBackend<T>(
  pathname: string,
  accessToken?: string,
): Promise<BackendResult<T>> {
  return backendRequest<T>("GET", pathname, { accessToken });
}

function jwtExpiresInSeconds(token: string): number {
  try {
    const payloadPart = token.split(".")[1];
    if (!payloadPart) return 3600;
    const payload = JSON.parse(
      Buffer.from(payloadPart, "base64url").toString("utf8"),
    ) as { exp?: number };
    if (typeof payload.exp !== "number") return 3600;
    const seconds = payload.exp - Math.floor(Date.now() / 1000);
    return seconds > 0 ? seconds : 3600;
  } catch {
    return 3600;
  }
}

type CookieOptions = {
  httpOnly: true;
  sameSite: "lax";
  path: "/";
  secure: boolean;
  maxAge: number;
};

export function cookieOptions(maxAge: number): CookieOptions {
  return {
    httpOnly: true,
    sameSite: "lax",
    path: "/",
    secure: process.env.NODE_ENV === "production",
    maxAge,
  };
}

export function setTokenCookies(
  // Минимальный контракт, совместимый с NextResponse и Response.
  response: {
    cookies: {
      set: (
        name: string,
        value: string,
        options: CookieOptions,
      ) => void;
    };
  },
  tokens: TokenPair,
) {
  response.cookies.set(
    ACCESS_COOKIE,
    tokens.accessToken,
    cookieOptions(jwtExpiresInSeconds(tokens.accessToken)),
  );
  response.cookies.set(
    REFRESH_COOKIE,
    tokens.refreshToken,
    cookieOptions(REFRESH_MAX_AGE_SECONDS),
  );
}

export function clearTokenCookies(response: {
  cookies: {
    set: (
      name: string,
      value: string,
      options: CookieOptions,
    ) => void;
  };
}) {
  response.cookies.set(ACCESS_COOKIE, "", cookieOptions(0));
  response.cookies.set(REFRESH_COOKIE, "", cookieOptions(0));
}

export function isTokenPair(value: unknown): value is TokenPair {
  if (typeof value !== "object" || value === null) return false;
  const record = value as Record<string, unknown>;
  return (
    typeof record.accessToken === "string" &&
    record.accessToken.length > 0 &&
    typeof record.refreshToken === "string" &&
    record.refreshToken.length > 0
  );
}
