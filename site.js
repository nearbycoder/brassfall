const guns = [
  ['Rook', 'Tap / Sidearm', 1, 'Time each tap on the ring for extra damage. Your first $26 at the Exchange buys a 50% increase in base power.'],
  ['Jackal', 'Double / Submachine gun', 1, 'One press sends two hits. Fit Pounce to gain overdrive when both find the mark.'],
  ['Harrier', 'Burst / Assault rifle', 1, 'Follow the ring through a three-hit burst. Wingtip boosts the first hit by 40%.'],
  ['Mammoth', 'Fan / Light machine gun', 2, 'Five impacts fan across the face at once. Keep all five on the armor to get the most out of each burst.'],
  ['Osprey', 'Charge / Marksman rifle', 3, 'Release early to catch a jump or wait for a full charge. The blue meter shows how much power you’ve built.'],
  ['Atlas', 'Spin / Rotary gun', 5, 'Hold to spin up the flywheel. At full speed, Atlas hits harder and unlocks a different set of mod effects.']
];
const byId = id => document.getElementById(id);
const pad = number => String(number).padStart(2,'0');
const lineup = document.querySelector('.lineup');
if (/Android/i.test(navigator.userAgent)) {
  const download=byId('get');
  download.href=byId('apk').href;
  download.querySelector('span').textContent='APK 1.8.0';
  download.setAttribute('aria-label','Download Brassfall 1.8.0 for Android');
}
function choose(i) {
  const [name,kind,stage,description] = guns[i];
  byId('unlock').textContent = stage===1?'Available from the start':'Issued at cube '+pad(stage);
  byId('weapon').textContent = name;
  byId('serial').textContent=pad(i+1);
  byId('model').hidden=false;
  byId('inspect').hidden=document.querySelector('.turn').hidden=true;
  if (viewer) viewer.select(i);
  byId('kind').textContent = kind;
  byId('description').textContent = description;
  byId('modsForGun').firstChild.nodeValue='Browse '+name+' mods ';
  byId('model').src = 'media/item'+i+'.webp?v=1.8.0';
  byId('model').alt = name+' in-game model';
  Array.from(lineup.children).forEach((button,j) => button.setAttribute('aria-pressed',String(i===j)));
}
guns.forEach(([name],i) => {
  const button = document.createElement('button');
  const num = document.createElement('small');
  num.textContent=pad(i+1);
  button.append(num,document.createTextNode(name));
  button.onclick=()=>choose(i);
  lineup.append(button);
});
let viewer;
choose(2);
new IntersectionObserver(([entry],observer)=>{
  if(!entry.isIntersecting)return;
  observer.disconnect();
  import('./viewer.js?v=1.8.0').then(module=>{
    viewer=module.init();
    viewer.select(Number(byId('serial').textContent)-1);
  }).catch(()=>{}); // The in-game still remains available without WebGL.
},{rootMargin:'320px'}).observe(byId('armory'));

const chapters=[
  ['marks','Follow the glowing ring. Hit the next mark soon after each jump. Three links tear a fault through the armor.'],
  ['starter','Try the single taps of Rook, the quick pairs of Jackal or the bursts of Harrier. Open the Armory to switch at any time.'],
  ['vendor','Tap Vendor, press Tab or use D-pad up. Follow the lit trail on foot. Step into the ring to open the Exchange.'],
  ['shop','Pick from three offers, reshuffle for free or browse all 18 shelves in the Catalog. The machine saves each purchase immediately.'],
  ['ranks','Spend cash on eight permanent upgrade tracks. Pin a rank to keep its price in view while you play.'],
  ['modes','Switch for free at the machine. Blitz rewards steady hits, Scout rewards quick links, Salvager boosts loot runs and Seismic hits fresh armor harder.'],
  ['shed','First the shell buckles. Then 25 plates peel away to reveal a smaller, differently colored skin. Follow the three colors on the health bar.'],
  ['collapse','Finish the last skin and hit the required marks. A larger cube takes its place on the same pad. Your position and upgrades carry over.'],
  ['perks','After cubes 17, 34, 51, 68 and 85, the Exchange offers a permanent perk. Pick one of three whenever you visit.'],
  ['growth','The Growth Log tracks all 102 cubes and your perks. Weather and light change across six shifts in the same yard.'],
  ['loadout','Open Loadout from Pause to see your stats, active effects, stored mods and perks. You keep the shared power bonus from every fitted mod when you switch guns or modes.'],
  ['controls','In Settings, open Controls and turn Camera shake down to zero to keep your view steady while the cube rocks. For reduced motion throughout the game, open Effects and switch off World and menu motion.']
];
function choices(selector,fn){
  const buttons=document.querySelectorAll(selector+' button');
  buttons.forEach((btn,i)=>btn.onclick=()=>{
    buttons.forEach(b=>b.setAttribute('aria-pressed',String(b===btn)));
    fn(i,btn.textContent);
  });
}
choices('#chapters',(index,label)=>{
  byId('scene').src='media/'+chapters[index][0]+'.webp?v=1.8.0';
  byId('scene').alt=label.slice(2).trim()+' in Brassfall';
  byId('detail').textContent=chapters[index][1];
});
const menu=document.querySelector('.menu');
function toggleMenu(open){
  byId('links').classList.toggle('open',open);
  menu.setAttribute('aria-expanded',String(open));
}
menu.onclick=()=>toggleMenu(menu.getAttribute('aria-expanded')!=='true');
document.addEventListener('click',e=>{if(!menu.contains(e.target))toggleMenu(false)});
document.addEventListener('keydown',e=>{
  if(e.key==='Escape' && byId('links').classList.contains('open')){toggleMenu(false);menu.focus()}
});

