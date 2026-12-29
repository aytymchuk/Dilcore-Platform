import { House, ShoppingCart, Truck, Users } from 'lucide-react'
import { useRef } from 'react'
import { createMemoryRouter, RouterProvider, useLocation } from 'react-router'
import { beforeEach, expect, test } from 'vitest'
import { page, userEvent } from 'vitest/browser'

import '@/shared/styles/global.css'
import { renderWithServices, testServices } from '@/shared/testing/services'

import { MainMenu } from './MainMenu'
import type { MenuGroup } from './menu'
import { useMenuState } from './menuContext'
import { MenuStateProvider } from './MenuStateProvider'

const menu: MenuGroup[] = [
  {
    items: [
      { id: 'home', label: 'Home', icon: House, to: '/', end: true },
      {
        id: 'customers',
        label: 'Customers',
        icon: Users,
        to: '/customers',
        items: [
          {
            id: 'new',
            label: 'New this month',
            to: '/new',
            items: [{ id: 'week', label: 'This week', to: '/week' }],
          },
        ],
      },
      { id: 'orders', label: 'Orders', icon: ShoppingCart, to: '/orders' },
    ],
  },
  {
    heading: 'Operations',
    items: [
      {
        id: 'deliveries',
        label: 'Deliveries',
        icon: Truck,
        items: [{ id: 'routes', label: 'Routes', to: '/routes' }],
      },
    ],
  },
]

function Page() {
  return <h1>At {useLocation().pathname}</h1>
}

// Stands in for the assistant, which collapses the menu while it is open.
function Holder() {
  const { collapseForNow } = useMenuState()
  const release = useRef(() => {})

  return (
    <>
      <button onClick={() => (release.current = collapseForNow())}>Hold</button>
      <button onClick={() => release.current()}>Release</button>
    </>
  )
}

async function renderMenu(path = '/', services = testServices()) {
  const element = (
    <MenuStateProvider userId="ada">
      <MainMenu label="App" menu={menu}>
        <Page />
        <Holder />
      </MainMenu>
    </MenuStateProvider>
  )
  const router = createMemoryRouter([{ path: '*', element }], { initialEntries: [path] })
  const screen = await renderWithServices(<RouterProvider router={router} />, services)

  return { screen, router, services, nav: screen.getByRole('navigation', { name: 'App' }) }
}

const link = (name: string) => page.getByRole('link', { name, exact: true })
const button = (name: string) => page.getByRole('button', { name, exact: true })
const heading = (path: string) => page.getByRole('heading', { name: `At ${path}`, exact: true })

beforeEach(async () => {
  await page.viewport(1024, 700)
})

test('MainMenu_Wide_ShowsItemsUnderTheirGroupHeadingsOnTheLeft', async () => {
  // Act
  const { nav } = await renderMenu()

  // Assert
  await expect.element(link('Home')).toHaveAttribute('aria-current', 'page')
  await expect.element(nav.getByText('Operations')).toBeVisible()
  expect(link('New this month').query()).toBeNull()
  const menuBox = nav.element().getBoundingClientRect()
  expect(menuBox.right).toBeLessThanOrEqual(heading('/').element().getBoundingClientRect().left)
})

test('MainMenu_NameOfAnItemWithAPage_OpensThePageAndTheBranch', async () => {
  // Arrange
  await renderMenu()

  // Act
  await link('Customers').click()

  // Assert
  await expect.element(heading('/customers')).toBeVisible()
  await expect.element(link('New this month')).toBeVisible()
  await expect.element(link('Customers')).toHaveAttribute('aria-current', 'page')
})

test('MainMenu_Chevron_OpensAndClosesTheBranchWithoutLeavingThePage', async () => {
  // Arrange
  await renderMenu()
  const chevron = button('Items in Customers')

  // Act
  await chevron.click()

  // Assert
  await expect.element(chevron).toHaveAttribute('aria-expanded', 'true')
  await expect.element(link('New this month')).toBeVisible()
  await expect.element(heading('/')).toBeVisible()
  await chevron.click()
  await expect.element(link('New this month')).not.toBeInTheDocument()
})

test('MainMenu_RowOfAnItemWithoutAPage_OpensAndClosesTheBranch', async () => {
  // Arrange
  await renderMenu()
  const row = button('Deliveries')

  // Act
  await row.click()

  // Assert
  await expect.element(link('Routes')).toBeVisible()
  await row.click()
  await expect.element(link('Routes')).not.toBeInTheDocument()
})

test('MainMenu_AtAThirdLevelPage_StartsWithItsBranchesOpen', async () => {
  // Act
  await renderMenu('/week')

  // Assert
  await expect.element(link('This week')).toHaveAttribute('aria-current', 'page')
  await expect.element(button('Items in New this month')).toHaveAttribute('aria-expanded', 'true')
})

