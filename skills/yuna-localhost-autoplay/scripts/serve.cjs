'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');
const root = path.resolve(__dirname, '../../..');
const args = process.argv.slice(2);
let build = 'WebGL';
let port = 8080;
let scene = '';
let arenaFinal = false;
function fail(message) {
    console.error(message);
    process.exit(1);
}
for (let i = 0; i < args.length; i++) {
    const flag = args[i];
    if (flag === '--help') {
        console.log('node skills/yuna-localhost-autoplay/scripts/serve.cjs [--build WebGL] [--port 8080] [--scene City_Gameplay] [--arena-final]');
        process.exit(0);
    }
    if (flag === '--arena-final') {
        arenaFinal = true;
        continue;
    }
    if (!['--build', '--port', '--scene'].includes(flag)) fail('Opcao desconhecida: ' + flag);
    const value = args[++i];
    if (!value || value.startsWith('--')) fail('Valor ausente para ' + flag);
    if (flag === '--build') build = value;
    if (flag === '--port') port = Number(value);
    if (flag === '--scene') scene = value;
}
if (!Number.isInteger(port) || port < 1 || port > 65535) fail('Porta deve ser inteira entre 1 e 65535.');
const directory = path.resolve(root, build);
if (!fs.existsSync(path.join(directory, 'index.html')) || !fs.existsSync(path.join(directory, 'Build'))) {
    fail('Build Unity WebGL ausente ou incompleta: ' + directory);
}
const url = new URL('http://127.0.0.1:' + port + '/');
url.searchParams.set('qa', '1');
url.searchParams.set('qa_autoplay', '1');
if (scene) url.searchParams.set('qa_scene', scene);
if (arenaFinal) url.searchParams.set('qa_arena_final', '1');
const child = spawn(process.execPath, [path.join(root, 'tools/serve_web_preview.cjs'), directory, String(port)], {
    cwd: root, stdio: ['inherit', 'pipe', 'inherit']
});
let announced = false;
child.stdout.on('data', chunk => {
    process.stdout.write(chunk);
    if (!announced && chunk.toString().includes('Unity preview:')) {
        announced = true;
        console.log('Build: ' + directory);
        console.log('Auto-Play: ' + url.href);
        console.log('Servidor em primeiro plano; Ctrl+C encerra. URL local nao publica na internet.');
    }
});
child.on('error', error => fail(error.message));
child.on('exit', (code, signal) => { process.exitCode = code === null ? (signal ? 1 : 0) : code; });
for (const signal of ['SIGINT', 'SIGTERM']) process.on(signal, () => child.kill(signal));
