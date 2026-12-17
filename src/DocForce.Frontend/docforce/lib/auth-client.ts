export type ProblemDetails = {
  title?: string | null;
  detail?: string | null;
  status?: number | string | null;
  errors?: Record<string, string[]> | null;
};

export type AuthSubmitResult =
  | { ok: true }
  | { ok: false; status: number; problem: ProblemDetails | null };

/**
 * Вызов Next proxy-роутов /api/auth/*. Токены на клиент не возвращаются:
 * при успехе сервер только ставит httpOnly-cookie.
 * status 0 — сеть/сервер недоступны (fetch бросил исключение).
 */
export async function submitAuth(
  path: string,
  body: Record<string, string>,
): Promise<AuthSubmitResult> {
  let response: Response;
  try {
    response = await fetch(path, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body),
    });
  } catch {
    return { ok: false, status: 0, problem: null };
  }

  if (response.ok) return { ok: true };

  let problem: ProblemDetails | null = null;
  try {
    problem = (await response.json()) as ProblemDetails;
  } catch {
    problem = null;
  }
  return { ok: false, status: response.status, problem };
}

const FIELD_ALIASES: Record<string, string> = {
  username: "username",
  password: "password",
  confirmpassword: "confirmPassword",
};

/** Достаёт ошибки полей из ProblemDetails (ключи в разных регистрах). */
export function fieldErrorsFromProblem(
  problem: ProblemDetails | null,
): Record<string, string> {
  const result: Record<string, string> = {};
  if (!problem?.errors) return result;
  for (const [key, messages] of Object.entries(problem.errors)) {
    const field = FIELD_ALIASES[key.toLowerCase()];
    const message = messages?.[0];
    if (field && message && !result[field]) {
      result[field] = message;
    }
  }
  return result;
}

export const NETWORK_ERROR_TEXT =
  "Не удалось связаться с сервером. Проверьте, что API запущен, и попробуйте ещё раз.";

/**
 * Безопасный внутренний путь возврата после входа/регистрации:
 * только относительные пути без `//`, без петель на auth-страницы.
 */
export function safeReturnTo(
  value: string | string[] | null | undefined,
): string {
  const raw = Array.isArray(value) ? value[0] : value;
  if (typeof raw !== "string") return "/home";
  const trimmed = raw.trim();
  if (
    !trimmed.startsWith("/") ||
    trimmed.startsWith("//") ||
    trimmed.includes("\\") ||
    trimmed.length > 512 ||
    trimmed === "/login" ||
    trimmed === "/register" ||
    trimmed.startsWith("/login?") ||
    trimmed.startsWith("/register?")
  ) {
    return "/home";
  }
  return trimmed;
}
