#ifndef WEGROWPEAS_GARDEN_PUDDLES_INCLUDED
#define WEGROWPEAS_GARDEN_PUDDLES_INCLUDED

#include "GardenFlood.hlsl"

float PuddleBox(float2 p, float2 halfExtent, float rounding)
{
    float2 q=abs(p)-halfExtent+rounding;
    return length(max(q,0))+min(0,max(q.x,q.y))-rounding;
}

// The five garden backgrounds share a 2560x1440 artboard and fence silhouette.
// Positive distance means available ground. Leave the fence and bush border dry.
float PuddleGround(float2 p, out float lawn)
{
    float2 yard=p-float2(-.18,.46);
    float extent=lerp(4.84,4.36,saturate((p.y+1.55)*.25));
    float bed=-PuddleBox(yard,float2(extent,1.92),.32);
    float fence=PuddleBox(p-float2(-.11,.36),float2(5.88,3.55),.56);
    float border=-PuddleBox(p,float2(8.04,4.43),3.04);
    lawn=step(0,fence);
    return max(bed,min(fence,border));
}

// Positive distance is the exposed side, behind the left-moving wave.
float GardenContact(float2 p, float tail, float age)
{
    return p.x-tail + .42*sin(3.1*p.y + age*4.7) + .26*sin(5.2*p.y-age*3.7)
            + .11*sin(10.8*p.y+age*6.3);
}

// Inverse advection. A basin starts upstream (right of its final position),
// travels left through the pinch and loses the last of its speed on the lawn.
// Keep the displacement smooth across each blob, independent of the small
// ripples that tear its neck. The same warp moves the ridges and bank masks.
float2 GardenSlip(float2 p, float tail, float age, float dry)
{
    float lane=sin(2.12*p.y+.4);
    // Beyond the left side of the garden the wave eases to a stop. Finish
    // the coast before the sprite is deactivated, including the last grass.
    float d=p.x-tail+.20*lane+.72*max(-9.0-tail,0);
    float remaining=saturate((6.35-d)/7.1);
    float coast=remaining*remaining*step(dry,0);
    return coast*float2(2.24+.30*lane,.085*sin(3.1*p.y+age*6.2));
}

void GardenPull_float(float2 UV, float2 World, float Tail, float Age, float Dry, out float2 PulledUV)
{
    PulledUV=UV-GardenSlip(World,Tail,Age,Dry)/float2(17.92,10.08);
}

void GardenPull_half(half2 UV,half2 World,half Tail,half Age,half Dry,out half2 PulledUV)
{
    float2 uv;
    GardenPull_float(UV,World,Tail,Age,Dry,uv);
    PulledUV=(half2)uv;
}

