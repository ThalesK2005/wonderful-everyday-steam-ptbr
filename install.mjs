#!/usr/bin/env node
/**
 * Instalador oficial da tradução PT-BR — Wonderful Everyday: Down the Rabbit-Hole (Steam)
 * Zero dependências externas (requer apenas Node.js 18+).
 *
 * Comandos:
 *   node install.mjs install [--game "<pasta>"] [--encoding ascii|cp1252|utf8]
 *   node install.mjs test-encoding [--game "<pasta>"]
 *   node install.mjs verify [--game "<pasta>"]
 *   node install.mjs restore [--game "<pasta>"]
 */

import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  buildPtBrFont,
  CUSTOM_FONT_NAME,
  installUserFontWindows,
  patchIplFont,
  PTBR_CHAR_TO_BYTE,
} from './font-patch.mjs';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const MANIFEST_PATH = path.join(__dirname, 'patch-manifest.json');
const BACKUP_DIR_NAME = '.ptbr-steam-backup';
const ARC_MAGIC = 'BURIKO ARC20';
const DSC_MAGIC = 'DSC FORMAT 1.00\0';

const STEAM_CANDIDATES = [
  'C:\\Program Files (x86)\\Steam\\steamapps\\common\\Wonderful Everyday Down the Rabbit-Hole',
  'C:\\SteamLibrary\\steamapps\\common\\Wonderful Everyday Down the Rabbit-Hole',
  'D:\\SteamLibrary\\steamapps\\common\\Wonderful Everyday Down the Rabbit-Hole',
  'E:\\SteamLibrary\\steamapps\\common\\Wonderful Everyday Down the Rabbit-Hole',
  'F:\\SteamLibrary\\steamapps\\common\\Wonderful Everyday Down the Rabbit-Hole',
];

function sha256(buf) {
  return crypto.createHash('sha256').update(buf).digest('hex');
}

function writeAtomic(filePath, buf) {
  const tmp = filePath + '.ptbr.tmp';
  fs.writeFileSync(tmp, buf);
  fs.renameSync(tmp, filePath);
}

function parseArgs(argv) {
  const args = { _: [] };
  for (let i = 0; i < argv.length; i++) {
    const t = argv[i];
    if (t.startsWith('--')) {
      const eq = t.indexOf('=');
      if (eq !== -1) args[t.slice(2, eq)] = t.slice(eq + 1);
      else if (i + 1 < argv.length && !argv[i + 1].startsWith('--')) args[t.slice(2)] = argv[++i];
      else args[t.slice(2)] = true;
    } else {
      args._.push(t);
    }
  }
  return args;
}

function detectGameDir(explicit) {
  if (explicit) {
    const resolved = path.resolve(explicit);
    if (!fs.existsSync(path.join(resolved, 'BGI.exe'))) {
      throw new Error('BGI.exe não encontrado na pasta informada: ' + resolved);
    }
    return resolved;
  }
  for (const candidate of STEAM_CANDIDATES) {
    if (fs.existsSync(path.join(candidate, 'BGI.exe'))) {
      return candidate;
    }
  }
  throw new Error(
    'Pasta do jogo não detectada automaticamente. Informe manualmente com:\n' +
    '  node install.mjs install --game "C:\\caminho\\para\\Wonderful Everyday Down the Rabbit-Hole"'
  );
}

function assertGameClosed(gameDir) {
  const exe = path.join(gameDir, 'BGI.exe');
  try {
    const fd = fs.openSync(exe, 'r+');
    fs.closeSync(fd);
  } catch (err) {
    if (err.code === 'EBUSY' || err.code === 'EPERM' || err.code === 'EACCES') {
      throw new Error('Feche o jogo (BGI.exe) antes de instalar ou restaurar o patch.');
    }
  }
}

