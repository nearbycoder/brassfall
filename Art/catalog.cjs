// Orthographic product plates baked from the game's six Blender exports.
// No browser, external image or registration service is required.
const fs=require("node:fs"), path=require("node:path"), zlib=require("node:zlib")
const res=path.resolve(__dirname,"../Game/Assets/Resources")
const w=1536,h=1152,col=w/2,row=h/3
const pixels=Buffer.alloc((w*4+1)*h)
const word=n=>{const b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b}
const chunk=(name,data)=>{
 const body=Buffer.concat([Buffer.from(name),data])
 let c=-1
 for(const b of body){
  c^=b
  for(let i=0;i<8;i++) c=(c>>>1)^((c&1)?0xedb88320:0)
 }
 return Buffer.concat([word(data.length),body,word(~c)])
}
function rotate(x,y,z){
 const dx=x*.978+z*.208,dz=z*.978-x*.208
 return [-dz,-y*.987+dx*.16,dx*.987+y*.16]
}
for(let n=0;n<6;n++){
 const data=fs.readFileSync(path.join(res,"Meshes","gun"+n+".bytes"))
 const xyz=i=>rotate(data.readFloatLE(i),data.readFloatLE(i+4),data.readFloatLE(i+8))
 let left=1e4,right=-1e4,top=1e4,bottom=-1e4
 for(let i=0;i<data.length;i+=28){
  const [x,y]=xyz(i)
  left=Math.min(x,left);right=Math.max(x,right);top=Math.min(y,top);bottom=Math.max(y,bottom)
 }
 const s=Math.min((col-42)/(right-left),(row-46)/(bottom-top))
 const project=i=>{
  let [x,y,z]=xyz(i)
  return [col/2+s*(x-(left+right)/2),row/2+s*(y-(top+bottom)/2),z]
 }
 const depth=new Float32Array(col*row).fill(-Infinity)
 for(let i=0;i<data.length;i+=84){
  const [ax,ay,az]=project(i),[bx,by,bz]=project(i+28),[cx,cy,cz]=project(i+56)
  const [nx,ny,nz]=xyz(i+12)
  const denom=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy)
  if(Math.abs(denom)<1e-7)continue
  const light=.73+.69*Math.max(0,.54*nz-.82*ny-.16*nx)
  const patina=data[i+27]<200?49:0
  const spec=69*Math.pow(Math.max(0,.88*nz-.48*ny),14)+patina
  for(let y=Math.floor(Math.min(ay,by,cy));y<=Math.max(ay,by,cy);y++)
   for(let x=Math.floor(Math.min(ax,bx,cx));x<=Math.max(ax,bx,cx);x++){
    const a=((by-cy)*(x-cx)+(cx-bx)*(y-cy))/denom,b=((cy-ay)*(x-cx)+(ax-cx)*(y-cy))/denom
    if(a<0||b<0||a+b>1)continue
    const z=a*az+b*bz+(1-a-b)*cz
    if(z<depth[y*col+x])continue
    depth[y*col+x]=z
    const addr=(4*w+1)*(y+Math.floor(n/2)*row)+4*(x+(n%2)*col)+1
    const noise=((x*751+y*631+x*y*31)%17)-8
    for(let k=0;k<3;k++)pixels[addr+k]=Math.max(0,Math.min(255,data[i+24+k]*light+spec+noise))
    pixels[addr+3]=255
   }
 }
}
const dest=path.join(res,"Type","Catalog.png")
fs.writeFileSync(dest,Buffer.concat([
 Buffer.from("89504e470d0a1a0a","hex"),
 chunk("IHDR",Buffer.concat([word(w),word(h),Buffer.from([8,6,0,0,0])])),
 chunk("IDAT",zlib.deflateSync(pixels,{level:9})),chunk("IEND",Buffer.alloc(0))
]))
fs.writeFileSync(dest+".meta",fs.readFileSync(path.join(res,"Type","Lineup.png.meta"),"utf8").replace(/guid: \w+/,"guid: ec57ea93517843589db2bd70203fff67"))
