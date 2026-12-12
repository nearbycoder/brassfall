// Six screen-printed elevations. Each panel has its own horizon, ink and weather.
const {Resvg}=require('@resvg/resvg-js'), fs=require('node:fs'), path=require('node:path')
const art=path.resolve(__dirname,'../Game/Assets/Resources/Type')
const palette=[
 ['f0bc73','d7793f','8d5e40','494433','1e2722'],
 ['ffd279','eb783d','b65231','6e3829','321e1c'],
 ['d5e5d5','98b7b1','5b858f','324959','15242f'],
 ['4f7384','bc7d66','41566b','252e46','111a2e'],
 ['ffb443','e3421b','a73724','692822','281d21'],
 ['b2c2a7','9c9570','59706c','36494b','1c2c31']
]
let seed=6608
const rand=n=>{seed=seed*16807%2147483647;return Math.floor(n*seed/2147483647)}
function panorama(i) {
 const [sky,haze,mountain,mid,ink]=palette[i], glow=i==3?'fff3c2':'ffecac'
 let s='<defs><linearGradient id="d'+i+'" x2="0" y2="1"><stop stop-color="#'+sky+'"/><stop offset="1" stop-color="#'+haze+'"/></linearGradient></defs>'
 s+='<rect width="512" height="192" fill="url(#d'+i+')"/>'
 function line(a,b,c,d,w,col){s+='<path d="M'+a+' '+b+'L'+c+' '+d+'" stroke="#'+col+'" stroke-width="'+w+'"/>'}
 function shape(d,col){s+='<path d="'+d+'" fill="#'+col+'"/>'}
 const box=(x,y,w,h,c)=>shape('M'+x+' '+y+'h'+w+'v'+h+'h-'+w+'Z',c)
 function dot(x,y,r,col){s+='<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="#'+col+'"/>'}
 const sun=[354,160,317,411,291,197][i]
 dot(sun,62,36,glow)
 for(let n=0;n<27;n++)box(rand(552)-80,11+rand(76),rand(96)+6,1+rand(3),n%4?sky:haze)
 for(let p=0;p<2;p++){
  const c=p?mid:mountain
  for(let x=-38;x<540;x+=14+rand(17)){
   const y=48+p*40+rand(55)
   if(i===1||i===3||i===5){
    box(x,y,55,166-y,c)
    if(i===1)box(x+7,y-8,27,10,c)
    if(i===3)for(let b=0;b<8;b++)box(x+rand(38),y+3+rand(44),4,2,glow)
   }else{
    shape('M'+x+' '+y+'l-66 82v52h150v-42Z',c)
    if(i===2)shape('M'+x+' '+y+'l-17 22 14-8 3 10 6-10 14 8Z','e0ebda')
   }
  }
 }
 function tower(x,y,w){
  box(x-w/2,y,w,175-y,ink)
  for(let r=0;r<3;r++)box(x-w/2,y+6+r*8,w,3,haze)
  box(x-w/2-2,y-2,w+4,4,ink)
  dot(x,y-4,1.5,glow)
 }
 function girder(x,y,w,h){
  for(let b=0;b<2;b++)line(x+b*w,y,x+b*w,y+h,3,ink)
  for(let dy=0;dy<=h-12;dy+=14){
   line(x,y+dy,x+w,y+dy+14,2,ink);line(x+w,y+dy,x,y+dy+14,1,ink)
  }
 }
 function pine(x,y,h){
  for(let n=0;n<4;n++)shape('M'+x+' '+(y+n*h*.18)+'l-'+(.11+n*.026)*h+' '+h*.5+'h'+(.22+n*.052)*h+'Z',ink)
 }
 if(i===0||i===2)for(let j=0;j<57;j++){let x=rand(530),h=rand(31)+(x<120||x>399?39:4);pine(x,163-h,h)}
 if(i===0||i===3){
  girder(129,41,20,125);box(68,34,225,7,ink);box(76,31,32,16,ink)
  line(92,34,139,9,2,ink);line(139,9,274,34,2,ink);line(139,8,139,34,3,ink)
  for(let x of [241,247])line(x,36,x,86,1,ink)
  box(235,83,17,12,ink)
 }
 if(i===1||i===4){
  for(const x of [64,96,379,402])tower(x,24+rand(58),13)
  for(let x=116;x<366;x+=43){
   box(x,115,39,52,ink);shape('M'+x+' 116l19-21 20 21Z',ink)
   for(let j=0;j<4;j++)box(x+4+j*8,123,5,13,glow)
  }
  line(64,62,402,87,4,ink)
 }
 if(i===2||i===5){
  for(const x of [88,376,456]){
   const y=x===376?18:59
   girder(x,y+28,18,139-y);line(x+9,y,x+9,y+41,3,ink);dot(x+9,y,3,glow)
   line(x+9,y+26,x-36,159,1,ink);line(x+9,y+26,x+59,159,1,ink)
   for(let j=0;j<3;j++)box(x-10+j*3,y+12+j*8,38-6*j,3,ink)
  }
 }
 for(let x=0;x<512;x+=21){
  const y=135+rand(26)
  box(x,y,23,170-y,ink);box(x+4,y-3,6,5,ink)
  for(let b=0;b<3;b++)if(rand(3))box(x+b*6+3,y+6,4,2,glow)
 }
 box(0,162,512,30,ink)
 for(let j=0;j<55;j++)box(rand(512),166+rand(24),rand(45),1,mid)
 for(let j=0;j<2600;j++)box(rand(512),rand(192),1+rand(3),1,rand(2)?'ffffff22':'00000025')
 return s
}
let atlas='<svg xmlns="http://www.w3.org/2000/svg" width="2048" height="1152" viewBox="0 0 1024 576">'
for(let i=0;i<6;i++)atlas+='<svg x="'+i%2*512+'" y="'+Math.floor(i/2)*192+'" width="512" height="192" overflow="hidden">'+panorama(i)+'</svg>'
const out=path.join(art,'Yards.png')
fs.writeFileSync(out,new Resvg(atlas+'</svg>').render().asPng())
fs.writeFileSync(out+'.meta',fs.readFileSync(path.join(art,'Dial.png.meta'),'utf8').replace(/guid: \w+/,'guid: 51edc22879024e07932adf300887a736').replace('nPOTScale: 1','nPOTScale: 0'))
