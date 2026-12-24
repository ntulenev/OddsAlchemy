import { build } from 'esbuild';

await build({
  entryPoints: ['src/main.js'],
  outdir: '../src/OddsAlchemy/wwwroot/assets',
  bundle: true,
  minify: true,
  format: 'esm',
  target: 'es2022',
  loader: { '.woff2': 'file', '.svg': 'file' }
});
