function waveArt(){
 const W=1243,H=110,ink='#251310';
 const n=x=>Math.round(x*100)/100;
 const clamp=x=>Math.min(1,Math.max(0,x));
 const smooth=x=>clamp(x)**2*(3-2*clamp(x));
 const path=(fill,d,opt='')=>'<path fill="'+fill+'" d="'+d+'"'+opt+'/>';
 const group=(name,s,opt='')=>'<g'+(name?' id="'+name+'"':'')+opt+'>'+s+'</g>';
 const oval=(color,cx,cy,rx,ry=rx)=>'<ellipse fill="'+color+'" cx="'+n(cx)+'" cy="'+n(cy)+'" rx="'+n(rx)+'" ry="'+n(ry)+'"/>';
 const box=(color,x,y,w,h,r=0)=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="'+r+'" fill="'+color+'"/>';
 const transform=(s,x,y,a=0,sx=1,sy=sx,o=1)=>group('',s,' transform="translate('+n(x)+' '+n(y)+') rotate('+n(a)+') scale('+n(sx)+' '+n(sy)+')"'+(o<.998?' opacity="'+n(clamp(o))+'"':''));
 const poly=(color,vertices)=>path(color,'M'+vertices.map(p=>n(p[0])+' '+n(p[1])).join('L')+'Z');
 const iceField=()=>{
  const xs=[-50,68,167,238,370,479,574,708,768,905,1012,1138,1207,1342];
  const upper=xs.map((x,i)=>[x+[3,-30,20,-3,12,8][i%6],10]);
  const mid=[[-55,39],[37,61],[129,32],[279,68],[331,42],[441,60],[609,37],[644,71],[815,40],[868,61],[998,30],[1078,55],[1237,69],[1290,38]];
  const base=xs.map((x,i)=>[x+[34,-5,36,8,-14,26,12][i%7],87]);
  const lower=base.map(([x,y],i)=>[x+[-27,14,-19,22,-9][i%5],106]);
  const ice=['#A7CEDD','#B6DFEC','#8FBAD2','#C9E7F0','#9BC5D9','#80B2CC','#9ECADA','#B1D8E7'];
  const cell=(col,v)=>{const d=v.map(q=>q.join(' ')).join('L');return path(col,'M'+d+'Z',' stroke="'+col+'" stroke-width="0.75" stroke-linejoin="round"')};
  let faces='',rim='',under='';
  for(let i=0;i<xs.length-1;i++){
    const a=upper[i],b=upper[i+1],c=mid[i],d=mid[i+1],e=base[i],f=base[i+1];
    const even=i%3===0;
    const top=even?[[a,b,d],[a,d,c]]:[[a,b,c],[c,b,d]];
    const low=i%2?[[c,d,e],[d,f,e]]:[[c,d,f],[c,f,e]];
    const tone=[[1,4,2,0],[0,2,5,6],[3,6,4,1],[7,4,0,2],[0,2,1,4],[7,0,4,6],[3,1,0,2]][i%7];
    faces+=top.concat(low).map((v,j)=>cell(ice[tone[j]],v)).join('');
    const lip=[a,[b[0],10],[b[0],i%2?19:15],[a[0],i%2?15:19]];
    rim+=cell(i%3===0?'#CAE7F2':'#DBF2F7',lip);
    under+=cell(['#639CBC','#548FB0','#437F9F','#65A9C5'][i%4],[e,f,lower[i+1],lower[i]]);
  }
  return group('Crystal',box('#91BDD4',0,0,W,H)+faces)+group('Blue-edge',under)+group('Frosted-edge',rim);
 };

 const dryField=()=>{
  const plates=[
   [[-25,-24],[133,-24],[166,41],[116,72],[4,58]],
   [[-8,57],[116,72],[162,121],[-19,123]],
   [[133,-24],[288,-24],[271,45],[222,65],[166,41]],
   [[116,72],[166,41],[222,65],[229,130],[158,130]],
   [[222,65],[271,45],[318,73],[355,138],[235,143]],
   [[288,-24],[428,-22],[398,41],[318,73],[271,45]],
   [[428,-22],[498,-18],[530,30],[462,63],[398,41]],
   [[318,73],[398,41],[462,63],[440,126],[351,123]],
   [[462,63],[530,30],[578,81],[523,128],[441,128]],
   [[498,-18],[638,-25],[675,44],[578,81],[530,30]],
   [[578,81],[675,44],[716,73],[703,130],[519,130]],
   [[638,-25],[764,-28],[752,29],[716,73],[675,44]],
   [[764,-28],[918,-22],[875,42],[816,58],[752,29]],
   [[716,73],[752,29],[816,58],[849,130],[703,130]],
   [[816,58],[875,42],[945,79],[920,127],[849,130]],
   [[918,-22],[1063,-27],[1049,31],[997,63],[945,79],[875,42]],
   [[945,79],[997,63],[1049,31],[1097,73],[1117,140],[914,140]],
   [[1063,-27],[1168,-24],[1154,61],[1097,73],[1049,31]],
   [[1168,-24],[1275,-23],[1292,51],[1213,80],[1154,61]],
   [[1097,73],[1154,61],[1213,80],[1280,48],[1280,149],[1119,132]]
  ];
  function slab(points,i,dx,dy){
   const mean=axis=>points.reduce((sum,v)=>sum+v[axis],0)/points.length;
   const x=mean(0),y=mean(1),k=[.906,.938,.88,.906,.862,.917][i%6];
   const pts=points.map(([a,b],j)=>[x+(a-x)*k+dx,y+(b-y)*k+dy+((i*13+j*5)%7-3)*.65]);
   const link=(a,b,t)=>[n(a[0]+(b[0]-a[0])*t),n(a[1]+(b[1]-a[1])*t)].join(' ');
   return pts.map((v,j)=>{
    const radius=[.08,.19,.11,.23,.14][(i+j)%5];
    const pre=pts[(j+pts.length-1)%pts.length],post=pts[(j+1)%pts.length];
    return (j?'L':'M')+link(v,pre,radius)+'Q'+link(v,v,0)+' '+link(v,post,radius);
   }).join('')+'Z';
  }
  const shapes=plates.map((v,i)=>slab(v,i,0,0));
  let seams=box('#603C25',0,0,W,H),earth='',edge='';
  plates.forEach((v,i)=>{
   seams+=path('#916748',slab(v,i,-3,5));
   earth+=path(['#C39B77','#CDA480','#BD9470','#C39B77'][i%4],shapes[i]);
  });
  edge=path('#E1B58C','M85 18L126 13 139 36 120 20ZM168 40L215 58 199 58ZM287 28L300 13 343 13ZM348 66L397 46 376 61ZM459 54L504 34 479 53ZM499 55L527 38 542 57 524 47ZM574 70L652 50 618 65ZM662 13L694 13 678 24ZM738 66L753 38 779 52 756 47ZM838 62L872 50 901 66 876 59ZM964 72L1031 37 1008 61ZM1083 16L1129 13 1123 21ZM1133 74L1156 66 1176 75Z');
  return group('Cracks',seams)+group('Clay',earth)+group('Split-Edges',edge)+group('Clay-Depth',box('#6F2F1E',0,86,W,24),' opacity=".4"');
 };
 const fields={Cold:iceField(),Drought:dryField()};

 function outline(w,t,flood=false){
  const r=55-t,X=w-55;
  if(w<110){
   const x=n(w/2),a=n(w/2-t),b=n(flood ? Math.sqrt(w*110)/2*(1-2*t/w) : Math.sqrt(w*110)/2-t);
   return 'M'+x+' '+n(55-b)+'a'+a+' '+b+' 0 1 1 0 '+n(2*b)+'a'+a+' '+b+' 0 1 1 0 '+n(-2*b)+'Z';
  }
  let right='A'+r+' '+r+' 0 0 1 '+n(X)+' '+(110-t);
  const start=n(X);
  return 'M55 '+t+'H'+start+right+'H55A'+r+' '+r+' 0 0 1 55 '+t+'Z';
 }
 const cycle=(t,a)=>t-Math.floor(t/a)*a;
 function melt(w,t,total,strength){
  let slips='',fall='';
  const seed=[.73,1.9,2.61],period=3.06;
  const waterTone='#83D0EF';
  // The drop stays attached to the receding underside until its neck separates.
  function film(x,y,r,h,neck,alpha){
    if(r<=0||h<.05||alpha<=.01)return '';
    const b=n(h-r),r0=n(r),c=n(h-.9*r),a=n((h-r)*.33),wide=n(2*r+3);
    const d='M-'+wide+' 0C-'+n(r*.76)+' 2 -'+n(neck)+' '+a+' -'+n(neck)+' '+n(b*.64)+
     'C-'+n(neck)+' '+n(b*.85)+' -'+r0+' '+n(b*.79)+' -'+r0+' '+c+
     'C-'+r0+' '+n(h+.34*r)+' '+r0+' '+n(h+.34*r)+' '+r0+' '+c+
     'C'+r0+' '+n(b*.79)+' '+n(neck)+' '+n(b*.85)+' '+n(neck)+' '+n(b*.64)+
     'C'+n(neck)+' '+a+' '+n(r*.76)+' 2 '+wide+' 0Z';
    return transform(path(waterTone,d),x,y,0,1,1,alpha);
  }
  for(let i=0;i<3;i++){
   const release=Math.floor((t-seed[i]+.64)/period)*period+seed[i];
   if(release<0||release>=total)continue;
   const birthW=W*(1-release/total);
   const k=smooth((W-birthW)/70)*smooth((birthW-100)/63);
   const age=t-release,size=[1,.91,.73][i],anchor=[40,56,32][i];
   const x=w-anchor,from=96-(i===2?5:0),r=12*size;
   if(age<0){
    const f=clamp(1+age/.64),s=smooth(f*1.4),tight=smooth((f-.65)/.35);
    const h=(9*s+18*f+19*f**6)*size;
    const throat=(10*s*(1-tight)+1.1)*size;
    slips+=film(x,from,r*(.54+.46*s),h,throat,.83*k*smooth(f/.3));
   }else{
    if(age<.22)slips+=film(x,from,6*size,14*(1-smooth(age/.22)),3,.72*k*(1-age/.22));
    if(age<.57){
     const f=age/.57,wide=1-.27*Math.exp(-age*26)+.105*Math.sin(age*42)*Math.exp(-age*7);
     const tall=1+Math.exp(-age*21)*.42-.08*Math.sin(age*42)*Math.exp(-age*7)+.24*f*f;
     const X=birthW-anchor-7*(1-Math.exp(-age*7)),Y=from+34*size+42*age+650*age*age;
     const a=k*(.8-.11*f)*(1-smooth((f-.62)/.38));
     const shape='M0 -13C-3 -13 -12 -6 -12 1C-12 16 12 16 12 1C12 -6 3 -13 0 -13Z';
     fall+=transform(path(waterTone,shape),X,Y,0,wide*size,tall*size,a);
    }
   }
  }
  return {face:'',over:slips+fall};
 }

// Seeded fracture times make scrubbing and frame-by-frame export identical.
 function erode(w,t,total,strength,seed=0){
  const speed=W/total,step=.187+.194*clamp((total-9)/30);
  const rand=(i,lane)=>{
   let h=Math.imul(i+91,0x1f123bb5)^Math.imul(seed+17,0x5e2d58d1)^Math.imul(lane+31,0x61c88647);
   h=Math.imul(h^(h>>>16),0x7feb352d);
   h=Math.imul(h^(h>>>15),0x846ca68b);
   return ((h^(h>>>16))>>>0)/4294967296;
  };
  const breaks=[];
  const now=Math.floor(t/step);
  // Each cut stays in the same piece of earth until the advancing edge reaches it.
  for(let i=Math.max(0,now-11);i<=now+1;i++){
   const r=k=>rand(i,k),birth=(i+.78+.57*r(0))*step,x0=W-birth*speed;
   const age=t-birth,k=smooth((W-x0)/65)*smooth((x0-130)/100);
   if(k<.012||age<-.15||age*speed>70&&age>1)continue;
   const lane=(i*2+Math.floor(2*r(1))+seed%5+5)%5;
   const y=19+lane*18+(r(7)-.5)*12;
   breaks.push({i,r,birth,x0,age,k,y,up:Math.min(y-2,14+r(8)*14),
    down:Math.min(108-y,13+r(9)*16),depth:(17+13*r(10)+11*clamp((speed-48)/90))*k});
  }
  function cut(b,y){
   const q=(y-b.y)/(y<b.y?b.up:b.down);
   if(Math.abs(q)>=1)return 0;
   const u=Math.abs(q),hinge=q<0?.27:.43;
   return b.depth*(u<hinge?1-u*.25:(1-u)*(1-.25*hinge)/(1-hinge));
  }
  // Inward-only motion: older scars do not spring back as the bar gets shorter.
  function loss(y,time){
   let d=0;
   for(const b of breaks){
    const a=time-b.birth;
    if(a<=0)continue;
    d=Math.max(d,cut(b,y)*smooth(a/.046)-a*speed);
   }
   return d;
  }
  const rim=y=>Math.sqrt(Math.max(0,y*(H-y)))-55;
  const relax=smooth((w-130)/85);
  let face='',powder='',chips='',outer,inner;
  const scars=breaks.filter(b=>b.age>0&&b.age*speed<b.depth);
  if(scars.length&&strength>.001){
   const ys=[0,1.1,4.5,10,18,28,41,55,69,82,92,100,105.5,108.9,110];
   for(const b of scars)ys.push(b.y-b.up,b.y-.27*b.up,b.y,b.y+.43*b.down,b.y+b.down);
   const edge=[...new Set(ys.map(n))].sort((a,b)=>a-b).map(y=>[w+rim(y)-loss(y,t)*relax,y]);
   const contour=(points,d)=>'M55 '+d+'L'+points.map(([x,y])=>n(x)+' '+n(y)).join('L')+
    'H55A'+(55-d)+' '+(55-d)+' 0 0 1 55 '+d+'Z';
   outer=contour(edge,0);
   // Sweep a radius-12 disc along the broken profile. This keeps the dark border
   // equally thick on steep facets and joins the inward corners with round arcs.
   const inset=[];
   for(let y=12;y<=98;y+=2){
    let x=w;
    for(let j=1;j<edge.length;j++){
     const [u,a]=edge[j-1],[v,b]=edge[j];
     if(y+12<a||y-12>b)continue;
     const slope=(v-u)/(b-a);
     const q=Math.max(a,Math.min(b,y-12*slope/Math.hypot(1,slope)));
     x=Math.min(x,u+slope*(q-a)-Math.sqrt(Math.max(0,144-(q-y)**2)));
    }
    inset.push([x,y]);
   }
   inner=contour(inset,12);
   for(const b of scars){
    const x=w+rim(b.y)-loss(b.y,t)*relax-10;
    const a=smooth(b.age/.055)*(1-smooth(b.age*speed/b.depth))*strength;
    face+=transform(path('#885134','M2 -19L-11 -6 -4 2 -20 8 -8 19 6 16Z')+
      path('#E9B788','M-1 -16L-14 -5 -7 2 -10 -5Z'),x,b.y,0,1,1,a);
   }
  }
  for(const b of breaks){
   const {r,x0,age,k,y}=b;
   const prev=loss(y,b.birth);
   const size=clamp((b.depth-prev)/22);
   if(size<.08)continue;
   if(age<0){
    const f=smooth((age+.15)/.15);
    face+=transform(path('#69432B','M2 -13L-13 -5 -8 2 -23 10 -15 15 -18 10 -4 3 -7 -4 5 -8Z'),
     w+rim(y)-loss(y,t)-11,y,0,f,f,k*f);
    continue;
   }
   const start=x0+rim(y)-prev,side=y<50?-1:1;
   if(age<.86){
    const bolt=path('#D3A57C','M-11 -8L2 -15 12 -5 9 8 -2 14 -12 6Z',
     ' stroke="'+ink+'" stroke-width="4.6" stroke-linejoin="round"')+
     path('#925D40','M-10 0L2 4 10 -3 7 7 -2 11 -10 5Z')+
     path('#F2CA94','M-9 -8L1 -12 6 -6 1 -8Z');
    const flake=path('#C79768','M-13 -7L-3 -13 11 -3 5 11 -6 7Z',
     ' stroke="'+ink+'" stroke-width="4" stroke-linejoin="round"')+
     path('#84533B','M-10 -3L7 0 4 8 -5 5Z');
    const count=r(12)<.62?1:2;
    for(let j=0;j<count;j++){
     const a=age-.035*j,life=.61+.19*r(13+j);
     if(a<0||a>=life)continue;
     const fade=1-smooth((a/life-.64)/.36);
     const x=start-6*size+a*(28+55*r(15+j)+j*39);
     const v=y+j*10*side+a*(-42+68*r(17+j)+side*26-48*j)+a*a*(435+125*r(19+j));
     const s=size*(j?.46:.81+.31*r(21))*smooth(.46+a/.057)*(.6+.4*fade);
     const angle=side*19+(r(22+j)>.48?1:-1)*a*(190+270*r(24+j));
     chips+=transform(j||r(26)<.35?flake:bolt,x,v,angle,s,s*(.86+.36*r(27+j)),fade);
    }
   }
   for(let q=0;q<6;q++){
    const z=30+q*7,a=age-.067*r(z),life=.35+.47*r(z+1);
    if(a<0||a>=life)continue;
    const f=a/life,s=(2.2+r(z+2)*4.6)*size*(1-f*f);
    const x=start+a*(18+131*r(z+3)),v=y+(r(z+4)-.5)*16+a*(-80+144*r(z+5))+a*a*(105+210*r(z+6));
    const grain=q%3?poly(q%2?'#EBC08F':'#B78350',[[-1,-.55],[.1,-1],[1,.15],[.45,1],[-.72,.74]]):oval('#E2B17B',0,0,1);
    powder+=transform(grain,x,v,a*(151+47*q),s,s,.85*(1-smooth((f-.38)/.62)));
   }
  }
  return {face,over:powder+chips,outer,inner};
 }
// Marching squares with a low ghost border. Use evenodd to retain islands
// and holes. Directed crossings form rings, including along the clip edge.
function floodContour(grid,cols,rows,level,sx,sy){
  const stride=cols+2, size=2*stride*(rows+2);
  let mem=floodContour.work;
  if(!mem||mem.next.length<size){
    mem=floodContour.work={next:new Int32Array(size),keys:new Int32Array(size),
      x:new Float32Array(size),y:new Float32Array(size),idx:new Int32Array(size)};
  }
  const {next,keys,x,y,idx}=mem;
  let count=0, path='';
  function link(from,to){ next[from]=to;keys[count++]=from; }
  for(let j=-1;j<rows;j++){
    const top=j>=0, bottom=j+1<rows, row=j*cols;
    let a=-1,d=-1;
    for(let i=-1;i<cols;i++){
      const k=row+i+1;
      const b=top&&i+1<cols?grid[k]-level:-1;
      const c=bottom&&i+1<cols?grid[k+cols]-level:-1;
      const mask=(a>=0?1:0)|(b>=0?2:0)|(c>=0?4:0)|(d>=0?8:0);
      if(mask!==0&&mask!==15){
        const T=((j+1)*stride+i+1)*2, R=T+3, B=T+2*stride, L=T+1;
        switch(mask){
          case 1:link(T,L);break;
          case 2:link(R,T);break;
          case 3:link(R,L);break;
          case 4:link(B,R);break;
          case 5:
            if(a*c>b*d){link(T,R);link(B,L)}else{link(T,L);link(B,R)}
            break;
          case 6:link(B,T);break;
          case 7:link(B,L);break;
          case 8:link(L,B);break;
          case 9:link(T,B);break;
          case 10:
            if(b*d>a*c){link(R,B);link(L,T)}else{link(R,T);link(L,B)}
            break;
          case 11:link(R,B);break;
          case 12:link(L,R);break;
          case 13:link(T,R);break;
          case 14:link(L,T);break;
        }
      }
      a=b;d=c;
    }
  }
  const step=Math.min(sx,sy), eps2=(.14*step)**2, unit=step<1?100:10;
  let n=0;
  // Keep the least number of bends needed at final display size.
  function reduce(lo,hi){
    const ax=x[lo],ay=y[lo],vx=x[hi]-ax,vy=y[hi]-ay,len=vx*vx+vy*vy;
    let split=-1,limit=eps2;
    for(let k=lo+1;k<hi;k++){
      const u=x[k]-ax,v=y[k]-ay,t=len?Math.max(0,Math.min(1,(u*vx+v*vy)/len)):0;
      const dx=u-t*vx,dy=v-t*vy,d2=dx*dx+dy*dy;
      if(d2>limit){split=k;limit=d2}
    }
    if(split<0){idx[n++]=lo;return}
    reduce(lo,split);reduce(split,hi);
  }
  const point=(a,b)=>Math.round(a*unit)/unit+' '+Math.round(b*unit)/unit;
  for(let p=0;p<count;p++){
    let edge=keys[p];
    if(next[edge]<0)continue;
    let m=0,far=0,dist=0;
    while(next[edge]>=0){
      const pos=edge>>1,i=pos%stride-1,j=Math.floor(pos/stride)-1;
      const vertical=edge&1,start=vertical?j:i,end=vertical?rows-1:cols-1;
      const k=j*cols+i,a=grid[k]-level;
      const f=start<0?0:start>=end?1:a/(grid[k]-grid[k+(vertical?cols:1)]);
      x[m]=(vertical?i:i+f)*sx;y[m]=(vertical?j+f:j)*sy;
      const d2=(x[m]-x[0])**2+(y[m]-y[0])**2;
      if(d2>dist){far=m;dist=d2}
      m++;
      const e=next[edge];next[edge]=-1;edge=e;
    }
    if(m<3||dist<eps2)continue;
    x[m]=x[0];y[m]=y[0];n=0;
    reduce(0,far);reduce(far,m);
    if(n<3)continue;
    // Round each bend. Limit the span so long straight runs stay straight.
    let i=idx[n-1],j=idx[0];
    let v=x[i]-x[j],w=y[i]-y[j],s=Math.min(.5,1.6*step/Math.hypot(v,w));
    path+='M'+point(x[j]+s*v,y[j]+s*w)+'Q';
    for(let k=0;k<n;k++){
      i=idx[k];j=idx[(k+1)%n];
      v=x[j]-x[i];w=y[j]-y[i];s=Math.min(.5,1.6*step/Math.hypot(v,w));
      path+=point(x[i],y[i])+' '+point(x[i]+s*v,y[i]+s*w);
      if(s<.5)path+='L'+point(x[j]-s*v,y[j]-s*w)+(k+1<n?'Q':'');
      else if(k+1<n)path+=' ';
    }
    path+='Z';
  }
  return path;
}
// Vector counterpart of OpaqueFloodBar and GardenFlood. The surface is
// anchored to the left socket; only the breaking front follows the cut.
function water(w,t){
  if(w<=0)return {face:'',over:''};
  const {sin,cos,sqrt,abs,min,max,floor,fround:F}=Math;
  const frac=v=>v-floor(v), ramp=(a,b,x)=>smooth((x-a)/(b-a));
  const travel=16.8*t, size=.74, width=3.2;
  const band=(shade,g,nx,ny,dx,dy,level,opacity=1)=>{
    const d=floodContour(g,nx,ny,level,dx,dy);
    return d?path(shade,d,' fill-rule="evenodd"'+(opacity===1?'':' opacity="'+opacity+'"')):'';
  };
  // Match the HLSL hash with single-precision products. Cache integer
  // lattice points as many neighbouring samples reuse the same corners.
  const coeff=[.1031,.103,.0973,33.33].map(F);
  let u=0,v=0;
  function hash(x,y){
    let a=frac(F(F(x)*coeff[0])),b=frac(F(F(y)*coeff[1])),c=frac(F(F(x)*coeff[2]));
    const d=F(F(F(a*F(b+coeff[3]))+F(b*F(c+coeff[3])))+F(c*F(a+coeff[3])));
    a=F(a+d);b=F(b+d);c=F(c+d);
    u=frac(F(F(a+b)*c));v=frac(F(F(a+c)*b));
  }
  const cache=water.cache||(water.cache=new Float32Array(3*8192));
  function key(x,y){
    const p=3*((x&127)+((y&63)<<7)),tag=x*256+y+1;
    if(cache[p]!==tag){
      hash(x,y);cache[p]=tag;cache[p+1]=u;cache[p+2]=v;
    }
    return p;
  }
  function noise(x,y){
    const i=floor(x),j=floor(y),a=key(i,j),b=key(i+1,j),c=key(i,j+1),d=key(i+1,j+1);
    let h=x-i,k=y-j;h=h*h*(3-2*h);k=k*k*(3-2*k);
    const A=(1-h)*(1-k),B=h*(1-k),C=(1-h)*k,D=h*k;
    u=A*cache[a+1]+B*cache[b+1]+C*cache[c+1]+D*cache[d+1];
    v=A*cache[a+2]+B*cache[b+2]+C*cache[c+2]+D*cache[d+2];
  }
  const dx=4,dy=2.5,cols=Math.ceil(w/dx)+1,rows=45;
  const grid=()=>new Float32Array(cols*rows);
  const lane=grid(),silt=grid(),sky=grid(),shine=grid();
  for(let j=0;j<rows;j++){
    const y=(H-j*dy)*.027+3.75;
    for(let i=0;i<cols;i++){
      const x=-i*dx*.022,k=i+j*cols;
      noise((x+.82*travel)*.28,y*.94+.14*t);
      const a=u,b=v;
      noise((x+travel)*.41+.62*a,y*2.74+.62*b-.23*t);
      const c=u,d=v;
      noise((x+1.23*travel)*.48+.41*a+.48*c,y*5.3+.41*b+.48*d+.19*t);
      lane[k]=a*.43+d*.46+u*.11;
      silt[k]=ramp(.31,.76,b)*ramp(.38,.64,c);
      sky[k]=.76*u+.24*d;
      shine[k]=min(.031-abs(.45*d+.55*v-.54),.32*(a-.615),.35*(u-.47));
    }
  }
  const surface=box('#124869',0,0,W,H)
    +band('#246E94',lane,cols,rows,dx,dy,.36)
    +band('#4B94B3',lane,cols,rows,dx,dy,.58)
    +band('#A29D82',silt,cols,rows,dx,dy,.36,.23)
    +band('#7EB8C7',sky,cols,rows,dx,dy,.708)
    +band('#D6E6EC',shine,cols,rows,dx,dy,0,.76);

  // Precompute the moving foam seeds once for each cell rather than
  // paying for trigonometry in every overlapping three-by-three stencil.
  const x0=floor(-.79*t/size)-4, y0=41, stride=16;
  const centers=new Float32Array(3*stride*12);
  for(let j=0;j<12;j++)for(let i=0;i<stride;i++){
    hash(i+x0,j+y0);
    const k=3*(j*stride+i);
    centers[k]=i+x0+.19+.62*u+.10*sin(6.283*v+2.7*t);
    centers[k+1]=j+y0+.19+.62*v+.10*sin(6.283*u+3.6*t);
    centers[k+2]=((.042+.2*v*v)*sin(frac(.95*t+u)*3.14159))**2;
  }
  let gap=0,nearest=0,fleck=0;
  function lace(x,y){
    const cell=3*((floor(y)-y0)*stride+floor(x)-x0);
    let a=9,b=9,c=9;
    fleck=-3;
    for(let q=-1;q<=1;q++)for(let p=-1;p<=1;p++){
      const k=cell+3*(q*stride+p);
      const d=(centers[k]-x)**2+(centers[k+1]-y)**2;
      c=min(c,max(d,b));b=min(b,max(d,a));a=min(a,d);
      fleck=max(fleck,centers[k+2]-d);
    }
    nearest=sqrt(a);
    gap=sqrt(b)-nearest-.0925*clamp(1-(sqrt(c)-sqrt(b))/.37)**2;
  }
  function front(y){
    return .23*sin(y*2.31+t*2.86)+.32*sin(y*1.42-t*1.7)+.072*sin(y*5.1+t*4.8);
  }
  const radius=size*1.4;
  const caps=[];
  for(let j=29;j<=37;j++){
    hash(j,31.9);
    const a=t*(2.5+u*1.8)+v*6.283;
    caps[j]={
      x:front((j+.5)*radius)/radius-.25*sin(a)-.31*(u-.5),
      y:j+.5-.12*sin(a*.71), r:.47+.38*v+.08*cos(a),
      bx:.39+.14*v,by:.34+.1*sin(a),br:.225+.17*u+.06*cos(a*1.4),tr:.36+.23*v
    };
  }
  function edge(x,y){
    const j=floor(y);
    let dist=10;
    for(let i=j-1;i<=j+1;i++){
      const p=caps[i],a=x-p.x,b=y-p.y;
      dist=min(dist,sqrt((a*.94)**2+b*b)-p.r,
        sqrt((a+p.bx)**2+(b+p.by)**2)-p.br,
        sqrt((.88*a-.42)**2+(b-.28)**2)-p.tr);
    }
    return dist*radius;
  }

  // A finer, short grid follows the lip. Small pockets open through the
  // white cap and reveal the same continuously moving sheet underneath.
  const step=2, start=max(0,floor(w-310)),nx=Math.ceil((w-start)/step)+1,ny=56;
  const skin=new Float32Array(nx*ny),rim=new Float32Array(nx*ny),shade=new Float32Array(nx*ny);
  for(let j=0;j<ny;j++){
    const wy=(H-j*step)*.027+3.75,y=wy+29.4;
    const wave=front(y),pulse=.19*sin(y*3.13+t*3.8)+.09*sin(y*6.27-t*4.57);
    const sy=y+.068*sin(y*4+t*3),crest=.018*sin(y*36+t*8),curlY=.038*sin(32*y+t*5);
    for(let i=0;i<nx;i++){
      const px=start+i*step,x=1.31+(w-12-px)*.022,d=x-1.56-wave,k=j*nx+i;
      if(d>=width*1.55+1){skin[k]=rim[k]=shade[k]=-1;continue}
      const wx=-px*.022+4.3*t;
      noise(wx*.25-t*.41,wy*.81+.18*t);
      const a=u,b=v;
      noise(wx*.49+t*.84+a*.84,wy*2.35-.23*t+b*.84);
      const c=u,e=v;
      noise(wx*1.41+t*.72+c*.72,wy*5.6+.37*t+e*.72);
      const sx=1.04*a+.67*c+.29*u-1, sw=1.04*b+.67*e+.29*v-1;
      const lip=edge((x-1.65+.21*pulse+.041*u)/radius,(y+.05*sx)/radius)+.052*sw+crest;
      const strip=(d+.25*sw+.76*pulse)/width;
      const thick=.33-.311*ramp(.15,1.04,strip);
      lace(((x-1.56-.42*wave)*.83-t*.79+.19*sx+.062*u)/size,(sy+.19*sw+.062*v)/size);
      const web=min(thick-gap,1.01-strip-sx*.29,d);
      const dots=min(fleck*3,1.24-strip);
      const holes=min(d-.52,.166-nearest);
      const curl=min(.067-abs(d+.5*pulse-.25+.24*sx+curlY),e-.53,d);
      const cover=max(min(max(-lip,web),-max(holes,curl)),dots);
      skin[k]=cover;
      rim[k]=.071-lip;
      shade[k]=min(cover, max(strip-.85,min(.30-d-.5*pulse-.24*sx-curlY,v-.4)));
    }
  }
  const foam=band('#A1CBD8',rim,nx,ny,step,step,0)
    +band('#E9F0F2',skin,nx,ny,step,step,0)
    +band('#BEDDE6',shade,nx,ny,step,step,0,.48);
  return {face:group('Current',surface)+group('Whitewater',transform(foam,start,0)),over:''};
}
 function fill(kind,time,duration=12,id='fill',seed=0){
  const t=Math.max(0,time),w=n(W*clamp(1-t/duration));
  const strength=smooth((W-w)/65)*smooth((w-130)/100);
  const fx=kind==='Cold'?melt(w,t,duration,strength):kind==='Drought'?erode(w,t,duration,strength,seed):water(w,t);
  const prefix=s=>s.replaceAll('id="','id="'+id+'-').replaceAll('url(#','url(#'+id+'-');
  const outer=w>0?path(ink,fx.outer||outline(w,0)):'';
  const clip=w>0?'<defs><clipPath id="'+id+'-in">'+path('#fff',fx.inner||outline(w,n(Math.min(12,w*.28)),kind==='Flood'))+'</clipPath></defs>':'';
  const interior=w>0?group(id+'-Body',prefix((fields[kind]||'')+fx.face),' clip-path="url(#'+id+'-in)"'):'';
  return group(id,outer+clip+interior+group(id+'-Particles',fx.over));
 }

 return {fill,W,H};
}
