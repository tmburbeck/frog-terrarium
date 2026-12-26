// Draws parts with the surface code of the game's Nature shader (see README.md): node render.js <folder> <scene.json> <out.png>
const fs=require('fs'),{chromium}=require('playwright');
const sc=JSON.parse(fs.readFileSync(process.argv[3])),dir=process.argv[2],out=process.argv[4];
const files={};for(const o of sc.objects)files[o.mesh]=fs.readFileSync(dir+'/'+o.mesh+'.bin').toString('base64');
(async()=>{const br=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});const pg=await br.newPage();
pg.on('console',m=>{if(!/Driver Message/.test(m.text()))console.log(m.text())});pg.on('pageerror',e=>console.log(e.message));await pg.setContent('<canvas id=c></canvas>');
const url=await pg.evaluate(({sc,files,frag})=>{
const W=sc.w*2,H=sc.h*2,c=document.getElementById('c');c.width=W;c.height=H;const gl=c.getContext('webgl2',{antialias:true,preserveDrawingBuffer:true});
const sub=(a,b)=>a.map((x,i)=>x-b[i]),dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0),cr=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],nz=a=>{const l=Math.hypot(...a);return a.map(x=>x/l)};
const look=(e,t)=>{const z=nz(sub(e,t)),x=nz(cr([0,1,0],z)),y=cr(z,x);return[x[0],y[0],z[0],0,x[1],y[1],z[1],0,x[2],y[2],z[2],0,-dot(x,e),-dot(y,e),-dot(z,e),1]};
const mul=(a,b)=>{const r=Array(16).fill(0);for(let i=0;i<4;i++)for(let j=0;j<4;j++)for(let k=0;k<4;k++)r[j*4+i]+=a[k*4+i]*b[j*4+k];return r};
const n=.05,f=60,t=1/Math.tan(sc.fov*Math.PI/360);const P=[t*H/W,0,0,0,0,t,0,0,0,0,-(f+n)/(f-n),-1,0,0,-2*f*n/(f-n),0];
const VP=mul(P,look(sc.eye,sc.at)),L=nz(sc.sun),R=sc.range||2.6;const LV=mul([1/R,0,0,0,0,1/R,0,0,0,0,-1/10,0,0,0,0,1],look(L.map((x,i)=>x*5+sc.at[i]),sc.at));
const sh=(ty,s)=>{const o=gl.createShader(ty);gl.shaderSource(o,s);gl.compileShader(o);if(!gl.getShaderParameter(o,gl.COMPILE_STATUS))console.log(gl.getShaderInfoLog(o));return o};
const vs=`#version 300 es
precision highp float;layout(location=0)in vec3 p;layout(location=1)in vec3 n;layout(location=2)in vec4 c;layout(location=3)in vec4 e;uniform mat4 VP;uniform vec4 at;uniform vec2 rs;
out highp vec3 i_positionWS;out highp vec3 i_normalWS;out highp vec3 i_positionOS;out highp vec4 i_extra;out highp vec4 i_color;
vec3 r(vec3 q){float a=cos(rs.x),b=sin(rs.x);return vec3(q.x*a+q.z*b,q.y,-q.x*b+q.z*a);}
void main(){vec3 w=r(p*rs.y)+at.xyz;i_positionWS=w;i_normalWS=r(n);i_positionOS=p;i_extra=e;i_color=c;gl_Position=VP*vec4(w,1.);}`;
const prog=fs=>{const o=gl.createProgram();gl.attachShader(o,sh(gl.VERTEX_SHADER,vs));gl.attachShader(o,sh(gl.FRAGMENT_SHADER,fs));gl.linkProgram(o);if(!gl.getProgramParameter(o,gl.LINK_STATUS))console.log(gl.getProgramInfoLog(o));return o};
const main=prog(frag),dep=prog(`#version 300 es
precision highp float;in highp vec3 i_positionWS;out vec4 o;void main(){o=vec4(gl_FragCoord.z);}`);
const mesh=(v,ix)=>{const a=gl.createVertexArray();gl.bindVertexArray(a);gl.bindBuffer(gl.ARRAY_BUFFER,gl.createBuffer());gl.bufferData(gl.ARRAY_BUFFER,v,gl.STATIC_DRAW);gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,gl.createBuffer());gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,ix,gl.STATIC_DRAW);
[[0,3,0],[1,3,12],[2,4,24],[3,4,40]].forEach(([l,s,o])=>{gl.enableVertexAttribArray(l);gl.vertexAttribPointer(l,s,gl.FLOAT,false,56,o)});return{a,n:ix.length}};
const lib={};for(const k in files){const b=Uint8Array.from(atob(files[k]),x=>x.charCodeAt(0)),h=new Int32Array(b.buffer,0,2);const v=new Float32Array(b.buffer,8,h[0]*14);for(let i=0;i<h[0];i++)for(let j=6;j<9;j++)v[i*14+j]*=.5;lib[k]=mesh(v,new Uint32Array(b.buffer,8+h[0]*56,h[1]))}
const hgt=(x,z)=>sc.stream?-.55*Math.max(0,Math.min(1,(sc.stream-Math.abs(z+.08*Math.sin(x*2.3)))/.3))**1.3+.02*Math.sin(x*3+z*2):0.01*Math.sin(x*2.1+z*3)*Math.min(1,Math.max(0,Math.hypot(x,z)-1));
{const N=240,S=24,v=[],ix=[];for(let j=0;j<=N;j++)for(let i=0;i<=N;i++){const g=q=>{const s=(q/N-.5)*2;return S/2*Math.sign(s)*Math.abs(s)**2};const x=g(i),z=g(j),e=.01;const nn=nz([hgt(x-e,z)-hgt(x+e,z),2*e,hgt(x,z-e)-hgt(x,z+e)]);v.push(x,hgt(x,z),z,...nn,.5,.5,.5,1,0,x,z,0);if(i<N&&j<N){const a=j*(N+1)+i;ix.push(a,a+N+1,a+1,a+1,a+N+1,a+N+2)}}lib._g=mesh(new Float32Array(v),new Uint32Array(ix));
const w=[];for(const[x,z]of[[-12,-12],[12,-12],[-12,12],[12,12]])w.push(x,-.1,z,0,1,0,.5,.5,.5,1,0,x,z,0);lib._w=mesh(new Float32Array(w),new Uint32Array([0,2,1,1,2,3]))}
const S=4096,tx=gl.createTexture();gl.activeTexture(gl.TEXTURE2);gl.bindTexture(gl.TEXTURE_2D,tx);gl.texStorage2D(gl.TEXTURE_2D,1,gl.DEPTH_COMPONENT24,S,S);for(const q of[gl.TEXTURE_MIN_FILTER,gl.TEXTURE_MAG_FILTER])gl.texParameteri(gl.TEXTURE_2D,q,gl.NEAREST);
const fb=gl.createFramebuffer();gl.bindFramebuffer(gl.FRAMEBUFFER,fb);gl.framebufferTexture2D(gl.FRAMEBUFFER,gl.DEPTH_ATTACHMENT,gl.TEXTURE_2D,tx,0);
const white=gl.createTexture();gl.activeTexture(gl.TEXTURE1);gl.bindTexture(gl.TEXTURE_2D,white);gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,1,1,0,gl.RGBA,gl.UNSIGNED_BYTE,new Uint8Array(4));
const U=(p,n)=>gl.getUniformLocation(p,n),block=frag.match(/uniform U (\w+);/)[1]+'.';gl.enable(gl.DEPTH_TEST);
const draw=(p,vp,all)=>{gl.useProgram(p);gl.uniformMatrix4fv(U(p,'VP'),false,vp);const go=(o,g)=>{const m=lib[o.mesh];gl.uniform4f(U(p,'at'),o.x||0,o.y||0,o.z||0,0);gl.uniform2f(U(p,'rs'),(o.turn||0)*Math.PI/180,o.scale||1);
if(all){const lin=(o.rgb||[128,128,128]).map(x=>Math.pow(x/255,2.2));gl.uniform4f(U(p,block+'_BaseColor'),...lin,1);gl.uniform1f(U(p,block+'_Wear'),o.wear||0);gl.uniform1f(U(p,block+'ground'),g)}
gl.bindVertexArray(m.a);if(o.two)gl.disable(gl.CULL_FACE);else gl.enable(gl.CULL_FACE);gl.drawElements(gl.TRIANGLES,m.n,gl.UNSIGNED_INT,0)};
gl.frontFace(gl.CCW);sc.objects.forEach(o=>go(o,0));if(all){gl.frontFace(gl.CCW);go({mesh:'_g',two:1},1);if(sc.stream)go({mesh:'_w',two:1},2)}};
gl.viewport(0,0,S,S);gl.clear(gl.DEPTH_BUFFER_BIT);draw(dep,LV,false);
gl.bindFramebuffer(gl.FRAMEBUFFER,null);gl.viewport(0,0,W,H);gl.clearColor(.62,.67,.65,1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);gl.useProgram(main);
gl.uniform1i(U(main,'SPIRV_Cross_CombinedshadowMapshadowS'),2);gl.uniform1i(U(main,'SPIRV_Cross_Combined_Picturesampler_Picture'),1);
gl.uniform4f(U(main,block+'cam'),...sc.eye,1);gl.uniform4f(U(main,block+'sun'),...L,0);gl.uniformMatrix4fv(U(main,block+'lightVP'),true,LV);gl.uniform1f(U(main,block+'_FrogCheapPieces'),sc.cheap||0);
draw(main,VP,true);console.log('gl',gl.getError());return c.toDataURL('image/png')},{sc,files,frag:fs.readFileSync(dir+'/frag.glsl','utf8')});
fs.writeFileSync(out,Buffer.from(url.split(',')[1],'base64'));await br.close();require('child_process').execSync(`python3 -c "from PIL import Image;i=Image.open('${out}').convert('RGB');i.resize((i.width//2,i.height//2),3).save('${out}')"`)})();
