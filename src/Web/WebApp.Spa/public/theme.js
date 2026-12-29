// Applies the theme before the page is painted. A file of its own, because the content security
// policy allows no inline scripts. The key and the rule are those of shared/theme.
;(function () {
  function saved() {
    try {
      return localStorage.getItem('dilcore.theme')
    } catch {
      return null
    }
  }

  var chosen = saved()
  var isChosen = chosen === 'light' || chosen === 'dark'
  var system = matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'
  var theme = isChosen ? chosen : system

  document.documentElement.classList.toggle('dark', theme === 'dark')
})()
