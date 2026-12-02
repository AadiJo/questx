import { test } from 'node:test'
import assert from 'node:assert/strict'
import { readFile } from 'node:fs/promises'
import ts from 'typescript'
import * as vue from 'vue'

async function loadConnectionState(getConfig) {
  const source = await readFile(new URL('../src/composables/useConnectionState.ts', import.meta.url), 'utf8')
  const compiled = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2022 },
  }).outputText
  const module = { exports: {} }
  const dependencies = { vue, '../api/config': { configApi: { getConfig } } }
  new Function('require', 'module', 'exports', compiled)(name => {
    if (!(name in dependencies)) throw new Error(`Unexpected test import: ${name}`)
    return dependencies[name]
  }, module, module.exports)
  return module.exports.useConnectionState()
}

test('a failed manual retry before any automatic failure waits the minimum delay', async t => {
  t.mock.method(console, 'log', () => {})
  t.mock.timers.enable({ apis: ['setInterval'] })
  let online = false
  const state = await loadConnectionState(async () => {
    if (!online) throw new Error('Failed to fetch')
  })

  assert.equal(await state.checkConnection(true), false)
  assert.equal(state.consecutiveFailures.value, 0)
  assert.equal(state.getReconnectDelay(), 3000)

  assert.equal(await state.checkConnection(), false)
  assert.equal(await state.checkConnection(), false)
  assert.equal(state.getReconnectDelay(), 6000)

  online = true
  assert.equal(await state.checkConnection(), true)
  assert.equal(state.getReconnectDelay(), 3000)
})