function decodeDsc(data) {
  if (data.length < 32 || data.subarray(0, 16).toString('latin1') !== DSC_MAGIC) {
    return Buffer.from(data);
  }
  let key = data.readUInt32LE(16);
  const size = data.readUInt32LE(20);
  const count = data.readUInt32LE(24);
  const magic = (data.readUInt16LE(0) << 16) >>> 0;
  const codes = [];
  for (let sym = 0; sym < 512; sym++) {
    const val = data[32 + sym];
    const v0 = (20021 * (key & 0xffff)) >>> 0;
    const v1 = (((magic | (key >>> 16)) * 20021 + key * 346 + (v0 >>> 16)) & 0xffff) >>> 0;
    key = (((v1 << 16) + (v0 & 0xffff) + 1) >>> 0);
    const depth = (val - (v1 & 255)) & 255;
    if (depth) codes.push([depth, sym]);
  }
  codes.sort((a, b) => a[0] - b[0] || a[1] - b[1]);
  const maxDepth = codes.reduce((m, c) => (c[0] > m ? c[0] : m), 0);
  const tableByDepth = Array.from({ length: maxDepth + 1 }, () => new Map());
  let code = 0, prev = 0;
  for (const [depth, sym] of codes) {
    code <<= (depth - prev);
    tableByDepth[depth].set(code, sym);
    code += 1;
    prev = depth;
  }
  let bitPos = 544 * 8;
  const readBits = n => {
    let val = 0;
    for (let i = 0; i < n; i++) {
      val = (val << 1) | ((data[bitPos >> 3] >> (7 - (bitPos & 7))) & 1);
      bitPos++;
    }
    return val;
  };
  const out = Buffer.alloc(size);
  let outPos = 0;
  for (let i = 0; i < count; i++) {
    let val = 0, sym;
    for (let d = 1; d <= maxDepth; d++) {
      val = (val << 1) | ((data[bitPos >> 3] >> (7 - (bitPos & 7))) & 1);
      bitPos++;
      sym = tableByDepth[d].get(val);
      if (sym !== undefined) break;
    }
    if (sym < 256) out[outPos++] = sym;
    else {
      const offset = readBits(12) + 2;
      const length = (sym & 255) + 2;
      for (let j = 0; j < length; j++) {
        out[outPos] = out[outPos - offset];
        outPos++;
      }
    }
  }
  if (outPos !== size) throw new Error('Falha ao descompactar DSC.');
  return out;
}

function readArc(raw) {
  if (raw.subarray(0, 12).toString('latin1') !== ARC_MAGIC) throw new Error('Arquivo ARC incompatível.');
  const count = raw.readUInt32LE(12);
  const base = 16 + 128 * count;
  const members = new Map();
  for (let i = 0; i < count; i++) {
    const rec = raw.subarray(16 + 128 * i, 16 + 128 * (i + 1));
    const nul = rec.indexOf(0);
    const name = rec.subarray(0, nul >= 0 && nul < 96 ? nul : 96).toString('latin1');
    const offset = rec.readUInt32LE(96);
    const size = rec.readUInt32LE(100);
    members.set(name, raw.subarray(base + offset, base + offset + size));
  }
  return members;
}

function rebuildArc(raw, replacements) {
  const count = raw.readUInt32LE(12);
  const base = 16 + 128 * count;
  const entries = [];
  for (let i = 0; i < count; i++) {
    const record = Buffer.from(raw.subarray(16 + 128 * i, 16 + 128 * (i + 1)));
    const nul = record.indexOf(0);
    const name = record.subarray(0, nul >= 0 && nul < 96 ? nul : 96).toString('latin1');
    const offset = record.readUInt32LE(96);
    const size = record.readUInt32LE(100);
    const payload = replacements.has(name) ? replacements.get(name) : raw.subarray(base + offset, base + offset + size);
    entries.push({ record, payload });
  }
  const header = Buffer.alloc(16);
  header.write(ARC_MAGIC, 0, 'latin1');
  header.writeUInt32LE(entries.length, 12);
  let dataOffset = 0;
  const records = [];
  const payloads = [];
  for (const { record, payload } of entries) {
    record.writeUInt32LE(dataOffset, 96);
    record.writeUInt32LE(payload.length, 100);
    records.push(record);
    payloads.push(payload);
    dataOffset += payload.length;
  }
  return Buffer.concat([header, ...records, ...payloads]);
}

