// Run with Node and @resvg/resvg-js to regenerate the cut vinyl lettering.
const {Resvg}=require('@resvg/resvg-js'),fs=require('node:fs'),path=require('node:path');
process.chdir(path.join(__dirname,'..'));
const render=(svg)=>new Resvg(svg,{font:{loadSystemFonts:false,fontFiles:['site/fonts/Anton-Regular.ttf']}}).render().asPng();
let seed=32304;
function rng(){seed=(seed*48271)%2147483647;return seed/2147483647;}
let d='';
for(let i=0;i<4900;i++){
 const x=Math.floor(rng()*1460),y=Math.floor(rng()*306),w=1+Math.floor(Math.pow(rng(),9)*14);
 d+='M'+x+' '+y+'l'+w+' -1 -1 '+(1+Math.floor(rng()*3))+' -'+w+' 0z';
}
const svg='<svg xmlns="http://www.w3.org/2000/svg" width="1460" height="326" viewBox="0 0 1460 326">'+
'<mask id="distress"><rect width="1460" height="326" fill="white"/><path d="'+d+'" fill="black"/><path d="M0 166h1460M0 172h1460" stroke="#111" stroke-width="3"/></mask>'+
'<text x="0" y="298" fill="#f3ecda" font-family="Anton" font-size="330" mask="url(#distress)">BRASSFALL</text></svg>';
const word=render(svg);
fs.writeFileSync('Game/Assets/Resources/Type/Wordmark.png',word);
fs.writeFileSync('site/media/wordmark.png',word);
fs.writeFileSync('Game/Assets/Resources/Icon.png',render(fs.readFileSync('assets/icon.svg','utf8')));
fs.copyFileSync('assets/icon.svg','site/icon.svg');
