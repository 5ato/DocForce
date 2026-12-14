import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { ProposalsPage } from "@/components/proposals/proposals-page";

export const metadata: Metadata = {
  title: "Открытые предложения",
  description: "Открытые предложения правок документа в DocForce.",
};

// Доступ зависит от cookie из запроса — роут рендерится на запрос.
export const instant = false;

export default async function ProposalsRoute({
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
    <ProposalsPage
      communityId={communityId}
      slug={decodeURIComponent(slug).toLowerCase()}
    />
  );
}
