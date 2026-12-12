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
