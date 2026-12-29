const pageNumber = /^[1-9]\d*$/

// Anything else in the address means the first page.
export function readPage(search: URLSearchParams) {
  const value = search.get('page') ?? ''

  return pageNumber.test(value) ? Number(value) : 1
}

export function pageSearch(page: number) {
  return `?page=${page}`
}
