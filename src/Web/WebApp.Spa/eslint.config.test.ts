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
    ['AppImportsSliceIndex', 'src/app/probe.ts', '../features/system/home'],
    ['AppImportsShared', 'src/app/probe.ts', '../shared/styles/global.css'],
    [
      'SliceImportsShared',
      'src/features/system/home/probe.ts',
      '../../../shared/styles/global.css',
    ],
    ['SliceImportsOwnFile', 'src/features/system/home/probe.ts', './HomePage'],
    ['AppImportsPackage', 'src/app/probe.ts', 'react'],
    ['AppImportsSliceIndexByAlias', 'src/app/probe.ts', '@/features/system/home'],
    [
      'SliceImportsSharedByAlias',
      'src/features/system/home/probe.ts',
      '@/shared/styles/global.css',
    ],
  ])('Boundaries_%s_Allows', async (_, filePath, target) => {
    // Act & Assert
    expect(await boundaryRules(filePath, `import '${target}'`)).toEqual([])
  })

  test.each([
    ['AppSkipsSliceIndex', 'src/app/probe.ts', '../features/system/home/HomePage'],
    ['SliceImportsApp', 'src/features/system/home/probe.ts', '../../../app/App'],
    ['SliceImportsAnotherSlice', 'src/features/system/other/probe.ts', '../home'],
    ['SharedImportsSlice', 'src/shared/probe.ts', '../features/system/home'],
    ['SharedImportsApp', 'src/shared/probe.ts', '../app/App'],
    ['LayerImportsUnknownFile', 'src/app/probe.ts', '../../vite.config'],
    ['AppSkipsSliceIndexByAlias', 'src/app/probe.ts', '@/features/system/home/HomePage'],
    ['SharedImportsSliceByAlias', 'src/shared/probe.ts', '@/features/system/home'],
  ])('Boundaries_%s_Rejects', async (_, filePath, target) => {
    // Act & Assert
    expect(await boundaryRules(filePath, `import '${target}'`)).not.toEqual([])
  })

  test.each([
    ['ReExport', "export * from '../features/system/home/HomePage'"],
    ['DynamicImport', "void import('../features/system/home/HomePage')"],
    ['TypeImport', "export type { HomePage } from '../features/system/home/HomePage'"],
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
