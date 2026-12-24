shader_type spatial;
render_mode cull_disabled;
uniform float planet = 5000.;
uniform float cave = 0.;
uniform float pulse = -1.; uniform vec3 source = vec3(0.); // onde d’écholocalisation
uniform float snow = 0.; uniform float autumn = 0.; // l’automne roussit l’herbe, l’hiver blanchit la surface
varying vec4 land;
varying vec3 w; varying float h; varying vec3 up;
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y); }
float fbm(vec2 p){ return noise(p)*.55+noise(p*2.3+7.)*.3+noise(p*5.1+3.)*.15; }
void vertex(){
	w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; up=NORMAL;
	vec2 q=w.xz-vec2(0.,-200.); h=w.y+dot(q,q)/(2.*planet); land=vec4(pow(COLOR.rgb,vec3(1.35)),COLOR.a);
}
void fragment(){
	vec2 p=w.xz;
	float n=fbm(p*.045),m=fbm(p*.6),s=fbm(p*6.);
	float steep=1.-clamp(up.y,0.,1.);
	vec3 sand=mix(vec3(.80,.66,.40),vec3(.93,.82,.58),m);
	vec3 seabed=mix(vec3(.46,.62,.50),vec3(.74,.70,.46),smoothstep(-12.,-1.,h)*.7+m*.3);
	// Les biomes sombres ont des rives de vase ou de cendre, pas de sable clair.
	sand=mix(land.rgb*(.9+.4*m)+.03,sand,smoothstep(.27,.36,dot(land.rgb,vec3(.3,.59,.11))));
	vec3 grass=land.rgb*(.72+.55*n+.22*m);
	float green=smoothstep(.02,.10,land.g-max(land.r,land.b)); grass=mix(grass,vec3(.62,.47,.20)*(.55+.6*n),autumn*green*(.30+.45*n));
	vec3 rock=mix(vec3(.30,.27,.27),vec3(.52,.46,.42),m)*mix(vec3(1.),land.rgb*1.7,.35);
	vec3 c;
	if(cave>.5) c=land.rgb*(.7+.6*m)*(.75+.35*up.y);
	else {
		c=mix(seabed,sand,smoothstep(-1.2,.25,h));
		c=mix(c,grass,smoothstep(.9,2.2,h+m*1.2-.6));
		c=mix(c,rock,smoothstep(.26,.46,steep+m*.06)*smoothstep(-3.,1.5,h));
		c=mix(c,vec3(.93,.95,1.),smoothstep(48.,58.,h+m*8.)*smoothstep(.55,.3,steep));
		c=mix(c,vec3(.9,.94,1.),snow*smoothstep(.35,.1,steep)*smoothstep(.6,2.,h)*smoothstep(.25,.6,n+m*.5));
	}
	c*=.86+.26*s;
	// Le sable mouillé garde la trace des vagues.
	if(cave<.5) c*=mix(.72,1.,smoothstep(.05,.55,h+sin(TIME*.7+p.x*.05)*.12));
	if(h<0. && cave<.5){
		vec2 q=p*.55; float t=TIME*.5;
		float a=noise(q+vec2(t,-t*.7))+noise(q*1.7-vec2(t*.8,t));
		float ca=pow(1.-abs(a-1.)*1.35,7.);
		EMISSION=vec3(.35,.75,.65)*max(ca,0.)*.22*smoothstep(-16.,-1.,h);
	}
	float hot=1.-land.a;
	if(hot>.02){
		float f=fbm(p*.5+vec2(TIME*.09,TIME*.05)),cr=fbm(p*1.7-vec2(TIME*.05,0.));
		float melt=smoothstep(.35,.75,hot);
		c=mix(c,vec3(.10,.05,.05),melt);
		EMISSION=mix(vec3(0.),mix(vec3(1.,.16,.02),vec3(1.,.62,.12),f)*(1.5*smoothstep(.62,.36,cr)+.25),melt)*1.5;
	}
	if(pulse>=0.){ float d=distance(w,source); EMISSION+=vec3(.25,.9,1.)*smoothstep(2.6,0.,abs(d-pulse*42.))*(1.-pulse)*1.3+vec3(.05,.22,.26)*step(d,pulse*42.)*(1.-pulse)*(.4+m); }
	ALBEDO=cave>.5 ? c*.62 : min(c*c*1.15,vec3(.74,.77,.82)); ROUGHNESS=.95; SPECULAR=.15;
}
