export type Filters = {
  search: string
  tags: string[]
  // Only the entities that are a base and nothing else.
  baseOnly: boolean
}

// What the address of the list holds.
export type Address = Filters & { page: number }

export const noFilters: Filters = { search: '', tags: [], baseOnly: false }

const pageNumber = /^[1-9]\d*$/

// Anything else in the address means the first page.
function readPage(search: URLSearchParams) {
  const value = search.get('page') ?? ''

  return pageNumber.test(value) ? Number(value) : 1
}

export function readAddress(search: URLSearchParams): Address {
  return {
    page: readPage(search),
    search: search.get('search')?.trim() ?? '',
    tags: search.getAll('tag').filter((tag) => tag.length > 0),
    baseOnly: search.get('baseOnly') === 'true',
  }
}

export function isFiltered({ search, tags, baseOnly }: Filters) {
  return search.length > 0 || tags.length > 0 || baseOnly
}

// The same words name the parts in the address and in the request to the BFF.
export function addressOf({ page, search, tags, baseOnly }: Address) {
  const params = new URLSearchParams({ page: String(page) })
  if (search) {
    params.set('search', search)
  }

  tags.forEach((tag) => params.append('tag', tag))
  if (baseOnly) {
    params.set('baseOnly', 'true')
  }

  return `?${params}`
}
