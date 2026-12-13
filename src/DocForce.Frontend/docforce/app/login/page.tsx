import type { Metadata } from "next";
import { AuthShell } from "@/components/auth/auth-shell";
import { LoginForm } from "@/components/auth/login-form";

export const metadata: Metadata = {
  title: "Вход",
  description: "Войдите в DocForce, чтобы открыть свои сообщества и страницы.",
};

export default function LoginPage() {
  return (
    <AuthShell
      title="Вход"
      intro="Войдите, чтобы вернуться к своим сообществам, страницам и голосованиям."
    >
      <LoginForm />
    </AuthShell>
  );
}
