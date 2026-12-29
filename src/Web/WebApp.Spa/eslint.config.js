import js from '@eslint/js'
import prettier from 'eslint-config-prettier/flat'
import boundaries from 'eslint-plugin-boundaries'
import reactHooks from 'eslint-plugin-react-hooks'
import { defineConfig, globalIgnores } from 'eslint/config'
import globals from 'globals'
import tseslint from 'typescript-eslint'

const fromLayer = (type) => ({ element: { type } })
const toLayers = (...types) => ({ to: { element: { types } } })
// A slice is entered only through its index.ts.
const toSliceIndex = { to: { element: { type: 'feature', fileInternalPath: 'index.ts' } } }

// Layers: app -> features -> shared. Slices do not import each other.
const layerPolicies = [
  { allow: { to: { module: { origin: ['external', 'core'] } } } },
  { from: fromLayer('app'), allow: toLayers('app', 'shared') },
  { from: fromLayer('app'), allow: toSliceIndex },
  { from: fromLayer('feature'), allow: toLayers('shared') },
  { from: fromLayer('shared'), allow: toLayers('shared') },
]

export default defineConfig(
  globalIgnores(['.vitest', 'coverage', 'dist']),
  js.configs.recommended,
  tseslint.configs.recommended,
  {
    files: ['*.{js,ts}'],
    languageOptions: { globals: globals.node },
  },
  {
    // Served to the browser as it is.
    files: ['public/**/*.js'],
    languageOptions: { sourceType: 'script', globals: globals.browser },
  },
  {
    files: ['src/**/*.{ts,tsx}'],
    extends: [reactHooks.configs.flat.recommended],
    languageOptions: { globals: globals.browser },
    plugins: { boundaries },
    settings: {
      'import/resolver': { typescript: { project: './tsconfig.json' } },
      'boundaries/elements': [
        { type: 'app', pattern: 'src/app' },
        { type: 'feature', pattern: 'src/features/*/*' },
        { type: 'shared', pattern: 'src/shared' },
      ],
    },
    rules: {
      'boundaries/dependencies': ['error', { default: 'disallow', policies: layerPolicies }],
      'boundaries/no-unknown-dependencies': ['error', { require: 'element' }],
      'boundaries/no-unknown-files': 'error',
    },
  },
  {
    // Admin code is loaded only when Admin is opened, which a static import would undo.
    files: ['src/app/**/*.{ts,tsx}'],
    ignores: ['src/app/admin/**'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              regex: '^(\\./|(\\.\\./)+|@/app/)admin/',
              message: 'Load Admin code with import(), as app/AdminRoute.tsx does.',
            },
          ],
        },
      ],
    },
  },
  {
    // Tests the two files of the page that are not modules of any layer.
    files: ['src/app/bootLoader.test.tsx'],
    rules: { 'boundaries/no-unknown-dependencies': 'off' },
  },
  prettier,
)
