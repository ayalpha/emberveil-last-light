import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';

const root = fileURLToPath(new URL('../', import.meta.url));
const compiler = process.env.CSC_PATH || path.join(process.env.WINDIR || 'C:\\Windows', 'Microsoft.NET', 'Framework64', 'v4.0.30319', 'csc.exe');
if (!fs.existsSync(compiler)) {
  console.error('Set CSC_PATH to a C# compiler. The default uses the Windows .NET Framework compiler.');
  process.exit(1);
}
const scratch = fs.mkdtempSync(path.join(os.tmpdir(), 'emberveil-rules-'));
const executable = path.join(scratch, 'RulesCheck.exe');
try {
  const compiled = spawnSync(compiler, ['/nologo', '/target:exe', '/out:' + executable,
    path.join(root, 'Assets/Scripts/RunState.cs'), path.join(root, 'Assets/Scripts/PinchGate.cs'),
    path.join(root, 'Tests/RulesCheck.cs')], { encoding: 'utf8' });
  if (compiled.stdout) process.stdout.write(compiled.stdout);
  if (compiled.stderr) process.stderr.write(compiled.stderr);
  if (compiled.status !== 0) throw new Error('C# rule compilation failed.');
  const checked = spawnSync(executable, [], { encoding: 'utf8' });
  if (checked.stdout) process.stdout.write(checked.stdout);
  if (checked.stderr) process.stderr.write(checked.stderr);
  if (checked.status !== 0) throw new Error('A rule check failed.');
} catch (error) {
  console.error(error.message);
  process.exitCode = 1;
} finally {
  for (const file of fs.readdirSync(scratch)) fs.unlinkSync(path.join(scratch, file));
  fs.rmdirSync(scratch);
}
