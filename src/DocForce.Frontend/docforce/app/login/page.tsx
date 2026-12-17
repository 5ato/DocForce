import type { Metadata } from "next";
import { AuthShell } from "@/components/auth/auth-shell";
import { LoginForm } from "@/components/auth/login-form";
import { safeReturnTo } from "@/lib/auth-client";

export const metadata: Metadata = {
  title: "Вход",
  description: "Войдите в DocForce, чтобы открыть свои сообщества и страницы.",
};

// returnTo берётся из query запроса — роут рендерится на запрос.
export const instant = false;

export default async function LoginPage({
  searchParams,
}: {
  searchParams: Promise<{ returnTo?: string | string[] }>;
}) {
  const query = await searchParams;
  const returnTo = safeReturnTo(query.returnTo);

  return (
    <AuthShell
      title="Вход"
      intro="Войдите, чтобы вернуться к своим сообществам, страницам и голосованиям."
    >
      <LoginForm returnTo={returnTo} />
    </AuthShell>
  );
}
