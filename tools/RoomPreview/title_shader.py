# Cuts the surface code out of the game's Nature.shader and Terrain.shader and turns it into one WebGL shader for title.js.
#   python3 title_shader.py <folder>   (needs glslangValidator and spirv-cross: apt-get install glslang-tools spirv-cross)
# The surfaces are the game's own; the light (the tank's lamp with its shadow, the fill light, the room's soft light) is
# worked out here with the game's numbers but simpler sums, so brightness is close and not exact.
import os,re,subprocess,sys
out=sys.argv[1]
shaders=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Shaders')
nature=open(os.path.join(shaders,'Nature.shader')).read()
ground=open(os.path.join(shaders,'Terrain.shader')).read()
helpers=nature[nature.index('    float NatureHash('):nature.index('    // Fading out (the wall panel')]
body=nature[nature.index('                float3 p = i.positionOS;'):nature.index('                InputData input = (InputData)0;')]
helpers2=ground[ground.index('    float TerrainHash('):ground.index('    ENDHLSL')]
body2=ground[ground.index('                float2 xz = i.positionWS.xz;'):ground.index('                InputData input = (InputData)0;')]
body2=body2.replace('float3 nGeo = normalize(i.normalWS);','').replace('i.layers','i.extra')
body,body2=[re.sub(r'half3 albedo','float3 albedo',b) for b in (body,body2)]
hl='''cbuffer U : register(b0) { float4 _BaseColor; float4 cam; float4x4 lightVP; float4 ambSky; float4 ambMid; float4 ambLow; float _FrogNight; float _Wear; float dim; };
static const float _FrogSimple=0,_FrogCheapPieces=0,_FrogPlainGround=0,_Glossiness=0.6,_Grain=0.35,_Bump=0.8;
Texture2D _Picture : register(t1); SamplerState sampler_Picture : register(s1);
Texture2D shadowMap : register(t2); SamplerState shadowS : register(s2);
#define SAMPLE_TEXTURE2D_GRAD(t,s,uv,dx,dy) t.SampleGrad(s,uv,dx,dy)
#define SRGBToLinear(c) pow(max(c,0.0),2.2)
float3 TransformObjectToWorldNormal(float3 n){return n;}
struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float3 positionOS:TEXCOORD2;float4 extra:TEXCOORD3;float4 color:TEXCOORD4;float kind:TEXCOORD5;};
'''+helpers+helpers2+'''
float Shadow(float3 ws,float3 n){float4 q=mul(lightVP,float4(ws+n*0.05,1));float3 c=q.xyz*0.5+0.5;if(any(c<0)||any(c>1))return 1;float s=0;
 for(int a=-2;a<=2;a++)for(int b=-2;b<=2;b++)s+=step(c.z-0.001,shadowMap.SampleLevel(shadowS,c.xy+float2(a,b)*0.0005,0).r);return lerp(0.12,1,s/25.0);}
float3 Env(float3 d){return d.y>0?lerp(ambMid.rgb,ambSky.rgb*1.6,smoothstep(0,0.7,d.y)):lerp(ambMid.rgb,ambLow.rgb,smoothstep(0,0.5,-d.y));}
void NatureLook(Varyings i,float3 nGeo,out float3 oA,out float3 oN,out float4 oS,out float2 oE){
'''+body+'''
 oA=albedo;oN=n;oS=float4(smooth,occlusion,metal,glow);oE=float2(emit,0);}
void GroundLookAt(Varyings i,float3 nGeo,out float3 oA,out float3 oN,out float4 oS,out float2 oE){
'''+body2+'''
 oA=albedo;oN=n;oS=float4(smooth,occlusion,0,0);oE=0;}
float3 Tone(float3 c){c*=exp2(0.45);c=clamp((c*(2.51*c+0.03))/(c*(2.43*c+0.59)+0.14),0,1);return pow(c,1/2.2);}
float4 main(Varyings i,bool front:SV_IsFrontFace):SV_Target{
 float3 V=normalize(cam.xyz-i.positionWS),nGeo=normalize(i.normalWS);
 if(dot(nGeo,V)<0&&i.kind!=1)nGeo=-nGeo;
 float3 albedo,n;float4 s;float2 e;float alpha=1;
 if(i.kind<0.5)NatureLook(i,nGeo,albedo,n,s,e);
 else if(i.kind<1.5)GroundLookAt(i,nGeo,albedo,n,s,e);
 else if(i.kind<2.5){float3 r=float3(TerrainNoise(i.positionWS.xz*3.0)-0.5,0,TerrainNoise(i.positionWS.xz*3.0+7.0)-0.5);albedo=float3(0.012,0.04,0.038);n=normalize(float3(0,1,0)+r*0.06);s=float4(0.93,1,0,0);e=0;alpha=0.62;}
 else if(i.kind<3.5){float f=pow(1-saturate(dot(nGeo,V)),4);return float4(Tone(Env(reflect(-V,nGeo))*0.8),0.05+0.35*f);}
 else {albedo=i.color.rgb;n=nGeo;s=float4(0.55,1,0,0);e=0;}
 float3 L=normalize(float3(0.304,0.848,-0.434)),L2=normalize(float3(-0.441,0.469,0.765)),H=normalize(V+L);
 float nl=saturate(dot(n,L)),nh=saturate(dot(n,H)),nv=saturate(dot(n,V)),lh=saturate(dot(L,H));
 float r=max((1-s.x)*(1-s.x),0.002),rr=r*r,d=nh*nh*(rr-1)+1.00001;
 float3 spec=lerp(0.04,albedo,s.z),diff=albedo*0.96*(1-s.z);
 float sp=rr/(d*d*max(0.1,lh*lh)*(r*4+2)),sh=Shadow(i.positionWS,nGeo);
 float3 lamp=float3(1.0,0.87,0.67)*1.6*dim,amb=n.y>0?lerp(ambMid.rgb,ambSky.rgb,n.y):lerp(ambMid.rgb,ambLow.rgb,-n.y);
 float3 c=(diff+spec*min(sp,8.0))*lamp*nl*sh+diff*float3(0.34,0.49,0.83)*0.32*saturate(dot(n,L2))+diff*amb*s.y;
 c+=Env(reflect(-V,n))*(spec+0.5*pow(1-nv,4)*s.x)*s.y*lerp(0.3,1,s.x);
 if(s.w>0)c+=albedo*lamp*sh*saturate(dot(-nGeo,L))*s.w;
 c+=albedo*e.x;
 return float4(Tone(c),alpha);}
'''
open(os.path.join(out,'title.hlsl'),'w').write(hl)
subprocess.run(['glslangValidator','-D','-V','-S','frag','-e','main','-o','title.spv','title.hlsl'],cwd=out,check=True,stdout=subprocess.DEVNULL)
subprocess.run('spirv-cross title.spv --es --version 300 --no-420pack-extension --glsl-emit-ubo-as-plain-uniforms --combined-samplers-inherit-bindings --output title.glsl'.split(),cwd=out,check=True)