function toCleanAscii(str) {
  return str
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[“”«»]/g, '"')
    .replace(/[‘’]/g, "'")
    .replace(/…/g, '...')
    .replace(/–/g, '-')
    .replace(/º/g, 'o')
    .replace(/ª/g, 'a');
}

function encodeBgiString(text, encoding = 'ptbr-font') {
  const chunks = [];
  const tokenRe = /(\[\[GAIJI_EF40\]\]|\[\[GAIJI_EF41\]\]|\[\[RAW_[0-9a-fA-F]{2,4}\]\]|—|→|\u3000)/g;
  for (const part of text.split(tokenRe)) {
    if (!part) continue;
    if (part === '[[GAIJI_EF40]]') { chunks.push((encoding === 'ascii' || encoding === 'ptbr-font') ? Buffer.from('-', 'ascii') : Buffer.from([0xef, 0x40])); continue; }
    if (part === '[[GAIJI_EF41]]') { chunks.push((encoding === 'ascii' || encoding === 'ptbr-font') ? Buffer.from('...', 'ascii') : Buffer.from([0xef, 0x41])); continue; }
    if (part.startsWith('[[RAW_') && part.endsWith(']]')) { if (encoding !== 'ascii' && encoding !== 'ptbr-font') chunks.push(Buffer.from(part.slice(6, -2), 'hex')); continue; }
    if (part === '—') {
      if (encoding === 'ptbr-font') { chunks.push(Buffer.from([PTBR_CHAR_TO_BYTE.get('—')])); continue; }
      chunks.push(encoding === 'ascii' ? Buffer.from(' - ', 'ascii') : (encoding === 'utf8' ? Buffer.from('—', 'utf8') : Buffer.from([0x81, 0x5c])));
      continue;
    }
    if (part === '→') { chunks.push((encoding === 'ascii' || encoding === 'ptbr-font') ? Buffer.from('->', 'ascii') : (encoding === 'utf8' ? Buffer.from('→', 'utf8') : Buffer.from([0x81, 0xa8]))); continue; }
    if (part === '\u3000') { chunks.push((encoding === 'ascii' || encoding === 'ptbr-font') ? Buffer.from(' ', 'ascii') : (encoding === 'utf8' ? Buffer.from('\u3000', 'utf8') : Buffer.from([0x81, 0x40]))); continue; }
    if (encoding === 'ptbr-font') {
      const norm = part.replace(/[“”«»]/g, '"').replace(/[‘’]/g, "'").replace(/…/g, '...');
      const bytes = [];
      for (const ch of norm) {
        const mapped = PTBR_CHAR_TO_BYTE.get(ch);
        if (mapped !== undefined) bytes.push(mapped);
        else if (ch.codePointAt(0) < 0x80) bytes.push(ch.codePointAt(0));
        else for (const a of toCleanAscii(ch)) bytes.push(a.charCodeAt(0) < 0x80 ? a.charCodeAt(0) : 0x3f);
      }
      chunks.push(Buffer.from(bytes));
    } else if (encoding === 'utf8') {
      chunks.push(Buffer.from(part, 'utf8'));
    } else if (encoding === 'cp1252') {
      const norm = part.replace(/[“”«»]/g, '"').replace(/[‘’]/g, "'").replace(/…/g, '...').replace(/–/g, '-');
      const bytes = [];
      for (const ch of norm) {
        const cp = ch.codePointAt(0);
        if (cp <= 0xff) bytes.push(cp);
        else for (const a of toCleanAscii(ch)) bytes.push(a.charCodeAt(0) < 0x80 ? a.charCodeAt(0) : 0x3f);
      }
      chunks.push(Buffer.from(bytes));
    } else {
      const ascii = toCleanAscii(part);
      const bytes = [];
      for (let i = 0; i < ascii.length; i++) bytes.push(ascii.charCodeAt(i) < 0x80 ? ascii.charCodeAt(i) : 0x3f);
      chunks.push(Buffer.from(bytes));
    }
  }
  return Buffer.concat(chunks);
}

