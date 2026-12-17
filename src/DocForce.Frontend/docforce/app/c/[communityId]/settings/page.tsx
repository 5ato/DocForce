import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { CommunitySettingsPage } from "@/components/community/community-settings-page";

export const metadata: Metadata = {
  title: "Настройки сообщества",
  description: "Название сообщества, выход из него и удаление.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function CommunitySettingsRoute({
  params,
}: {
  params: Promise<{ communityId: string }>;
}) {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  const { communityId } = await params;

  return <CommunitySettingsPage communityId={communityId} />;
}
