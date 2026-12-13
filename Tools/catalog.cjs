// Export the game's stockbook so the website and the Exchange agree on every ID.
const fs = require('node:fs');
const path = require('node:path');
const root = path.join(__dirname, '..');
const source = fs.readFileSync(path.join(root, 'Game/Assets/Scripts/Core/Designs.cs'), 'utf8');
const labels = source.match(/string\[\] Sections\s*=\s*\{([^}]+)\}/)[1];
const shelves = Array.from(labels.matchAll(/"(?:[^"\\]|\\.)*"/g), m => JSON.parse(m[0]));
const items = Array.from(source.matchAll(/new Design\((.*)\),/g), m => JSON.parse('[' + m[1] + ']'));
if (shelves.length !== 18 || items.length !== 216 || new Set(items.map(row => row[0])).size !== items.length ||
    items.some(row => row.length !== 2 || !row.every(x => typeof x === 'string' && x.length))) {
  throw new Error('Check the shelf count, names and descriptions in Designs.cs.');
}
const file = path.join(root, 'site/catalog.js');
const result = [
  '// Generated from the game by node Tools/catalog.cjs.',
  'export const shelves = ' + JSON.stringify(shelves) + ';',
  'export const stock = [',
  ...items.map(row => '  ' + JSON.stringify(row) + ','),
  '];', ''
].join('\n');
if (process.argv.includes('--check')) {
  if (fs.readFileSync(file, 'utf8') !== result) throw new Error('Run node Tools/catalog.cjs to refresh the site.');
} else fs.writeFileSync(file, result);
console.log('Catalog matches ' + items.length + ' designs on ' + shelves.length + ' shelves.');
