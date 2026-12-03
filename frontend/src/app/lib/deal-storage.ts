const DEALS_LAST_VISIT_KEY = 'scrapgo:deals:lastVisit';

/**
 * Gets the timestamp of the last visit to the Deal Pipeline page.
 * Returns ISO string or null if never visited.
 */
export function getDealsLastVisit(): string | null {
    if (typeof window === 'undefined') return null;
    try {
        return localStorage.getItem(DEALS_LAST_VISIT_KEY);
    } catch {
        return null;
    }
}

/**
 * Sets the timestamp of the last visit to the Deal Pipeline page.
 * Uses current time in ISO format.
 */
export function setDealsLastVisit(): void {
    if (typeof window === 'undefined') return;
    try {
        localStorage.setItem(DEALS_LAST_VISIT_KEY, new Date().toISOString());
    } catch {
        // Ignore localStorage errors (private browsing, quota exceeded, etc.)
    }
}

/**
 * Checks if there are new deals since the last visit.
 * This is a client-side heuristic; the server also supports `since` parameter.
 */
export function hasNewDealsSinceLastVisit(
    deals: Array<{ dateCreated?: string | null }>,
    lastVisit = getDealsLastVisit()
): boolean {
    if (!lastVisit || deals.length === 0) return false;

    const lastVisitTime = new Date(lastVisit).getTime();
    return deals.some(deal => {
        if (!deal.dateCreated) return false;
        const dealTime = new Date(deal.dateCreated).getTime();
        return dealTime > lastVisitTime;
    });
}