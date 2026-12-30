#ifndef WEGROWPEAS_GARDEN_FLOOD_INCLUDED
#define WEGROWPEAS_GARDEN_FLOOD_INCLUDED

// Shared by GardenFlood.shadergraph and OpaqueFloodBar.shader.
// The garden receives the sorting-layer capture, the bar uses Water alone.
// Use Screen Position (Default).xy + Offset to sample URP's NearCam capture.
// Base Color = lerp(scene, Water, TintWeight), Alpha = Opacity.
// Without the capture, use Water and Opacity * TintWeight for standard blending.

float2 GardenFloodHash(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031, .1030, .0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.xx + q.yz) * q.zy);
}

float2 GardenFloodNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(GardenFloodHash(i), GardenFloodHash(i + float2(1,0)), f.x),
                lerp(GardenFloodHash(i + float2(0,1)), GardenFloodHash(i + 1.0), f.x), f.y);
}

// A row of staggered overlapping caps, in crest space. Smaller buds travel
// along the line of impact and grow through the larger lobes.
float GardenFront(float y, float t)
{
    return .23*sin(y*2.31+t*2.86)+.32*sin(y*1.42-t*1.7)+.072*sin(y*5.1+t*4.8);
}

float2 GardenBreak(float d, float y, float t, float scale)
{
    float row = floor(y);
    float2 dist = 10.0;
    [unroll] for(int j=-1; j<=1; ++j)
    {
        float2 h = GardenFloodHash(float2(row+j,31.9));
        float a = t * (2.5 + h.x*1.8) + h.y * 6.283;
        float v = y-(row+j+.5) + .12*sin(a*.71);
        float peak = GardenFront((row+j+.5)*scale,t);
        float u = d-peak/scale+.25*sin(a)+.31*(h.x-.5);
        float r = .47 + .38*h.y + .08*cos(a);
        float big = length(float2(u*.94,v))-r;
        float bud = length(float2(u+.39+.14*h.y,v+.34+.1*sin(a)))-.225-.17*h.x-.06*cos(a*1.4);
        dist.x = min(dist.x,min(big,bud));
        float tongue = length(float2(.88*u-.42, v-.28))-.36-.23*h.y;
        dist.y=min(dist.y,tongue);
    }
    return dist;
}

// The voids in the foam are rounded. Accumulating nearby cell weights
// softens triple junctions into the broad white webs of breaking water.
float3 GardenLace(float2 p, float t)
{
    float2 cell=floor(p),local=frac(p);
    float first=9.0,second=9.0,third=9.0;
    float bubbles=-3.0;
    [unroll] for(int j=-1;j<=1;++j)
    [unroll] for(int k=-1;k<=1;++k)
    {
        float2 off=float2(k,j);
        float2 r=GardenFloodHash(cell+off);
        float2 delta=off+.19+.62*r-local+.10*sin(6.283*r.yx+t*float2(2.7,3.6));
        float ds=dot(delta,delta);
        third=min(third,max(ds,second));
        second=min(second,max(ds,first));
        first=min(first,ds);
        float f=frac(.95*t+r.x);
        float size=(.042+.20*r.y*r.y)*sin(f*3.14159);
        bubbles=max(bubbles,size*size-ds);
    }
    float3 D=sqrt(float3(first,second,third));
    float h=saturate(1.0-(D.z-D.y)/.37);
    return float3(D.y-D.x-h*h*.0925,D.x,bubbles);
}

// The flood and its thinning sheet share the same travelling paint layers.
float3 GardenCurrent(float2 World, float t, float Flow, float SiltAmount)
{
    // Linear colours for the opaque levels of the painted current.
    const float3 pool=float3(.006,.064,.141);
    const float3 river=float3(.018,.156,.294);
    const float3 shallows=float3(.071,.296,.450);
    const float3 sky=float3(.246,.535,.615);
    const float3 whiteWater=float3(.813,.874,.886);
    const float3 sand=float3(.217,.263,.217);

    // The surface overtakes the slower eddies underneath it. Long coherent
    // sheets with a faster, narrower wake make downstream motion legible.
    float travel=t*Flow;
    float2 stream=GardenFloodNoise((World+float2(.82*travel,0))*float2(.28,.94)+float2(0,.14*t));
    float2 ripples=GardenFloodNoise((World+float2(travel,0))*float2(.41,2.74)
                                    +.62*stream+float2(0,-.23*t));
    float2 shear=GardenFloodNoise((World+float2(1.23*travel,0))*float2(.48,5.3)
                                  +.41*stream+.48*ripples+float2(0,.19*t));
    float lane=stream.x*.43+ripples.y*.46+shear.x*.11;
    float3 color=lerp(pool,river,smoothstep(.345,.375,lane));
    color=lerp(color,shallows,smoothstep(.566,.595,lane));
    float haze=smoothstep(.31,.76,stream.y)*smoothstep(.38,.64,ripples.x);
    color=lerp(color,sand,haze*SiltAmount*.66);
    float highlights=smoothstep(.688,.729,.76*shear.x+.24*ripples.y);
    color=lerp(color,sky,highlights*.82);
    float thread=abs(.45*ripples.y+.55*shear.y-.54);
    float glint=(1-smoothstep(.013,.035,thread))*smoothstep(.54,.8,stream.x)*smoothstep(.40,.64,shear.x);
    color=lerp(color,whiteWater,.68*glint);
    return color;
}

