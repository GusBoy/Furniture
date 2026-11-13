/** Storefront GraphQL allows at most 50 items in any list, nested ones included (checked on orange5). */
export const PAGE_SIZE = 50;

/** Lists that can be cut at 50 items; the adapter reports products where one of them was. */
export const BOUNDED_LISTS = ['productOptions', 'customFields', 'categories', 'variants'];

const PRODUCT_NODE = `
  entityId sku name path
  brand { entityId name }
  defaultImage { url(width: 500) }
  prices { price { value } basePrice { value } salePrice { value } retailPrice { value } }
  width { value } height { value } depth { value } weight { value }
  categories(first: ${PAGE_SIZE}) { pageInfo { hasNextPage } edges { node { entityId name path } } }
  customFields(first: ${PAGE_SIZE}) { pageInfo { hasNextPage } edges { node { name value } } }
  productOptions(first: ${PAGE_SIZE}) {
    pageInfo { hasNextPage }
    edges { node { __typename displayName isVariantOption
      ... on MultipleChoiceOption { values(first: ${PAGE_SIZE}) { pageInfo { hasNextPage } edges { node { label } } } } } }
  }
  variants(first: ${PAGE_SIZE}) { pageInfo { hasNextPage } edges { node { prices { price { value } } } } }`;

/** `sort` is one of the platform values: FEATURED, BEST_SELLING, A_TO_Z, ... */
export const CATEGORY_PRODUCTS_QUERY = `
  query CategoryProducts($categoryId: Int!, $cursor: String, $sort: SearchProductsSortInput) {
    site { search { searchProducts(filters: { categoryEntityId: $categoryId }, sort: $sort) {
      products(first: ${PAGE_SIZE}, after: $cursor) {
        pageInfo { hasNextPage endCursor }
        edges { node { ${PRODUCT_NODE} } }
      }
    } } }
  }`;

/** Products of a category within a price range, with the range's total: used to load big categories in parallel. */
export const CATEGORY_PRICE_RANGE_QUERY = `
  query CategoryPriceRange($categoryId: Int!, $min: Float, $max: Float, $cursor: String) {
    site { search { searchProducts(filters: { categoryEntityId: $categoryId, price: { minPrice: $min, maxPrice: $max } }, sort: FEATURED) {
      products(first: ${PAGE_SIZE}, after: $cursor) {
        pageInfo { hasNextPage endCursor }
        collectionInfo { totalItems }
        edges { node { ${PRODUCT_NODE} } }
      }
    } } }
  }`;

/** Products matching a search phrase, in the platform's order for `sort` (RELEVANCE is the platform default for search). */
export const SEARCH_PRODUCTS_QUERY = `
  query SearchProducts($term: String!, $cursor: String, $sort: SearchProductsSortInput) {
    site { search { searchProducts(filters: { searchTerm: $term }, sort: $sort) {
      products(first: ${PAGE_SIZE}, after: $cursor) {
        pageInfo { hasNextPage endCursor }
        edges { node { ${PRODUCT_NODE} } }
      }
    } } }
  }`;

/** Products matching a search phrase within a price range, with the range's total (parallel loading of big results). */
export const SEARCH_PRICE_RANGE_QUERY = `
  query SearchPriceRange($term: String!, $min: Float, $max: Float, $cursor: String) {
    site { search { searchProducts(filters: { searchTerm: $term, price: { minPrice: $min, maxPrice: $max } }) {
      products(first: ${PAGE_SIZE}, after: $cursor) {
        pageInfo { hasNextPage endCursor }
        collectionInfo { totalItems }
        edges { node { ${PRODUCT_NODE} } }
      }
    } } }
  }`;

/** How many products match a search phrase (one tiny request). */
export const SEARCH_TOTAL_QUERY = `
  query SearchTotal($term: String!) {
    site { search { searchProducts(filters: { searchTerm: $term }) {
      products(first: 1) { collectionInfo { totalItems } }
    } } }
  }`;

/** How many products the platform lists for a category (one tiny request). */
export const CATEGORY_TOTAL_QUERY = `
  query CategoryTotal($categoryId: Int!) {
    site { search { searchProducts(filters: { categoryEntityId: $categoryId }) {
      products(first: 1) { collectionInfo { totalItems } }
    } } }
  }`;

/** Only identity and order of products: used to turn the platform's sort order into ranks. */
export const CATEGORY_ORDER_QUERY = `
  query CategoryOrder($categoryId: Int!, $cursor: String, $sort: SearchProductsSortInput) {
    site { search { searchProducts(filters: { categoryEntityId: $categoryId }, sort: $sort) {
      products(first: ${PAGE_SIZE}, after: $cursor) {
        pageInfo { hasNextPage endCursor }
        edges { node { entityId } }
      }
    } } }
  }`;

// The platform rejects queries above a complexity of 10000: three levels fit on orange5, four do not.
const TREE_DEPTH = 3;
// The last level asks only for the ids of deeper children, so deeper branches are noticed and fetched separately.
const treeLevel = (depth) => `entityId name path productCount children { ${depth > 1 ? treeLevel(depth - 1) : 'entityId'} }`;

/** The top of the category tree, CATEGORY_TREE_DEPTH levels. */
export const CATEGORY_TREE_QUERY = `{ site { categoryTree { ${treeLevel(TREE_DEPTH)} } } }`;
/** A branch below a node: returns that node with its subtree, CATEGORY_TREE_DEPTH levels. */
export const CATEGORY_SUBTREE_QUERY = `query Subtree($root: Int!) { site { categoryTree(rootEntityId: $root) { ${treeLevel(TREE_DEPTH)} } } }`;
export const CATEGORY_TREE_DEPTH = TREE_DEPTH;
