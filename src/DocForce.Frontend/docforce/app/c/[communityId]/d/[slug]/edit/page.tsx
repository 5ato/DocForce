import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { ProposalEditPage } from "@/components/proposals/proposal-edit-page";

export const metadata: Metadata = {
  title: "Предложить правку",
  description: "Предложите правку страницы — она вступит в силу после голосования.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function ProposalEditRoute({
  params,
}: {
  params: Promise<{ communityId: string; slug: string }>;
}) {
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    !cookieStore.get("df_access")?.value &&
    !cookieStore.get("df_refresh")?.value
  ) {
    redirect("/login");
  }

  const { communityId, slug } = await params;

  return (
    <ProposalEditPage
      communityId={communityId}
      slug={decodeURIComponent(slug).toLowerCase()}
    />
  );
}
