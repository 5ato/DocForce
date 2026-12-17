import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { InvitationsPage } from "@/components/community/invitations-page";

export const metadata: Metadata = {
  title: "Приглашения сообщества",
  description: "Ссылки-приглашения сообщества DocForce: создание и отзыв.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function InvitationsRoute({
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

  return <InvitationsPage communityId={communityId} />;
}
