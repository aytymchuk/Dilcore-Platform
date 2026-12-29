// Checks the running container and its image. Usage: make docker-smoke
const assert = require('node:assert/strict')
const { execFileSync } = require('node:child_process')
const { setTimeout: sleep } = require('node:timers/promises')
const { chromium, request } = require('playwright')

const [baseURL, name] = process.argv.slice(2)
const startAttempts = 30
const pages = ['/', '/workspaces/acme']
// Signed-out users are sent away from every other page, to Clerk or to this one.
const signedOutPage = '/login-failed'
const appFetch = { 'Sec-Fetch-Site': 'same-origin', 'X-CSRF': '1' }

const docker = (...args) => execFileSync('docker', args, { encoding: 'utf8' }).trim()

async function waitForHealth(http) {
  for (let attempt = 1; ; attempt++) {
    try {
      const response = await http.get('/health')
      assert.equal(response.status(), 200)
      return
    } catch (error) {
      if (attempt === startAttempts) {
        throw error
      }

      await sleep(1000)
    }
  }
}

function checkSecurityHeaders(response) {
  const headers = response.headers()
  assert.match(headers['content-security-policy'] ?? '', /default-src 'self'/)
  assert.match(headers['content-security-policy'], /frame-ancestors 'none'/)
  assert.equal(headers['x-content-type-options'], 'nosniff')
  assert.equal(headers['referrer-policy'], 'strict-origin-when-cross-origin')
}

async function checkResponses(http) {
  let html = ''

  for (const path of pages) {
    const response = await http.get(path)
    assert.equal(response.status(), 200, path)
    checkSecurityHeaders(response)
    html = await response.text()
    assert.match(html, /id="root"/, path)
  }

  const asset = await http.get(html.match(/src="(\/assets\/[^"]+\.js)"/)[1])
  assert.equal(asset.status(), 200)
  assert.match(asset.headers()['cache-control'], /immutable/)

  for (const path of ['/api/unknown', '/api/users/me', '/api/tenants']) {
    assert.equal((await http.get(path, { headers: appFetch })).status(), 404, path)
  }
}

// Without the app's header a BFF endpoint answers 403, and without a session 401.
async function checkAccess(http) {
  for (const path of ['/bff/session', '/bff/profile', '/bff/workspaces']) {
    assert.equal((await http.get(path)).status(), 403, path)
    const signedOut = await http.get(path, { headers: appFetch, maxRedirects: 0 })
    assert.equal(signedOut.status(), 401, path)
  }
}

// What the browser saw, for a failure that only happens in CI.
function recordEvents(page) {
  const events = []
  page.on('pageerror', (error) => events.push(`page error: ${error.message}`))
  page.on('console', (message) => events.push(`console ${message.type()}: ${message.text()}`))
  page.on('response', (response) => events.push(`${response.status()} ${response.url()}`))
  page.on('requestfailed', (request) => events.push(`${request.failure()?.errorText} ${request.url()}`))

  return events
}

async function report(page, events) {
  console.error(`The browser saw:\n${events.join('\n')}`)
  console.error(`The page was:\n${await page.content()}`)
}

// Headers alone do not show whether the policy breaks the app, so load it in a browser.
async function checkBrowser() {
  const browser = await chromium.launch()

  try {
    const page = await browser.newPage({ baseURL, ignoreHTTPSErrors: true })
    const events = recordEvents(page)
    const problems = []
    page.on('pageerror', (error) => problems.push(error.message))
    await page.exposeFunction('reportViolation', (violation) => problems.push(violation))
    await page.addInitScript(() => {
      document.addEventListener('securitypolicyviolation', (event) =>
        window.reportViolation(`${event.violatedDirective} blocked ${event.blockedURI}`),
      )
    })

    try {
      await page.goto(signedOutPage, { waitUntil: 'networkidle' })
      await page.locator('h1').waitFor()
      assert.deepEqual(problems, [])
    } catch (error) {
      await report(page, events).catch((reason) => console.error(reason))
      throw error
    }
  } finally {
    await browser.close()
  }
}

function checkImage() {
  const user = docker('image', 'inspect', '--format', '{{.Config.User}}', name)
  assert.ok(!['', '0', 'root'].includes(user), `The image runs as "${user}"`)

  const script = [
    'command -v node nodejs',
    "find /app /home -name '.env*' -o -name '*.pfx' -o -name '*.pem' -o -name '*.key'",
    "find /app/wwwroot -name '*.map'",
    'true',
  ].join('; ')
  const found = docker('run', '--rm', '--user', '0', '--entrypoint', 'sh', name, '-c', script)
  assert.equal(found, '', `The image must not contain: ${found}`)
}

function checkOneContainer() {
  const running = docker('ps', '--filter', `ancestor=${name}`, '--format', '{{.Names}}')
  assert.equal(running, name)
}

async function main() {
  const http = await request.newContext({ baseURL, ignoreHTTPSErrors: true })

  try {
    checkOneContainer()
    await waitForHealth(http)
    await checkResponses(http)
    await checkAccess(http)
    await checkBrowser()
    checkImage()
  } finally {
    await http.dispose()
  }

  console.log('Smoke test passed.')
}

main().catch((error) => {
  console.error(error)
  process.exitCode = 1
})