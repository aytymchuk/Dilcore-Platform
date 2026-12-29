import { House } from 'lucide-react'
import { expect, test } from 'vitest'

import { currentTrail, type MenuGroup } from './menu'

const menu: MenuGroup[] = [
  {
    items: [
      { id: 'home', label: 'Home', icon: House, to: '/w/acme', end: true },
      {
        id: 'customers',
        label: 'Customers',
        icon: House,
        to: '/w/acme/customers',
        items: [{ id: 'new', label: 'New', to: '/w/acme/new' }],
      },
    ],
  },
]

test.each([
  ['AreaRoot', '/w/acme', ['home']],
  ['TrailingSlash', '/w/acme/', ['home']],
  ['NestedItem', '/w/acme/new', ['customers', 'new']],
  ['PageBelowAnItem', '/w/acme/customers/42', ['customers']],
  ['PageBelowAnEndItem', '/w/acme/unknown', []],
])('currentTrail_%s_ReturnsTheItemsToTheCurrentPage', (_, pathname, expected) => {
  // Act & Assert
  expect(currentTrail(menu, pathname)).toEqual(expected)
})
