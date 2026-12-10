#!/usr/bin/env node
// Bundles Tier 0's css/js/fonts into the Tier 1 Umbraco site's wwwroot, the
// same way root package.json's build:css/build:js bundle them into
// 00-html-css-js/ — same esbuild flags, same source of truth
// (00-html-css-js/css|js|fonts), no Tier 0 file is ever edited. This is a
// second, separate pipeline (not a copy of the Tier 0 output) because the
// Umbraco site serves images from Media, not from wwwroot, and because
// script.js/gallery.js's runtime-injected 'map.js'/'lightbox.js' script srcs
// need rewriting to root-absolute paths — relative works at Tier 0 (every
// page lives at /) but breaks under Umbraco's nested URLs (e.g. /menu/).
//
// Run from the repo root: node tools/build-site-assets.mjs
// (wired up as root package.json's "build:site" script).

import { build } from 'esbuild';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import fs from 'node:fs/promises';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const REPO_ROOT = path.join(__dirname, '..');
const TIER0 = path.join(REPO_ROOT, '00-html-css-js');
const WWWROOT = path.join(REPO_ROOT, 'src', 'CleanBean.Site', 'wwwroot');

const SCRIPT_REWRITES = [
  // esbuild normalizes string literals to double quotes in its output.
  { file: 'script.js', from: '"map.js"', to: '"/map.js"' },
  { file: 'gallery.js', from: '"lightbox.js"', to: '"/lightbox.js"' },
];

async function buildCss() {
  await build({
    entryPoints: [path.join(TIER0, 'css', 'main.css')],
    bundle: true,
    charset: 'utf8',
    loader: { '.png': 'empty' },
    external: ['/fonts/*'],
    banner: { css: '/* GENERATED — do not edit. Source: 00-html-css-js/css/. Build: npm run build:site */' },
    outfile: path.join(WWWROOT, 'style.css'),
  });
  console.log('wwwroot/style.css built');
}

async function buildJs() {
  const entryPoints = (await fs.readdir(path.join(TIER0, 'js')))
    .filter((f) => f.endsWith('.js'))
    .map((f) => path.join(TIER0, 'js', f));

  await build({
    entryPoints,
    bundle: true,
    charset: 'utf8',
    format: 'iife',
    banner: { js: '/* GENERATED — do not edit. Source: 00-html-css-js/js/. Build: npm run build:site */' },
    outdir: WWWROOT,
    outbase: path.join(TIER0, 'js'),
  });
  console.log('wwwroot/*.js built');
}

async function rewriteScriptLiterals() {
  for (const { file, from, to } of SCRIPT_REWRITES) {
    const filePath = path.join(WWWROOT, file);
    const contents = await fs.readFile(filePath, 'utf8');
    if (!contents.includes(from)) {
      throw new Error(`${file}: expected literal ${from} not found — did js/${file} change? Update SCRIPT_REWRITES in tools/build-site-assets.mjs.`);
    }
    await fs.writeFile(filePath, contents.replaceAll(from, to));
    console.log(`wwwroot/${file}: rewrote ${from} -> ${to}`);
  }
}

async function copyStaticAssets() {
  await fs.cp(path.join(TIER0, 'fonts'), path.join(WWWROOT, 'fonts'), { recursive: true });
  await fs.copyFile(path.join(TIER0, 'favicon.svg'), path.join(WWWROOT, 'favicon.svg'));
  console.log('wwwroot/fonts/ and wwwroot/favicon.svg copied');
}

async function main() {
  await fs.mkdir(WWWROOT, { recursive: true });
  await buildCss();
  await buildJs();
  await rewriteScriptLiterals();
  await copyStaticAssets();
}

main().catch((err) => {
  console.error(err);
  process.exitCode = 1;
});
