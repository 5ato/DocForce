import type { Metadata } from "next";
import { InvitePage } from "@/components/invitations/invite-page";

export const metadata: Metadata = {
  title: "Приглашение в сообщество",
  description: "Примите приглашение и вступите в сообщество DocForce.",
};

// Страница публичная: гостям показываем вход/регистрацию с returnTo,
// авторизованным — предпросмотр по токену.
export default async function InviteRoute({
  params,
}: {
  params: Promise<{ token: string }>;
}) {
  const { token } = await params;

  return <InvitePage token={decodeURIComponent(token)} />;
}
