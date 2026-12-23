shader_type spatial;
render_mode cull_disabled;

uniform vec4 skin : source_color = vec4(.3,.8,.65,1.);
uniform vec4 belly : source_color = vec4(.9,.95,.8,1.);
uniform vec4 mark : source_color = vec4(.1,.5,.55,1.);
uniform int pattern = 2;
uniform float phase = 0.;   // horloge des membres
uniform float gait = 0.;    // amplitude de marche
uniform float swim = .3;    // amplitude d’ondulation
uniform float jaw = 0.;
uniform float reach = 0.;   // coup porté par les bras
uniform float flash = 0.;
uniform float ghost = 0.;
uniform vec4 emblem : source_color = vec4(0.);  // liseré lumineux du héros
uniform vec3 look = vec3(0.);     // x lacet, y tangage de la tête, z couché
uniform float sleep = 0.;         // sommeil : corps au sol, paupières closes
uniform float wound = 0.;         // boiterie
uniform float hide = 0.;          // camouflage
uniform float frost = 0.; uniform float burn = 0.;
uniform float style = 0.;         // 0 quadrupède, 1 bipède, 2 insecte, 3 sauteur
uniform float neck = -.15;        // z où commence la tête
uniform float squash = 0.;
uniform vec4 garb : source_color = vec4(0.); uniform float weave = 0.; // vêtement porté : 0 tissu, 1 fourrure, 2 plaques, 3 masque
varying vec3 local; varying float worn;

float hash(vec3 p){ return fract(sin(dot(p,vec3(12.98,78.23,37.71)))*43758.5453); }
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
	float kind=UV2.x,w=UV2.y;
	if(kind>=1. && kind<2.){
		float p=phase+(kind-1.)*TAU,step=.2,lift=.16;
		if(style>2.5){ p=phase; step=.3; lift=.22; }        // les deux pattes ensemble
		else if(style>1.5){ p=phase*1.35+(kind-1.)*TAU; step=.13; lift=.1; }
		else if(style>.5){ step=.27; lift=.2; }
		float limp=1.-wound*.7*step*(v.x>0.?3.:0.);
		v.z-=cos(p)*step*w*gait*limp;
		v.y+=max(0.,sin(p))*lift*w*gait*limp;
		v.z+=.22*w*(1.-gait)*swim; v.y+=.16*w*w*swim*(1.-gait);
		v.y+=sleep*w*.18; v.z-=sleep*w*.16; v.x*=1.+sleep*w*.5;
	}
	else if(kind>=3. && kind<4.) v.y+=sin(phase*.9)*.14*w*(.4+swim);
	else if(kind>=4. && kind<5.) v.y+=sin(phase*1.6)*.2*w*(.15+reach+gait*.25);
	else if(kind>=5. && kind<6.) v.x+=sin(phase-2.4-w)*.2*w*(.35+swim+gait*.4);
	else if(kind>=7. && kind<8.) v.y+=jaw*w*.16;
	else if(kind>=9. && kind<10.) v.x+=sin(TIME*2.3+v.z*3.)*.05*w;
	else if(kind>=10.){ v.z-=reach*w*.3; v.y+=sin(phase+v.x*9.)*.05*w*gait+reach*w*.12; }
	v.x+=sin(phase-v.z*4.2)*.085*swim*smoothstep(-.7,.6,v.z);
	// Chaque allure a son balancement : la marche bipède roule, le saut comprime puis détend.
	float hop=max(0.,sin(phase));
	if(style>2.5) v.y+=hop*.2*gait;
	else if(style>1.5) v.y+=sin(phase*2.7)*.008*gait;
	else if(style>.5){ v.y+=abs(sin(phase))*.045*gait; v.x+=sin(phase)*.03*gait*(1.-w); v.z-=v.y*.10*gait; }
	else { v.y+=abs(sin(phase))*.025*gait+sin(phase*2.+v.z*3.)*.014*gait; }
	// La tête suit le regard, plonge pour manger et se relève.
	float hd=smoothstep(neck+.12,neck-.22,v.z)*(kind>=1.&&kind<2.?0.:1.);
	v.x+=(neck-v.z)*look.x*hd; v.y+=(neck-v.z)*look.y*hd; v.z+=(neck-v.z)*abs(look.y)*.25*hd;
	v.y*=1.-squash*.22; v.xz*=1.+squash*.12;
	if(COLOR.a>.6) v+=NORMAL*sin(TIME*mix(2.1+gait*4.,.9,sleep)+v.z*2.)*mix(.006,.014,sleep);
	// Le vêtement épouse le corps, quelle que soit sa forme.
	worn=0.;
	if(garb.a>.5 && COLOR.a>.9){
		worn=weave>2.5 ? smoothstep(.16,.13,UV.x)*step(.02,UV.x) : smoothstep(.27,.29,UV.x)*smoothstep(.70,.68,UV.x);
		float puff=weave>1.5&&weave<2.5 ? .035 : weave>.5&&weave<1.5 ? .05+.02*sin(v.z*60.+v.x*50.) : .022;
		v+=NORMAL*worn*puff;
	}
	VERTEX=v;
}

