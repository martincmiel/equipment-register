// Starts the API for the E2E tests on a fresh copy of the hand-off data, so a run never touches
// data/ and always starts from the same records. Playwright starts this before globalSetup, so the
// copy can't be made there.
import { spawn } from 'node:child_process'
import { cpSync, mkdtempSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

const [apiUrl] = process.argv.slice(2)
const repositoryRoot = join(import.meta.dirname, '..', '..', '..')
// A new folder per run. With one fixed folder, emptied first, two runs starting together could
// both get this far, and one would erase the other's data.
const dataDirectory = mkdtempSync(join(tmpdir(), 'equipment-register-e2e-'))

cpSync(join(repositoryRoot, 'tests', 'EquipmentRegister.Api.Tests', 'data'), dataDirectory, {
  recursive: true,
})

// Release: while the app runs from bin/Debug it locks the files there, and a Debug build failed.
const api = spawn(
  'dotnet',
  [
    'run',
    '--project',
    join(repositoryRoot, 'src', 'EquipmentRegister.Api'),
    '--configuration',
    'Release',
    '--',
    '--urls',
    apiUrl,
    `--Storage:DataDirectory=${dataDirectory}`,
  ],
  { stdio: 'inherit' },
)
api.on('exit', (code) => process.exit(code ?? 1))