function patchScript(originalBuf, scriptEntry, encoding) {
  if (sha256(originalBuf) !== scriptEntry.sourceSha256) {
    throw new Error('Roteiro incompatível (SHA-256 diferente do esperado na edição Steam): ' + scriptEntry.script);
  }
  const output = Buffer.from(originalBuf);
  const appended = [];
  let cursor = output.length;
  const cache = new Map();

  for (const patch of scriptEntry.patches) {
    const op = output.readUInt32LE(patch.ptrOffset - 4);
    if (op !== 0x03) throw new Error('Integridade do ponteiro falhou em ' + scriptEntry.script);
    const encoded = encodeBgiString(patch.pt, encoding);
    const hex = encoded.toString('hex');
    let relOffset = cache.get(hex);
    if (relOffset === undefined) {
      relOffset = cursor - scriptEntry.hdrSize;
      const nul = Buffer.concat([encoded, Buffer.from([0x00])]);
      appended.push(nul);
      cursor += nul.length;
      cache.set(hex, relOffset);
    }
    output.writeUInt32LE(relOffset >>> 0, patch.ptrOffset);
  }
  return appended.length > 0 ? Buffer.concat([output, ...appended]) : output;
}

function install(gameDir, encoding) {
  assertGameClosed(gameDir);
  const manifest = JSON.parse(fs.readFileSync(MANIFEST_PATH, 'utf8'));
  const backupDir = path.join(gameDir, BACKUP_DIR_NAME);
  const receiptPath = path.join(backupDir, 'receipt.json');
  fs.mkdirSync(backupDir, { recursive: true });

  const receipt = fs.existsSync(receiptPath)
    ? JSON.parse(fs.readFileSync(receiptPath, 'utf8'))
    : { version: manifest.version, createdAt: new Date().toISOString(), archives: {} };

  if (encoding === 'ptbr-font') {
    console.log('  [FONTE] Gerando e instalando fonte customizada ' + CUSTOM_FONT_NAME + '.ttf (acentos PT-BR)...');
    const ttfBuf = buildPtBrFont();
    installUserFontWindows(ttfBuf, CUSTOM_FONT_NAME);
    const sysArcName = 'system.arc';
    const backupSys = path.join(backupDir, sysArcName);
    const targetSys = path.join(gameDir, sysArcName);
    const cleanSys = fs.existsSync(backupSys) ? fs.readFileSync(backupSys) : fs.readFileSync(targetSys);
    const sysMembers = readArc(cleanSys);
    const iplPayload = sysMembers.get('ipl._bp');
    if (!iplPayload) throw new Error('ipl._bp não encontrado em system.arc');
    const { buffer: patchedIpl } = patchIplFont(decodeDsc(iplPayload), CUSTOM_FONT_NAME);
    if (!receipt.archives[sysArcName]) {
      writeAtomic(backupSys, cleanSys);
      receipt.archives[sysArcName] = { originalSha256: sha256(cleanSys) };
    }
    const rebuiltSys = rebuildArc(cleanSys, new Map([['ipl._bp', patchedIpl]]));
    writeAtomic(targetSys, rebuiltSys);
    receipt.archives[sysArcName].installedSha256 = sha256(rebuiltSys);
    console.log('  [FONTE] system.arc atualizado com suporte a acentos e ç!\n');
  }

  const byArc = new Map();
  for (const s of manifest.scripts) {
    if (!byArc.has(s.arc)) byArc.set(s.arc, []);
    byArc.get(s.arc).push(s);
  }

  let totalLines = 0;
  for (const [arcName, scripts] of byArc.entries()) {
    const backupArc = path.join(backupDir, arcName);
    const targetArc = path.join(gameDir, arcName);
    const cleanRaw = fs.existsSync(backupArc) ? fs.readFileSync(backupArc) : fs.readFileSync(targetArc);
    const members = readArc(cleanRaw);
    const replacements = new Map();

    for (const s of scripts) {
      const payload = members.get(s.script);
      if (!payload) throw new Error('Roteiro ausente no ARC: ' + s.script);
      const origBuf = decodeDsc(payload);
      const patched = patchScript(origBuf, s, encoding);
      replacements.set(s.script, patched);
      totalLines += s.patches.length;
      console.log('  [OK] ' + arcName.padEnd(15) + ' ' + s.script.padEnd(22) + ' ' + s.patches.length + ' linhas');
    }

    if (!receipt.archives[arcName]) {
      writeAtomic(backupArc, cleanRaw);
      receipt.archives[arcName] = { originalSha256: sha256(cleanRaw) };
    }
    const rebuilt = rebuildArc(cleanRaw, replacements);
    writeAtomic(targetArc, rebuilt);
    receipt.archives[arcName].installedSha256 = sha256(rebuilt);
  }

  receipt.version = manifest.version;
  receipt.encoding = encoding;
  receipt.updatedAt = new Date().toISOString();
  writeAtomic(receiptPath, Buffer.from(JSON.stringify(receipt, null, 2), 'utf8'));

  console.log('\nInstalação concluída! ' + manifest.scripts.length + ' roteiros (' + totalLines + ' linhas) traduzidos.');
  console.log('Encoding aplicado: ' + encoding);
  console.log('Backup original salvo em: ' + backupDir);
}

