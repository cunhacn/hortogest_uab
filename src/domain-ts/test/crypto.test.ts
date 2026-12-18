/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { fromBase64, pbkdf2Sha256, sha256Hex, toBase64, toHex, utf8, verifyPin } from '../src/shared/crypto.ts';

// Vetores: FIPS 180-4 (SHA-256), RFC 7914 §11 (PBKDF2-HMAC-SHA256) e um hash gerado no formato do servidor (PosPin.cs).
const SERVER_PIN_1357 = 'pbkdf2-sha256$20000$AAECAwQFBgcICQoLDA0ODw==$e+80Ql8FSFADEmkDKxBpl+0Hy1W1ma9GKqGakTdYgJo=';

test('SHA-256 — vetores FIPS e mensagens multi-bloco/UTF-8 iguais ao node:crypto', () => {
  assert.equal(sha256Hex('abc'), 'ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad');
  assert.equal(sha256Hex(''), 'e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855');
  assert.equal(sha256Hex('a'.repeat(1000)), '41edece42d63e8d9bf515a9ba6932e1c20cbc9f5a5d134645adb5db1b9737ea3');
  for (const s of ['Maria José Kiala — Peixaria "Mãe"', 'x'.repeat(55), 'x'.repeat(56), 'x'.repeat(64), '🐟'.repeat(40)])
    assert.equal(sha256Hex(s), createHash('sha256').update(s).digest('hex'));
});

test('PBKDF2-HMAC-SHA256 — RFC 7914', () => {
  assert.equal(toHex(pbkdf2Sha256(utf8('passwd'), utf8('salt'), 1, 64)),
    '55ac046e56e3089fec1691c22544b605f94185216dde0465e68b9d57c20dacbc49ca9cccf179b645991664b39d77ef317c71b845b1e30bd509112041d3a19783');
});

test('PIN de supervisor no formato do servidor é verificado offline (FSSR-006)', () => {
  assert.equal(verifyPin('1357', SERVER_PIN_1357), true);
  assert.equal(verifyPin('1358', SERVER_PIN_1357), false);
  assert.equal(verifyPin('1357', null), false);
  assert.equal(verifyPin('1357', 'bcrypt$x$y$z'), false);
});

test('base64 ida e volta', () => {
  const b = new Uint8Array([0, 1, 2, 250, 251, 252, 253]);
  for (let n = 0; n <= b.length; n++) assert.deepEqual(fromBase64(toBase64(b.subarray(0, n))), b.subarray(0, n));
  assert.equal(toBase64(utf8('Hortomar')), Buffer.from('Hortomar').toString('base64'));
});