test('MainMenu_LeavingAnOpenBranch_KeepsItOpen', async () => {
  // Arrange
  await renderMenu('/new')

  // Act
  await link('Orders').click()

  // Assert
  await expect.element(heading('/orders')).toBeVisible()
  await expect.element(link('New this month')).toBeVisible()
})

test('MainMenu_NavigatingIntoAClosedBranch_OpensIt', async () => {
  // Arrange
  const { router } = await renderMenu()

  // Act
  await router.navigate('/routes')

  // Assert
  await expect.element(link('Routes')).toHaveAttribute('aria-current', 'page')
})

test('MainMenu_CollapseButton_NarrowsTheMenuAndRemembersItForTheUser', async () => {
  // Arrange
  const { nav, services } = await renderMenu()

  // Act
  await button('Collapse menu').click()

  // Assert
  await expect.element(button('Expand menu')).toBeVisible()
  expect(nav.element().getBoundingClientRect().width).toBe(56)
  expect(services.menuStore.isCollapsed('ada')).toBe(true)
  await button('Expand menu').click()
  await expect.element(button('Collapse menu')).toBeVisible()
  expect(services.menuStore.isCollapsed('ada')).toBe(false)
})

async function renderCollapsed(path = '/') {
  const services = testServices()
  services.menuStore.setCollapsed('ada', true)

  return renderMenu(path, services)
}

test('MainMenu_CollapsedIconHovered_ShowsATooltipWithItsName', async () => {
  // Arrange
  const { screen } = await renderCollapsed()

  // Act
  await link('Orders').hover()

  // Assert
  await expect.element(screen.getByRole('tooltip')).toHaveTextContent('Orders')
})

test('MainMenu_CollapsedIconFocused_ShowsATooltipThatEscapeHides', async () => {
  // Arrange
  const { screen } = await renderCollapsed()

  // Act
  await userEvent.tab()

  // Assert
  await expect.element(screen.getByRole('tooltip')).toHaveTextContent('Home')
  await userEvent.keyboard('{Escape}')
  await expect.element(screen.getByRole('tooltip')).not.toBeInTheDocument()
})

test('MainMenu_CollapsedItemWithAPage_OpensAFlyoutWithThePageFirst', async () => {
  // Arrange
  const { screen } = await renderCollapsed('/new')
  const trigger = button('Customers')
  await expect.element(trigger).toHaveAttribute('aria-current', 'true')

  // Act
  await trigger.click()

  // Assert
  const flyout = screen.getByRole('dialog', { name: 'Customers' })
  await expect.element(flyout).toBeVisible()
  const links = flyout.getByRole('link').elements()
  expect(links.map((item) => item.textContent)).toEqual([
    'Customers',
    'New this month',
    'This week',
  ])
  await userEvent.keyboard('{Escape}')
  await expect.element(flyout).not.toBeInTheDocument()
})

test('MainMenu_CollapsedItemWithoutAPage_HeadsTheFlyoutWithItsName', async () => {
  // Arrange
  const { screen } = await renderCollapsed()

  // Act
  await button('Deliveries').click()

  // Assert
  const flyout = screen.getByRole('dialog', { name: 'Deliveries' })
  await expect.element(flyout.getByText('Deliveries')).toBeVisible()
  await flyout.getByRole('link', { name: 'Routes' }).click()
  await expect.element(heading('/routes')).toBeVisible()
  await expect.element(flyout).not.toBeInTheDocument()
})

test('MainMenu_Keyboard_WorksTheChevronAndTheCollapseButton', async () => {
  // Arrange
  await renderMenu()

  // Act
  ;(button('Items in Customers').element() as HTMLElement).focus()
  await userEvent.keyboard('{Enter}')

  // Assert
  await expect.element(link('New this month')).toBeVisible()
  ;(button('Collapse menu').element() as HTMLElement).focus()
  await userEvent.keyboard(' ')
  await expect.element(button('Expand menu')).toBeVisible()
})

test('MainMenu_HeldCollapsed_BringsBackTheChoiceOnRelease', async () => {
  // Arrange
  const { services } = await renderMenu()

  // Act
  await button('Hold').click()

  // Assert
  await expect.element(button('Expand menu')).toBeVisible()
  expect(services.menuStore.isCollapsed('ada')).toBe(false)
  await button('Release').click()
  await expect.element(button('Collapse menu')).toBeVisible()
})

test('MainMenu_ExpandedWhileHeld_StaysExpanded', async () => {
  // Arrange
  await renderMenu()
  await button('Hold').click()

  // Act
  await button('Expand menu').click()

  // Assert
  await expect.element(button('Collapse menu')).toBeVisible()
})
