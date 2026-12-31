import { useSearchParams } from 'react-router'

import { addressOf, type Filters, readAddress } from './pageSearch'

export function useListAddress() {
  const [params, setParams] = useSearchParams()
  const address = readAddress(params)

  // Another search or filter starts at the first page.
  function narrow(change: Partial<Filters>, options?: { replace: boolean }) {
    setParams(addressOf({ ...address, ...change, page: 1 }), options)
  }

  return { address, narrow }
}
