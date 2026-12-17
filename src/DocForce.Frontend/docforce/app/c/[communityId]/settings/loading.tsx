export default function CommunitySettingsLoading() {
  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
      aria-hidden
    >
      <div
        style={{
          height: "48px",
          borderBottom: "1px solid var(--border)",
        }}
      >
        <div className="mx-auto flex h-full max-w-[820px] items-center px-4 md:px-8">
          <div className="skeleton w-32" />
        </div>
      </div>
      <div className="mx-auto max-w-[820px] space-y-4 px-4 pt-12 md:px-8">
        <div className="skeleton w-56" style={{ height: "30px" }} />
        <div className="skeleton w-full" style={{ height: "160px" }} />
        <div className="skeleton w-full" style={{ height: "140px" }} />
      </div>
    </div>
  );
}
