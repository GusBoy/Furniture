/**
 * The platform does not expose `sort_order` or `total_sold`, but it can return a category in
 * FEATURED and BEST_SELLING order. The client only compares these two numbers, so ranks that keep
 * that order are enough: no ties, nothing absolute.
 */

/** Position in the FEATURED order, 0 = first. Smaller sorts first, like `sort_order`. */
export function featuredRanks(idsInFeaturedOrder) {
  return new Map(idsInFeaturedOrder.map((id, index) => [id, index]));
}

/** Larger = sells better, like `total_sold`: the best seller gets the count of products, the worst gets 1. */
export function bestSellingRanks(idsInBestSellingOrder) {
  const total = idsInBestSellingOrder.length;
  return new Map(idsInBestSellingOrder.map((id, index) => [id, total - index]));
}
