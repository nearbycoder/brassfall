// Original monochrome equipment marks. 8 columns, 4 rows, rendered at 128 px per cell.
const fs=require('node:fs'), {Resvg}=require('@resvg/resvg-js')
const file=require('node:path').resolve(__dirname,'../Game/Assets/Resources/Type/Dial.png')
const path=(d,w=3)=>'<path stroke-width="'+w+'" d="'+d+'"/>'
const fill=d=>'<path stroke="none" fill="white" d="'+d+'"/>'
const ring=(r,x=24,y=24)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'"/>'
const repeat=(n,shape)=>Array.from({length:n},(_,i)=>'<g transform="rotate('+i*360/n+' 24 24)">'+shape+'</g>').join('')
const glyphs=[
 // fractured cube, wallet, drive, wrench
 fill('M3 13L23 2L42 12L29 19L24 16L16 21Z M3 17L21 27V46L3 35Z M26 26L44 16V35L26 46V38L35 31L26 34Z'),
 path('M4 12H44V37H4Z M4 20H44 M10 29H20 M35 26V32 M30 26V32'),
 fill('M26 2L8 28H22L18 46L41 16H28L35 2Z'),
 path('M40 21A12 12 0 0 1 25 24L11 40A4 4 0 0 1 5 34L21 19A12 12 0 0 1 35 4L27 12L35 19L43 11Q44 17 40 21Z'),
 // pin, arrow, sliders, manual
 path('M12 13L35 36 M25 7L42 24 M17 18L27 9 M30 31L40 22 M12 13L11 19L29 37L35 36 M19 29L6 42'),
 path('M5 24H42 M27 10L42 24L27 38',4),
 path('M6 11H15 M23 11H42 M6 24H29 M37 24H42 M6 37H11 M19 37H42')+ring(4,19,11)+ring(4,33,24)+ring(4,15,37),
 path('M24 13Q17 8 4 8V37Q17 37 24 42Q31 37 44 37V8Q31 8 24 13V42 M11 17L18 19 M11 24L18 26 M30 19L37 17 M30 26L37 24'),
 // audio, video, pointer, HUD
 path('M5 18H13L23 9V39L13 30H5Z M30 15Q40 24 30 33 M36 9Q51 24 36 39'),
 path('M4 7H44V33H4Z M24 33V40 M12 41H36'),
 path('M8 5L41 25L27 28L20 41Z M27 28L39 42'),
 path('M4 18V7H16 M32 7H44V18 M4 30V41H16 M32 41H44V30 M14 24H34 M24 14V34'),
 // effects, damage, pad, lock
 path('M8 40L22 26 M6 25L11 20 M20 41L27 34')+fill('M30 3L33 15L45 18L33 21L30 33L27 21L15 18L27 15Z M13 4L15 10L21 12L15 14L13 20L11 14L5 12L11 10Z'),
 ring(15)+ring(6)+repeat(4,path('M24 3V12')),
 path('M12 12Q7 12 5 23L3 34Q3 43 11 36L17 30H31L37 36Q45 43 45 34L43 23Q41 12 36 12Z M10 21H20 M15 16V26')+ring(1.6,30,23)+ring(1.6,36,18),
 path('M9 20H39V41H9Z M15 20V14A9 9 0 0 1 33 14V20 M24 28V34',3.5),
 // check, streak, fault, drone
 path('M6 24L19 37L42 11',5),
 fill('M26 2C25 15 9 17 9 30Q9 40 21 45Q13 34 24 25Q23 31 29 33Q32 30 31 26Q39 38 27 45Q44 40 40 25Q38 18 34 16Q35 22 31 23Q33 13 26 2Z'),
 path('M3 25H13L20 9L27 39L33 25H45',4),
 path('M3 12H14L19 21H29L34 12H45 M8 12V20L17 25H31L40 20V12 M18 29L24 37L30 29'),
 // progress, play, new, pause
 path('M5 34L18 21L25 28L42 10 M29 10H42V23'),
 fill('M12 5L43 24L12 43Z'),
 path('M40 17A17 17 0 1 1 32 9 M40 5V18H27'),
 fill('M10 6H20V42H10Z M28 6H38V42H28Z'),
 // ammunition, timer, compass, back
 fill('M6 14L10 6L14 14V35H6Z M20 14L24 6L28 14V35H20Z M34 14L38 6L42 14V35H34Z M6 38H14V42H6Z M20 38H28V42H20Z M34 38H42V42H34Z'),
 ring(16,24,27)+path('M17 4H31 M24 4V11 M38 16L43 11 M24 17V27L31 30'),
 ring(17)+fill('M36 10L27 28L10 36L20 19Z'),
 path('M43 24H6 M21 10L6 24L21 38',4),
 // receipt, chevrons, expanding corners, star
 path('M10 5H38V42L31 38L24 42L17 38L10 42Z M16 14H31 M16 22H31 M16 30H23'),
 path('M7 8L22 24L7 40 M25 8L40 24L25 40',4),
 path('M5 18V6H17 M31 6H43V18 M43 30V42H31 M17 42H5V30'),
 fill('M24 2L30 17L46 18L34 29L38 45L24 36L10 45L14 29L2 18L18 17Z')
]
let svg='<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="512" viewBox="0 0 448 224" fill="none" stroke="white" stroke-width="3" stroke-linejoin="round" stroke-linecap="round">'
glyphs.forEach((g,i)=>{svg+='<g transform="translate('+(i%8*56+4)+' '+(Math.floor(i/8)*56+4)+')">'+g+'</g>'})
fs.writeFileSync(file,new Resvg(svg+'</svg>').render().asPng())
fs.writeFileSync(file+'.meta',fs.readFileSync(file.replace('Dial.png','Wordmark.png.meta'),'utf8').replace(/guid: \w+/,'guid: 15c321315c05490d84b2a479ee524fb2'))

