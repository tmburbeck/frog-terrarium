# Cuts the painting and bending code out of the game's frog shaders and turns it into WebGL GLSL.
#   python3 shader.py <folder>   (needs glslangValidator and spirv-cross: apt-get install glslang-tools spirv-cross)
import os, subprocess, sys
out = sys.argv[1]
game = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Shaders/')
s = open(game + 'FrogSkin.shader').read()
skin = s[s.index('// ==== shared with tools/FrogPreview: from here ===='):s.index('// ==== shared with tools/FrogPreview: to here ====')]
e = open(game + 'FrogEye.shader').read()
eye = e[e.index('    float EyeHash('):e.index('    ENDHLSL')]
top = '''cbuffer U : register(b0) { float4x4 VP, M; float4 cam, sun; float4x4 lightVP, skyVP; float what; float backdrop; float4 _BaseColor;
 float4 _SkinBack,_SkinMark,_SkinBelly,_SkinPattern,_SkinToe,_SkinExtra,_LegKnee,_LegAnkle,_LegToe,_LegUp,_BodyEar,_BodyNose,_BodyEye,_BodyMouth,_EyeIris,_EyeSkin; };
Texture2D shadowMap : register(t1); SamplerState shadowS : register(s1);
Texture2D skyMap : register(t2); SamplerState skyS : register(s2);
struct V2F{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float3 positionOS:TEXCOORD2;float4 extra:TEXCOORD3;float3 normalOS:TEXCOORD4;float scale:TEXCOORD5;};
''' + skin + eye
vert = top + '''
V2F main(float3 p:POSITION,float3 n:NORMAL,float4 e:TEXCOORD0){V2F o;o.positionOS=p;o.normalOS=n;o.extra=e;
 if(what==1.0&&abs(_SkinMark.a-1.0)<0.5)FrogLegBend(p,n,_LegKnee,_LegAnkle,_LegToe,_LegUp);
 float3 w=mul(M,float4(p,1)).xyz;o.positionWS=w;float3x3 m=(float3x3)M;
 float3 a=float3(m[0][0],m[1][0],m[2][0]),b=float3(m[0][1],m[1][1],m[2][1]),c=float3(m[0][2],m[1][2],m[2][2]);
 o.normalWS=normalize(cross(b,c)*n.x+cross(c,a)*n.y+cross(a,b)*n.z);o.scale=length(b);o.positionCS=mul(VP,float4(w,1));return o;}
'''
frag = top + '''
float Shadow(float3 ws,float3 n){float4 q=mul(lightVP,float4(ws+n*0.0015,1));float3 c=q.xyz*0.5+0.5;float s=0;
 for(int a=-3;a<=3;a++)for(int b=-3;b<=3;b++)s+=step(c.z-0.0006,shadowMap.SampleLevel(shadowS,c.xy+float2(a,b)*0.0007,0).r);return s/49.0;}
float Sky(float3 ws,float3 n){float s=0;float turn=frac(sin(dot(ws.xz,float2(127.1,311.7))*91.7)*43758.5)*6.28;
 for(int k=0;k<24;k++){float r=sqrt((k+0.5)/24.0)*0.06;float a=k*2.4+turn;float3 at=ws+n*0.004+float3(cos(a)*r,0,sin(a)*r);
 float4 q=mul(skyVP,float4(at,1));float3 c=q.xyz*0.5+0.5;s+=step(c.z-0.0008,skyMap.SampleLevel(skyS,c.xy,0).r);}return s/24.0;}
float3 Room(float3 d){float3 c=lerp(float3(0.07,0.07,0.045),float3(0.42,0.48,0.5),smoothstep(-0.25,0.6,d.y));
 float2 w=abs(float2(dot(d,normalize(float3(-0.7,0,0.7))),d.y-0.62));c+=1.6*smoothstep(0.34,0.24,w.x)*smoothstep(0.2,0.13,w.y)*step(0,dot(d,float3(0.7,0,0.7)));return c;}
float4 main(V2F i):SV_Target{
 float3 nGeo=normalize(i.normalWS),n=nGeo,V=normalize(cam.xyz-i.positionWS),L=normalize(sun.xyz),H=normalize(V+L);
 float3 sunC=float3(2.1,1.95,1.65);float3 colour=_BaseColor.rgb;float gloss=0.3,smooth=0.4,open=1,thin=0;bool skinned=what==1.0;
 if(skinned){float pixel=length(fwidth(i.positionWS))/max(i.scale,1e-4);
  SkinSurface k=PaintSkin(i.positionOS,normalize(i.normalOS),i.extra,pixel,_SkinBack,_SkinMark,_SkinBelly,_SkinPattern,_SkinToe,_SkinExtra,_BodyEar,_BodyNose,_BodyEye,_BodyMouth);
  n=SkinBump(i.positionWS,nGeo,k.height*i.scale);colour=k.colour;gloss=k.gloss;smooth=lerp(0.32,0.8,gloss);open=k.open;thin=k.thin;}
 if(what==2.0){colour=PaintEye(normalize(i.positionOS),_EyeIris,_EyeSkin);smooth=0.96;}
 if(what==3.0){float3 p=i.positionWS;float a=SkinFbm(p*6.0+3.0);float3 c1=SkinCells(p*90.0),c2=SkinCells(p*41.0+7.0);float f=SkinFbm(p*60.0);
  float moss=smoothstep(0.40,0.52,a+0.10*(f-0.5)),far=smoothstep(0.35,1.4,length(p.xz));float g=SkinNoise(p*150.0),g2=SkinNoise(p*340.0),h=0.55*f+0.3*g+0.15*g2;
  float3 soil=float3(0.075,0.046,0.026)*(0.35+1.4*h*h*1.6),leafy=lerp(float3(0.012,0.022,0.006),float3(0.085,0.125,0.028),smoothstep(0.25,0.75,h));
  colour=lerp(lerp(soil,leafy,moss),lerp(float3(0.05,0.035,0.02),float3(0.035,0.055,0.014),moss),far);
  n=SkinBump(p,nGeo,(1.0-far)*lerp(0.010*h,0.020*h+0.006*moss,moss));smooth=0.15;open=0.6;}
 float nl=saturate(dot(n,L)),nh=saturate(dot(n,H)),nv=saturate(dot(n,V)),lh=saturate(dot(L,H));
 float r=max((1-smooth)*(1-smooth),0.002),rr=r*r,d=nh*nh*(rr-1)+1.00001,sp=rr/(d*d*max(0.1,lh*lh)*(r*4+2));
 float sh=Shadow(i.positionWS,nGeo),sky=lerp(0.25,1.0,Sky(i.positionWS,nGeo));if(nGeo.y<-0.2)sky=min(sky,0.6);
 float3 amb=lerp(float3(0.10,0.11,0.06),float3(0.50,0.55,0.58),n.y*0.5+0.5)*sky*open;
 float3 R=reflect(-V,n);float3 env=lerp(lerp(float3(0.10,0.11,0.06),float3(0.50,0.55,0.58),R.y*0.5+0.5),Room(R),smoothstep(0.4,0.9,smooth))*sky*open;
 float3 c=(colour*0.96+0.04*min(sp,60.0))*sunC*nl*sh+colour*amb+env*(0.04+smooth*0.5*pow(1-nv,4.0))/(r*r+1.0);
 if(skinned){float film=pow(saturate(dot(normalize(lerp(nGeo,n,0.35)),H)),260.0)*gloss*1.2;c+=sunC*film*sh*open;
  c+=colour*sunC*pow(saturate(dot(V,-L)),4.0)*lerp(0.15,0.6,thin)*(0.7+0.6*gloss)*(0.5+0.5*sh);float ndl=dot(nGeo,L);
  c+=colour*float3(1.0,0.6,0.45)*sunC*(saturate((ndl+0.45)/1.45)-saturate(ndl))*lerp(0.28,0.5,thin)*sh;}
 if(what==2.0)c+=sunC*pow(saturate(dot(n,H)),900.0)*3.0*sh;
 if(what==3.0){float far=length(i.positionWS-float3(0,0,0));c=lerp(c,float3(0.17,0.2,0.16)*backdrop,smoothstep(0.9,3.2,far));}
 c*=0.72;c=c*(2.51*c+0.03)/(c*(2.43*c+0.59)+0.14);return float4(pow(saturate(c),1/2.2),1);}
'''
for name, stage, code in (('vert', 'vert', vert), ('frag', 'frag', frag)):
    with open(os.path.join(out, name + '.hlsl'), 'w') as f: f.write(code)
    subprocess.run(['glslangValidator', '-D', '-V', '-S', stage, '-e', 'main', '-o', name + '.spv', name + '.hlsl'], cwd=out, check=True, stdout=subprocess.DEVNULL)
    subprocess.run(['spirv-cross', name + '.spv', '--es', '--version', '300', '--no-420pack-extension', '--glsl-emit-ubo-as-plain-uniforms', '--combined-samplers-inherit-bindings', '--output', name + '.glsl'], cwd=out, check=True)
