const fs=require('fs');const V='REPO/Assets/_Game/Scripts/Unity/Views/';
let prims=[];
const C=(r,g,b)=>({r,g,b});
const PF={Box:(n,t,p,s,c)=>{prims.push({k:'box',p,s,c})},Cylinder:(n,t,p,r,h,c)=>{prims.push({k:'cyl',p,r,h,c})},Group:()=>null};
function js(src){return src.replace(/\/\/.*$/gm,'')
 .replace(/(\d)f\b/g,'$1').replace(/new Vector3\(/g,'V(').replace(/Vector3\.zero/g,'V(0,0,0)').replace(/new Color\(/g,'C(')
 .replace(/Color\[\] (\w+) = \{([^}]*)\};/g,'let $1=[$2];').replace(/for \((int|float) /g,'for(let ')
 .replace(/^(\s*)(Color|float|int|Transform|GameObject|Material) (?=\w+ =)/gm,'$1let ')
 .replace(/PlaceholderFactory\./g,'PF.').replace(/i \/ 2/g,'Math.floor(i/2)').replace(/i \/ 5/g,'Math.floor(i/5)');}
function run(body,flat){prims=[];new Function('PF','V','C','t','body','flat','ghost','pastel','ArtLibrary',js(body))(PF,(x,y,z)=>[x,y,z],C,0,0,flat,false,false,{Spawn:()=>1});return prims}
const out={};const src=fs.readFileSync(V+'FurnitureView.cs','utf8');
function meth(name){const m=new RegExp('static (void|GameObject) '+name+'\\([^)]*\\)\\s*\\{').exec(src);let i=m.index+m[0].length,d=1,j=i;while(d){const c=src[j++];if(c=='{')d++;if(c=='}')d--}return src.slice(i,j-1)}
const w=C(.8,.6,.4);
for(const [id,m,f] of [['drinks','DrinksStation'],['oven','Oven'],['pasta','PastaCooker'],['plancha','Plancha'],['range','Range'],['winefridge','WineFridge'],['wok','WokBurner'],['bamboo','BambooSteamer'],['kgrill','KoreanGrill'],['tandoor','Tandoor'],['stockpot','StockPot'],['rotisserie','Rotisserie'],['noodle','NoodleBoiler'],['bar','BarCounter'],['taps','BeerTaps'],['steamer','Steamer'],['stringlights','StringLights'],['awning','Awning'],['heater','Heater'],['neon','Neon'],['speaker','Speaker'],['parasol','Parasol',C(.96,.59,.49)]]) out[id]=run(meth(m),f||w);
function cas(name){let a=src.indexOf('case Catalog.'+name);a=src.indexOf('\n',a);const b=src.indexOf('break;',a);return src.slice(a,b).replace(/^.*Chairs\(.*$/gm,'').replace(/tintOverride != null \? flat : /g,'')}
for(const [id,n] of [['till','FurnTill2'],['walkin','FurnWalkIn'],['ramenbar','FurnRamenBar'],['fineset','FurnFineSet']]) out[id]=run(cas(n),w);
// grouped literal lines from the other views
function lines(file,re,extra={}){let s=fs.readFileSync(V+file,'utf8').split('\n').filter(l=>re.test(l)&&/(Box|Cylinder)\(/.test(l)).map(l=>{const m=/(PlaceholderFactory\.)?(Box|Cylinder)\(.*\)/.exec(l);let x=m[0];x=x.slice(x.search(/(Box|Cylinder)\(/));let d=0,i=0;for(;i<x.length;i++){if(x[i]=='(')d++;if(x[i]==')'&&--d==0)break}return 'PF.'+x.slice(0,i+1)+';'}).join('\n');
 prims=[];const names=Object.keys(extra);new Function('PF','V','C',...names,js(s))(PF,(x,y,z)=>[x,y,z],C,...names.map(n=>extra[n]));return prims}
const wood=C(.55,.38,.22),cream=C(.95,.91,.8),dark=C(.16,.16,.18),orange=C(.91,.47,.12);
const g=new Proxy({},{get:()=>0});
out.tinatruck=lines('StandView.cs',/"Truck (body|cab|hatch|wheel)/,{g,orange,dark});
out.rivalshop=lines('StandView.cs',/"Shop (floor|back|counter|roof)/,{g,main:C(.78,.2,.18)});
out.comboboard=lines('StandView.cs',/"Combo board/,{board:0});
out.closedsign=lines('StandView.cs',/"Closed sign (board|stripe)/,{sign:0});
out.k_sign=lines('KeepsakeView.cs',/"Sign /,{sign:0,wood,cream});out.k_mug=lines('KeepsakeView.cs',/"Mug /,{mug:0});
out.k_easel=lines('KeepsakeView.cs',/"(Easel|Canvas|Painted)/,{easel:0,wood,cream});out.k_spatula=lines('KeepsakeView.cs',/"(Hook|Spatula)/,{spat:0});out.k_lantern=lines('KeepsakeView.cs',/"Lantern (base|glass|top)/,{lan:0});
out.bin=lines('CleanView.cs',/"Bin /,{bin:0});
const h=x=>C((x>>16&255)/255,(x>>8&255)/255,(x&255)/255);
const B=(x,y,z,a,b,c,col)=>({k:'box',p:[x,y,z],s:[a,b,c],c:h(col)}),Y=(x,y,z,r,H,col)=>({k:'cyl',p:[x,y,z],r,h:H,c:h(col)});
out.stall=[B(0,.45,0,1.6,.9,.7,0x9C7248),B(-.75,1,-.3,.08,2,.08,0x6B4F35),B(.75,1,-.3,.08,2,.08,0x6B4F35),B(0,2.05,0,1.9,.1,1.1,0xE07A5F)];
out.tree=[Y(0,.6,0,.15,1.2,0x7A5536),B(0,1.8,0,1.4,1.3,1.4,0x5FA35A)];
out.pine=[B(0,.3,0,.3,.6,.3,0x6B4F35),B(0,1.1,0,1.6,1,1.6,0x2F6B4F),B(0,2,0,.9,.9,.9,0x2F6B4F)];
out.lamppole=[Y(0,1.5,0,.06,3,0x3A3D45),B(0,3,0,.3,.2,.3,0xFFE3A8)];
out.stage=[B(0,.5,0,6,1,3,0x4A3F5E),B(0,2.2,-1.4,6,2.4,.2,0x8F6AD0)];
out.pumpkinhay=[Y(-.6,.25,0,.3,.45,0xE8791F),Y(0,.25,.4,.35,.45,0xE8791F),B(1,.35,0,1.2,.7,.7,0xC9A23F)];
const T=0x1FC0C9,R=0xFFD23F,D=0x2A2A2E;
out.mytruck=[B(0,.55,.6,3.6,.2,1.8,T),B(0,1.7,-.3,3.6,2.2,.12,T),B(-1.75,1.7,.6,.12,2.2,1.8,T),B(1.75,1.7,.6,.12,2.2,1.8,T),B(0,.95,1.45,3.6,.7,.12,T),B(0,1.32,1.55,3.2,.08,.35,R),B(0,2.85,.6,3.7,.14,1.9,R),B(0,2.6,1.9,3.4,.08,.9,R),B(-2.45,1.2,.6,1.2,1.5,1.7,T),B(-2.45,1.55,1.47,.9,.6,.04,0xBFE3F0),...[-2.45,-.9,1.1].map(x=>B(x,.3,1.45,.6,.6,.2,D))];
const c=(r,gg,b)=>C(r,gg,b);
out.umbrella=[{k:'cyl',p:[0,2,0],r:.55,h:.06,c:c(.18,.44,.71)},{k:'cyl',p:[0,1.5,0],r:.02,h:1,c:c(.2,.2,.22)}];
out.clipboard=[{k:'box',p:[0,.2,0],s:[.28,.36,.03],c:c(.5,.34,.2)},{k:'box',p:[0,.2,.015],s:[.23,.3,.01],c:c(.97,.96,.92)},{k:'box',p:[0,.39,.02],s:[.1,.04,.02],c:c(.65,.67,.7)}];
out.phone=[{k:'box',p:[0,.1,0],s:[.1,.18,.02],c:c(.15,.16,.2)}];
out.pigeon=[{k:'cyl',p:[0,.1,0],r:.09,h:.14,c:c(.55,.57,.6)},{k:'cyl',p:[0,.2,.07],r:.05,h:.06,c:c(.42,.44,.5)}];
out.cards=[{k:'box',p:[-.06,0,0],s:[.1,.01,.14],c:c(1,1,1)},{k:'box',p:[.06,0,.02],s:[.1,.01,.14],c:c(.9,.35,.35)}];
out.fries=[{k:'box',p:[0,.05,0],s:[.14,.1,.1],c:c(.85,.2,.2)},{k:'box',p:[0,.13,0],s:[.11,.08,.07],c:c(.98,.82,.3)}];
out.trayfood=[{k:'box',p:[0,0,0],s:[.4,.03,.3],c:c(.75,.75,.78)},{k:'box',p:[0,.07,0],s:[.2,.1,.16],c:c(.85,.6,.3)}];
out.backpack=[{k:'box',p:[0,.3,0],s:[.45,.45,.25],c:h(0x1E8A34)}];
out.puddle=[{k:'cyl',p:[0,.01,0],r:.42,h:.02,c:c(.45,.36,.27)},{k:'box',p:[.5,.02,.2],s:[.18,.01,.13],c:c(.95,.93,.88)}];
out.flowerbox=[{k:'box',p:[0,0,0],s:[.9,.16,.16],c:wood},{k:'box',p:[0,.11,0],s:[.82,.07,.12],c:c(.37,.62,.34)},...[0,1,2,3,4,5].map(k=>({k:'box',p:[-.34+k*.136,.18+(k%2)*.035,0],s:[.085,.085,.085],c:k%2?c(.95,.5,.6):c(.98,.85,.4)}))];
const wl=c(.72,.78,.9),fl=c(.85,.86,.85),dk=c(.2,.2,.22);
out.restwalls=[{k:'box',p:[0,.04,0],s:[4,.08,4],c:fl},{k:'box',p:[0,.6,-2],s:[4,1.1,.1],c:wl},{k:'box',p:[-2,.6,0],s:[.1,1.1,4],c:wl},{k:'box',p:[0,.4,2],s:[4,.7,.1],c:wl},...[-1.2,0,1.2].map(x=>({k:'box',p:[x,1.05,2],s:[.14,2.1,.14],c:dk}))];
out.restcounter=[{k:'box',p:[0,.45,0],s:[4,.9,.6],c:c(.78,.7,.6)},{k:'box',p:[0,.92,0],s:[4.1,.06,.7],c:dk}];
out.restdoor=[{k:'box',p:[-.8,1.15,0],s:[.16,2.3,.16],c:dk},{k:'box',p:[.8,1.15,0],s:[.16,2.3,.16],c:dk},{k:'box',p:[0,2.3,0],s:[1.76,.14,.16],c:dk},{k:'box',p:[0,2.85,.05],s:[3.2,.7,.08],c:c(.3,.4,.55)},...Array.from({length:8},(_,i)=>({k:'box',p:[-.9+i*.25,2.3,.34],s:[.25,.06,.6],c:i%2?c(.97,.95,.9):c(.9,.32,.28)}))];
fs.writeFileSync('placeholders.json',JSON.stringify(out));for(const k in out)process.stdout.write(k+':'+out[k].length+' ');
