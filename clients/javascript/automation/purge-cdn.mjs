import { readdir, readFile } from 'node:fs/promises';

const root = new URL('../', import.meta.url);
const { name } = JSON.parse(await readFile(new URL('package.json', root), 'utf-8'));
const files = (await readdir(new URL('dist/', root))).filter((file) => file.endsWith('.js'));

const urls = ['', ...files.map((file) => `/dist/${file}`)].map((path) => `https://purge.jsdelivr.net/npm/${name}@latest${path}`);

const results = await Promise.all(urls.map(async (url) => {
  try {
    return { url, status: (await fetch(url)).status };
  } catch (error) {
    return { url, status: String(error) };
  }
}));

for (const { url, status } of results) console.log(`${status === 200 ? 'Purged' : 'Failed'}: ${url} (${status})`);
if (results.some(({ status }) => status !== 200)) process.exit(1);
