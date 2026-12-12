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
  byId('unlock').textContent = 'Stage '+pad(stage);
  byId('weapon').textContent = name;
  byId('kind').textContent = kind;
  byId('description').textContent = description;
  byId('model').src = 'media/item'+i+'.webp?v=1.3.0';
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
choose(2);
const slides=[
  [1,'Pine Ridge'],[6,'Dust Basin'],[10,'Dust Basin'],[14,'Cold Snap'],
  [17,'Night Watch'],[21,'Afterburn'],[30,'Dead Signal']
];
const cores=document.querySelector('.cores');
slides.forEach(([stage,place],i)=>{
  const button=document.createElement('button');
  button.textContent=pad(stage);
  button.setAttribute('aria-label','Core '+stage+' at '+place);
  button.onclick=()=>step(i-current);
  cores.append(button);
});
let current=0;
function step(by) {
  current=(current+by+slides.length)%slides.length;
  const [stage,place]=slides[current];
  byId('scene').src='media/stage'+pad(stage)+'.webp?v=1.3.0';
  byId('scene').alt='First-person gameplay at '+place+', stage '+stage;
  byId('position').textContent=pad(current+1)+' / '+pad(slides.length);
  byId('caption').textContent=place;
  const n=stage-1;
  const meters=(2.1+.54*n+.025*n*n).toFixed(1);
  byId('height').textContent='Core '+pad(stage)+'  /  '+meters+' m';
  Array.from(cores.children).forEach((button,i)=>button.setAttribute('aria-pressed',String(i===current)));
}
step(0);
document.querySelector('.next').onclick=()=>step(1);
document.querySelector('.prev').onclick=()=>step(-1);

const bench=[
  ['shop','See what the next rank costs and how it changes your stats before you spend a credit.'],
  ['armory','Turn each gun around on the inspection stand and check the firing pattern before it unlocks.'],
  ['draft','Keep one perk from each of the first five Citadels for the rest of the campaign.'],
  ['settings1','Choose 1440p or 4K on compatible displays. Tune motion, particle density, the crosshair and four audio levels.']
];
const tabs=document.querySelectorAll('.bench-tabs button');
tabs.forEach((tab,i)=>tab.onclick=()=>{
  tabs.forEach((el,j)=>el.setAttribute('aria-pressed',String(i===j)));
  byId('inside').src='media/'+bench[i][0]+'.webp?v=1.3.0';
  byId('inside').alt=tab.textContent+' in Brassfall';
  byId('detail').textContent=bench[i][1];
});
