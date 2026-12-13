import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { ProfilePage } from "@/components/profile/profile-page";

export const metadata: Metadata = {
  title: "Профиль",
  description: "Профиль пользователя DocForce: имя и дата регистрации.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function ProfileRoute() {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  return <ProfilePage />;
}
