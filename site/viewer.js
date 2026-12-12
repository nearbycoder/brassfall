// Orthographic inspection stand. Same 28-byte vertices and local axes as Art.Load in Unity.
const vertex=`
attribute vec3 position,normal;
attribute vec4 paint;
uniform vec3 center;
uniform vec2 spin,fit;
varying vec3 lightNormal,metal,local;
vec3 rotate(vec3 v) {
  vec2 c=cos(spin), s=sin(spin);
  v.xz=mat2(c.x,-s.x,s.x,c.x)*v.xz;
  v.yz=mat2(c.y,s.y,-s.y,c.y)*v.yz;
  v.xy=mat2(.994,-.109,.109,.994)*v.xy;
  return v;
}
void main(){
  vec3 v=rotate(position-center);
  gl_Position=vec4(v.xy*fit+vec2(0.,.145),v.z*.5,1.);
  lightNormal=rotate(normal);
  metal=paint.rgb;
  local=position;
}`;
const fragment=`
precision highp float;
varying vec3 lightNormal,metal,local;
void main(){
  vec3 n=normalize(lightNormal);
  float top=max(0.,dot(n,normalize(vec3(-.37,.85,-.6))));
  float rim=pow(1.-abs(n.z),3.);
  float wear=fract(sin(dot(floor(local*640.),vec3(11.83,29.24,35.04)))*9415.1);
  vec3 key=vec3(1.,.94,.83)*top;
  vec3 fill=vec3(.45,.6,.76)*max(0.,dot(n,vec3(.86,.18,-.44)));
  vec3 base=metal*(.53+1.04*key+fill+.24*wear);
  vec3 glow=vec3(.98,.42,.14)*rim*max(0.,n.y-.27*n.x)*.57;
  gl_FragColor=vec4(base+glow+vec3(.035,.033,.03)*(1.+wear),1.);
}`;
export function init(){
  const canvas=document.getElementById('inspect'),still=document.getElementById('model');
  const turn=document.querySelector('.turn');
  const gl=canvas.getContext('webgl',{alpha:true,antialias:true});
  if(!gl)throw Error('No graphics context');
  const program=gl.createProgram();
  for(const [stage,text] of [[gl.VERTEX_SHADER,vertex],[gl.FRAGMENT_SHADER,fragment]]){
    const shader=gl.createShader(stage);
    gl.shaderSource(shader,text);gl.compileShader(shader);gl.attachShader(program,shader);
    gl.deleteShader(shader);
  }
  gl.linkProgram(program);
  if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw Error(gl.getProgramInfoLog(program));
  gl.useProgram(program);
  gl.enable(gl.DEPTH_TEST);
  gl.bindBuffer(gl.ARRAY_BUFFER,gl.createBuffer());
  for(const [field,n,offset] of [['position',3,0],['normal',3,12],['paint',4,24]]){
    const attr=gl.getAttribLocation(program,field);
    gl.enableVertexAttribArray(attr);
    gl.vertexAttribPointer(attr,n,offset===24?gl.UNSIGNED_BYTE:gl.FLOAT,offset===24,28,offset);
  }
  const uniform=name=>gl.getUniformLocation(program,name);
  const center=uniform('center'),spin=uniform('spin'),fit=uniform('fit');
  let yaw,tilt,dimensions,count=0,request=0;
  function render(){
    if(!count || canvas.hidden)return;
    const scale=Math.min(2,window.devicePixelRatio || 1);
    const w=Math.round(canvas.clientWidth*scale),h=Math.round(canvas.clientHeight*scale);
    if(!w || !h)return;
    if(canvas.width!==w || canvas.height!==h){canvas.width=w;canvas.height=h}
    gl.viewport(0,0,w,h);
    gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
    gl.uniform2f(spin,yaw,tilt);
    const [x,y,z]=dimensions;
    const width=Math.abs(Math.cos(yaw))*x+Math.abs(Math.sin(yaw))*z;
    const depth=Math.abs(Math.cos(yaw))*z+Math.abs(Math.sin(yaw))*x;
    const height=Math.cos(tilt)*y+Math.abs(Math.sin(tilt))*depth;
    const factor=Math.min(1.77*w/(h*z),1.45/(height+.11*width));
    gl.uniform2f(fit,factor*h/w,factor);
    gl.drawArrays(gl.TRIANGLES,0,count);
  }
  async function select(index){
    const ticket=++request;
    try{
      const response=await fetch('media/models/gun'+index+'.bytes?v=1.7.0');
      if(!response.ok)return;
      const data=await response.arrayBuffer();
      if(ticket!==request || !data.byteLength || data.byteLength%84 || gl.isContextLost())return;
      const values=new Float32Array(data),lo=[Infinity,Infinity,Infinity],hi=lo.map(x=>-x);
      for(let i=0;i<values.length;i+=7)for(let j=0;j<3;j++){
        lo[j]=Math.min(lo[j],values[i+j]);
        hi[j]=Math.max(hi[j],values[i+j]);
      }
      gl.bufferData(gl.ARRAY_BUFFER,data,gl.STATIC_DRAW);
      gl.uniform3fv(center,lo.map((a,j)=>(a+hi[j])/2));
      dimensions=hi.map((a,j)=>a-lo[j]);count=data.byteLength/28;
      yaw=-1.30;tilt=-.19;
      canvas.hidden=turn.hidden=false;still.hidden=true;render();
    }catch{ /* Offline or missing model. The original Unity still stays visible. */ }
  }
  const rotate=(dx,dy=0)=>{yaw+=dx;tilt=Math.min(.62,Math.max(-.62,tilt+dy));render()};
  let x=0,y=0;
  canvas.onpointerdown=e=>{canvas.setPointerCapture(e.pointerId);x=e.clientX;y=e.clientY};
  canvas.onpointermove=e=>{
    if(!canvas.hasPointerCapture(e.pointerId))return;
    rotate((e.clientX-x)*5/canvas.clientWidth,(e.clientY-y)*2/canvas.clientHeight);
    x=e.clientX;y=e.clientY;
  };
  canvas.onkeydown=e=>{
    if(!['ArrowRight','ArrowLeft','ArrowUp','ArrowDown'].includes(e.key))return;
    e.preventDefault();
    rotate(e.key==='ArrowRight' ? .2:e.key==='ArrowLeft'?-.2:0,e.key==='ArrowUp'?-.08:e.key==='ArrowDown' ? .08:0);
  };
  turn.firstElementChild.onclick=()=>rotate(-.42);
  turn.lastElementChild.onclick=()=>rotate(.42);
  canvas.onwebglcontextlost=()=>{canvas.hidden=turn.hidden=true;still.hidden=false};
  new ResizeObserver(render).observe(canvas.parentElement);
  return {select};
}