void GardenPuddles_float(float2 UV, float2 World, float Basin, float Detail, float Grain,
    float Tail, float Dry, float Age, float WaterLevel, float RimWidth,
    float3 Pool, float3 Edge, float3 Shine, out float3 Color, out float Alpha)
{
    float2 p=(UV-.5)*float2(17.92,10.08);
    float lawn;
    float2 basinPos=p-GardenSlip(World,Tail,Age,Dry);
    float usable=PuddleGround(basinPos,lawn);
    float dry=smoothstep(.07,.99,Dry);

    // A single elevation per pixel. Derive all shore lines *after* combining
    // octaves, clipping to terrain and receding. There are no individual decals.
    float s=GardenContact(World,Tail,Age);
    float release=1.0-smoothstep(.12,4.3,s);
    float draining=step(Dry,0);
    float tether=release*draining;
    float reveal=draining>0 ? 1-smoothstep(9,14,Tail) : smoothstep(-.1,.28,World.x-Tail);
    // Low ridges split the field into wetter hollows and wider dry patches.
    float ridge=.5+.25*sin(1.26*basinPos.x+.83*basinPos.y)+.25*sin(1.72*basinPos.y-.68*basinPos.x);
    float field=.74*Basin+.20*Detail+.06*Grain-.105*smoothstep(.46,.88,ridge);
    float level=field+WaterLevel-1.0-.47*dry;
    float shore=min(level-.23*pow(saturate(1-usable/.39),2),.53*usable);
    float pool=shore;
    float sheet=draining>0 ? -.19*s : -4.0;
    float2 channels=.5;
    [branch] if (tether>0 && reveal>0)
    {
        // Moving channels split the receding sheet into tongues of different
        // lengths. A thick tip outlives the thinning bridge to the main flow.
        channels=GardenFloodNoise(float2((World.x-.43*Tail)*.95,World.y*3.05+.28*Age));
        float finger=smoothstep(.23,.91,channels.x);
        float neckDist=s-.71-.41*channels.y;
        float neck=exp(-7.5*neckDist*neckDist);
        pool+=tether*(.056-.088*neck+.028*finger);
        sheet+=.102*(Detail-.48)+.192*(finger-.32);
        sheet-=neck*(.097-.122*finger);
    }
    float h=saturate(1-abs(sheet-pool)/.134);
    float depth=max(sheet,pool)+.0335*h*h;
    float2 slope=float2(ddx(depth),ddy(depth));
    float pixels=depth/max(length(slope),.0012);
    float pix=max(.6,fwidth(p.y)*110);
    float sd=pixels*pix;
    float contour=RimWidth;
    float damp=(1-smoothstep(.68,1,dry))*smoothstep(-contour*2.1-pix,-contour*.7+pix,sd);
    float water=smoothstep(-pix,pix,sd);
    float rim=smoothstep(-contour-pix,-contour+pix,sd)-water;
    float dip=1-smoothstep(0,contour*1.7,sd);
    float3 bank=lerp(Edge,float3(.032,.063,.026),lawn);
    float3 tint=lerp(Pool,Pool*float3(.84,1.01,.84),lawn);
    tint=lerp(tint,dot(tint,float3(.22,.67,.11)).xxx,.25);
    tint=lerp(tint,float3(.162,.151,.092),.14+.16*Detail);
    tint=lerp(tint,float3(.057,.204,.299),tether);
    float shimmer=.068*sin(4.8*basinPos.x+1.35*Age)+.025*sin(8*basinPos.x-2.3*Age);
    float row=p.y+shimmer;
    float blue=smoothstep(.47,.56,Detail+.08*sin(5.7*row));
    float3 surface=tint*lerp(.68,1.11,blue);
    // Carry the actual river bands through the last sheet and into each
    // moving fragment. Ease out contrast, never the clock or the flow phase.
    [branch] if (tether>0 && water>0 && reveal>0)
    {
        float2 flowUV=World+.155*(channels-.5);
        float3 current=GardenCurrent(flowUV,_Time.y,16.8,.38);
        surface=lerp(surface,current,.91*tether);
    }
    surface=lerp(surface,tint*.48,dip*.56);
    // Broken directional reflections and a narrow lit bank on one side.
    float front=saturate(-slope.y/max(length(slope),.0001));
    float lip=(1-smoothstep(.35*pix,1.45*pix,abs(sd-contour*1.16)))*front;
    float stripe=abs(frac(row*2.72+.085*sin(Age+1.3*p.x))-.5);
    float broken=(1-smoothstep(.026,.072,stripe))*smoothstep(.56,.71,Grain);
    float shine=max(.46*broken*(1-tether),(.52+.31*tether)*lip);
    surface=lerp(surface,Shine,shine);

    float a=water*(.49+.23*shine-.035*lawn+.12*tether);
    float b=.52*rim+.30*damp*(1-water-rim);
    float total=a+b;
    // Attenuate only the light returning from the grass. The clear reflection
    // stays on top. A soft, darker bank lingers just beyond the visible pool.
    float soak = lawn * (1-tether) * (1-smoothstep(.62,1,dry));
    float fringe = smoothstep(-contour*5.2,-contour*.35,sd);
    float occlusion = .25*fringe + water*(.18+.17*dip*(1-front));
    float absorbed = (1-total)*soak*occlusion;
    total += absorbed;
    Color=(surface*a+bank*b+float3(.012,.032,.013)*absorbed)/max(total,.0001);
    Alpha=saturate(total)*reveal*(1-smoothstep(.85,1,dry));
}

void GardenPuddles_half(half2 UV, half2 World, half Basin, half Detail, half Grain,
    half Tail, half Dry, half Age, half WaterLevel, half RimWidth,
    half3 Pool, half3 Edge, half3 Shine, out half3 Color, out half Alpha)
{
    float3 c;
    float a;
    GardenPuddles_float(UV,World,Basin,Detail,Grain,Tail,Dry,Age,WaterLevel,RimWidth,Pool,Edge,Shine,c,a);
    Color=(half3)c;
    Alpha=(half)a;
}

#endif
