import type { Metadata } from "next";
import { AuthShell } from "@/components/auth/auth-shell";
import { RegisterForm } from "@/components/auth/register-form";
import { safeReturnTo } from "@/lib/auth-client";

export const metadata: Metadata = {
  title: "Регистрация",
  description:
    "Создайте аккаунт DocForce и первое сообщество для командной базы знаний.",
};

// returnTo берётся из query запроса — роут рендерится на запрос.
export const instant = false;

export default async function RegisterPage({
  searchParams,
}: {
  searchParams: Promise<{ returnTo?: string | string[] }>;
}) {
  const query = await searchParams;
  const returnTo = safeReturnTo(query.returnTo);

  return (
    <AuthShell
      title="Регистрация"
      intro="Создайте аккаунт, чтобы завести первое сообщество и пригласить в него команду."
    >
      <RegisterForm returnTo={returnTo} />
    </AuthShell>
  );
}
