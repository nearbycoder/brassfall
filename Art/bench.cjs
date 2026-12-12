// Original screen-print shapes. Run with Node and @resvg/resvg-js.
const {Resvg}=require('@resvg/resvg-js'),fs=require('node:fs'),crypto=require('node:crypto')
process.chdir(require("path").join(__dirname,'..'))
const folder="Game/Assets/Resources/Type/"
let seed=43215
function random(){ seed=(seed*16807)%2147483647;return seed/2147483647 }
function stamp(name,w,h,shapes,grain=0){
 let grains=''
 for(let i=0;i<grain;i++){
  let x=(random()*w)|0,y=(random()*h)|0
  grains+='M'+x+' '+y+'l'+(1+8*random()**4)+' -0.6 0 '+(1+2*random())+' -4 0z'
 }
 const svg='<svg xmlns="http://www.w3.org/2000/svg" width="'+w*2+'" height="'+h*2+'" viewBox="0 0 '+w+' '+h+'"><mask id="a"><rect width="100%" height="100%" fill="white"/><path d="'+grains+'" fill="#d4d4d4"/></mask><g mask="url(#a)">'+shapes+'</g></svg>'
 let file=folder+name+'.png'
 fs.writeFileSync(file,new Resvg(svg).render().asPng())
 let meta=fs.readFileSync(folder+'Wordmark.png.meta','utf8').replace(/guid: \w+/,'guid: '+crypto.createHash('md5').update('brassfall-'+name).digest('hex')).replace('nPOTScale: 1','nPOTScale: 0')
 fs.writeFileSync(file+'.meta',meta)
}
stamp('Ribbon',360,72,'<path fill="white" d="M0 13L13 0H360L349 55L333 72H0Z"/><path d="M346 72L356 23V56Z" fill="white"/>',170)
stamp('Chit',440,476,'<path d="M16 0H440V369q-12 8 0 16v69l-22 22H0v-91q12-8 0-16V16Z" fill="white"/>',850)
stamp('Plate',900,628,'<path fill="white" d="M0 42L42 0H720L739 17H885L900 32V594L866 628H190L170 611H16L0 595Z"/>',250)
const spokes=(n,shape)=>Array.from({length:n},(_,i)=>'<g transform="rotate('+i*360/n+' 128 128)">'+shape+'</g>').join('')
const circle=(r,w=3,d='')=>'<circle cx="128" cy="128" r="'+r+'" fill="none" stroke-width="'+w+'" stroke-dasharray="'+d+'"/>'
const path=(d,w=4)=>'<path d="'+d+'" stroke-width="'+w+'"/>'
const plate=(d,c='#29251f')=>'<path d="'+d+'" fill="'+c+'"/>'
let drawings=[
 spokes(8,plate('M116 44L122 22H134L140 44L145 61H111Z'))+circle(74,10)+circle(59)+circle(49,8,'3 8')+plate('M95 92H161L146 131H171L128 179L85 131H110Z','#302920')+path('M112 104H145M115 111H142',2),
 spokes(3,plate('M124 107Q77 57 119 28C168 5 200 65 194 90Q158 48 124 107Z','#40362b')+path('M121 87Q110 40 153 43',3))+circle(24,6)+circle(11)+circle(96,4,'14 9'),
 [65,32,0].map(y=>'<g transform="translate(0 '+y+')">'+plate('M42 88L128 48L214 88V106L128 146L42 106Z')+path('M42 88L128 128L214 88M128 128V146M62 88L128 58L194 88L128 118Z',2)+'</g>').join(''),
 circle(83,4)+circle(70,9,'2 10')+circle(48)+circle(21,6)+spokes(4,path('M128 18V91M115 32H141M121 77H135'))+circle(4,7),
 [64,48,32,16,0].map(y=>'<g transform="translate(0 '+y+')"><path d="M52 92V108A76 32 0 0 0 204 108V92" fill="#2b251f"/><ellipse cx="128" cy="92" rx="76" ry="32" fill="#302a21"/></g>').join('')+path('M102 80L92 102H105L116 80ZM125 80L115 102H128L139 80ZM148 80L138 102H151L162 80Z',3),
 spokes(4,'<g transform="translate(72 72)"><circle r="30"/><circle r="22" stroke-dasharray="6 6"/><circle r="8"/><path d="M8 8L48 48L32 48L4 16Z" fill="#302520"/></g>')+plate('M97 106L128 85L159 106L149 159L128 170L107 159Z')+path('M108 115H148M115 127H141M120 139H136'),
 circle(91)+circle(64)+circle(34)+path('M128 29V227M29 128H227M128 128L186 59',2)+plate('M128 128L150 43Q193 55 211 100Z','#75532f')+path('M72 161H98M85 148V174M156 85H186M171 70V100',6),
 circle(85,4,'22 7')+circle(71)+path('M15 127H65L85 80L105 168L135 37L150 218L168 108L184 128H242',8)
]
drawings.forEach((d,i)=>{
 let base='<g stroke="white" fill="none" stroke-width="3" stroke-linejoin="round">'+circle(114,1,'12 5')+circle(108,2,'1 6')+spokes(4,path('M128 7V28M122 12H134',2))+d+'</g>'
 stamp('Diagram'+i,256,256,base,175)
})
