// Notification deep-links point at a campaign page in one of two shapes:
//   /campaigns/{address}   — the public/published campaign page
//   /creator/draft/{id}    — the creator's draft/publish page
// Both are keyed in the campaign query (qk.campaign) by their last path segment (address or id).
// Extract it so a notification click can refresh that campaign's cache. This matters when the user
// is ALREADY on the target route: react-router's navigate() to the current URL is a no-op, so the
// page won't refetch on its own — e.g. clicking "draft approved" while sitting on that draft must
// surface the publish step. Returns null for non-campaign links (e.g. /creator/appeals).
export function campaignKeyFromLink(link: string | null | undefined): string | null {
  if (!link) return null;
  const m = /^\/(?:campaigns|creator\/draft)\/([^/?#]+)/.exec(link);
  return m ? m[1] : null;
}