// Fifteen silk-screened perk designs, in campaign order. 4 × 4 with one spare.
const eagles=path('M8 24L1 19H14L24 24L34 19H47L40 24 M5 28H13L18 31 M43 28H35L30 31',3)
const badge=[
 fill('M8 7H40V18L32 27H16L8 18Z M15 30H33L24 44Z')+path('M4 38L13 41 M44 38L35 41 M4 30L8 33 M44 30L40 33'),
 glyphs[2]+path('M4 21L12 10 M35 38L43 27 M6 31L11 31'),
 ring(17)+path('M31 15H20C12 15 12 24 20 24H28C36 24 36 33 28 33H17 M24 11V37',3.5),
 glyphs[19]+path('M12 4H19L24 11L29 4H36 M18 38L24 44L30 38'),
 glyphs[22]+fill('M25 11L15 27H24L22 37L34 20H26Z'),
 path('M2 24Q24 -5 46 24Q24 53 2 24Z M24 3V9 M24 39V45')+ring(9)+ring(3),
 path('M24 4L42 11V22Q40 36 24 45Q8 36 6 22V11Z M12 23H18L22 16L27 29L31 23H36'),
 glyphs[30]+ring(12)+ring(4),
 eagles+fill('M24 3L32 16L24 20L16 16Z M20 27H28V36L24 45L20 36Z'),
 glyphs[17]+path('M5 19L11 10 M5 8L9 3 M39 42L45 34'),
 path('M6 10H42V39H6Z M6 16H42 M14 10V39 M34 10V39')+fill('M18 21L31 27L18 34Z'),
 glyphs[1]+path('M18 6L24 2L30 6 M18 42L24 46L30 42'),
 fill('M24 2L44 16V28L24 15L4 28V16Z M24 21L44 34V44L24 32L4 44V34Z'),
 path('M2 30Q-1 6 24 6Q49 6 46 30 M9 24H13 M12 14L16 18 M24 11V15 M39 24H35 M11 37H37')+fill('M19 26L40 10L28 31H19Z'),
 ring(14,16,24)+ring(14,32,24)+ring(3,13,24)+ring(3,35,24)+path('M24 4V10 M24 38V44')
]
const border=[
 path('M24 -19L61 2V46L24 67L-13 46V2Z',2.5)+path('M24 -14L56 5V43L24 62L-8 43V5Z',1),
 ring(42)+ring(38)+repeat(36,path('M24 -13V-10',1.7)),
 path('M24 -18L63 -4V23Q60 53 24 67Q-12 53 -15 23V-4Z',3)+path('M24 -13L57 -1V24Q53 50 24 62Q-5 50 -9 24V-1Z',1)
]
let plates='<svg xmlns="http://www.w3.org/2000/svg" width="2048" height="2048" viewBox="0 0 384 384" fill="none" stroke="white" stroke-width="3" stroke-linejoin="round" stroke-linecap="round">'
badge.forEach((g,i)=>{
 const n=Math.floor(i/3)+1, bits=Array.from({length:n},(_,j)=>'<g transform="translate('+(j-(n-1)/2)*5+' 0)">'+path("M24 49V53",2.4)+'</g>').join('')
 plates+='<g transform="translate('+(i%4*96+24)+' '+(Math.floor(i/4)*96+24)+')">'+border[i%3]+g+bits+'</g>'
})
const issue=file.replace('Dial.png','Insignia.png')
fs.writeFileSync(issue,new Resvg(plates+'</svg>').render().asPng())
fs.writeFileSync(issue+'.meta',fs.readFileSync(file+'.meta','utf8').replace(/guid: \w+/,'guid: abb797182ac94358bed3944795e428bc'))
