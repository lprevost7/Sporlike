shader_type spatial;
render_mode cull_disabled;

// Livrée
uniform vec4 skin : source_color = vec4(.3,.8,.65,1.);
uniform vec4 belly : source_color = vec4(.9,.95,.8,1.);
uniform vec4 mark : source_color = vec4(.1,.5,.55,1.);
uniform vec4 emblem : source_color = vec4(0.);  // liseré lumineux du héros
uniform int pattern = 2;
uniform float coat = 0.;    // 0 peau souple, 1 écailles, 2 pelage, 3 chitine
// Mouvement
uniform float phase = 0.;   // horloge des membres
uniform float gait = 0.;    // amplitude de marche
uniform float swim = .3;    // amplitude d’ondulation
uniform float jaw = 0.;
uniform float reach = 0.;   // coup porté par les bras
uniform vec3 look = vec3(0.); // x lacet, y tangage de la tête
uniform float style = 0.;   // 0 quadrupède, 1 bipède, 2 insecte, 3 sauteur
uniform float neck = -.15;  // z où commence la tête
uniform float nape = 0.;    // hauteur de la nuque
uniform float squash = 0.;
// États visibles sur le corps
uniform float sleep = 0.; uniform float wound = 0.; uniform float hide = 0.;
uniform float frost = 0.; uniform float sweat = 0.; uniform float burn = 0.; uniform float flash = 0.;
uniform float youth = 0.;   // 1 nouveau-né : grosse tête, grands yeux
uniform float old = 0.;     // 1 vieillard : poil gris, dos bas
uniform float blink = 0.; uniform float brow = 0.; // paupières, et sourcils froncés des chasseurs
uniform float bloom = 2.;   // une onde parcourt le corps quand il change
uniform float ghost = 0.;
uniform vec4 garb : source_color = vec4(0.); uniform float weave = 0.; // vêtement : 0 tissu, 1 fourrure, 2 plaques, 3 masque
varying vec3 local; varying float worn;

float hash(vec3 p){ p=fract(p*vec3(.1031,.1030,.0973)); p+=dot(p,p.yxz+33.33); return fract((p.x+p.y)*p.z); }
float noise(vec3 p){
	vec3 i=floor(p), f=fract(p); f=f*f*(3.-2.*f);
	return mix(mix(mix(hash(i),hash(i+vec3(1.,0.,0.)),f.x),mix(hash(i+vec3(0.,1.,0.)),hash(i+vec3(1.,1.,0.)),f.x),f.y),mix(mix(hash(i+vec3(0.,0.,1.)),hash(i+vec3(1.,0.,1.)),f.x),mix(hash(i+vec3(0.,1.,1.)),hash(i+vec3(1.,1.,1.)),f.x),f.y),f.z);
}
float cells(vec3 p){
	vec3 i=floor(p), f=fract(p); float d=1.;
	for(int x=-1;x<=1;x++) for(int y=-1;y<=1;y++) for(int z=-1;z<=1;z++){
		vec3 o=vec3(float(x),float(y),float(z));
		vec3 q=o+vec3(hash(i+o),hash(i+o+7.),hash(i+o+13.))-f;
		d=min(d,dot(q,q));
	}
	return sqrt(d);
}

