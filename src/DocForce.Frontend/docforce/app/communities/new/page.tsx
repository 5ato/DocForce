import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { AuthShell } from "@/components/auth/auth-shell";
import { CreateCommunityForm } from "@/components/communities/create-community-form";

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export const metadata: Metadata = {
  title: "Новое сообщество",
  description: "Создайте сообщество в DocForce и пригласите команду.",
};

export default async function NewCommunityPage() {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  return (
    <AuthShell
      title="Создать сообщество"
      intro="Вы станете владельцем и участником с ролью Maintainer. Вместе с сообществом создадутся роли Reader, Contributor и Maintainer."
    >
      <CreateCommunityForm />
    </AuthShell>
  );
}
