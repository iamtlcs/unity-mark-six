import { build } from 'esbuild';
import { cp, readFile, writeFile, access } from 'node:fs/promises';

// Only the Vercel deployment needs the launch function and telemetry.
const source = 'Build/Web';
const html = await readFile(source + '/index.html', 'utf8');
const start = html.indexOf("<script>\nif(typeof createUnityInstance===");
const end = html.indexOf('</script>', start);
if (start < 0 || end < 0) throw new Error('Unity bootstrap not found in the Web player');
for (const file of ['Web.loader.js', 'Web.wasm', 'Web.framework.js', 'Web.data']) {
  await access(source + '/Build/' + file);
}
await cp(source, 'dist', { recursive: true });
await build({
  entryPoints: ['web/vercel.js'], outfile: 'dist/vercel-player.js',
  bundle: true, minify: true, platform: 'browser', target: 'es2022',
  define: { 'process.env.NODE_ENV': '"production"' }
});
await writeFile('dist/index.html', html.slice(0, start) +
  '<script src="/vercel-player.js"></script>' + html.slice(end + '</script>'.length));