void vertex(){
	vec3 v=VERTEX; local=v;
	float kind=UV2.x,w=UV2.y; bool leg=kind>=1. && kind<2.;
	float hd=smoothstep(neck+.12,neck-.22,v.z)*(leg?1.-min(1.,w*3.):1.);
	// Un petit a une tête trop grande pour lui.
	float baby=1.+.34*youth*hd; v=vec3(v.x*baby,nape+(v.y-nape)*baby,neck+(v.z-neck)*mix(1.,baby,hd));
	if(leg){
		float p=phase+(kind-1.)*TAU,step=.25,lift=.17;
		if(style>2.5){ p=phase; step=.3; lift=.2; }         // les deux pattes ensemble
		else if(style>1.5){ p=phase*1.35+(kind-1.)*TAU; step=.13; lift=.1; }
		else if(style>.5){ step=.3; lift=.22; }
		float limp=1.-wound*.7*step*(v.x>0.?3.:0.);
		// Appui : le pied reste au sol et recule. Envol : il revient vite, genou plié.
		float s=fract(p/TAU),q=clamp((s-.58)/.42,0.,1.),sweep=s<.58?mix(1.,-1.,s/.58):mix(-1.,1.,q*q*(3.-2.*q)),up=sin(q*PI);
		v.z-=sweep*step*w*gait*limp; v.y+=up*lift*w*gait*limp; v.z-=sin(w*PI)*up*.09*gait;
		v.z+=.22*w*(1.-gait)*swim; v.y+=.16*w*w*swim*(1.-gait);
		v.y+=sleep*w*.18; v.z-=sleep*w*.16; v.x*=1.+sleep*w*.5;
	}
	else if(kind>=3. && kind<4.) v.y+=sin(phase*.9)*.14*w*(.4+swim);
	else if(kind>=4. && kind<5.) v.y+=sin(phase*1.6)*.2*w*(.15+reach+gait*.25);
	else if(kind>=5. && kind<6.){ v.x+=sin(phase-2.4-w)*.2*w*(.35+swim+gait*.3); v.y+=sin(TIME*1.1-w*2.)*.03*w; }
	else if(kind>=7. && kind<8.) v.y+=jaw*w*.16;
	else if(kind>=9. && kind<10.) v.x+=sin(TIME*2.3+v.z*3.)*.05*w;
	else if(kind>=10.){ v.z-=reach*w*.3; v.y+=sin(phase+v.x*9.)*.05*w*gait+reach*w*.12; }
	v.x+=sin(phase-v.z*4.2)*.085*swim*smoothstep(-.7,.6,v.z);
	// Chaque allure a son balancement : la marche bipède roule, le saut comprime puis détend.
	float hop=max(0.,sin(phase)),calm=leg?1.-w:1.;
	if(style>2.5) v.y+=hop*.2*gait;
	else if(style>1.5) v.y+=sin(phase*2.7)*.008*gait;
	else if(style>.5){ v.y+=abs(sin(phase))*.045*gait*calm; v.x+=sin(phase)*.03*gait*calm; v.z-=v.y*.10*gait; }
	else { v.y+=(abs(sin(phase))*.022+sin(phase*2.+v.z*3.)*.014)*gait*calm; v.x+=sin(phase-v.z*2.6)*.022*gait*calm; }
	v.y-=old*.05*hd+old*.03*calm;
	// La tête suit le regard, plonge pour manger et se relève.
	v.x+=(neck-v.z)*look.x*hd; v.y+=(neck-v.z)*look.y*hd; v.z+=(neck-v.z)*abs(look.y)*.25*hd;
	v.y*=1.-squash*.22; v.xz*=1.+squash*.12;
	if(COLOR.a>.6) v+=NORMAL*sin(TIME*mix(2.1+gait*4.,.9,sleep)+v.z*2.)*mix(.006,.014,sleep)*calm;
	// Le vêtement épouse le corps, quelle que soit sa forme.
	worn=0.;
	if(garb.a>.5 && COLOR.a>.7){
		worn=weave>2.5 ? smoothstep(.16,.13,UV.x)*step(.02,UV.x) : smoothstep(.27,.29,UV.x)*smoothstep(.70,.68,UV.x)*(leg?smoothstep(.45,.4,w):1.);
		float puff=weave>1.5&&weave<2.5 ? .035 : weave>.5&&weave<1.5 ? .05+.02*sin(v.z*60.+v.x*50.) : .022;
		v+=NORMAL*worn*puff;
	}
	VERTEX=v;
}

