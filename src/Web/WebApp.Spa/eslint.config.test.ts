import { ESLint } from 'eslint'
import { describe, expect, test } from 'vitest'

const eslint = new ESLint()

async function boundaryRules(filePath: string, code: string) {
  const [result] = await eslint.lintText(code, { filePath })
  const ruleIds = result.messages.map((message) => message.ruleId ?? message.message)

  return ruleIds.filter((ruleId) => !ruleId.startsWith('@typescript-eslint/'))
}

describe('import boundaries', () => {
  test.each([
    ['AppImportsSliceIndex', 'src/app/probe.ts', '../features/tenancy/list'],
    ['AppImportsShared', 'src/app/probe.ts', '../shared/styles/global.css'],
    [
      'SliceImportsShared',
      'src/features/tenancy/list/probe.ts',
      '../../../shared/styles/global.css',
    ],
    ['SliceImportsOwnFile', 'src/features/tenancy/list/probe.ts', './TenantList'],
    ['AppImportsPackage', 'src/app/probe.ts', 'react'],
    ['AppImportsSliceIndexByAlias', 'src/app/probe.ts', '@/features/tenancy/list'],
    [
      'SliceImportsSharedByAlias',
      'src/features/tenancy/list/probe.ts',
      '@/shared/styles/global.css',
    ],
  ])('Boundaries_%s_Allows', async (_, filePath, target) => {
    // Act & Assert
    expect(await boundaryRules(filePath, `import '${target}'`)).toEqual([])
  })

  test.each([
    ['AppSkipsSliceIndex', 'src/app/probe.ts', '../features/tenancy/list/TenantList'],
    ['SliceImportsApp', 'src/features/tenancy/list/probe.ts', '../../../app/App'],
    ['SliceImportsAnotherSlice', 'src/features/tenancy/other/probe.ts', '../list'],
    ['SharedImportsSlice', 'src/shared/probe.ts', '../features/tenancy/list'],
    ['SharedImportsApp', 'src/shared/probe.ts', '../app/App'],
    ['LayerImportsUnknownFile', 'src/app/probe.ts', '../../vite.config'],
    ['AppSkipsSliceIndexByAlias', 'src/app/probe.ts', '@/features/tenancy/list/TenantList'],
    ['SharedImportsSliceByAlias', 'src/shared/probe.ts', '@/features/tenancy/list'],
  ])('Boundaries_%s_Rejects', async (_, filePath, target) => {
    // Act & Assert
    expect(await boundaryRules(filePath, `import '${target}'`)).not.toEqual([])
  })

  test.each([
    ['ReExport', "export * from '../features/tenancy/list/TenantList'"],
    ['DynamicImport', "void import('../features/tenancy/list/TenantList')"],
    ['TypeImport', "export type { TenantList } from '../features/tenancy/list/TenantList'"],
  ])('Boundaries_%sSkipsSliceIndex_Rejects', async (_, code) => {
    // Act & Assert
    expect(await boundaryRules('src/app/probe.ts', code)).toContain('boundaries/dependencies')
  })

  test('Boundaries_SourceFileOutsideLayers_Rejects', async () => {
    // Act & Assert
    expect(await boundaryRules('src/probe.ts', 'export {}')).toContain(
      'boundaries/no-unknown-files',
    )
  })
})

describe('Admin code', () => {
  test.each([
    ['Relative', 'src/app/probe.ts', './admin/AdminArea'],
    ['Alias', 'src/app/layouts/probe.ts', '@/app/admin/AdminArea'],
    ['FromBelow', 'src/app/layouts/probe.ts', '../admin/AdminArea'],
  ])('AdminImport_%sStatic_Rejects', async (_, filePath, target) => {
    // Act & Assert
    expect(await boundaryRules(filePath, `import '${target}'`)).toEqual(['no-restricted-imports'])
  })

  test('AdminImport_Dynamic_Allows', async () => {
    // Act & Assert
    const code = "export const load = () => import('./admin/AdminArea')"
    expect(await boundaryRules('src/app/probe.ts', code)).toEqual([])
  })
})
