const guns = [
  ['Rook', 'Sidearm', 1, 'The starter. Eighteen rounds give you room to learn the first core and bank your first upgrade.'],
  ['Jackal', 'Submachine gun', 3, 'Twice the starting fire rate of the Rook. Grab a supply drone to keep the streak going.'],
  ['Harrier', 'Assault rifle', 6, 'A steady all-rounder for tracking a moving target through a long streak.'],
  ['Mammoth', 'Light machine gun', 10, 'A 65-round magazine makes it easier to keep firing as the core sheds armor.'],
  ['Osprey', 'Marksman rifle', 14, 'A slower rhythm with a bigger reward for each bullseye.'],
  ['Atlas', 'Rotary gun', 19, 'Ninety rounds and the fastest base fire rate in the armory. Save overdrive for the Citadels.']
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
  byId('model').src = 'media/item'+i+'.webp';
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
  [1,'Pine Ridge'],[6,'Dust Basin'],[14,'Cold Snap'],
  [17,'Night Watch'],[21,'Afterburn'],[30,'Dead Signal']
];
let current=0;
function step(by) {
  current=(current+by+slides.length)%slides.length;
  const [stage,place]=slides[current];
  byId('scene').src='media/stage'+pad(stage)+'.webp';
  byId('scene').alt='First-person gameplay at '+place+', stage '+stage;
  byId('position').textContent=pad(current+1)+' / '+pad(slides.length);
  byId('caption').textContent=place;
}
document.querySelector('.next').onclick=()=>step(1);
document.querySelector('.prev').onclick=()=>step(-1);