// Relief du tégument, estompé dès qu’il devient plus fin qu’un pixel.
vec3 emboss(vec3 n,vec3 at,float h,float k){
	vec3 dx=dFdx(at),dy=dFdy(at),a=cross(dy,n),b=cross(n,dx); float det=dot(dx,a);
	return normalize(abs(det)*n-k*sign(det)*(dFdx(h)*a+dFdy(h)*b));
}
void eye(vec2 p,vec3 iris,bool slit,vec3 lid,out vec3 c,out float rough,out vec3 glow){
	p.y-=look.y*.25; float r=length(p); glow=vec3(0.); rough=.08;
	c=mix(vec3(.90,.87,.80),vec3(.62,.50,.46),smoothstep(.55,1.05,r));
	float rim=.56+.07*youth,ring=smoothstep(rim+.03,rim-.02,r);
	vec3 tint=iris*(.45+.9*smoothstep(0.,rim,r))*(.85+.3*noise(vec3(atan(p.y,p.x)*5.,r*3.,1.)));
	tint=mix(tint,iris*.12,smoothstep(rim-.14,rim,r)); c=mix(c,tint,ring);
	float hole=slit?length(vec2(p.x*3.1,p.y))-.40:r-.25-.05*youth; c=mix(c,vec3(.012,.012,.02),smoothstep(.04,-.02,hole));
	glow+=vec3(.95)*smoothstep(.13,.07,length(p-vec2(.17,.2)))+vec3(.35)*smoothstep(.07,.03,length(p-vec2(-.16,-.18)));
	float top=mix(.58-brow*.3+brow*.42*-p.x,-1.4,blink)-p.x*p.x*.12,low=mix(-.86,-1.05,blink)+p.x*p.x*.1;
	float shut=max(smoothstep(.98,1.08,r),max(smoothstep(top-.02,top+.03,p.y),smoothstep(low+.02,low-.03,p.y)));
	c*=mix(.6,1.,smoothstep(0.,.34,top-p.y)); c=mix(c,lid*mix(.45,.9,smoothstep(0.,.12,max(p.y-top,low-p.y))),shut); glow*=1.-shut; rough=mix(rough,.6,shut);
}

