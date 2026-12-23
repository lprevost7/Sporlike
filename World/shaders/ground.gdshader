shader_type spatial;
render_mode cull_disabled;
uniform float planet = 5000.;
varying vec3 w; varying float h; varying vec3 up;
float hash(vec2 p){ return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 p){ vec2 i=floor(p),f=fract(p); f=f*f*(3.-2.*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y); }
float fbm(vec2 p){ return noise(p)*.55+noise(p*2.3+7.)*.3+noise(p*5.1+3.)*.15; }
void vertex(){
	w=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; up=NORMAL;
	vec2 q=w.xz-vec2(0.,-200.); h=w.y+dot(q,q)/(2.*planet);
}
void fragment(){
	vec2 p=w.xz;
	float n=fbm(p*.045),m=fbm(p*.6),s=fbm(p*6.);
	float steep=1.-clamp(up.y,0.,1.);
	vec3 sand=mix(vec3(.80,.66,.40),vec3(.93,.82,.58),m);
	vec3 seabed=mix(vec3(.46,.62,.50),vec3(.74,.70,.46),smoothstep(-12.,-1.,h)*.7+m*.3);
	vec3 grass=mix(vec3(.24,.40,.17),vec3(.50,.60,.27),n*.8+m*.35);
	grass=mix(grass,vec3(.62,.58,.20),smoothstep(.58,.75,fbm(p*.017+4.)));
	vec3 rock=mix(vec3(.30,.27,.27),vec3(.52,.46,.42),m);
	vec3 c=mix(seabed,sand,smoothstep(-1.2,.25,h));
	c=mix(c,grass,smoothstep(1.1,2.6,h+m*1.2-.6));
	c=mix(c,rock,smoothstep(.22,.42,steep+m*.06)*smoothstep(-3.,1.5,h));
	c=mix(c,vec3(.93,.95,1.),smoothstep(46.,56.,h+m*8.)*smoothstep(.55,.3,steep));
	c*=.86+.26*s;
	// Le sable mouillé garde la trace des vagues.
	c*=mix(.72,1.,smoothstep(.05,.55,h+sin(TIME*.7+p.x*.05)*.12));
	if(h<0.){
		vec2 q=p*.55; float t=TIME*.5;
		float a=noise(q+vec2(t,-t*.7))+noise(q*1.7-vec2(t*.8,t));
		float ca=pow(1.-abs(a-1.)*1.35,7.);
		EMISSION=vec3(.35,.75,.65)*max(ca,0.)*.22*smoothstep(-16.,-1.,h);
	}
	ALBEDO=c*c*1.15; ROUGHNESS=.95; SPECULAR=.15;
}