void fragment(){
	if(dot(NORMAL,VIEW)<0.) NORMAL=-NORMAL;
	vec3 own=pow(COLOR.rgb,vec3(2.2));
	vec3 c=own; float rough=.28;
	if(COLOR.a>.6){
		float m=0.;
		if(COLOR.a>.9){
			if(pattern==1) m=smoothstep(.1,.35,sin(UV.x*46.+sin(UV.y*3.)*1.2))*smoothstep(-.5,.1,UV.y);
			else if(pattern==2) m=1.-smoothstep(.3,.38,cells(local*6.5));
			else if(pattern==3) m=smoothstep(.15,.62,UV.y+.12*sin(local.z*17.));
			else if(pattern==4){ float d=cells(local*5.); m=smoothstep(.22,.27,d)-smoothstep(.36,.42,d); }
			else if(pattern==5) m=smoothstep(.0,.35,sin(local.z*13.+4.*sin(local.y*9.+local.x*7.)));
		}
		c=mix(skin.rgb,mark.rgb,m*.9);
		float under=COLOR.a>.9?smoothstep(-.15,-.75,UV.y):0.;
		c=mix(c,belly.rgb,under);
		c*=.94+.12*hash(floor(local*70.));
		if(worn>.4){
			vec3 g=garb.rgb; float edge=min(abs(UV.x-.285),abs(UV.x-.685));
			if(weave<.5) g*=.86+.14*sin(local.z*95.)*sin(local.x*95.+local.y*95.);
			else if(weave<1.5) g*=.72+.4*hash(floor(local*vec3(38.,16.,38.)));
			else if(weave<2.5){ float d=cells(local*7.); g*=.55+.75*smoothstep(.5,.18,d); }
			if(weave<2.5) g=mix(g*.55,g,smoothstep(.008,.018,edge));
			c=g; under=0.;
		}
		rough=.5;
		if(COLOR.a>.9 && emblem.a>.01){
			// Trois chevrons lumineux sur les flancs, toujours visibles.
			float band=abs(fract(UV.x*9.-abs(UV.y)*.6)-.5); float zone=smoothstep(.30,.36,UV.x)*smoothstep(.72,.66,UV.x)*smoothstep(.75,.45,abs(UV.y-.05));
			float e=smoothstep(.10,.05,band)*zone; c=mix(c,emblem.rgb,e); EMISSION+=emblem.rgb*e*(.55+.25*sin(TIME*2.2-UV.x*9.));
		}
	}
	else if(COLOR.a>.4){ EMISSION=own*1.6*(1.-sleep*.8); }
	else if(COLOR.a>.1){ // nageoires et pièces teintées avec la couleur des motifs
		c=mix(mark.rgb,skin.rgb,.25+.35*UV.x)*own; c*=.82+.18*sin(UV.x*20.+UV.y*3.);
		rough=.45;
	}
	c=mix(c,c*vec3(.75,.88,1.05)+vec3(.18,.24,.3),frost*.7); c=mix(c,vec3(.12,.07,.06),burn*.5); EMISSION+=vec3(1.,.32,.05)*burn*.6*smoothstep(.55,.15,cells(local*5.+vec3(0.,-TIME*1.6,0.)));
	ALBEDO=c; ROUGHNESS=rough; SPECULAR=.4;
	if(hide>.01 && mod(floor(FRAGCOORD.x)+floor(FRAGCOORD.y)*1.7,3.)<hide*2.6) discard;
	RIM=.12; RIM_TINT=.8;
	EMISSION+=vec3(1.,.35,.25)*flash*.9;
	if(ghost>.5){ ALBEDO=vec3(.3,.9,.7); EMISSION=vec3(.1,.5,.35); }
}