void GardenFlood_float(float2 UV, float2 World, float Time,
    float Flow, float Density, float Refraction, float FoamWidth, float FoamSize, float SiltAmount,
    out float3 Water, out float2 Offset, out float Opacity, out float TintWeight)
{

    const float3 whiteWater=float3(.813,.874,.886);
    const float3 coolFoam=float3(.424,.684,.739);

    float t=Time;
    float x=UV.x*70.0, y=UV.y*70.0;
    float aa=max(fwidth(x),.005);
    float wave=GardenFront(y,t);
    float d=x-1.56-wave;
    float crestScale=max(.1,FoamSize);
    float bandWidth=max(.2,FoamWidth);
    float head=1.0-smoothstep(.0,4.8,d);
    float wet=smoothstep(-aa,aa,d);

    // Keep the bank, foam and refracted garden on their original clock.
    // World = fixed field under the moving sprite, mirrored for the HUD.
    float2 uv=World+float2(t*4.3,0);
    float2 tide=GardenFloodNoise(uv*float2(.25,.81)+float2(-t*.41,.18*t));
    float2 eddy=GardenFloodNoise(uv*float2(.49,2.35)+float2(t*.84,-.23*t)+tide*.84);
    float2 small=GardenFloodNoise(uv*float2(1.41,5.6)+float2(t*.72,.37*t)+eddy*.72);
    float2 swirl=1.04*tide+.67*eddy+.29*small-1.0;
    float retreat=1.0-smoothstep(62.3,69.9,x+.48*swirl.y);
    Offset=swirl*Refraction*retreat*(1+.34*head);
    Offset.x*=_ScreenParams.y/max(1.0,_ScreenParams.x);

    float3 color=GardenCurrent(World,t,Flow,SiltAmount);
    float density=saturate(Density+.26*head-.066*smoothstep(9,63,x)+.067*swirl.y);


    float foam=0;
    float3 foamColor=whiteWater;
    [branch] if (d>-1.94 && d<bandWidth*1.55+1.0)
    {
        float size=clamp(crestScale*1.40,.3,1.18);
        float pulse=.19*sin(y*3.13+t*3.8)+.09*sin(y*6.27-t*4.57);
        float2 caps=GardenBreak((x-1.65+.21*pulse+.041*small.x)/size,(y+.05*swirl.x)/size,t,size);
        float lip=min(caps.x,caps.y)*size+.052*swirl.y+.018*sin(y*36+t*8);
        float lobe=1.0-smoothstep(-aa,aa,lip);
        float bank=1.0-smoothstep(.015,.115,lip);
        color=lerp(color,coolFoam,bank*.76);

        // Rip open the trailing blanket of foam as it stretches back into the pool.
        float2 q=float2((x-1.56-.42*wave)*.83-t*.79, y+.068*sin(y*4+t*3));
        float3 cells=GardenLace((q+.19*swirl+.062*small)/crestScale,t);
        float band=(d+.25*swirl.y+.76*pulse)/bandWidth;
        float width=lerp(.33,.019,smoothstep(.15,1.04,band));
        float a=aa/crestScale;
        float web=1.0-smoothstep(width-a,width+a,cells.x);
        float torn=1.0-smoothstep(.81,1.20,band+swirl.x*.29);
        float flecks=smoothstep(-a*.16,a*.16,cells.z);
        float spindrift=1.0-smoothstep(.18,1.28,-d);
        float webMask=wet*max(web*torn,flecks*(1-smoothstep(.96,1.5,band)));
        float skin=max(lobe,webMask);
        // Ripple shadows under separate overhanging curls; blue breaks in
        // the white tell the eye where each little surge falls back.
        float ripple=d+.5*pulse-.25+.24*swirl.x+.038*sin(32*y+t*5);
        float holes=1-smoothstep(.15,.15+a,cells.y);
        float pockets=smoothstep(.28,.76,d)*holes;
        float curl=(1-smoothstep(.04,.095,abs(ripple)))*smoothstep(.38,.61,eddy.y);
        float shade=(1-smoothstep(-.15,.05,ripple))*smoothstep(.22,.65,small.y);
        float spray=0;
        [branch] if(d<0)
        {
            float2 sprayUV=float2(x+.65*t,y-.13*t)*float2(3.0,3.8);
            float2 key=floor(sprayUV);
            float2 seed=GardenFloodHash(key);
            float phase=sin(2.59*t+6.283*seed.y);
            float2 localPos=frac(sprayUV)-.5+.5*(seed-.5)+.062*phase;
            float drop=(.095+.13*seed.x)*(.72+.28*phase);
            spray=(1-smoothstep(drop-.032,drop+.032,length(localPos)))*spindrift;
        }
        foam=max(skin*(1.0-max(pockets,.77*curl)*wet),max(spray,flecks*spindrift*(1-wet)));
        foamColor=lerp(whiteWater,coolFoam,.32*shade+.5*smoothstep(.37,1.18,band));
    }

    float coverage=wet*retreat*(1.0-foam);
    Opacity=foam+coverage;
    float pigment=foam+coverage*density;
    TintWeight=saturate(pigment/max(Opacity,.0001));
    Water=lerp(color,foamColor,foam/max(pigment,.0001));
}

void GardenFlood_half(half2 UV, half2 World, half Time,
    half Flow, half Density, half Refraction, half FoamWidth, half FoamSize, half SiltAmount,
    out half3 Water, out half2 Offset, out half Opacity, out half TintWeight)
{
    float3 rgb;
    float2 delta;
    float alpha, tint;
    GardenFlood_float(UV, World, Time, Flow, Density, Refraction, FoamWidth, FoamSize, SiltAmount,
        rgb, delta, alpha, tint);
    Water = (half3)rgb;
    Offset = (half2)delta;
    Opacity = (half)alpha;
    TintWeight = (half)tint;
}

#endif