import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';

const root = fileURLToPath(new URL('../', import.meta.url));
const read = file => fs.readFileSync(path.join(root, file), 'utf8');
const requireCheck = (ok, message) => { if (!ok) throw new Error(message); };
const walk = directory => fs.readdirSync(path.join(root, directory), { withFileTypes: true }).flatMap(item => {
  const file = directory + '/' + item.name;
  return item.isDirectory() ? [file, ...walk(file)] : [file];
});

try {
  const files = walk('Assets');
  const source = files.filter(file => file.endsWith('.cs'));
  requireCheck(source.length >= 3, 'At least three real C# source files are required.');
  const manifest = JSON.parse(read('Packages/manifest.json'));
  requireCheck(manifest.dependencies['com.bytedance.pico.xr'] ===
    'https://github.com/Pico-Developer/PICO-Unity-SDK.git?path=/XR#a4010e79840d27b66e1dc564784217f7a1ea6654',
    'The official OS 6 PICO SDK must use the inspected public source pin.');
  const input = read('Assets/Scripts/PicoHands.cs');
  for (const expected of ['PXR_HandTracking.GetAimState', 'HandType.HandLeft', 'HandType.HandRight',
    'HandAimStatus.AimRayValid', 'HandAimStatus.AimIndexPinching', 'AddComponent<PXR_Manager>'])
    requireCheck(input.includes(expected), 'Missing native PICO integration: ' + expected);
  const game = read('Assets/Scripts/EmberveilGame.cs');
  for (const expected of ['hands.Initialize(view)', 'hands.CastPressed', 'hands.WardHeld', 'run.ReceiveImpact',
    'run.RecordDefeat', 'Physics.SphereCast', 'run.Reset()', 'sound.Initialize()', 'Regent cast warning',
    'THE HOLLOW REGENT IS CASTING', 'RAISE YOUR WARD'])
    requireCheck(game.includes(expected), 'A declared game feature is disconnected: ' + expected);
  const settings = read('ProjectSettings/ProjectSettings.asset');
  requireCheck((settings.match(/ENABLE_PICO_XR_SDK/g) || []).length === 2, 'Enable the PICO SDK for Android and Standalone compilation.');
  requireCheck(settings.includes('runInBackground: 1'), 'Unity 6 PICO settings require Run In Background.');
  requireCheck(read('Assets/Resources/PXR_ProjectSetting.asset').includes('handTracking: 1'), 'Hand tracking is disabled.');

  const guids = new Set();
  for (const file of files) {
    if (!file.endsWith('.meta')) {
      requireCheck(fs.existsSync(path.join(root, file + '.meta')), 'Missing asset metadata: ' + file);
      continue;
    }
    const guid = /^guid: ([a-f0-9]{32})/m.exec(read(file))?.[1];
    requireCheck(guid && !guids.has(guid), 'Missing or duplicate GUID: ' + file);
    guids.add(guid);
  }
  // These script GUIDs were checked against official PICO 6.3.2 and the official
  // Unity XR Management 4.6.1 package, rather than guessed from class names.
  const external = new Set(['563682312a45bbe4bbd8d243e5e14608', '1c52faa1787e89a4eaf8abdae2e6ae25',
    '261e5777ad4ae374eb318821653de6aa', 'd2dc886499c26824283350fa532d087d',
    'd236b7d11115f2143951f1e14045df39', 'f4c3631f5e58749a59194e0cf6baf6d5']);
  const serialized = files.filter(file => file.endsWith('.asset') || file.endsWith('.unity'));
  serialized.push('ProjectSettings/EditorBuildSettings.asset');
  for (const file of serialized)
    for (const match of read(file).matchAll(/guid: ([a-f0-9]{32})/g))
      requireCheck(guids.has(match[1]) || external.has(match[1]), 'Unresolved asset GUID in ' + file);
  const scriptGuid = /^guid: ([a-f0-9]{32})/m.exec(read('Assets/Scripts/EmberveilGame.cs.meta'))[1];
  requireCheck(read('Assets/Scenes/EmberveilArena.unity').includes(scriptGuid), 'The scene must instantiate the actual game.');
  requireCheck(read('ProjectSettings/EditorBuildSettings.asset').includes('Assets/Scenes/EmberveilArena.unity'), 'The game scene must be included in builds.');
  for (const shader of ['EmberveilLit', 'EmberveilGlow']) {
    const code = read('Assets/Resources/' + shader + '.shader');
    requireCheck(code.includes('UNITY_VERTEX_OUTPUT_STEREO') && code.includes('UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX'), 'Missing stereo shader path: ' + shader);
  }
  requireCheck(read('LICENSE').startsWith('MIT License'), 'The repository needs its own relevant license.');
  const log = spawnSync('git', ['log', '--since=2026-11-18T00:00:00Z', '--format=%ae'], { cwd: root, encoding: 'utf8' });
  requireCheck(log.status === 0, 'Could not read the project history.');
  const authored = log.stdout.trim().split(/\r?\n/).filter(email => email === '262727664+ayalpha@users.noreply.github.com');
  requireCheck(authored.length >= 3, 'Three meaningful competition-period commits by ayalpha are required.');
  console.log('PASS: ' + source.length + ' Unity C# files, ' + authored.length + ' ayalpha commits, PICO hand integration, asset references, shaders, scene binding, and license.');
  console.log('Static checks only. Unity package import, full compilation, APK and runtime playtests are separate.');
} catch (error) {
  console.error('FAIL: ' + error.message);
  process.exitCode = 1;
}
