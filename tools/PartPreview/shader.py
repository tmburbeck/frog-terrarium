# Cuts the surface part out of the game's Nature.shader and turns it into WebGL GLSL.
#   python3 shader.py <folder>   (needs glslangValidator and spirv-cross: apt-get install glslang-tools spirv-cross)
import os,re,subprocess,sys
out=sys.argv[1]
s=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/Shaders/Nature.shader')).read()
helpers=s[s.index('    float NatureHash('):s.index('    // Fading out (the wall panel')]
body=s[s.index('                float3 p = i.positionOS;'):s.index('                InputData input = (InputData)0;')]
body=re.sub(r'half3 albedo','float3 albedo',body)
hl='''cbuffer U : register(b0) { float4 _BaseColor; float4 cam; float4 sun; float4x4 lightVP; float _FrogSimple; float _FrogCheapPieces; float _FrogNight; float _Wear; float ground; };
Texture2D _Picture : register(t1); SamplerState sampler_Picture : register(s1);
Texture2D shadowMap : register(t2); SamplerState shadowS : register(s2);
#define SAMPLE_TEXTURE2D_GRAD(t,s,uv,dx,dy) t.SampleGrad(s,uv,dx,dy)
float3 TransformObjectToWorldNormal(float3 n){return n;}
struct Varyings{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float3 positionOS:TEXCOORD2;float4 extra:TEXCOORD3;float4 color:TEXCOORD4;};
'''+helpers+'''
float Shadow(float3 ws,float3 n){float4 q=mul(lightVP,float4(ws+n*0.006,1));float3 c=q.xyz*0.5+0.5;float s=0;
 for(int a=-2;a<=2;a++)for(int b=-2;b<=2;b++)s+=step(c.z-0.0012,shadowMap.SampleLevel(shadowS,c.xy+float2(a,b)*0.0007,0).r);return s/25.0;}
float4 main(Varyings i,bool front:SV_IsFrontFace):SV_Target{
 float3 nGeo=normalize(i.normalWS);
'''+body+'''
 float3 V=normalize(cam.xyz-i.positionWS),L=normalize(sun.xyz),H=normalize(V+L);
 if(ground>0.5){float g=NatureFbm(i.positionWS*9.0),g2=NatureNoise(i.positionWS*140.0),g3=NatureNoise(i.positionWS*1.3+4.0);
  albedo=lerp(float3(0.03,0.05,0.015),float3(0.06,0.085,0.025),g)*(0.55+0.75*g2);albedo=lerp(albedo,float3(0.11,0.08,0.05)*(0.6+0.6*g2),smoothstep(0.55,0.75,g3*0.6+g*0.4));
  smooth=0.05;n=normalize(nGeo+0.5*float3(g2-0.5,0,NatureNoise(i.positionWS*140.0+9.0)-0.5));occlusion=1;metal=0;}
 if(ground>1.5){albedo=float3(0.012,0.03,0.028);n=normalize(float3(0.03*(NatureNoise(i.positionWS*6.0)-0.5),1,0.03*(NatureNoise(i.positionWS*6.0+7.0)-0.5)));smooth=0.93;occlusion=1;}
 float nl=saturate(dot(n,L)),nh=saturate(dot(n,H)),nv=saturate(dot(n,V)),lh=saturate(dot(L,H));
 float r=max((1-smooth)*(1-smooth),0.002),rr=r*r,d=nh*nh*(rr-1)+1.00001;
 float3 spec=lerp(0.04,albedo,metal),diff=albedo*0.96*(1-metal);
 float sp=rr/(d*d*max(0.1,lh*lh)*(r*4+2));
 float sh=Shadow(i.positionWS,nGeo);
 float3 sky=lerp(float3(0.16,0.14,0.10),float3(0.50,0.56,0.62),n.y*0.5+0.5);
 float3 Rf=reflect(-V,n);float3 env=lerp(float3(0.10,0.09,0.06),float3(0.55,0.62,0.70),smoothstep(-0.2,0.6,Rf.y));
 float3 c=(diff+spec*min(sp,8.0))*float3(1.75,1.62,1.42)*nl*sh+diff*sky*occlusion+env*(spec+(1-(1-smooth))*0.5*pow(1-nv,4)*0.6)*occlusion*lerp(0.3,1,smooth);
 if(glow>0)c+=albedo*float3(1.75,1.62,1.42)*sh*saturate(dot(-nGeo,L))*glow;
 c+=albedo*emit;
 float dist=length(cam.xyz-i.positionWS);c=lerp(c,float3(0.34,0.40,0.38),(ground>0.5?1.0:0.4)*smoothstep(4.0,14.0,dist));
 c*=0.62;c=c*(2.51*c+0.03)/(c*(2.43*c+0.59)+0.14);return float4(pow(saturate(c),1/2.2),1);}
'''
with open(os.path.join(out,'frag.hlsl'),'w') as f: f.write(hl)
subprocess.run(['glslangValidator','-D','-V','-S','frag','-e','main','-o','f.spv','frag.hlsl'],cwd=out,check=True)
subprocess.run('spirv-cross f.spv --es --version 300 --no-420pack-extension --glsl-emit-ubo-as-plain-uniforms --combined-samplers-inherit-bindings --output frag.glsl'.split(),cwd=out,check=True)
