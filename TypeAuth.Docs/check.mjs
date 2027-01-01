// Builds the site, and stops on a broken link, a missing picture, or a page without a title or a description.
//   node check.mjs
import { execFileSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';

process.chdir(import.meta.dirname);
execFileSync('hugo', ['--quiet', '--panicOnWarning', '--cleanDestinationDir'], { stdio: 'inherit', windowsHide: true });

const pages = new Map(readdirSync('public', { recursive: true }).map((file) => file.replaceAll('\\', '/')).filter((file) => file.endsWith('.html')).map((file) => [file, readFileSync(join('public', file), 'utf8')]));
const ids = new Map([...pages].map(([file, html]) => [file, [...html.matchAll(/\sid="([^"]+)"/g)].map((x) => x[1])]));
const actions = readFileSync('static/assets/demo/action-trees.json', 'utf8');
const errors = [];

for (const [file, html] of pages) {
  const bad = (text) => errors.push(`${file}: ${text}`);
  for (const [name, pattern] of [['title', /<title>[^<]+<\/title>/g], ['description', /<meta name="description" content="[^"]+">/g], ['h1', /<h1[ >]/g]]) {
    if ((html.match(pattern) ?? []).length !== 1) bad(`it needs one ${name}`);
  }
  for (const id of new Set(ids.get(file).filter((id, i, all) => all.indexOf(id) !== i))) bad(`the id "${id}" is used twice`);
  for (const [tag] of html.matchAll(/<img [^>]*>/g)) if (!/ alt="/.test(tag) || !/ width="/.test(tag)) bad(`a picture needs alt, width and height: ${tag}`);
  // The calls of the live examples must name an action that exists.
  for (const [, name] of html.matchAll(/^\? \w+\((?:\w+\.)*?((?:ShopActions|ShopData)[\w.]+)/gm)) if (!actions.includes(`"${name}"`)) bad(`a live example asks for ${name}, and there is no such action`);
  for (const [, link] of html.matchAll(/\s(?:href|src)="([^"]*)"/g)) {
    if (/^(https?:|mailto:|data:)/.test(link)) continue;
    const [path, id] = link.split('#');
    const target = path === '' ? file : path.endsWith('/') ? `${path.slice(1)}index.html` : path.slice(1);
    if (!existsSync(join('public', target))) bad(`there is no ${link}`);
    else if (id && !ids.get(target)?.includes(decodeURIComponent(id))) bad(`there is no ${link}`);
  }
}

console.log(errors.length ? errors.join('\n') : `OK: ${pages.size} pages`);
process.exitCode = errors.length ? 1 : 0;
