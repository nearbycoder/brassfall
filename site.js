const guns = [
  ['Rook', 'Tap / Sidearm', 1, 'Eight rounds, two shots per second and one point of base power. Time your taps on the mark and save $796 for your first Impact upgrade.'],
  ['Jackal', 'Double / Submachine gun', 3, 'One press sets off two hits. Release early to let the second follow through.'],
  ['Harrier', 'Burst / Assault rifle', 6, 'Steer a three-hit burst as the mark jumps. Landing the last hit on the ring pays a bonus.'],
  ['Mammoth', 'Fan / Light machine gun', 10, 'Five simultaneous impacts tear across the plate. Center the fan for more damage. Each blast can earn one mark.'],
  ['Osprey', 'Charge / Marksman rifle', 14, 'Hold for a full-power shot or release early to catch a moving mark. Watch the blue meter.'],
  ['Atlas', 'Spin / Rotary gun', 19, 'Keep firing as the flywheel gathers speed. Stay at full speed for a damage boost.']
];
const byId = id => document.getElementById(id);
const pad = number => String(number).padStart(2,'0');
const lineup = document.querySelector('.lineup');
function choose(i) {
  const [name,kind,stage,description] = guns[i];
  byId('unlock').textContent = 'Issued at core '+pad(stage);
  byId('weapon').textContent = name;
  byId('serial').textContent=pad(i+1);
  byId('model').hidden=false;
  byId('inspect').hidden=document.querySelector('.turn').hidden=true;
  if (viewer) viewer.select(i);
  byId('kind').textContent = kind;
  byId('description').textContent = description;
  byId('model').src = 'media/item'+i+'.webp?v=1.7.0';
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
  import('./viewer.js?v=1.7.0').then(module=>{
    viewer=module.init();
    viewer.select(Number(byId('serial').textContent)-1);
  }).catch(()=>{}); // The in-game still remains available without WebGL.
},{rootMargin:'320px'}).observe(byId('armory'));

const chapters=[
  ['stage06','Watch the damage climb as you chase the mark. Catch three jumps in a row to tear a fault through the armor.'],
  ['salvage','Land eight marks on one layer to knock a canister loose. Sprint to the green ring before the timer runs out.'],
  ['shop','Pin a rank in the workshop. As soon as you earn enough, fit it from the yard. Your first $796 buys a 50% boost to base damage.'],
  ['locks','When the armor closes, hold fire on the numbered locks in order. These shots cost no ammo.'],
  ['draft','Every fifth core is a Citadel. Each of the first five gives you a choice of three perks to keep for the rest of your run.'],
  ['orders','Pause to check your three work orders. Collect stamps across all 30 cores to unlock seven new colors for critical hits. Pick your favorite in Settings under Damage.'],
  ['collapse','The last hit starts a chain reaction across 25 panels. A Citadel sends up a second burst in your earned ink.'],
  ['settings4','In Settings, open Effects to change the particle limit, smoke and metal fragments. Automatic adapts to your device and graphics preset.'],
  ['map','Choose Campaign Map on the title screen to browse the six yards, see each cleared core and revisit your perk choices. Resume picks up at your last save.'],
  ['focus','Under Settings → HUD, switch HUD layout to Focus. Compact gauges and fewer labels leave more room to see the mark.']
];
function choices(selector,fn){
  const buttons=document.querySelectorAll(selector+' button');
  buttons.forEach((btn,i)=>btn.onclick=()=>{
    buttons.forEach(b=>b.setAttribute('aria-pressed',String(b===btn)));
    fn(i,btn.textContent);
  });
}
choices('#chapters',(index,label)=>{
  byId('scene').src='media/'+chapters[index][0]+'.webp?v=1.7.0';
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
const places=['Pine Ridge','Dust Basin','Cold Snap','Night Watch','Afterburn','Dead Signal'];
const reduce=matchMedia('(prefers-reduced-motion: reduce)');
let yard=4,paused=reduce.matches || navigator.connection?.saveData || false,visible=true;
function motionState(){
  motion.setAttribute('aria-label',paused?'Play backdrop':'Pause backdrop');
  motion.querySelector('use').setAttribute('href',paused?'#play':'#pause');
  if(paused || !visible || document.hidden || modal.open){loop.pause();return}
  if(loop.dataset.yard!==String(yard)){
    loop.dataset.yard=String(yard);
    loop.src='media/yard'+yard+'.mp4?v=1.7.0';
  }
  loop.play().catch(error=>{if(error.name!=='AbortError'){paused=true;motionState()}});
}
loop.onplaying=()=>loop.classList.toggle('on',loop.dataset.yard===String(yard));
function changeYard(diff){
  loop.pause();
  yard=(yard+diff+places.length)%places.length;
  const photo=byId('yard');
  photo.src='media/yard'+yard+'.webp?v=1.7.0';
  photo.alt='Armored core in the '+places[yard]+' yard';
  byId('sector').textContent='Yard '+pad(yard+1)+' / 06';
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
document.querySelector('.watch').onclick=()=>{
  modal.showModal();motionState();
  if(!film.src)film.src='media/gameplay.mp4?v=1.7.0';
  film.currentTime=0;
  film.play().catch(()=>{});
};
modal.onclick=e=>{if(e.target===modal)modal.close()};
modal.onclose=()=>{film.pause();motionState()};

const bindings=[
 ['Move / sprint','LS / press LS','WASD / Shift','Left stick / push past ring'],
 ['Look / center','RS / press RS','Mouse / F','Swipe right side / Find'],
 ['Jump','A','Space','Jump'],
 ['Fire / zoom','RT / LT','Left / right click','Fire / Zoom'],
 ['Reload','X','R','Tap ammo'],
 ['Armory / cycle','Y / LB or RB','Q / 1–6','Armory'],
 ['Workshop / fit','D-pad up / down','Tab / X','Upgrades / tap pin'],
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
const actions=['Jump','Back','Reload','Armory','Previous gun','Next gun','Zoom','Fire','Workshop','Pause','Sprint','Face core','Workshop','Fit pinned rank','Unassigned','Overdrive'];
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