function verify(gameDir) {
  const receiptPath = path.join(gameDir, BACKUP_DIR_NAME, 'receipt.json');
  if (!fs.existsSync(receiptPath)) throw new Error('Patch PT-BR não está instalado nesta pasta.');
  const receipt = JSON.parse(fs.readFileSync(receiptPath, 'utf8'));
  let ok = 0;
  for (const [arcName, info] of Object.entries(receipt.archives)) {
    const cur = sha256(fs.readFileSync(path.join(gameDir, arcName)));
    if (cur !== info.installedSha256) throw new Error('Arquivo modificado após instalação: ' + arcName);
    ok++;
  }
  console.log('Verificação OK: ' + ok + ' arquivos conferem (versão ' + receipt.version + ', encoding ' + receipt.encoding + ').');
}

function restore(gameDir) {
  assertGameClosed(gameDir);
  const backupDir = path.join(gameDir, BACKUP_DIR_NAME);
  const receiptPath = path.join(backupDir, 'receipt.json');
  if (!fs.existsSync(receiptPath)) {
    console.log('Nenhum patch instalado — o jogo já está original.');
    return;
  }
  const receipt = JSON.parse(fs.readFileSync(receiptPath, 'utf8'));
  for (const [arcName, info] of Object.entries(receipt.archives)) {
    const saved = fs.readFileSync(path.join(backupDir, arcName));
    if (sha256(saved) !== info.originalSha256) throw new Error('Backup corrompido: ' + arcName);
    writeAtomic(path.join(gameDir, arcName), saved);
    console.log('  [RESTAURADO] ' + arcName);
  }
  fs.unlinkSync(receiptPath);
  console.log('\nJogo restaurado 100% ao estado original da Steam!');
}

function main() {
  const args = parseArgs(process.argv.slice(2));
  const cmd = (args._[0] || 'install').toLowerCase();
  const encoding = (args.encoding || 'ascii').toLowerCase();

  try {
    const gameDir = detectGameDir(args.game);
    console.log('Pasta do jogo: ' + gameDir + '\n');
    if (cmd === 'install') install(gameDir, encoding);
    else if (cmd === 'verify') verify(gameDir);
    else if (cmd === 'restore') restore(gameDir);
    else {
      console.log('Uso: node install.mjs [install|verify|restore] [--game "<pasta>"] [--encoding ascii|cp1252|utf8]');
    }
  } catch (err) {
    console.error('\n[ERRO] ' + err.message + '\n');
    process.exit(1);
  }
}

main();
