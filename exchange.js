import { shelves, stock } from './catalog.js?v=1.8.0';

const el = id => document.getElementById(id);
const picker = el('shelves');
const query = el('query');
const cards = el('tickets');
const previous = el('stockPrev');
const next = el('stockNext');
const size = 3;
let start = 0;
let pool = [];

// Same dial and specimen atlases as the in-game cabinet.
const emblems = [2,26,1,18,13,17,12,19,0,25,22,20];
const groups = ['Weapon', 'Mode', 'Shared'];
const type = i => i < 6 ? 0 : i < 10 ? 1 : 2;
const groupNodes = groups.map(label => {
  const node = document.createElement('optgroup');
  node.label = label;
  picker.append(node);
  return node;
});
shelves.forEach((label,i) => groupNodes[type(i)].append(new Option(label,String(i))));
const inventory = stock.map(([name, effect],i) => {
  const shelf = Math.floor(i/12);
  const search = [shelves[shelf],groups[type(shelf)],name,effect,String(i+1).padStart(3,'0')].join(' ').toLowerCase();
  return {id:i+1,name,effect,shelf,search};
});

function part(tag, text = '') {
  const node = document.createElement(tag);
  node.textContent = text;
  return node;
}

function ticket({id,name,effect,shelf}) {
  const family = type(shelf);
  const row = part('li');
  row.className = 'ticket ticket-' + family;
  const heading = part('div');
  const emblem = part('div');
  const price = part('div');
  const print = part('span');
  heading.className = 'foil';
  heading.append(part('strong', shelves[shelf]), part('small', groups[family]));
  emblem.className = 'schematic';
  emblem.setAttribute('aria-hidden','true');
  if (!family) {
    print.className = 'mini';
    print.style.backgroundPosition = (shelf%2)*100 + '% ' + Math.floor(shelf/2)*50 + '%';
  } else {
    const symbol = emblems[shelf-6];
    print.className = 'symbol';
    print.style.setProperty('--at', (symbol%8)*100/7 + '% ' + Math.floor(symbol/8)*100/3 + '%');
  }
  emblem.append(print);
  price.className = 'tear';
  price.append(part('span','MOD  /  #'+String(id).padStart(3,'0')),part('strong','1 chip'));
  row.append(heading,emblem,part('h3',name),part('p',effect),price);
  return row;
}

function render() {
  const count = pool.length;
  cards.replaceChildren(...pool.slice(start,start+size).map(ticket));
  el('empty').hidden = count > 0;
  cards.hidden = !count;
  el('count').textContent = count ? (start+1)+'–'+Math.min(count,start+size)+' of '+count : '0 matches';
  previous.disabled = next.disabled = count <= size;
  el('surprise').disabled = count < 2;
}
function filter() {
  const selected = Number(picker.value);
  const terms = query.value.trim().toLowerCase().replaceAll('#','').split(/\s+/);
  pool = inventory.filter(item => (selected === -1 || item.shelf === selected) &&
    terms.every(term => item.search.includes(term)));
  start = 0;
  render();
}

picker.addEventListener('change',filter);
query.addEventListener('input',filter);
previous.onclick = () => {start = start ? start-size : Math.floor((pool.length-1)/size)*size; render()};
next.onclick = () => {start = start+size < pool.length ? start+size : 0; render()};
el('surprise').onclick = () => {
  const first = pool[start];
  for (let j = pool.length-1; j>0; j--) {
    const k = Math.floor(Math.random()*(j+1));
    [pool[j],pool[k]] = [pool[k],pool[j]];
  }
  if (pool[0] === first) pool.push(pool.shift());
  start = 0;
  render();
};
el('empty').querySelector('button').onclick = () => {
  picker.value='-1';
  query.value='';
  filter();
  query.focus();
};
el('modsForGun').onclick=()=>{
  picker.value=String(Number(el('serial').textContent)-1);
  query.value='';
  filter();
};
// Start with the three designs on the Harrier's opening tickets.
const picks = [24,72,133];
pool = [...picks.map(i=>inventory[i]),...inventory.filter((_,i)=>!picks.includes(i))];
render();
