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
varying vec3 local;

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
		float p=phase+(kind-1.)*TAU;
		v.z-=cos(p)*.2*w*gait;
		v.y+=max(0.,sin(p))*.16*w*gait;
		v.z+=.22*w*(1.-gait)*swim; v.y+=.16*w*w*swim*(1.-gait);
	}
	else if(kind>=3. && kind<4.) v.y+=sin(phase*.9)*.14*w*(.4+swim);
	else if(kind>=4. && kind<5.) v.y+=sin(phase*1.6)*.2*w*(.15+reach+gait*.25);
	else if(kind>=5. && kind<6.) v.x+=sin(phase-2.4-w)*.2*w*(.35+swim+gait*.4);
	else if(kind>=7. && kind<8.) v.y+=jaw*w*.16;
	else if(kind>=9. && kind<10.) v.x+=sin(TIME*2.3+v.z*3.)*.05*w;
	else if(kind>=10.){ v.z-=reach*w*.3; v.y+=sin(phase+v.x*9.)*.05*w*gait+reach*w*.12; }
	v.x+=sin(phase-v.z*4.2)*.085*swim*smoothstep(-.7,.6,v.z);
	v.y+=abs(sin(phase))*.03*gait;
	if(COLOR.a>.6) v+=NORMAL*sin(TIME*2.1)*.005;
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
		rough=.5;
	}
	else if(COLOR.a>.4){ EMISSION=own*1.6; }
	else if(COLOR.a>.1){ // nageoires et pièces teintées avec la couleur des motifs
		c=mix(mark.rgb,skin.rgb,.25+.35*UV.x)*own; c*=.82+.18*sin(UV.x*20.+UV.y*3.);
		rough=.45;
	}
	ALBEDO=c; ROUGHNESS=rough; SPECULAR=.4;
	RIM=.12; RIM_TINT=.8;
	EMISSION+=vec3(1.,.35,.25)*flash*.9;
	if(ghost>.5){ ALBEDO=vec3(.3,.9,.7); EMISSION=vec3(.1,.5,.35); }
}