const loop=byId('loop'),film=byId('film'),modal=document.querySelector('dialog'),motion=byId('motion');
const places=['First Light','Dust Storm','Cold Snap','Night Watch','Afterburn','Dead Signal'];
const reduce=matchMedia('(prefers-reduced-motion: reduce)');
let yard=4,paused=reduce.matches || navigator.connection?.saveData || false,visible=true;
function motionState(){
  motion.setAttribute('aria-label',paused?'Play backdrop':'Pause backdrop');
  motion.querySelector('use').setAttribute('href',paused?'#play':'#pause');
  if(paused || !visible || document.hidden || modal.open){loop.pause();return}
  if(loop.dataset.yard!==String(yard)){
    loop.dataset.yard=String(yard);
    loop.src='media/yard'+yard+'.mp4?v=1.8.0';
  }
  loop.play().catch(error=>{if(error.name!=='AbortError'){paused=true;motionState()}});
}
loop.onplaying=()=>loop.classList.toggle('on',loop.dataset.yard===String(yard));
function changeYard(diff){
  loop.pause();
  yard=(yard+diff+places.length)%places.length;
  const photo=byId('yard');
  photo.src='media/yard'+yard+'.webp?v=1.8.0';
  photo.alt='Armored cube under the light of the '+places[yard]+' shift';
  byId('sector').textContent='Shift '+pad(yard+1)+' / 06';
  byId('place').textContent=places[yard];
  loop.classList.remove('on');
  motionState();
}
document.querySelector('.prev').onclick=()=>changeYard(-1);
document.querySelector('.next').onclick=()=>changeYard(1);
motion.onclick=()=>{paused=!paused;motionState()};
reduce.onchange=()=>{paused=reduce.matches;motionState()};
document.addEventListener('visibilitychange',motionState);
new IntersectionObserver(([entry])=>{visible=entry.isIntersecting;motionState()}).observe(loop);
function playClip(name,poster,label){
  modal.setAttribute('aria-label',label);
  film.setAttribute('aria-label',label);
  modal.showModal();motionState();
  if(film.dataset.clip!==name){
    film.dataset.clip=name;
    film.poster='media/'+poster+'.webp?v=1.8.0';
    film.src='media/'+name+'.mp4?v=1.8.0';
  }
  film.currentTime=0;
  film.play().catch(()=>{});
}
document.querySelector('.watch').onclick=()=>playClip('gameplay','marks','Gameplay reel');
byId('impactFilm').onclick=()=>playClip('impact','impact','Fixed camera showing the first cube breaking and the next one forming');
modal.onclick=e=>{if(e.target===modal)modal.close()};
modal.onclose=()=>{film.pause();motionState()};

const bindings=[
 ['Move / sprint','LS / press LS','WASD / Shift','Left stick / push past ring'],
 ['Look / center','RS / press RS','Mouse / F','Swipe right side / Find'],
 ['Jump','A','Space','Jump'],
 ['Fire / zoom','RT / LT','Left / right click','Fire / Zoom'],
 ['Reload','X','R','Tap ammo'],
 ['Armory / cycle','Y / LB or RB','Q / 1–6','Armory'],
 ['Find / use vendor','D-pad up','Tab / X','Vendor / Upgrade'],
 ['Overdrive','D-pad right','E','Tap meter'],
 ['Pause / back','Menu / B','Esc','Pause / Back']
];
const hand=byId('hand').querySelector('input');
hand.onchange=()=>layout(2);
function layout(i){
  byId('hand').hidden=i!==2;
  bindings[0][3]=hand.checked?'Right stick / push past ring':'Left stick / push past ring';
  bindings[1][3]=hand.checked?'Swipe left side / Find':'Swipe right side / Find';
  byId('map').replaceChildren(...bindings.flatMap(row=>['dt','dd'].map((tag,j)=>{
    const el=document.createElement(tag);
    el.textContent=row[j?1+i:0];return el;
  })));
}
layout(0);choices('.inputTabs',layout);
const actions=['Jump','Back','Reload','Armory','Previous gun','Next gun','Zoom','Fire','Find vendor','Pause','Sprint','Face cube','Find vendor','Find vendor','Unassigned','Overdrive'];
const keys=Array.from(document.querySelectorAll('[data-key]'));
let poll;
function readController(){
  let device;
  try{
    const list=Array.from(navigator.getGamepads?.()||[]).filter(p=>p?.connected && p.mapping==='standard');
    device=list.find(p=>p.buttons.some(b=>b.pressed) || p.axes.some(x=>Math.abs(x)>.18)) || list[0];
  }catch{byId('signal').textContent='Gamepad input unavailable';return}
  const labels=[];
  keys.forEach(key=>{
    const i=Number(key.dataset.key),value=device?.buttons[i]?.value || 0;
    const active=value>((i===6 || i===7) ? .24 : .5);
    key.classList.toggle('lit',active);
    if(active)labels.push(actions[i]);
  });
  for(let i=0;i<2;i++){
    const x=device?.axes[2*i]||0,y=device?.axes[2*i+1]||0;
    const active=Math.hypot(x,y)>.16;
    const transform=active?'translate('+(x*11)+' '+(y*11)+')':'';
    byId(i?'rightStick':'leftStick').setAttribute('transform',transform);
    byId(i?'rs':'ls').setAttribute('transform',transform);
    if(active)labels.push(i?'Look':'Move');
  }
  const status=labels.length?labels.join(' + '):device?'Gamepad connected':'Press a button to connect';
  if(byId('signal').textContent!==status)byId('signal').textContent=status;
  poll=requestAnimationFrame(readController);
}
new IntersectionObserver(([entry])=>{
  cancelAnimationFrame(poll);
  if(entry.isIntersecting)readController();
}).observe(byId('pad'));