void fragment(){
	if(dot(NORMAL,VIEW)<0.) NORMAL=-NORMAL;
	vec3 own=pow(COLOR.rgb,vec3(2.2)),c=own; float rough=.42,a=COLOR.a,pixel=length(fwidth(local)),spec=.4; vec3 light=vec3(0.),flat_n=NORMAL;
	if(a>.6){
		float trunk=smoothstep(.95,.98,a),limb=COLOR.g,foot=limb*smoothstep(.5,1.,UV2.y),m=0.,wild=noise(local*5.);
		if(a>.78){
			if(pattern==1) m=smoothstep(-.1,.35,sin(local.z*21.+wild*2.6+abs(local.x)*5.))*smoothstep(-.55,.15,UV.y);
			else if(pattern==2) m=1.-smoothstep(.27,.40,cells(local*6.5)+wild*.08);
			else if(pattern==3) m=smoothstep(.1,.62,UV.y+.18*(wild-.5)+.08*sin(local.z*17.))*(1.-limb);
			else if(pattern==4){ float d=cells(local*5.)+wild*.05; m=smoothstep(.20,.27,d)-smoothstep(.36,.44,d); }
			else if(pattern==5) m=smoothstep(-.1,.45,sin(local.z*13.+4.*sin(local.y*9.+local.x*7.)+wild*2.));
		}
		// Dos plus sombre, ventre plus clair, extrémités foncées : la même loi pour tous les vivants.
		vec3 base=skin.rgb*(.86+.28*noise(local*2.3+3.)); base=mix(base,base*.62+mark.rgb*.10,smoothstep(.15,1.,UV.y)*(a>.78?1.:0.));
		c=mix(base,mark.rgb*(.8+.35*wild),m*.88); c=mix(c,belly.rgb*(.9+.15*wild),smoothstep(-.02,-.78,UV.y)*(1.-limb*.6)*(a>.78?1.:0.));
		c=mix(c,mark.rgb*.55+c*.18,foot*.62);
		c=mix(vec3(.24,.03,.06),c,a>.78?COLOR.b:1.);
		c=mix(c,vec3(dot(c,vec3(.3,.6,.1)))*1.15+.03,old*(.35+.45*smoothstep(neck+.1,neck-.2,local.z)));
		if(coat<.5){ float f=1.-smoothstep(.25,.9,pixel*30.); if(f>.01) NORMAL=emboss(NORMAL,VERTEX,noise(local*26.)*.0035+noise(local*9.)*.006,f); rough=.52; spec=.38; }
		else if(coat<1.5){ float f=1.-smoothstep(.15,.6,pixel*24.); if(f>.01){ float d=cells(local*vec3(24.,24.,19.)); NORMAL=emboss(NORMAL,VERTEX,-d*.009,f); c*=mix(1.,.80+.28*smoothstep(.62,.12,d),f); } rough=.56; spec=.32; }
		else if(coat<2.5){ float f=1.-smoothstep(.2,.8,pixel*24.),h=noise(local*vec3(24.,20.,11.)+vec3(wild*2.,local.z*9.,0.))*.65+noise(local*vec3(52.,44.,24.)+vec3(0.,local.z*14.,0.))*.35*f; if(f>.01) NORMAL=emboss(NORMAL,VERTEX,h*.008,f); c*=.80+.40*h; rough=.88; spec=.15; light+=c*.16*pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.5); }
		else { float seg=abs(fract(local.z*7.)-.5); c*=mix(.62,1.05,smoothstep(.02,.12,seg)); rough=.34; spec=.5; }
		if(worn>.4){
			vec3 g=garb.rgb; float edge=min(abs(UV.x-.285),abs(UV.x-.685));
			if(weave<.5) g*=.86+.14*sin(local.z*95.)*sin(local.x*95.+local.y*95.);
			else if(weave<1.5) g*=.72+.4*noise(local*vec3(38.,16.,38.));
			else if(weave<2.5){ float d=cells(local*7.); g*=.55+.75*smoothstep(.5,.18,d); }
			if(weave<2.5) g=mix(g*.55,g,smoothstep(.008,.018,edge));
			c=g; rough=.8;
		}
		float hollow=a>.78?COLOR.r:1.; c*=mix(.42,1.,hollow); AO=mix(.5,1.,hollow);
		if(trunk>.5 && emblem.a>.01){
			// Trois ocelles lumineux sur chaque flanc, de plus en plus petits : le signe de la lignée.
			float along=UV.x*9.-3.,spot=floor(along); if(spot>=0. && spot<=2. && abs(UV.y)<.9){ float size=.34-.06*spot,d=length(vec2(fract(along)-.5,(UV.y-.22)*1.25))/size; float e=smoothstep(1.,.80,d)*(1.-smoothstep(.1,.35,limb)); float core=smoothstep(.62,.45,d); c=mix(c,mix(mark.rgb*.5,emblem.rgb,core),e); light+=emblem.rgb*e*core*(.5+.25*sin(TIME*2.2-spot*1.3)); }
		}
		// Froid : givre sur le dos et les extrémités. Chaud : peau rougie, gouttes de sueur.
		float rime=smoothstep(.75,.25,noise(local*14.)+.55*(1.-clamp(flat_n.y*.5+.5,0.,1.))-.35*foot)*frost; c=mix(c,c*vec3(.62,.80,1.08),frost*.55); c=mix(c,vec3(.82,.92,1.),rime*.9); rough=mix(rough,.7,rime);
		float drop=smoothstep(.16,.10,cells(local*13.+vec3(0.,TIME*.10,0.))); c=mix(c,c*vec3(1.25,.68,.58)+vec3(.05,0.,0.),sweat*.6); rough=mix(rough,.05,sweat*drop); light+=vec3(.25)*drop*sweat*.5;
	}
	else if(a>.45) light+=own*1.6*(1.-sleep*.8);
	else if(a>.31){ vec3 glow; eye(UV,own,a>.38,skin.rgb,c,rough,glow); light+=glow; spec=.7; }
	else if(a>.1){ // membranes et pièces teintées avec la couleur des motifs
		c=mix(mark.rgb,skin.rgb,.22+.38*UV.x)*own; float rib=UV.y>5.?abs(fract(UV.y*5.+.5)-.5):.5; c*=mix(.58,1.,smoothstep(.02,.14,rib))*(.82+.4*UV.x); // les nervures ne tracent que les voiles
		 BACKLIGHT=c*.5; rough=.5; spec=.3;
	}
	c=mix(c,vec3(.12,.07,.06),burn*.5); light+=vec3(1.,.32,.05)*burn*.6*smoothstep(.55,.15,cells(local*5.+vec3(0.,-TIME*1.6,0.)));
	if(bloom<1.5){ float b=smoothstep(.34,0.,abs(local.z-mix(1.4,-1.5,bloom))); vec3 glow=emblem.a>.01?emblem.rgb:vec3(.45,1.,.8); light+=glow*b*1.5; }
	ALBEDO=c; ROUGHNESS=rough; SPECULAR=spec; RIM=.16; RIM_TINT=.75;
	if(hide>.01 && mod(floor(FRAGCOORD.x)+floor(FRAGCOORD.y)*1.7,3.)<hide*2.6) discard;
	EMISSION=light+vec3(1.,.35,.25)*flash*.9;
	if(ghost>.5){ ALBEDO=vec3(.3,.9,.7); EMISSION=vec3(.1,.5,.35); }
}
