// Règle « une classe par élément » (docs/FRONTEND.md, DS13) : un élément porte au plus
// une classe et un modificateur. Échoue si un attribut class statique en contient plus de 2,
// ou si un élément cumule plus de 2 classes entre class="…" et [class.x] liés.
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join, relative } from 'node:path';

const root = new URL('../src/app/', import.meta.url).pathname;
const MAX = 2;

function* files(dir) {
  for (const name of readdirSync(dir)) {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) yield* files(path);
    else if (name.endsWith('.html') || (name.endsWith('.ts') && !name.endsWith('.spec.ts'))) yield path;
  }
}

// Gabarit d'un composant : fichier .html, ou propriété template: `…` d'un .ts.
function templates(path) {
  const text = readFileSync(path, 'utf8');
  if (path.endsWith('.html')) return [{ text, offset: 0 }];
  return [...text.matchAll(/template:\s*`([\s\S]*?)`/g)].map((m) => ({ text: m[1], offset: m.index }));
}

const problems = [];
for (const path of files(root)) {
  const source = readFileSync(path, 'utf8');
  for (const { text, offset } of templates(path)) {
    for (const tag of text.matchAll(/<[a-z][\w-]*(\s[^<>]*?)?\/?>/gs)) {
      const attrs = tag[1] ?? '';
      const statik = /\sclass="([^"]*)"/.exec(attrs);
      const count = (statik ? statik[1].trim().split(/\s+/).filter(Boolean).length : 0) + [...attrs.matchAll(/\[class\.[\w-]+\]/g)].length;
      if (count > MAX) {
        const line = source.slice(0, source.indexOf(tag[0], offset)).split('\n').length;
        problems.push(`${relative(process.cwd(), path)}:${line}  ${count} classes : ${tag[0].slice(0, 90)}`);
      }
    }
  }
}

if (problems.length) {
  console.error(`Plus de ${MAX} classes sur un élément (une classe + un modificateur au plus) :\n${problems.join('\n')}`);
  process.exit(1);
}
console.log('Gabarits : au plus une classe et un modificateur par élément');
