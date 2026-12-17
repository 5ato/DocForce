"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CircleAlert } from "lucide-react";
import {
  fieldErrorsFromProblem,
  NETWORK_ERROR_TEXT,
  submitAuth,
} from "@/lib/auth-client";
import { PasswordInput } from "./password-input";

const FIELD_IDS = {
  username: "reg-username",
  password: "reg-password",
  confirmPassword: "reg-confirm-password",
} as const;

export function RegisterForm({ returnTo = "/home" }: { returnTo?: string }) {
  const router = useRouter();
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  function focusFirstError(errors: Record<string, string>) {
    for (const field of ["username", "password", "confirmPassword"] as const) {
      if (errors[field]) {
        document.getElementById(FIELD_IDS[field])?.focus();
        return;
      }
    }
  }

  function validate(values: {
    username: string;
    password: string;
    confirmPassword: string;
  }) {
    const errors: Record<string, string> = {};
    if (!values.username.trim()) errors.username = "Укажите имя пользователя";
    if (!values.password) errors.password = "Укажите пароль";
    if (!values.confirmPassword) {
      errors.confirmPassword = "Повторите пароль";
    } else if (values.password && values.password !== values.confirmPassword) {
      errors.confirmPassword = "Пароли не совпадают";
    }
    return errors;
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);

    const errors = validate({ username, password, confirmPassword });
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) {
      focusFirstError(errors);
      return;
    }

    setPending(true);
    const result = await submitAuth("/api/auth/register", {
      username: username.trim(),
      password,
      confirmPassword,
    });

    if (result.ok) {
      router.push(returnTo);
      router.refresh();
      return;
    }

    setPending(false);

    if (result.status === 409) {
      const message = "Это имя пользователя уже занято";
      setFieldErrors({ username: message });
      focusFirstError({ username: message });
      return;
    }

    if (result.status === 400 || result.status === 422) {
      const mapped = fieldErrorsFromProblem(result.problem);
      const detail = result.problem?.detail ?? "";
      if (/password/i.test(detail) && /match|совпад|equal/i.test(detail)) {
        mapped.confirmPassword =
          mapped.confirmPassword ?? "Пароли не совпадают";
      }
      if (Object.keys(mapped).length > 0) {
        setFieldErrors(mapped);
        focusFirstError(mapped);
      } else {
        setFormError("Проверьте введённые данные и попробуйте ещё раз");
      }
      return;
    }

    setFormError(
      result.status === 0 || result.status === 502
        ? NETWORK_ERROR_TEXT
        : "Не удалось создать аккаунт. Попробуйте ещё раз",
    );
  }

  const values = { username, password, confirmPassword };

  return (
    <form onSubmit={onSubmit} noValidate>
      {formError && (
        <p className="notice notice-error mb-4 flex items-start gap-2 text-[13px] leading-[18px]" role="alert">
          <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
          <span>{formError}</span>
        </p>
      )}

      <div className="space-y-4">
        <div>
          <label className="label" htmlFor="reg-username">
            Имя пользователя
          </label>
          <input
            id="reg-username"
            name="username"
            className="input"
            autoComplete="username"
            autoCapitalize="off"
            autoCorrect="off"
            spellCheck={false}
            value={username}
            onChange={(event) => {
              setUsername(event.target.value);
              if (fieldErrors.username) {
                setFieldErrors((prev) => ({ ...prev, username: "" }));
              }
            }}
            onBlur={() =>
              setFieldErrors((prev) => ({
                ...prev,
                username: validate(values).username ?? "",
              }))
            }
            aria-invalid={fieldErrors.username ? true : undefined}
            aria-describedby={
              fieldErrors.username ? "reg-username-error" : undefined
            }
          />
          {fieldErrors.username && (
            <p id="reg-username-error" className="field-error">
              {fieldErrors.username}
            </p>
          )}
        </div>

        <div>
          <PasswordInput
            id="reg-password"
            label="Пароль"
            name="password"
            autoComplete="new-password"
            value={password}
            onChange={(value) => {
              setPassword(value);
              if (fieldErrors.password) {
                setFieldErrors((prev) => ({ ...prev, password: "" }));
              }
            }}
            onBlur={() =>
              setFieldErrors((prev) => ({
                ...prev,
                password: validate(values).password ?? "",
              }))
            }
            invalid={Boolean(fieldErrors.password)}
            describedBy={
              fieldErrors.password ? "reg-password-error" : undefined
            }
          />
          {fieldErrors.password && (
            <p id="reg-password-error" className="field-error">
              {fieldErrors.password}
            </p>
          )}
        </div>

        <div>
          <PasswordInput
            id="reg-confirm-password"
            label="Повтор пароля"
            name="confirmPassword"
            autoComplete="new-password"
            value={confirmPassword}
            onChange={(value) => {
              setConfirmPassword(value);
              if (fieldErrors.confirmPassword) {
                setFieldErrors((prev) => ({
                  ...prev,
                  confirmPassword: "",
                }));
              }
            }}
            onBlur={() =>
              setFieldErrors((prev) => ({
                ...prev,
                confirmPassword: validate(values).confirmPassword ?? "",
              }))
            }
            invalid={Boolean(fieldErrors.confirmPassword)}
            describedBy={
              fieldErrors.confirmPassword
                ? "reg-confirm-password-error"
                : undefined
            }
          />
          {fieldErrors.confirmPassword && (
            <p id="reg-confirm-password-error" className="field-error">
              {fieldErrors.confirmPassword}
            </p>
          )}
        </div>
      </div>

      <button
        type="submit"
        className="btn btn-primary mt-6 w-full"
        disabled={pending}
        aria-busy={pending}
      >
        {pending ? "Создаём аккаунт…" : "Создать аккаунт"}
      </button>

      <p className="mt-6 text-center text-[13px] leading-[18px]">
        <span style={{ color: "var(--muted)" }}>Уже есть аккаунт? </span>
        <Link
          href={
            returnTo !== "/home"
              ? `/login?returnTo=${encodeURIComponent(returnTo)}`
              : "/login"
          }
        >
          Войти
        </Link>
      </p>
    </form>
  );
}
