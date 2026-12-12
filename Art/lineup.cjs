// Project the same painted Blender props used by Unity into six flat inventory silhouettes.
const {Resvg}=require('@resvg/resvg-js'),fs=require('node:fs'),path=require('node:path')
const data=path.resolve(__dirname,'../Game/Assets/Resources')
let svg='<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="768" viewBox="0 0 1024 768">'
for(let n=0;n<6;n++){
 const buf=fs.readFileSync(path.join(data,'Meshes','gun'+n+'.bytes'))
 let x0=Infinity,y0=Infinity,x1=-Infinity,y1=-Infinity,tris=[]
 for(let i=0;i<buf.length;i+=84){
  const tri=[]
  for(let j=i;j<i+84;j+=28){
   const x=-buf.readFloatLE(j+8),y=-buf.readFloatLE(j+4)
   x0=Math.min(x0,x);x1=Math.max(x1,x);y0=Math.min(y0,y);y1=Math.max(y1,y)
   tri.push([x,y])
  }
  // All triangles must have the same winding for a nonzero union.
  const [[a,b],[c,d],[e,f]]=tri
  if((c-a)*(f-b)-(d-b)*(e-a)>1e-9)tris.push(tri)
 }
 const scale=Math.min(476/(x1-x0),230/(y1-y0))
 const xy=([x,y])=>[256+(x-(x1+x0)/2)*scale,128+(y-(y1+y0)/2)*scale].map(q=>q.toFixed(2)).join(',')
 const shape=tris.map(t=>'M'+t.map(xy).join('L')+'Z').join('')
 svg+='<path transform="translate('+n%2*512+' '+Math.floor(n/2)*256+')" fill="white" d="'+shape+'"/>'
}
const out=path.join(data,'Type','Lineup.png')
fs.writeFileSync(out,new Resvg(svg+'</svg>').render().asPng())
fs.writeFileSync(out+'.meta',fs.readFileSync(path.join(data,'Type','Yards.png.meta'),'utf8').replace(/guid: \w+/,'guid: cb96ebafff214434ab3c243c36938653'))
